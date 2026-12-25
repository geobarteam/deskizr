using System.Net;
using System.Net.Http.Json;
using Deskizr.Application.Home.Domain;
using Deskizr.Contracts.Home;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Home;

/// <summary>
/// P-001: the home page's API through the API's real entry point and container. The original's home page greets an Azure host
/// when its server has WEBSITE_SITE_NAME (<c>TicketDesk.Web.Client/Views/Home/Index.cshtml:30-35</c>); the port's API answers
/// where it runs. And DEV-3: an unhandled failure answers 500 as problem details without the exception.
/// </summary>
public sealed class TicketDeskHomeApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskHomeApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskHomeApiTests>>
{
    private static readonly Uri s_hosting = new("/api/home/hosting", UriKind.Relative);

    [Theory]
    [Trait("Item", "P-001")]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("deskizr-api", true)]
    public async Task Hosting_answers_an_Azure_App_Service_only_when_WEBSITE_SITE_NAME_is_set(string? siteName, bool onAzure)
    {
        using var client = Client(builder => builder.UseSetting("WEBSITE_SITE_NAME", siteName));

        var response = await client.GetAsync(s_hosting);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<HostingDto>()).ShouldBe(new HostingDto(onAzure));
    }

    [Fact]
    [Trait("Item", "P-001")]
    [Trait("Deviation", "DEV-3")]
    public async Task An_unhandled_failure_answers_500_as_problem_details_without_the_exception()
    {
        var platform = Substitute.For<IHostingPlatform>();
        platform.OnAzureAppService.Returns(_ => throw new InvalidOperationException("The platform secret is s3cr3t"));
        using var client = Client(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IHostingPlatform>();
            services.AddSingleton(platform);
        }));

        var response = await client.GetAsync(s_hosting);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain("s3cr3t");
        body.ShouldNotContain("InvalidOperationException");
        body.ShouldNotContain("   at ");
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.ShouldNotBeNull().Status.ShouldBe(StatusCodes.Status500InternalServerError);
        problem.Detail.ShouldBeNull();
    }

    private HttpClient Client(Action<Microsoft.AspNetCore.Hosting.IWebHostBuilder> configure) =>
        api.WithWebHostBuilder(configure).CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
