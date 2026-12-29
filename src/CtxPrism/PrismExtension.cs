using CtxUi.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace CtxPrism;

public sealed class PrismExtension : IPanelExtension
{
    public void Register(ExtensionContext context)
    {
        context.Services.AddSingleton(new ProfileStore(Path.Combine(context.DataDirectory, "profiles.db")));
        context.Services.AddScoped<IExtensionInitializer, ProfileInitializer>();
        context.Panel.AddSection<ProfilesPage>(() => "Prism");
    }

    private sealed class ProfileInitializer(ProfileStore profiles) : IExtensionInitializer
    {
        public Task InitializeAsync(CancellationToken ct) => profiles.InitializeAsync(ct);
    }
}
