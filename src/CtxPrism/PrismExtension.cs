using Microsoft.AspNetCore.Http;
using CtxUi.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace CtxPrism;

public sealed class PrismExtension : IPanelExtension
{
    public void Register(ExtensionContext context)
    {
        context.Services.AddSingleton(new ProfileStore(Path.Combine(context.DataDirectory, "profiles.db")));
        context.Services.AddSingleton<ICabinetBinding>(services => services.GetRequiredService<ProfileStore>());
        context.Services.AddSingleton(new CabinetLinks(
            context.Configuration["SetupUrl"] ?? Environment.GetEnvironmentVariable("PRISM_SETUP_URL"),
            context.Configuration["SupportUrl"] ?? Environment.GetEnvironmentVariable("PRISM_SUPPORT_URL"),
            context.Configuration["RenewalUrl"] ?? Environment.GetEnvironmentVariable("PRISM_RENEWAL_URL")));
        context.Services.AddHttpClient<PrismUpdates>(client => client.Timeout = TimeSpan.FromSeconds(10));
        context.Services.AddScoped<IExtensionInitializer, ProfileInitializer>();
        context.Panel.AddSection<ProfilesPage>(() => "Prism");
    }

    public void MapCabinet(CabinetRoutes routes)
    {
        routes.MapPage<CabinetPage>("/");
        routes.MapGet("/activity.js", (_, _) => Task.FromResult(Results.Stream(
            typeof(PrismExtension).Assembly.GetManifestResourceStream("CtxPrism.activity.js")!, "text/javascript")));
    }

    private sealed class ProfileInitializer(ProfileStore profiles) : IExtensionInitializer
    {
        public Task InitializeAsync(CancellationToken ct) => profiles.InitializeAsync(ct);
    }
}
