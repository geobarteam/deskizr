using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Refit;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-018: the project administration's pages rendered with bUnit on the client's real registrations (BR-13), only the API clients and the
/// browser faked: the in-process twin of <c>ProjectSettingsParityTests</c> for what the pages do (<c>Views/ProjectSettings/</c>).
/// </summary>
public sealed class TicketDeskProjectSettingsPageTests : BunitContext
{
    private readonly IProjectSettingsApi _api = Substitute.For<IProjectSettingsApi>();

    public TicketDeskProjectSettingsPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<IProjectSettingsApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _api.GetProjectsAsync(Arg.Any<CancellationToken>()).Returns([new(1, "Default", "Default project", 37), new(2, "NullSoft", null, 0)]);
        _api.GetProjectAsync(2, Arg.Any<CancellationToken>()).Returns(new ProjectEditDto(new(2, "NullSoft", "NullSoft Rocks"), true, [new(1, "Default")]));
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Fact]
    [Trait("Item", "P-018")]
    public void The_list_shows_each_project_with_its_description_and_its_tickets()
    {
        var cut = Render<ProjectsPage>();

        cut.WaitForAssertion(() => cut.FindAll("main table tr.clickable td").Select(cell => cell.TextContent.Trim()).ShouldBe(["Default", "Default project", "37", "NullSoft", "", "0"]));
        cut.FindAll("main table tr.clickable td a").Select(link => link.GetAttribute("href")).ShouldBe(["/admin/project/1", "/admin/project/2"]);
        cut.FindAll("main table th").Select(cell => cell.TextContent.Trim()).ShouldBe(["Project", "Description", "Tickets"]);
        cut.Find("main .panel-footer a").GetAttribute("href").ShouldBe("/admin/project/new");
        cut.Find("#collapseProjectDescription").ClassList.ShouldNotContain("in");
    }

    [Fact]
    [Trait("Item", "P-018")]
    public void The_legends_button_shows_and_hides_more_information()
    {
        var cut = Render<ProjectsPage>();

        cut.Find("main legend .btn-link").Click();
        cut.Find("#collapseProjectDescription").ClassList.ShouldContain("in");
        cut.Find("#collapseProjectDescription").TextContent.ShouldContain("Projects are top-level containers for grouping tickets.");

        cut.Find("main legend .btn-link").Click();
        cut.Find("#collapseProjectDescription").ClassList.ShouldNotContain("in");
    }

    [Fact]
    [Trait("Item", "P-018")]
    public void A_click_on_a_row_opens_the_projects_edit_page()
    {
        var cut = Render<ProjectsPage>();
        cut.WaitForAssertion(() => cut.FindAll("main table tr.clickable").Count.ShouldBe(2));

        cut.FindAll("main table tr.clickable")[1].Click();

        Navigation.Uri.ShouldEndWith("/admin/project/2");
    }

    [Fact]
    [Trait("Item", "P-018")]
    public void A_list_the_api_cannot_give_fails_the_page()
    {
        _api.GetProjectsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));

        Should.Throw<InvalidOperationException>(() => Render<ProjectsPage>());
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_new_project_without_a_name_is_refused_with_the_fields_message()
    {
        var cut = Render<NewProjectPage>();

        cut.Find("form").Submit();

        cut.FindAll("main .validation-summary-errors li").Select(item => item.TextContent).ShouldBe(["The Project Name field is required."]);
        await _api.DidNotReceiveWithAnyArgs().CreateAsync(default!, default);
        Navigation.Uri.ShouldEndWith("/");
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_new_project_is_created_and_the_list_shows()
    {
        var cut = Render<NewProjectPage>();
        cut.Find("#ProjectName").Change("Alpha");
        cut.Find("#ProjectDescription").Change("The alpha project");

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Navigation.Uri.ShouldEndWith("/admin/projects"));
        await _api.Received(1).CreateAsync(new ProjectForm { ProjectName = "Alpha", ProjectDescription = "The alpha project" }, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_new_project_the_api_refuses_shows_its_messages_and_stays()
    {
        var refusal = await ProblemAsync("""{"title":"One or more validation errors occurred.","errors":{"ProjectName":["Too long."]}}""");
        _api.CreateAsync(Arg.Any<ProjectForm>(), Arg.Any<CancellationToken>()).ThrowsAsync(refusal);
        var cut = Render<NewProjectPage>();
        cut.Find("#ProjectName").Change("Alpha");

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.FindAll("main .validation-summary-errors li").Select(item => item.TextContent).ShouldBe(["Too long."]));
        Navigation.Uri.ShouldEndWith("/");
    }

    [Fact]
    [Trait("Item", "P-018")]
    public void The_edit_page_shows_the_project_and_offers_the_delete()
    {
        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 2));

        cut.WaitForAssertion(() => cut.Find("#ProjectName").GetAttribute("value").ShouldBe("NullSoft"));
        cut.Find("#ProjectDescription").GetAttribute("value").ShouldBe("NullSoft Rocks");
        cut.Find("main a.btn-danger").TextContent.Trim().ShouldBe("Delete");
        cut.Find("#delete-confirm").ClassList.ShouldNotContain("in");
        cut.FindAll("#delete-confirm #ReassignTo option").Select(option => $"{option.GetAttribute("value")}|{option.TextContent}").ShouldBe(["|-- select --", "1|Default"]);
    }

    [Fact]
    [Trait("Item", "P-018")]
    public void With_one_project_the_edit_page_offers_no_delete()
    {
        _api.GetProjectAsync(1, Arg.Any<CancellationToken>()).Returns(new ProjectEditDto(new(1, "Default", null), false, []));

        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 1));

        cut.WaitForAssertion(() => cut.Find("#ProjectName").GetAttribute("value").ShouldBe("Default"));
        cut.FindAll("main a.btn-danger").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-018")]
    public void The_edit_page_of_a_project_that_does_not_exist_goes_to_the_list()
    {
        _api.GetProjectAsync(9, Arg.Any<CancellationToken>()).Returns(new ProjectEditDto(null, false, []));

        Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 9));

        Navigation.Uri.ShouldEndWith("/admin/projects");
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_change_saved_goes_to_the_list()
    {
        _api.UpdateAsync(2, Arg.Any<ProjectForm>(), Arg.Any<CancellationToken>()).Returns(new ProjectSavedDto(true));
        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 2));
        cut.WaitForAssertion(() => cut.Find("#ProjectName").GetAttribute("value").ShouldBe("NullSoft"));
        cut.Find("#ProjectName").Change("NullSoft Two");

        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => Navigation.Uri.ShouldEndWith("/admin/projects"));
        await _api.Received(1).UpdateAsync(2, new ProjectForm { ProjectName = "NullSoft Two", ProjectDescription = "NullSoft Rocks" }, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_save_without_change_stays_on_the_page()
    {
        _api.UpdateAsync(2, Arg.Any<ProjectForm>(), Arg.Any<CancellationToken>()).Returns(new ProjectSavedDto(false));
        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 2));
        cut.WaitForAssertion(() => cut.Find("#ProjectName").GetAttribute("value").ShouldBe("NullSoft"));

        cut.Find("main form").Submit();

        await _api.Received(1).UpdateAsync(2, Arg.Any<ProjectForm>(), Arg.Any<CancellationToken>());
        Navigation.Uri.ShouldEndWith("/");
        cut.Find("#ProjectName").GetAttribute("value").ShouldBe("NullSoft");
        cut.FindAll("main .validation-summary-errors li").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-018")]
    public void A_change_the_api_refuses_shows_its_message_and_stays()
    {
        _api.UpdateAsync(2, Arg.Any<ProjectForm>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 2));
        cut.WaitForAssertion(() => cut.Find("#ProjectName").GetAttribute("value").ShouldBe("NullSoft"));

        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => cut.FindAll("main .validation-summary-errors li").Select(item => item.TextContent).ShouldBe(["The API could not be reached."]));
        Navigation.Uri.ShouldEndWith("/");
    }

    [Fact]
    [Trait("Item", "P-018")]
    public void The_delete_opens_its_dialog_and_cancel_closes_it()
    {
        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 2));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));

        cut.Find("main a.btn-danger").Click();
        cut.Find("#delete-confirm").ClassList.ShouldContain("in");
        cut.Find("#delete-confirm .modal-title").TextContent.ShouldBe("Are you sure you want to delete this project?");

        cut.Find("#delete-confirm .modal-footer button.btn-default").Click();
        cut.Find("#delete-confirm").ClassList.ShouldNotContain("in");

        cut.Find("main a.btn-danger").Click();
        cut.Find("#delete-confirm button.close").Click();
        cut.Find("#delete-confirm").ClassList.ShouldNotContain("in");
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_without_a_project_for_the_tickets_is_refused()
    {
        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 2));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));
        cut.Find("main a.btn-danger").Click();

        cut.Find("#delete-confirm form").Submit();

        cut.Find("#delete-confirm .field-validation-error").TextContent.ShouldBe("Please select a project.");
        await _api.DidNotReceiveWithAnyArgs().DeleteAsync(default, default!, default);
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_goes_to_the_list()
    {
        _api.DeleteAsync(2, Arg.Any<ReassignProject>(), Arg.Any<CancellationToken>()).Returns(new ProjectDeletedDto(true));
        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 2));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));
        cut.Find("main a.btn-danger").Click();
        cut.Find("#delete-confirm #ReassignTo").Change("1");

        cut.Find("#delete-confirm form").Submit();

        cut.WaitForAssertion(() => Navigation.Uri.ShouldEndWith("/admin/projects"));
        await _api.Received(1).DeleteAsync(2, new ReassignProject { ReassignTo = 1 }, Arg.Any<CancellationToken>());
    }

    /// <summary>After a delete the page goes to the list and reads the deleted project no more.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_reads_the_deleted_project_no_more()
    {
        _api.DeleteAsync(2, Arg.Any<ReassignProject>(), Arg.Any<CancellationToken>()).Returns(new ProjectDeletedDto(true));
        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 2));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));
        cut.Find("main a.btn-danger").Click();
        cut.Find("#delete-confirm #ReassignTo").Change("1");

        cut.Find("#delete-confirm form").Submit();

        cut.WaitForAssertion(() => Navigation.Uri.ShouldEndWith("/admin/projects"));
        await _api.Received(1).GetProjectAsync(2, Arg.Any<CancellationToken>());
    }

    /// <summary>A delete the original refuses shows the project's edit page again, read anew, its dialog closed.</summary>
    [Fact]
    [Trait("Item", "P-018")]
    public async Task A_delete_refused_shows_the_edit_page_again()
    {
        _api.DeleteAsync(2, Arg.Any<ReassignProject>(), Arg.Any<CancellationToken>()).Returns(new ProjectDeletedDto(false));
        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 2));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));
        cut.Find("main a.btn-danger").Click();
        cut.Find("#delete-confirm #ReassignTo").Change("1");

        cut.Find("#delete-confirm form").Submit();

        cut.WaitForAssertion(() => cut.Find("#delete-confirm").ClassList.ShouldNotContain("in"));
        await _api.Received(2).GetProjectAsync(2, Arg.Any<CancellationToken>());
        Navigation.Uri.ShouldEndWith("/");
    }

    [Fact]
    [Trait("Item", "P-018")]
    public void A_delete_the_api_cannot_do_fails_the_page()
    {
        _api.DeleteAsync(2, Arg.Any<ReassignProject>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var cut = Render<EditProjectPage>(parameters => parameters.Add(page => page.ProjectId, 2));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));
        cut.Find("main a.btn-danger").Click();
        cut.Find("#delete-confirm #ReassignTo").Change("1");

        Should.Throw<InvalidOperationException>(() => cut.Find("#delete-confirm form").Submit());
    }

    private static async Task<ApiException> ProblemAsync(string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/admin/projects");
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent(json, Encoding.UTF8, "application/problem+json") };
        return await ApiException.Create(request, HttpMethod.Post, response, RefitSettings.ForJsonContext(ApiJsonContext.Default));
    }
}

