using System.Reflection;
using Enfilade;

namespace CtxPrism;

public sealed class PrismUpdates(HttpClient http) : IVersionUpdates
{
    public static string CurrentVersion { get; } = typeof(PrismExtension).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    private readonly GitHubVersionUpdates releases = new(http, "Echways/ctx-prism");

    public Task<VersionUpdate?> CheckAsync(string currentVersion, CancellationToken cancellationToken) =>
        releases.CheckAsync(currentVersion, cancellationToken);
}
