using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Users;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>
/// P-004: the role lists of the original's <c>TdAuthorize</c> by the pages' route prefixes, what they say to each visitor, the sign-in
/// address with its return URL, and MVC's <c>Url.IsLocalUrl</c>.
/// </summary>
public sealed class PageAuthorizationTests
{
    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("", null, PageAccess.Allowed)]
    [InlineData("about", null, PageAccess.Allowed)]
    [InlineData("user/sign-in?ReturnUrl=%2Ftickets", null, PageAccess.Allowed)]
    [InlineData("access-denied", null, PageAccess.Allowed)]
    [InlineData("account/manage", null, PageAccess.SignIn)]
    [InlineData("account/manage", TicketDeskRoles.PendingUsers, PageAccess.Allowed)]
    [InlineData("ACCOUNT", TicketDeskRoles.InternalUsers, PageAccess.Allowed)]
    [InlineData("tickets", null, PageAccess.SignIn)]
    [InlineData("tickets/opentickets/2?x=1", TicketDeskRoles.PendingUsers, PageAccess.AccessDenied)]
    [InlineData("ticket/new", TicketDeskRoles.InternalUsers, PageAccess.Allowed)]
    [InlineData("ticket-activity/load-activity", TicketDeskRoles.HelpDeskUsers, PageAccess.Allowed)]
    [InlineData("search#top", TicketDeskRoles.Administrators, PageAccess.Allowed)]
    [InlineData("file/get-attachments-info", TicketDeskRoles.PendingUsers, PageAccess.AccessDenied)]
    [InlineData("auto-complete/tag-list", null, PageAccess.SignIn)]
    [InlineData("admin/users", null, PageAccess.SignIn)]
    [InlineData("admin/users", TicketDeskRoles.HelpDeskUsers, PageAccess.AccessDenied)]
    [InlineData("Admin/Projects", TicketDeskRoles.InternalUsers, PageAccess.AccessDenied)]
    [InlineData("admin/search-manager", TicketDeskRoles.Administrators, PageAccess.Allowed)]
    [InlineData("administration", null, PageAccess.Allowed)]
    public void A_page_is_allowed_to_the_roles_of_its_role_list(string path, string? role, PageAccess expected)
    {
        var user = role is null ? null : new CurrentUserDto("someone", "Someone", [role]);

        PageAuthorization.Decide(path, user).ShouldBe(expected);
    }

    /// <summary>One role of the list is enough: a user also pending is still a ticket user (<c>AuthorizeAttribute</c>'s any-of roles).</summary>
    [Fact]
    [Trait("Item", "P-004")]
    public void One_role_of_the_list_is_enough() =>
        PageAuthorization.Decide("tickets", new CurrentUserDto("someone", "Someone", [TicketDeskRoles.PendingUsers, TicketDeskRoles.InternalUsers]))
            .ShouldBe(PageAccess.Allowed);

    [Fact]
    [Trait("Item", "P-004")]
    public void No_address_is_refused() => Should.Throw<ArgumentNullException>(() => PageAuthorization.Decide(null!, null));

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("tickets", "/user/sign-in?ReturnUrl=%2Ftickets")]
    [InlineData("admin/users?page=2", "/user/sign-in?ReturnUrl=%2Fadmin%2Fusers%3Fpage%3D2")]
    public void The_sign_in_address_carries_the_page_as_its_return_url(string path, string expected) =>
        PageAuthorization.SignInAddress(path).ShouldBe(expected);

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("/", true)]
    [InlineData("/about", true)]
    [InlineData("~/about", true)]
    [InlineData("~/", true)]
    [InlineData("/about?from=a\\b#top", true)]
    [InlineData("/%09/example.com", true)]
    [InlineData("/%5Cexample.com", true)]
    [InlineData("//example.com/", false)]
    [InlineData("/\\example.com", false)]
    [InlineData("/\t/example.com", false)]
    [InlineData("/\n/example.com", false)]
    [InlineData("/\r\\example.com", false)]
    [InlineData("/about\t", false)]
    [InlineData("\t//example.com", false)]
    [InlineData("~//example.com", false)]
    [InlineData("~/\\example.com", false)]
    [InlineData("~/\t/example.com", false)]
    [InlineData("https://example.com/", false)]
    [InlineData("about", false)]
    [InlineData("~", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_an_address_of_this_application_is_local(string? url, bool local) =>
        PageAuthorization.IsLocalUrl(url).ShouldBe(local);
}
