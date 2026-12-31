using CtxUi.Extensions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CtxPrism.Tests;

public sealed class AccessTests : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
    private readonly CabinetIdentity identity = new("https://id.example.org", "alice");

    private async Task<ProfileStore> OpenAsync()
    {
        var store = new ProfileStore(path);
        await store.InitializeAsync();
        return store;
    }

    [Fact]
    public async Task Templates_are_opt_in_and_revocation_prevents_another_free_account()
    {
        var store = await OpenAsync();
        var template = Guid.NewGuid();
        var client = Guid.NewGuid();
        var issued = 0;
        Task<Guid?> Create(Guid id, string name, CancellationToken ct)
        {
            Assert.Equal(template, id);
            Assert.StartsWith("Alice · ", name);
            issued++;
            return Task.FromResult<Guid?>(client);
        }

        Task<bool> Register() => store.RegisterAsync(identity, "Alice", null, Create, default);
        Assert.False(await Register());
        Assert.Throws<ArgumentException>(() => store.Configure(new(true, false, false, null)));
        store.Configure(new(true, false, false, template));
        Assert.False(await store.RegisterAsync(new(AccessFlow.EmailIssuer, "user@example.org"), "Alice", null, Create, default));
        Assert.True(await Register());
        Assert.False(await Register());
        Assert.Equal(client, await store.ResolveAsync(identity, default));
        Assert.True(await store.RevokeAsync(Assert.Single(await store.ListAsync())));
        Assert.False(await Register());
        Assert.Equal(1, issued);
    }

    [Fact]
    public async Task Invitation_is_single_use_replaced_and_never_falls_back_to_public_registration()
    {
        var store = await OpenAsync();
        var client = Guid.NewGuid();
        store.Configure(new(true, true, true, Guid.NewGuid()));
        var old = store.Invite(client);
        var token = store.Invite(client);
        Task<bool> Join(string invite, string subject) => store.RegisterAsync(new(identity.Issuer, subject),
            "Guest", invite, (_, _, _) => throw new InvalidOperationException(), default);
        Assert.False(await Join(old, "alice"));
        Assert.True(await Join(token, "alice"));
        Assert.False(await Join(token, "bob"));
        Assert.Equal(client, await store.ResolveAsync(identity, default));
        var pending = store.Invite(client);
        store.Configure(new(false, false, false, null));
        store.Configure(new(false, false, true, null));
        Assert.False(await Join(pending, "bob"));
    }

    [Fact]
    public async Task New_factor_rotates_sessions_and_recovery_and_time_steps_are_single_use()
    {
        var store = await OpenAsync();
        await store.BindAsync(new(identity.Issuer, identity.Subject, Guid.NewGuid()));
        var original = store.Find(identity)!;
        Assert.True(store.EnableFactor(original.Stamp, "sealed", ProfileStore.Digest("recovery"), 20));
        var current = (await OpenAsync()).Find(identity)!;
        Assert.NotEqual(original.Stamp, current.Stamp);
        Assert.False(store.UseStep(current.Stamp, 20));
        Assert.True(store.UseStep(current.Stamp, 21));
        Assert.False(store.UseStep(current.Stamp, 21));
        Assert.False(store.Recover(current.Stamp, "wrong"));
        Assert.True(store.Recover(current.Stamp, "recovery"));
        Assert.False(store.Recover(current.Stamp, "recovery"));
        Assert.NotEqual(current.Stamp, store.Find(identity)!.Stamp);
        Assert.Null(store.Find(identity)!.Factor);
    }

    [Fact]
    public async Task Email_challenges_are_isolated_and_attempts_and_resends_are_limited()
    {
        var sender = new Sender();
        using var codes = new EmailCodes(sender);
        Assert.Null(await codes.SendAsync("a@example.org,b@example.org", default));
        var first = await codes.SendAsync("Alice@example.org", default);
        Assert.NotNull(first);
        Assert.Null(await codes.SendAsync("alice@example.org", default));
        Assert.Null(codes.Verify("unknown", sender.Code));
        Assert.Equal("alice@example.org", codes.Verify(first, sender.Code));
        Assert.Null(codes.Verify(first, sender.Code));
        var second = await codes.SendAsync("b@example.org", default);
        Assert.NotNull(second);
        for (var i = 0; i < 5; i++)
            Assert.Null(codes.Verify(second, "bad"));
        Assert.Null(codes.Verify(second, sender.Code));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/base")]
    public async Task Email_retry_clears_the_challenge_but_keeps_the_invitation(string pathBase)
    {
        using var codes = new EmailCodes(new Sender());
        var flow = new AccessFlow(await OpenAsync(), codes, new EphemeralDataProtectionProvider());
        var http = new DefaultHttpContext();
        http.Request.PathBase = pathBase;
        http.Request.Method = HttpMethods.Post;
        http.Request.ContentType = "application/json";
        var providers = new Dictionary<string, string>();
        var (_, _, invalid) = await flow.HandleAsync(http, null, providers);
        Assert.Equal(415, Assert.IsAssignableFrom<IStatusCodeHttpResult>(invalid).StatusCode);

        http.Request.ContentType = "application/x-www-form-urlencoded";
        http.Request.Headers.Cookie = "__Secure-Prism.Invite=token; __Secure-Prism.Email=challenge";
        http.Request.Form = new FormCollection(new() { ["action"] = "clear" });
        var (_, _, redirect) = await flow.HandleAsync(http, null, providers);
        Assert.All(http.Response.Headers.SetCookie, cookie => Assert.Contains($"path={pathBase}/cabinet/access", cookie));
        Assert.Equal(pathBase + "/cabinet/access", Assert.IsAssignableFrom<Microsoft.AspNetCore.Http.HttpResults.RedirectHttpResult>(redirect).Url);
        Assert.Contains(http.Response.Headers.SetCookie, value => value!.StartsWith("__Secure-Prism.Email="));
        Assert.DoesNotContain(http.Response.Headers.SetCookie, value => value!.StartsWith("__Secure-Prism.Invite="));
    }

    [Fact]
    public async Task Exhausted_email_challenge_returns_to_address_entry_without_losing_invitation()
    {
        var store = await OpenAsync();
        store.Configure(new(false, true, true, null));
        using var codes = new EmailCodes(new Sender());
        var id = await codes.SendAsync("guest@example.org", default);
        Assert.NotNull(id);
        var flow = new AccessFlow(store, codes, new EphemeralDataProtectionProvider());
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var http = new DefaultHttpContext();
            http.Request.Method = HttpMethods.Post;
            http.Request.ContentType = "application/x-www-form-urlencoded";
            http.Request.Headers.Cookie = $"__Secure-Prism.Invite=token; __Secure-Prism.Email={id}";
            http.Request.Form = new FormCollection(new() { ["action"] = "email", ["code"] = "wrong" });
            var (identity, _, _) = await flow.HandleAsync(http, null, new Dictionary<string, string>());
            Assert.Null(identity);
            Assert.Equal(attempt < 5, codes.Pending(id));
            Assert.Equal(attempt == 5, http.Response.Headers.SetCookie.Any(c => c!.StartsWith("__Secure-Prism.Email=")));
            Assert.DoesNotContain(http.Response.Headers.SetCookie, c => c!.StartsWith("__Secure-Prism.Invite="));
        }
    }

    private sealed class Sender : ICodeSender
    {
        public bool Ready => true;
        public string Code { get; private set; } = "";

        public Task SendAsync(string address, string code, CancellationToken ct)
        {
            Code = code;
            return Task.CompletedTask;
        }
    }

    public void Dispose()
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
        SqliteConnection.ClearPool(connection);
        File.Delete(path);
    }
}
