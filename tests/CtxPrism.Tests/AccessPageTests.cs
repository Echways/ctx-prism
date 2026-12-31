using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CtxPrism.Tests;

public sealed class AccessPageTests
{
    [Theory]
    [InlineData(false, false, false, "email")]
    [InlineData(false, false, true, "code")]
    [InlineData(true, false, false, "nickname")]
    [InlineData(true, true, false, "factor")]
    public async Task Shows_only_fields_for_the_current_step(bool verified, bool registered, bool waiting, string field)
    {
        var body = await RenderAsync(new
        {
            Providers = new Dictionary<string, string> { ["github"] = "GitHub" },
            EmailEnabled = true, Open = true, Waiting = waiting, Verified = verified,
            Registered = registered, HasFactor = registered
        });
        Assert.Contains("action=\"/base/cabinet/access\"", body);
        Assert.Contains("__RequestVerificationToken", body);
        Assert.Equal(!verified && !waiting, body.Contains("/base/cabinet/access/provider/github"));
        foreach (var name in new[] { "email", "nickname", "code", "factor" })
            Assert.Equal(field == name, body.Contains($"name=\"{name}\""));
    }

    [Fact]
    public async Task Failed_send_preserves_escaped_email_and_associates_error_with_input()
    {
        const string email = "person&team@example.com";
        var body = await RenderAsync(new
        {
            Providers = new Dictionary<string, string>(),
            EmailEnabled = true, EmailAddress = email, Error = "Could not send access email."
        });
        Assert.Contains("name=\"email\"", body);
        Assert.Contains("value=\"person&amp;team@example.com\"", body);
        Assert.Contains("aria-describedby=\"access-error\"", body);
        Assert.Contains("id=\"access-error\"", body);
        Assert.Contains("Could not send access email.", body);
    }

    private static async Task<string> RenderAsync(object parameters)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddRazorComponents();
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        http.Request.PathBase = "/base";
        http.Request.Scheme = "https";
        http.Request.Host = new HostString("localhost");
        http.Response.Body = new MemoryStream();
        await new RazorComponentResult<AccessPage>(parameters).ExecuteAsync(http);
        http.Response.Body.Position = 0;
        return await new StreamReader(http.Response.Body).ReadToEndAsync();
    }
}
