using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Users.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Refit;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// P-020: the user administration's pages rendered with bUnit on the client's real registrations (BR-13), only the API client and the
/// browser (the roles list's select2 script, <c>wwwroot/js/admin-edit-user.js</c>) faked: the in-process twin of
/// <c>UserAdministrationParityTests</c> for what the pages do (<c>Views/UserAdministration/</c>).
/// </summary>
public sealed class TicketDeskUserAdministrationPageTests : BunitContext
{
    private const string StaffId = "72bdddfb-805a-4883-94b9-aa494f5f52dc";

    private static readonly RoleOptionDto[] s_roles =
        [new("TdPendingUsers", "Pending Approval"), new("TdHelpDeskUsers", "Help Desk Staff"), new("TdAdministrators", "Administrator")];

    private readonly IUserAdministrationApi _api = Substitute.For<IUserAdministrationApi>();

    private readonly BunitJSModuleInterop _script;

    public TicketDeskUserAdministrationPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<IUserAdministrationApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _script = JSInterop.SetupModule("./js/admin-edit-user.js");
        _api.GetUsersAsync(1, Arg.Any<CancellationToken>()).Returns(new UserListDto(
            [new("a1", "admin@example.com", "Admin User", ["Administrator"], false), new(StaffId, "staff@example.com", "HelpDesk User", ["Help Desk Staff", "Administrator"], true)],
            1,
            2));
        _api.GetUsersAsync(2, Arg.Any<CancellationToken>()).Returns(new UserListDto([new("z1", "zed", "Zed Zimmer", [], false)], 2, 2));
        _api.GetUserAsync(StaffId, Arg.Any<CancellationToken>()).Returns(new UserEditDto(Staff(), null, s_roles));
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Fact]
    [Trait("Item", "P-020")]
    public void The_list_shows_each_user_with_roles_and_lock()
    {
        var cut = Render<UsersPage>();

        cut.WaitForAssertion(() => cut.FindAll("main table tr.clickable td:first-child a").Select(link => link.TextContent.Trim())
            .ShouldBe(["Admin User (admin@example.com)", "HelpDesk User (staff@example.com)"]));
        cut.FindAll("main table tr.clickable td:first-child a").Select(link => link.GetAttribute("href")).ShouldBe(["/admin/user/a1", $"/admin/user/{StaffId}"]);
        cut.FindAll("main table tr.clickable")[1].QuerySelectorAll("td li").Select(item => item.TextContent).ShouldBe(["Help Desk Staff", "Administrator"]);
        cut.FindAll("main table tr.clickable td:nth-child(3) i").Select(icon => icon.ClassName).ShouldBe(["fa fa-2x fa-unlock", "fa fa-2x fa-lock text-danger"]);
        cut.FindAll("main table th").Select(cell => cell.TextContent.Trim()).ShouldBe(["User", "Roles", "Status"]);
        cut.FindAll("#userListBody .pagination li").Select(item => item.TextContent.Trim()).ShouldBe(["1", "2", "»"]);
        cut.Find("main a.btn-primary").GetAttribute("href").ShouldBe("/admin/new");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void The_pager_shows_another_page_in_place()
    {
        var cut = Render<UsersPage>();
        cut.WaitForAssertion(() => cut.FindAll("#userListBody .pagination li a").Count.ShouldBe(2));

        cut.FindAll("#userListBody .pagination li a")[0].Click();

        cut.WaitForAssertion(() => cut.FindAll("main table tr.clickable td:first-child a").Select(link => link.TextContent.Trim()).ShouldBe(["Zed Zimmer (zed)"]));
        Navigation.Uri.ShouldEndWith("/");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void The_list_opens_on_the_page_its_address_names()
    {
        var cut = Render<UsersPage>(parameters => parameters.Add(page => page.Page, 2));

        cut.WaitForAssertion(() => cut.FindAll("main table tr.clickable td:first-child a").Select(link => link.TextContent.Trim()).ShouldBe(["Zed Zimmer (zed)"]));
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void A_click_on_a_row_opens_the_users_page()
    {
        var cut = Render<UsersPage>();
        cut.WaitForAssertion(() => cut.FindAll("main table tr.clickable").Count.ShouldBe(2));

        cut.FindAll("main table tr.clickable")[1].Click();

        Navigation.Uri.ShouldEndWith($"/admin/user/{StaffId}");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void A_list_the_api_cannot_give_fails_the_page()
    {
        _api.GetUsersAsync(1, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));

        Should.Throw<InvalidOperationException>(() => Render<UsersPage>());
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_new_user_is_created_and_the_list_shows()
    {
        var cut = Render<NewUserPage>();
        cut.Find("#UserName").Input("morgan.diaz");
        cut.Find("#Email").Input("morgan.diaz@example.org");
        cut.Find("#Password").Input("Secret-12");
        cut.Find("#ConfirmPassword").Input("Secret-12");
        cut.Find("#DisplayName").Input("Morgan Diaz");

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Navigation.Uri.ShouldEndWith("/admin/users"));
        await _api.Received(1).CreateAsync(
            new Register { UserName = "morgan.diaz", Email = "morgan.diaz@example.org", Password = "Secret-12", ConfirmPassword = "Secret-12", DisplayName = "Morgan Diaz" },
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_refused_new_user_shows_the_messages_and_keeps_the_form()
    {
        _api.CreateAsync(Arg.Any<Register>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ProblemAsync("""{"title":"One or more validation errors occurred.","status":400,"errors":{"":["Name staff is already taken.","Email 'staff@example.org' is already taken."]}}"""));
        var cut = Render<NewUserPage>();
        cut.Find("#UserName").Input("staff");
        cut.Find("#Email").Input("staff@example.org");
        cut.Find("#Password").Input("Secret-12");
        cut.Find("#ConfirmPassword").Input("Secret-12");
        cut.Find("#DisplayName").Input("Morgan Diaz");

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.FindAll("main [data-dv=validation-summary] li, main [data-refusal]").Select(item => item.TextContent)
            .ShouldBe(["Name staff is already taken.", "Email 'staff@example.org' is already taken."]));
        cut.Find("#UserName").GetAttribute("value").ShouldBe("staff");
        cut.Find("#Password").GetAttribute("value").ShouldBeNullOrEmpty();
        Navigation.Uri.ShouldEndWith("/");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_new_user_without_a_user_name_is_refused_with_the_fields_message()
    {
        var cut = Render<NewUserPage>();

        cut.Find("form").Submit();

        cut.FindAll("main [data-dv=validation-summary] li, main [data-refusal]").Select(item => item.TextContent).ShouldContain("The Username field is required.");
        await _api.DidNotReceiveWithAnyArgs().CreateAsync(default!, default);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void The_edit_page_shows_the_account_and_starts_the_roles_list()
    {
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));

        cut.WaitForAssertion(() => cut.Find("#User_UserName").GetAttribute("value").ShouldBe("staff@example.com"));
        cut.Find("#User_Email").GetAttribute("value").ShouldBe("staff@example.org");
        cut.Find("#User_DisplayName").GetAttribute("value").ShouldBe("HelpDesk User");
        cut.Find("#IsLocked").HasAttribute("checked").ShouldBeFalse();
        cut.Find("#IsDisabled").HasAttribute("checked").ShouldBeTrue();
        cut.FindAll("main .text-muted.small").ShouldBeEmpty();
        cut.Find("main .panel-footer a:not(.btn)").GetAttribute("href").ShouldBe("/admin/users");
        var start = _script.VerifyInvoke("start");
        start.Arguments[0].ShouldBe(s_roles);
        start.Arguments[1].ShouldBe(Staff().Roles);
        start.Arguments[2].ShouldBe("TdPendingUsers");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void A_locked_account_shows_when_its_lock_ends()
    {
        var end = new DateTime(2026, 12, 24, 15, 30, 0, DateTimeKind.Utc);
        _api.GetUserAsync(StaffId, Arg.Any<CancellationToken>()).Returns(new UserEditDto(Staff() with { IsLocked = true, IsDisabled = false }, end, s_roles));

        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));

        cut.WaitForAssertion(() => cut.Find("#IsLocked").HasAttribute("checked").ShouldBeTrue());
        cut.Find("main .text-muted.small").TextContent.Trim().ShouldBe($"(unlock at: {end.ToLocalTime().ToString(System.Globalization.CultureInfo.CurrentCulture)})");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void The_edit_page_of_a_user_who_does_not_exist_goes_to_the_list()
    {
        _api.GetUserAsync("gone", Arg.Any<CancellationToken>()).Returns(new UserEditDto(null, null, s_roles));

        Render<EditUserPage>(parameters => parameters.Add(page => page.Id, "gone"));

        Navigation.Uri.ShouldEndWith("/admin/users");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_save_sends_the_account_with_the_roles_list_and_goes_to_the_list()
    {
        _script.Setup<string[]>("read").SetResult(["TdAdministrators"]);
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => _script.VerifyInvoke("start"));

        cut.Find("#User_DisplayName").Change("Help Desk Lead");
        cut.Find("#IsLocked").Change(true);
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Navigation.Uri.ShouldEndWith("/admin/users"));
        await _api.Received(1).UpdateAsync(
            StaffId,
            Arg.Is<UserAccountForm>(form => form.Id == StaffId && form.UserName == "staff@example.com" && form.Email == "staff@example.org"
                && form.DisplayName == "Help Desk Lead" && form.IsLocked && form.IsDisabled && form.Roles.SequenceEqual(new[] { "TdAdministrators" })),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_refused_save_shows_the_messages_and_keeps_what_was_typed()
    {
        _script.Setup<string[]>("read").SetResult(["TdHelpDeskUsers"]);
        _api.UpdateAsync(StaffId, Arg.Any<UserAccountForm>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ProblemAsync("""{"title":"One or more validation errors occurred.","status":400,"errors":{"":["Unable to change profile details for demo user."]}}"""));
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => _script.VerifyInvoke("start"));
        cut.Find("#User_DisplayName").Change("Changed Name");

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.FindAll("main [data-dv=validation-summary] li, main [data-refusal]").Select(item => item.TextContent).ShouldBe(["Unable to change profile details for demo user."]));
        cut.Find("#User_DisplayName").GetAttribute("value").ShouldBe("Changed Name");
        Navigation.Uri.ShouldEndWith("/");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task An_empty_display_name_is_refused_with_the_fields_message()
    {
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => _script.VerifyInvoke("start"));
        cut.Find("#User_DisplayName").Change(string.Empty);

        cut.Find("form").Submit();

        cut.FindAll("main [data-dv=validation-summary] li, main [data-refusal]").Select(item => item.TextContent).ShouldBe(["The Display Name field is required."]);
        await _api.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default!, default);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void The_delete_asks_first_then_deletes_and_goes_to_the_list()
    {
        _api.DeleteAsync(StaffId, Arg.Any<CancellationToken>()).Returns(new UserDeletedDto(true));
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));

        cut.Find("main a.btn-danger").Click();
        cut.Find("#delete-confirm").ClassList.ShouldContain("in");
        cut.Find("#delete-confirm .modal-title").TextContent.ShouldBe("Are you sure you want to delete this account?");
        cut.Find("#delete-confirm .modal-footer .btn-primary").Click();

        cut.WaitForAssertion(() => Navigation.Uri.ShouldEndWith("/admin/users"));
    }

    /// <summary>In demo mode the API refuses to delete a demo account with 400 and its message (DEV-46): the page shows it, as a refused save does.</summary>
    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_delete_the_api_refuses_shows_its_message_on_the_page()
    {
        _api.DeleteAsync(StaffId, Arg.Any<CancellationToken>())
            .ThrowsAsync(await ProblemAsync("""{"title":"One or more validation errors occurred.","status":400,"errors":{"":["Unable to change profile details for demo user."]}}"""));
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));
        cut.Find("main a.btn-danger").Click();

        cut.Find("#delete-confirm .modal-footer .btn-primary").Click();

        cut.WaitForAssertion(() => cut.FindAll("main [data-dv=validation-summary] li, main [data-refusal]").Select(item => item.TextContent).ShouldBe(["Unable to change profile details for demo user."]));
        cut.Find("#delete-confirm").ClassList.ShouldNotContain("in");
        Navigation.Uri.ShouldEndWith("/");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_delete_dialogs_cancel_closes_it()
    {
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));
        cut.Find("main a.btn-danger").Click();

        cut.Find("#delete-confirm .modal-footer .btn-default").Click();

        cut.Find("#delete-confirm").ClassList.ShouldNotContain("in");
        await _api.DidNotReceiveWithAnyArgs().DeleteAsync(default!, default);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_refused_delete_shows_the_users_page_again()
    {
        _api.DeleteAsync(StaffId, Arg.Any<CancellationToken>()).Returns(new UserDeletedDto(false));
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));
        cut.Find("#User_DisplayName").Change("Typed");
        cut.Find("main a.btn-danger").Click();

        cut.Find("#delete-confirm .modal-footer .btn-primary").Click();

        cut.WaitForAssertion(() => cut.Find("#User_DisplayName").GetAttribute("value").ShouldBe("HelpDesk User"));
        cut.Find("#delete-confirm").ClassList.ShouldNotContain("in");
        await _api.Received(2).GetUserAsync(StaffId, Arg.Any<CancellationToken>());
        Navigation.Uri.ShouldEndWith("/");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_roles_script_is_loaded_once_and_stopped_when_the_page_goes()
    {
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => _script.VerifyInvoke("start"));

        await DisposeComponentsAsync();

        JSInterop.VerifyInvoke("import", 1);
        _script.VerifyInvoke("stop");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void The_info_button_shows_and_hides_the_role_descriptions()
    {
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => cut.Find("#collapseRoleDescription").ClassList.ShouldNotContain("in"));

        cut.Find("main .input-group-btn button").Click();
        cut.Find("#collapseRoleDescription").ClassList.ShouldContain("in");
        cut.Find("#collapseRoleDescription dt").TextContent.ShouldBe("Pending Approval");

        cut.Find("main .input-group-btn button").Click();
        cut.Find("#collapseRoleDescription").ClassList.ShouldNotContain("in");
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void The_roles_list_starts_once_for_each_reading_of_the_user()
    {
        _api.DeleteAsync(StaffId, Arg.Any<CancellationToken>()).Returns(new UserDeletedDto(false));
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => _script.VerifyInvoke("start"));

        cut.Find("main .input-group-btn button").Click();
        _script.Invocations["start"].Count.ShouldBe(1);
        cut.Find("main a.btn-danger").Click();
        cut.Find("#delete-confirm .modal-footer .btn-primary").Click();

        cut.WaitForAssertion(() => _script.Invocations["start"].Count.ShouldBe(2));
        JSInterop.VerifyInvoke("import", 1);
    }

    [Fact]
    [Trait("Item", "P-020")]
    public void An_account_shown_unlocked_has_no_unlock_hint()
    {
        _api.GetUserAsync(StaffId, Arg.Any<CancellationToken>())
            .Returns(new UserEditDto(Staff() with { IsLocked = false }, new DateTime(2026, 12, 24, 15, 30, 0, DateTimeKind.Utc), s_roles));

        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));

        cut.WaitForAssertion(() => cut.Find("#User_UserName").GetAttribute("value").ShouldBe("staff@example.com"));
        cut.FindAll("main .text-muted.small").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task A_delete_goes_to_the_list_without_reading_the_user_again()
    {
        _api.DeleteAsync(StaffId, Arg.Any<CancellationToken>()).Returns(new UserDeletedDto(true));
        var cut = Render<EditUserPage>(parameters => parameters.Add(page => page.Id, StaffId));
        cut.WaitForAssertion(() => cut.FindAll("main a.btn-danger").Count.ShouldBe(1));
        cut.Find("main a.btn-danger").Click();

        cut.Find("#delete-confirm .modal-footer .btn-primary").Click();

        cut.WaitForAssertion(() => Navigation.Uri.ShouldEndWith("/admin/users"));
        await _api.Received(1).GetUserAsync(StaffId, Arg.Any<CancellationToken>());
    }

    private static UserAccountForm Staff() => new()
    {
        Id = StaffId,
        UserName = "staff@example.com",
        Email = "staff@example.org",
        DisplayName = "HelpDesk User",
        IsLocked = false,
        IsDisabled = true,
        Roles = ["TdHelpDeskUsers"],
    };

    private static async Task<ApiException> ProblemAsync(string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/admin/users");
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent(json, Encoding.UTF8, "application/problem+json") };
        return await ApiException.Create(request, HttpMethod.Post, response, RefitSettings.ForJsonContext(ApiJsonContext.Default));
    }
}
