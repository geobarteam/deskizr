namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The one selector map per application (roadmap Q-3): the original's views and the port's pages may mark the same element
/// differently, so a parity test names what it looks for here, never a selector of its own.
/// </summary>
public sealed record ParitySelectors(
    string AboutHeading,
    string AboutParagraphs,
    string HomeWelcome,
    string HomeChangeListHeading,
    string HomeAzureAlert,
    string AccessDeniedLegend,
    string AccessDeniedMessage,
    string AccessDeniedHomeLink,
    string MenuLinks,
    string AccountMenuToggle,
    string SignInLink,
    string SignedInBar,
    string Footer,
    string ActiveMenuEntries,
    string BrandLink,
    string LanguageMenuToggle)
{
    /// <summary>
    /// The original's markup: <c>TicketDesk.Web.Client/Views/Home/About.cshtml</c>, <c>Index.cshtml</c>, <c>AccessDenied.cshtml</c>
    /// and <c>Views/Shared/_Layout.cshtml</c> with its partials.
    /// </summary>
    private static readonly ParitySelectors Original = new(
        AboutHeading: "main article header h2",
        AboutParagraphs: "main article > p",
        HomeWelcome: "main article fieldset legend",
        HomeChangeListHeading: "main aside h3",
        HomeAzureAlert: "main .alert-info",
        AccessDeniedLegend: "main fieldset legend",
        AccessDeniedMessage: "main .panel-body",
        AccessDeniedHomeLink: "main .panel-footer a",
        MenuLinks: "#main-menu-collapse a",
        AccountMenuToggle: "#main-menu-collapse a.dropdown-toggle:has-text('Account')",
        SignInLink: "#loginLink",
        SignedInBar: "#mainNav > .container-fluid",
        Footer: "footer p",
        ActiveMenuEntries: "#mainNav .active",
        BrandLink: "#mainNav .navbar-brand",
        LanguageMenuToggle: "#main-menu-collapse a.dropdown-toggle:has(.fa-language)");

    /// <summary>The port's markup, which keeps the original's.</summary>
    private static readonly ParitySelectors Port = Original;

    public static ParitySelectors For(ParityApplication application) =>
        application == ParityApplication.Original ? Original : Port;
}
