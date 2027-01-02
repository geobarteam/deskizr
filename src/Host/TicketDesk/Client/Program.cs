using System.Globalization;
using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Users;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace Deskizr.Host.TicketDesk.Client;

/// <summary>
/// The client's composition: it calls the client's one registration method and registers nothing itself. An explicit
/// Program.Main, not top-level statements, so that Stryker.NET can compile the client for the mutation check (roadmap Q-6).
/// Before the first page, the client takes the culture of the <c>_culture</c> cookie (roadmap item P-002; the host then loads that
/// culture's resources), tells the browser that language, and starts following its navigations, for the language address's way back; and it reads the session token
/// kept in the browser's storage (roadmap item P-004).
/// </summary>
public static class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");

        builder.Services.AddClient(builder.Configuration);

        var host = builder.Build();
        var document = host.Services.GetRequiredService<IBrowserDocument>();
        var culture = await ClientCulture.ReadAsync(document);
        await document.SetLanguageAsync(culture.Name);
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        host.Services.GetRequiredService<NavigationReferrer>();
        await host.Services.GetRequiredService<ISessionTokenStore>().LoadAsync();

        await host.RunAsync();
    }
}
