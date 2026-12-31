using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace CtxPrism;

internal interface ICodeSender
{
    bool Ready { get; }
    Task SendAsync(string address, string code, CancellationToken ct);
}

internal sealed class SmtpSender : ICodeSender
{
    private static string? Setting(string name) => Environment.GetEnvironmentVariable($"PRISM_SMTP_{name}");
    public bool Ready => !string.IsNullOrWhiteSpace(Setting("HOST")) && MailAddress.TryCreate(Setting("FROM"), out _);

    public async Task SendAsync(string address, string code, CancellationToken ct)
    {
        using var smtp = new SmtpClient(Setting("HOST"), int.TryParse(Setting("PORT"), out var port) ? port : 587)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(Setting("USER"), Setting("PASSWORD"))
        };
        using var message = new MailMessage(Setting("FROM")!, address, "Код входа в Prism",
            $"Ваш код: {code}. Он действует 10 минут. Никому его не сообщайте. Если вы не запрашивали код, проигнорируйте письмо.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        await smtp.SendMailAsync(message, timeout.Token);
    }
}

internal sealed class EmailCodes(ICodeSender sender) : IDisposable
{
    private sealed record Challenge(string Address, byte[] Hash)
    {
        public int Attempts { get; set; }
    }

    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 20000 });
    private readonly Lock gate = new();
    public bool Ready => sender.Ready;

    internal async Task<string?> SendAsync(string email, CancellationToken ct)
    {
        email = email.Trim().ToLowerInvariant();
        if (!Ready || email.Length > 254 || !MailAddress.TryCreate(email, out var address) ||
            address.Address != email || email.Any(char.IsControl))
            return null;

        var code = RandomNumberGenerator.GetInt32(100_000_000).ToString("D8");
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        lock (gate)
        {
            if (cache.TryGetValue("wait:" + email, out _))
                return null;
            Put("wait:" + email, true, 1);
            if (cache.TryGetValue<string>("latest:" + email, out var previous) && previous is not null)
                cache.Remove(previous);
            Put("latest:" + email, id, 10);
            Put(id, new Challenge(email, SHA256.HashData(Encoding.UTF8.GetBytes(code))), 10);
        }

        try
        {
            await sender.SendAsync(email, code, ct);
            return id;
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException or OperationCanceledException or ArgumentException)
        {
            cache.Remove(id);
            return null;
        }
    }

    private void Put(string key, object value, int minutes) => cache.Set(key, value,
        new MemoryCacheEntryOptions { Size = 1, AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(minutes) });

    internal bool Pending(string id) => cache.TryGetValue(id, out Challenge? challenge) && challenge is not null;

    internal string? Verify(string id, string code)
    {
        lock (gate)
        {
            if (!cache.TryGetValue<Challenge>(id, out var challenge) || challenge is null)
                return null;
            var valid = CryptographicOperations.FixedTimeEquals(challenge.Hash, SHA256.HashData(Encoding.UTF8.GetBytes(code)));
            if (++challenge.Attempts >= 5 || valid)
                cache.Remove(id);
            return valid ? challenge.Address : null;
        }
    }

    internal bool AllowFactorAttempt(Guid stamp)
    {
        lock (gate)
        {
            var key = "attempts:" + stamp;
            var count = cache.Get<int>(key);
            if (count >= 5)
                return false;
            Put(key, count + 1, 1);
            return true;
        }
    }

    internal string Start(string address)
    {
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        Put("proof:" + key, address, 5);
        return key;
    }

    internal string? Read(string? key) => cache.Get<string>("proof:" + key);
    internal void End(string? key) => cache.Remove("proof:" + key);

    public void Dispose() => cache.Dispose();
}
