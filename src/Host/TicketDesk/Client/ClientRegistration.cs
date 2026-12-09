using System.Text.Json.Serialization;
using Deskizr.Contracts.Home;
using Deskizr.Host.TicketDesk.Client.Home;
using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Deskizr.Host.TicketDesk.Client;

/// <summary>The JSON of every type that crosses the API, source-generated: each command, each DTO and the problem details of a failure. A type not listed here cannot be sent or read.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(ProblemDetails))]
[JsonSerializable(typeof(HostingDto))]
public sealed partial class ApiJsonContext : JsonSerializerContext;

public static class ClientRegistration
{
    /// <summary>The name of the API's HttpClient. A Refit client is added beside it with AddRefitGeneratedClient, the same base address and the same handler.</summary>
    public const string ApiClient = "Api";

    public static IServiceCollection AddClient(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var api = new Uri(configuration["Api:BaseAddress"]
            ?? throw new InvalidOperationException("Api:BaseAddress is not configured: set it in wwwroot/appsettings.json."));

        // Every request to the API carries the session: the cookie handler goes on every client.
        services.AddTransient<CookieHandler>();
        services.AddHttpClient(ApiClient, client => client.BaseAddress = api).AddHttpMessageHandler<CookieHandler>();

        // The Refit clients (source-generated from the interfaces of Contracts, on the JSON context above), the service delegates
        // and the view models of each feature are registered here, in this order.
        services.AddRefitGeneratedClient<IHomeApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api).AddHttpMessageHandler<CookieHandler>();

        services.AddSingleton(TicketDeskSettings.From(configuration));
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<IHomeServiceDelegate, HomeServiceDelegate>();

        services.AddScoped<ILayoutViewModel, LayoutViewModel>();
        services.AddScoped<IHomeViewModel, HomeViewModel>();
        return services;
    }
}
