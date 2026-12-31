using System.Security.Cryptography;
using CtxUi.Extensions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using OtpNet;

namespace CtxPrism;

internal sealed class AccessFlow(ProfileStore store, EmailCodes codes, IDataProtectionProvider protection)
{
    internal const string Key = "CtxUi.Cabinet.Access.v1";
    internal const string EmailIssuer = "urn:ctx-ui:email";
    private const string Root = "/cabinet/access";
    private const string EmailCookie = "__Secure-Prism.Email";
    private const string InviteCookie = "__Secure-Prism.Invite";
    private const string ProofCookie = "__Secure-Prism.Verified";
    private const string SetupCookie = "__Secure-Prism.Setup";
    private readonly IDataProtector factor = protection.CreateProtector("Prism.Factor.v1");

    internal async Task<(CabinetIdentity?, Guid?, IResult)> HandleAsync(HttpContext http, CabinetIdentity? proof,
        IReadOnlyDictionary<string, string> providers)
    {
        var request = http.Request;
        CookieOptions Cookie() => new()
        {
            Path = request.PathBase + Root,
            Secure = true,
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromMinutes(10)
        };

        var ct = http.RequestAborted;
        if (HttpMethods.IsPost(request.Method) && !request.HasFormContentType)
            return (null, null, Results.StatusCode(StatusCodes.Status415UnsupportedMediaType));

        var form = HttpMethods.IsPost(request.Method) ? await request.ReadFormAsync(ct) : null;
        string Field(string name) => form?[name].ToString().Trim() ?? "";
        var action = Field("action");
        var policy = store.Policy();
        var invite = request.Cookies[InviteCookie];
        var emailEnabled = policy.Email && codes.Ready;
        var emailId = request.Cookies[EmailCookie];
        var waiting = emailEnabled && emailId is not null && codes.Pending(emailId);
        var proofKey = request.Cookies[ProofCookie];
        if (proof is null && emailEnabled && codes.Read(proofKey) is { } email)
            proof = new(EmailIssuer, email);
        void Clear(bool keepInvitation = false)
        {
            codes.End(proofKey);
            foreach (var name in new[] { ProofCookie, EmailCookie, SetupCookie })
                http.Response.Cookies.Delete(name, Cookie());
            if (!keepInvitation)
                http.Response.Cookies.Delete(InviteCookie, Cookie());
        }
        var nickname = Field("nickname");
        LoginAccount? Find() => proof is null ? null : store.Find(proof);
        (CabinetIdentity?, Guid?, IResult) Page(string? error = null, string? setup = null, string? recovery = null)
        {
            var current = Find();
            return (null, null, new RazorComponentResult<AccessPage>(new
            {
                EmailAddress = action == "send" && !waiting ? Field("email") : null,
                Providers = providers, EmailEnabled = emailEnabled, EmailProof = proof?.Issuer == EmailIssuer, Waiting = waiting, Nickname = nickname,
                Verified = proof is not null, Registered = current is not null,
                HasFactor = current?.Factor is not null,
                Open = policy.Open, Invitation = policy.Invitations && invite is not null,
                Error = error, Setup = setup, Recovery = recovery
            }));
        }

        if (action == "clear")
        {
            Clear(keepInvitation: true);
            return (null, null, Results.LocalRedirect(request.PathBase + Root));
        }
        if (action == "invite" && policy.Invitations && Field("invite").Length == 64 && Field("invite").All(Uri.IsHexDigit))
        {
            http.Response.Cookies.Append(InviteCookie, Field("invite"), Cookie());
            return (null, null, Results.LocalRedirect(request.PathBase + Root));
        }
        if (action == "send" && emailEnabled && proof is null)
        {
            if (await codes.SendAsync(Field("email"), ct) is not { } challenge)
                return Page("Проверьте адрес и повторите отправку через минуту.");
            http.Response.Cookies.Append(EmailCookie, challenge, Cookie());
            waiting = true;
            return Page();
        }
        if (action == "email" && emailEnabled && proof is null)
        {
            if (!waiting || codes.Verify(emailId!, Field("code")) is not { } address)
            {
                if (waiting && codes.Pending(emailId!))
                    return Page("Неверный код. Проверьте цифры в последнем письме.");
                http.Response.Cookies.Delete(EmailCookie, Cookie());
                waiting = false;
                return Page("Код больше не действует. Запросите новый.");
            }
            http.Response.Cookies.Delete(EmailCookie, Cookie());
            waiting = false;
            proof = new(EmailIssuer, address);
            proofKey = codes.Start(address);
            http.Response.Cookies.Append(ProofCookie, proofKey, Cookie());
            return Page();
        }

        if (action is not ("continue" or "enable"))
            return Page();
        if (proof is null)
            return Page("Время подтверждения истекло. Войдите заново.");

        var account = store.Find(proof);
        if (account is null)
        {
            var create = http.RequestServices.GetRequiredKeyedService<Func<Guid, string, CancellationToken, Task<Guid?>>>(Key);
            if (!await store.RegisterAsync(proof, nickname, invite, create, ct))
            {
                return Page("Регистрация недоступна. Проверьте имя и приглашение или обратитесь к оператору.");
            }
            account = store.Find(proof);
            if (account is null)
                return (null, null, Results.StatusCode(403));
            http.Response.Cookies.Delete(InviteCookie, Cookie());
        }

        if (account.Factor is not null)
        {
            if (!codes.AllowFactorAttempt(account.Stamp))
                return Page("Слишком много попыток. Подождите минуту.");
            var input = Field("factor");
            if (input.Length == 32 && store.Recover(account.Stamp, input.ToUpperInvariant()))
                return Page("Резервный код использован. Настройте второй фактор заново.");

            try
            {
                var totp = new Totp(Base32Encoding.ToBytes(factor.Unprotect(account.Factor)));
                if (input.Length != 6 || !totp.VerifyTotp(input, out var step, VerificationWindow.RfcSpecifiedNetworkDelay)
                    || !store.UseStep(account.Stamp, step))
                    return Page("Введите новый код аутентификатора или резервный код.");
            }
            catch (CryptographicException)
            {
                return Page("Используйте резервный код или обратитесь к администратору.");
            }
        }
        else if (Field("setup") == "yes" || action == "enable")
        {
            var secret = Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20));
            var protector = factor.CreateProtector(account.Stamp.ToString()).ToTimeLimitedDataProtector();
            if (action == "enable" && request.Cookies[SetupCookie] is { } pending)
            {
                try { secret = protector.Unprotect(pending); }
                catch (CryptographicException) { return Page("Начните настройку заново."); }
                var totp = new Totp(Base32Encoding.ToBytes(secret));
                if (!totp.VerifyTotp(Field("factor"), out var step, VerificationWindow.RfcSpecifiedNetworkDelay))
                    return Page("Проверьте код приложения.", secret);
                var recovery = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
                if (!store.EnableFactor(account.Stamp, factor.Protect(secret), ProfileStore.Digest(recovery), step))
                    return Page("Настройки изменились. Войдите заново.");
                Clear();
                return Page(recovery: recovery);
            }
            http.Response.Cookies.Append(SetupCookie, protector.Protect(secret, TimeSpan.FromMinutes(10)), Cookie());
            return Page(setup: secret);
        }

        Clear();
        return (proof, account.Stamp, Results.LocalRedirect(request.PathBase + "/cabinet/extensions/ctx-prism/"));
    }
}
