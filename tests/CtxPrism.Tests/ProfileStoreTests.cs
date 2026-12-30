using CtxPrism;
using CtxUi.Extensions;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CtxPrism.Tests;

public sealed class ProfileStoreTests
{
    [Fact]
    public async Task BindResolveRevokeAndRebindPreserveBindingIdentity()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

        try
        {
            var store = new ProfileStore(path);
            await store.InitializeAsync();

            var first = new ClientProfile("issuer", "alice", Guid.NewGuid());
            var second = new ClientProfile("issuer", "bob", Guid.NewGuid());

            var alice = new CabinetIdentity(first.Issuer, first.Subject);
            var bob = new CabinetIdentity(second.Issuer, second.Subject);
            var ct = CancellationToken.None;

            Assert.True(await store.BindAsync(first));
            Assert.True(await store.BindAsync(second));
            Assert.False(await store.BindAsync(new ClientProfile(first.Issuer, first.Subject, second.ClientId)));
            Assert.Equal(first.ClientId, await store.ResolveAsync(alice, ct));
            Assert.Equal(second.ClientId, await store.ResolveAsync(bob, ct));
            Assert.Null(await store.ResolveAsync(new CabinetIdentity("issuer", "ALICE"), ct));
            Assert.Null(await store.ResolveAsync(new CabinetIdentity("Issuer", "alice"), ct));

            var snapshot = (await store.ListAsync()).Single(p => p.Subject == first.Subject);
            Assert.True(await store.RevokeAsync(snapshot));
            Assert.Null(await store.ResolveAsync(alice, ct));

            var replacement = snapshot with { };
            Assert.True(await store.BindAsync(replacement));
            Assert.False(await store.RevokeAsync(snapshot));
            Assert.Equal(replacement.ClientId, await store.ResolveAsync(alice, ct));

            var reopened = new ProfileStore(path);
            await reopened.InitializeAsync();
            Assert.Equal(replacement.ClientId, await reopened.ResolveAsync(alice, ct));
            Assert.Equal(second.ClientId, await reopened.ResolveAsync(bob, ct));
        }
        finally
        {
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
            SqliteConnection.ClearPool(connection);

            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                var file = path + suffix;
                if (File.Exists(file))
                    File.Delete(file);
            }
        }
    }
}
