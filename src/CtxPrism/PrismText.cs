using System.Globalization;

namespace CtxPrism;

internal static class PrismText
{
    internal static string T(string english, string russian) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? russian : english;

    internal static string Accounts => T("Accounts", "Аккаунты");
    internal static string Invitations => T("Invitations", "Приглашения");
    internal static string Registration => T("Registration", "Регистрация");
}