/// <summary>
/// P-018 on the client's real registrations with its real Refit client, only the network faked: each call goes to its route on the
/// configured address, and its answer is read back.
/// </summary>
public sealed class TicketDeskProjectSettingsClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri, string? Body)> _requested = [];

    public TicketDeskProjectSettingsClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task Each_call_goes_to_its_route_and_its_answer_is_read()
    {
        var projects = Services.GetRequiredService<IProjectSettingsServiceDelegate>();

        var list = await projects.GetProjectsAsync(CancellationToken.None);
        list.Error.ShouldBeNull();
        list.Value!.Single().ShouldBe(new ProjectListItemDto(1, "Default", "Default project", 37));
        (await projects.CreateAsync(new ProjectForm { ProjectName = "Alpha" }, CancellationToken.None)).ShouldBeEmpty();
        (await projects.GetProjectAsync(2, CancellationToken.None)).Value!.Project.ShouldBe(new ProjectDetailsDto(2, "NullSoft", null));
        (await projects.UpdateAsync(2, new ProjectForm { ProjectName = "Beta" }, CancellationToken.None)).Value.ShouldBe(new ProjectSavedDto(true));
        (await projects.DeleteAsync(2, new ReassignProject { ReassignTo = 1 }, CancellationToken.None)).Value.ShouldBe(new ProjectDeletedDto(true));

        _requested.ShouldBe([
            (HttpMethod.Get, new Uri("https://localhost:7028/api/admin/projects"), null),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/projects"), """{"projectName":"Alpha","projectDescription":null}"""),
            (HttpMethod.Get, new Uri("https://localhost:7028/api/admin/projects/2"), null),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/projects/2"), """{"projectName":"Beta","projectDescription":null}"""),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/projects/2/delete"), """{"reassignTo":1}""")]);
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri, string? Body)> requested) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            requested.Add((request.Method, request.RequestUri, body));
            var path = request.RequestUri!.AbsolutePath;
            var answer = (request.Method.Method, path) switch
            {
                ("GET", "/api/admin/projects") => """[{"projectId":1,"projectName":"Default","projectDescription":"Default project","numberOfTickets":37}]""",
                ("GET", _) => """{"project":{"projectId":2,"projectName":"NullSoft","projectDescription":null},"enableDelete":true,"reassignList":[]}""",
                ("POST", "/api/admin/projects/2") => """{"saved":true}""",
                ("POST", "/api/admin/projects/2/delete") => """{"backToList":true}""",
                _ => null,
            };
            return answer is null
                ? new HttpResponseMessage(HttpStatusCode.NoContent)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(answer, Encoding.UTF8, "application/json") };
        }
    }
}
