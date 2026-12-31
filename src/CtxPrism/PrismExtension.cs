using Microsoft.AspNetCore.Http;
using CtxUi.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace CtxPrism;

public sealed class PrismExtension : IPanelExtension
{
    public void Register(ExtensionContext context)
    {
        context.Services.AddSingleton(new ProfileStore(Path.Combine(context.DataDirectory, "profiles.db")));
        context.Services.AddSingleton<ICabinetBinding>(services => new Binding(
            services.GetRequiredService<ProfileStore>(), services.GetRequiredService<IServiceProviderIsKeyedService>()));
        context.Services.AddSingleton(new CabinetLinks(
            context.Configuration["SetupUrl"] ?? Environment.GetEnvironmentVariable("PRISM_SETUP_URL"),
            context.Configuration["SupportUrl"] ?? Environment.GetEnvironmentVariable("PRISM_SUPPORT_URL"),
            context.Configuration["RenewalUrl"] ?? Environment.GetEnvironmentVariable("PRISM_RENEWAL_URL")));
        context.Services.AddSingleton<ICodeSender, SmtpSender>();
        context.Services.AddSingleton<EmailCodes>();
        context.Services.AddScoped<AccessFlow>();
        context.Services.AddKeyedScoped<Func<HttpContext, CabinetIdentity?, IReadOnlyDictionary<string, string>,
            Task<(CabinetIdentity?, Guid?, IResult)>>>(AccessFlow.Key, (services, _) =>
                services.GetRequiredService<AccessFlow>().HandleAsync);
        context.Services.AddKeyedScoped<Func<CabinetIdentity, CancellationToken, Task<Guid?>>>(AccessFlow.Key,
            (services, _) => (identity, _) =>
                Task.FromResult(services.GetRequiredService<ProfileStore>().Find(identity)?.Stamp));
        context.Services.AddHttpClient<PrismUpdates>(client => client.Timeout = TimeSpan.FromSeconds(10));
        context.Services.AddScoped<IExtensionInitializer, ProfileInitializer>();
        context.Panel.AddCaption(() => "Prism")
            .AddSection<InvitationsPage>(() => PrismText.Invitations)
            .AddSection<ProfilesPage>(() => PrismText.Accounts)
            .AddSection<RegistrationSettings>(() => PrismText.Registration);
    }

    public void MapCabinet(CabinetRoutes routes)
    {
        routes.MapPage<CabinetPage>("/");
        routes.MapGet("/activity.js", (_, _) => Task.FromResult(Results.Stream(
            typeof(PrismExtension).Assembly.GetManifestResourceStream("CtxPrism.activity.js")!, "text/javascript")));
    }

    private sealed class Binding(ProfileStore store, IServiceProviderIsKeyedService services) : ICabinetBinding
    {
        public Task<Guid?> ResolveAsync(CabinetIdentity identity, CancellationToken cancellationToken)
        {
            // A legacy host cannot enforce an enrolled second factor.
            if (!services.IsKeyedService(typeof(Func<Guid, string, CancellationToken, Task<Guid?>>), AccessFlow.Key)
                && store.Find(identity)?.Factor is not null)
                return Task.FromResult<Guid?>(null);

            if (identity.Issuer == AccessFlow.EmailIssuer && !store.Policy().Email)
                return Task.FromResult<Guid?>(null);
            return store.ResolveAsync(identity, cancellationToken);
        }
    }

    private sealed class ProfileInitializer(ProfileStore profiles) : IExtensionInitializer
    {
        public Task InitializeAsync(CancellationToken ct) => profiles.InitializeAsync(ct);
    }
}
