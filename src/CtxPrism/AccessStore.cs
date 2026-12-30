using System.Security.Cryptography;
using System.Text;
using CtxUi.Extensions;
using Microsoft.Data.Sqlite;

namespace CtxPrism;

public sealed record RegistrationPolicy(bool Open, bool Email, bool Invitations, Guid? Template);
internal sealed record LoginAccount(Guid Stamp, string? Factor);

public sealed partial class ProfileStore
{
    private const string AccessSchema = """
        ALTER TABLE profiles ADD COLUMN nickname TEXT;
        ALTER TABLE profiles ADD COLUMN factor TEXT;
        ALTER TABLE profiles ADD COLUMN recovery TEXT;
        ALTER TABLE profiles ADD COLUMN last_step INTEGER NOT NULL DEFAULT -1;
        CREATE UNIQUE INDEX binding_stamp ON profiles(binding_id);
        CREATE TABLE registration (
            id INTEGER PRIMARY KEY CHECK(id=1), open INTEGER, email INTEGER, invitations INTEGER, template TEXT
        );
        INSERT INTO registration VALUES(1,0,0,0,NULL);
        CREATE TABLE invites (client TEXT PRIMARY KEY, digest TEXT UNIQUE NOT NULL, expires INTEGER NOT NULL);
        CREATE TABLE revoked (issuer TEXT, subject TEXT, PRIMARY KEY(issuer,subject));
        CREATE TRIGGER remember_revocation AFTER DELETE ON profiles BEGIN
            INSERT OR IGNORE INTO revoked VALUES(old.issuer,old.subject);
        END;
        PRAGMA user_version=2;
        """;

    internal static string Digest(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }

    private static RegistrationPolicy Policy(SqliteCommand query)
    {
        query.CommandText = "SELECT open,email,invitations,template FROM registration WHERE id=1";
        using var row = query.ExecuteReader();
        row.Read();
        return new(row.GetBoolean(0), row.GetBoolean(1), row.GetBoolean(2), row.IsDBNull(3) ? null : row.GetGuid(3));
    }

    public RegistrationPolicy Policy()
    {
        using var connection = Open();
        using var query = connection.CreateCommand();
        return Policy(query);
    }

    public void Configure(RegistrationPolicy policy)
    {
        if (policy.Open && policy.Template is null)
            throw new ArgumentException("Select a template client.");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var query = connection.CreateCommand();
        query.Transaction = transaction;
        query.CommandText = """
            UPDATE registration SET open=$open,email=$email,invitations=$invites,template=$template;
            DELETE FROM invites WHERE $invites=0;
            """;
        query.Parameters.AddWithValue("$open", policy.Open);
        query.Parameters.AddWithValue("$email", policy.Email);
        query.Parameters.AddWithValue("$invites", policy.Invitations);
        query.Parameters.AddWithValue("$template", (object?)policy.Template ?? DBNull.Value);
        query.ExecuteNonQuery();
        transaction.Commit();
    }

    public string Invite(Guid client)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        using var connection = Open();
        using var query = connection.CreateCommand();
        query.CommandText = """
            INSERT OR REPLACE INTO invites(client,digest,expires)
            SELECT $client,$digest,$expires FROM registration WHERE invitations=1;
            """;
        query.Parameters.AddWithValue("$client", client);
        query.Parameters.AddWithValue("$digest", Digest(token));
        query.Parameters.AddWithValue("$expires", DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds());
        if (query.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("Invitations are disabled.");
        return token;
    }

    internal LoginAccount? Find(CabinetIdentity identity)
    {
        using var connection = Open();
        using var query = connection.CreateCommand();
        query.CommandText = "SELECT binding_id,factor FROM profiles WHERE issuer=$iss AND subject=$sub";
        query.Parameters.AddWithValue("$iss", identity.Issuer);
        query.Parameters.AddWithValue("$sub", identity.Subject);
        using var row = query.ExecuteReader();
        return row.Read() ? new(row.GetGuid(0), row.IsDBNull(1) ? null : row.GetString(1)) : null;
    }

