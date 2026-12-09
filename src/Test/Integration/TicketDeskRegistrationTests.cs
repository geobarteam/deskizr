using Deskizr.Application;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Deskizr.Test.Integration;

public sealed class TicketDeskRegistrationTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskRegistrationTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskRegistrationTests>>
{
    [Fact]
    [Trait("Rule", "BR-7")]
    public void Every_handler_and_query_interface_of_Application_resolves_from_the_API_s_container()
    {
        var contracts = typeof(ApplicationRegistration).Assembly.GetTypes()
            .Where(type => type.IsInterface)
            .Where(type => type.Name.EndsWith("Handler", StringComparison.Ordinal) || type.Name.EndsWith("Query", StringComparison.Ordinal))
            .ToList();

        using var scope = api.Services.CreateScope();
        foreach (var contract in contracts)
        {
            scope.ServiceProvider.GetService(contract).ShouldNotBeNull($"{contract.Name} is not registered: the convention of ApplicationRegistration found no class for it");
        }
    }
}
