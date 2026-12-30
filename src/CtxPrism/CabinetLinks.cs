namespace CtxPrism;

public sealed class CabinetLinks(string? setup, string? support, string? renewal)
{
    public Uri? Setup { get; } = PublicLink(setup);
    public Uri? Support { get; } = PublicLink(support);
    public Uri? Renewal { get; } = PublicLink(renewal);

    private static Uri? PublicLink(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0 ? uri : null;
}