    internal async Task<bool> RegisterAsync(CabinetIdentity identity, string nickname, string? token,
        Func<Guid, string, CancellationToken, Task<Guid?>> create, CancellationToken ct)
    {
        if (nickname.Length is < 1 or > 48 || nickname.Any(char.IsControl))
            return false;

        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var query = connection.CreateCommand();
        query.Transaction = transaction;
        var policy = Policy(query);
        if (identity.Issuer == AccessFlow.EmailIssuer && !policy.Email)
            return false;
        query.Parameters.AddWithValue("$iss", identity.Issuer);
        query.Parameters.AddWithValue("$sub", identity.Subject);
        query.CommandText = "SELECT 1 FROM profiles WHERE issuer=$iss AND subject=$sub";
        if (query.ExecuteScalar() is not null)
            return false;

        Guid client;
        if (token is not null)
        {
            if (!policy.Invitations)
                return false;
            query.CommandText = "DELETE FROM invites WHERE digest=$digest AND expires>$now RETURNING client";
            query.Parameters.AddWithValue("$digest", Digest(token));
            query.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            if (!Guid.TryParse(query.ExecuteScalar() as string, out client))
                return false;
        }
        else
        {
            query.CommandText = "SELECT 1 FROM revoked WHERE issuer=$iss AND subject=$sub";
            if (!policy.Open || policy.Template is not Guid template || query.ExecuteScalar() is not null)
                return false;

            var name = $"{nickname} · {Convert.ToHexString(RandomNumberGenerator.GetBytes(6))}";
            if (await create(template, name, ct) is not Guid created)
                return false;
            client = created;
        }

        query.CommandText = """
            INSERT INTO profiles(issuer,subject,client_id,binding_id,nickname)
            VALUES($iss,$sub,$client,$stamp,$nickname)
            """;
        query.Parameters.AddWithValue("$client", client);
        query.Parameters.AddWithValue("$stamp", Guid.NewGuid());
        query.Parameters.AddWithValue("$nickname", nickname);
        query.ExecuteNonQuery();
        transaction.Commit();
        return true;
    }

    internal bool EnableFactor(Guid stamp, string protectedSecret, string recoveryDigest, long step)
    {
        using var connection = Open();
        using var query = connection.CreateCommand();
        query.CommandText = """
            UPDATE profiles SET binding_id=$new,factor=$factor,recovery=$recovery,last_step=$step
            WHERE binding_id=$stamp AND factor IS NULL
            """;
        query.Parameters.AddWithValue("$stamp", stamp);
        query.Parameters.AddWithValue("$new", Guid.NewGuid());
        query.Parameters.AddWithValue("$factor", protectedSecret);
        query.Parameters.AddWithValue("$recovery", recoveryDigest);
        query.Parameters.AddWithValue("$step", step);
        return query.ExecuteNonQuery() == 1;
    }

    internal bool UseStep(Guid stamp, long step)
    {
        using var connection = Open();
        using var query = connection.CreateCommand();
        query.CommandText = "UPDATE profiles SET last_step=$step WHERE binding_id=$stamp AND factor IS NOT NULL AND last_step<$step";
        query.Parameters.AddWithValue("$stamp", stamp);
        query.Parameters.AddWithValue("$step", step);
        return query.ExecuteNonQuery() == 1;
    }

    internal bool Recover(Guid stamp, string code)
    {
        using var connection = Open();
        using var query = connection.CreateCommand();
        query.CommandText = """
            UPDATE profiles SET binding_id=$new,factor=NULL,recovery=NULL,last_step=-1
            WHERE binding_id=$stamp AND recovery=$digest
            """;
        query.Parameters.AddWithValue("$stamp", stamp);
        query.Parameters.AddWithValue("$new", Guid.NewGuid());
        query.Parameters.AddWithValue("$digest", Digest(code));
        return query.ExecuteNonQuery() == 1;
    }
}
