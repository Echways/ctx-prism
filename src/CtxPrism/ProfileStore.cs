using Microsoft.Data.Sqlite;

namespace CtxPrism;

public sealed record ClientProfile(string Issuer, string Subject, Guid ClientId)
{
    public string? Nickname { get; init; }
    internal Guid BindingId { get; init; }
}

public sealed partial class ProfileStore(string databasePath) : CtxUi.Extensions.ICabinetBinding
{
    private readonly string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = databasePath
    }.ToString();

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(ct);
        using var transaction = connection.BeginTransaction();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version";
        var version = (long)(await command.ExecuteScalarAsync(ct))!;

        switch (version)
        {
            case 0:
                command.CommandText = """
                    CREATE TABLE profiles (
                        issuer TEXT NOT NULL COLLATE BINARY,
                        subject TEXT NOT NULL COLLATE BINARY,
                        client_id TEXT NOT NULL,
                        binding_id TEXT NOT NULL,
                        PRIMARY KEY (issuer, subject)
                    );
                    PRAGMA user_version = 1;
                    """;
                await command.ExecuteNonQueryAsync(ct);
                break;
            case 1:
            case 2:
                break;
            default:
                throw new InvalidOperationException($"Unsupported Prism database version {version}.");
        }

        if (version < 2)
        {
            command.CommandText = AccessSchema;
            await command.ExecuteNonQueryAsync(ct);
        }

        await transaction.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<ClientProfile>> ListAsync(CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT issuer, subject, client_id, binding_id, nickname
            FROM profiles
            ORDER BY issuer, subject;
            """;
        await using var reader = await command.ExecuteReaderAsync(ct);
        var profiles = new List<ClientProfile>();
        while (await reader.ReadAsync(ct))
        {
            profiles.Add(new ClientProfile(reader.GetString(0), reader.GetString(1), reader.GetGuid(2))
            {
                BindingId = reader.GetGuid(3),
                Nickname = reader.IsDBNull(4) ? null : reader.GetString(4)
            });
        }

        return profiles;
    }

    public async Task<bool> BindAsync(ClientProfile profile, CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO profiles (issuer, subject, client_id, binding_id)
            VALUES ($issuer, $subject, $client, $binding)
            ON CONFLICT (issuer, subject) DO NOTHING;
            """;
        command.Parameters.AddWithValue("$issuer", profile.Issuer);
        command.Parameters.AddWithValue("$subject", profile.Subject);
        command.Parameters.AddWithValue("$client", profile.ClientId);
        command.Parameters.AddWithValue("$binding", Guid.NewGuid());
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }

    /// <summary>Revoke only the binding captured by ListAsync.</summary>
    public async Task<bool> RevokeAsync(ClientProfile profile, CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DELETE FROM profiles
            WHERE issuer = $issuer AND subject = $subject AND binding_id = $binding;
            """;
        command.Parameters.AddWithValue("$issuer", profile.Issuer);
        command.Parameters.AddWithValue("$subject", profile.Subject);
        command.Parameters.AddWithValue("$binding", profile.BindingId);
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<Guid?> ResolveAsync(
        CtxUi.Extensions.CabinetIdentity identity,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT client_id
            FROM profiles
            WHERE issuer = $issuer AND subject = $subject;
            """;
        command.Parameters.AddWithValue("$issuer", identity.Issuer);
        command.Parameters.AddWithValue("$subject", identity.Subject);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is null or DBNull ? null : Guid.Parse((string)result);
    }
}
