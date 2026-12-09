using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace Deskizr.Host.TicketDesk.Client;

/// <summary>
/// The client's composition: it calls the client's one registration method and registers nothing itself. An explicit
/// Program.Main, not top-level statements, so that Stryker.NET can compile the client for the mutation check (roadmap Q-6).
/// </summary>
public static class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");

        builder.Services.AddClient(builder.Configuration);

        await builder.Build().RunAsync();
    }
}
