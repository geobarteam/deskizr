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
    string LanguageMenuToggle,
    string SignInLegend,
    string SignInHeader,
    string SignInLabels,
    string SignInDemoAlert,
    string SignInUserNameOrEmail,
    string SignInPassword,
    string SignInRememberMe,
    string SignInSubmit,
    string SignInRegisterLink,
    string ValidationSummary,
    string FieldValidationErrors,
    string LockoutLegend,
    string LockoutMessage,
    string UserMenuToggle,
    string UserMenuLinks,
    string AdminMenuToggle,
    string AdminMenuLinks,
    string SessionCookie,
    string AccountLegend,
    string AccountHeader,
    string AccountLinks,
    string AccountStatusMessage,
    string AccountLabels,
    string AccountOldPassword,
    string AccountNewPassword,
    string AccountConfirmPassword,
    string AccountEmail,
    string AccountDisplayName,
    string AccountSubmit,
    string AccountBackLink,
    string RegisterLink,
    string RegisterUserName,
    string RegisterPassword)
{
    /// <summary>
    /// The original's markup: <c>TicketDesk.Web.Client/Views/Home/About.cshtml</c>, <c>Index.cshtml</c>, <c>AccessDenied.cshtml</c>,
    /// <c>Views/User/Signin.cshtml</c>, <c>Views/User/Lockout.cshtml</c> and <c>Views/Shared/_Layout.cshtml</c> with its partials;
    /// the OWIN application cookie (<c>App_Start/Startup.Auth.cs</c>).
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
        LanguageMenuToggle: "#main-menu-collapse a.dropdown-toggle:has(.fa-language)",
        SignInLegend: "main fieldset legend",
        SignInHeader: "main .panel-heading .panel-title",
        SignInLabels: "main form label",
        SignInDemoAlert: "main .alert-warning",
        SignInUserNameOrEmail: "#UserNameOrEmail",
        SignInPassword: "#Password",
        SignInRememberMe: "#RememberMe",
        SignInSubmit: "main button[type=submit]",
        SignInRegisterLink: "main .panel-footer a",
        ValidationSummary: "main .validation-summary-errors li",
        FieldValidationErrors: "main .field-validation-error",
        LockoutLegend: "main fieldset legend",
        LockoutMessage: "main .alert-danger",
        UserMenuToggle: "#main-menu-collapse li.dropdown:has(.fa-user) > a.dropdown-toggle",
        UserMenuLinks: "#main-menu-collapse li.dropdown:has(.fa-user) .dropdown-menu a",
        AdminMenuToggle: "#mainNav > .container-fluid .dropdown-toggle:has(.fa-gears)",
        AdminMenuLinks: "#mainNav > .container-fluid .dropdown-menu-right a",
        SessionCookie: ".AspNet.ApplicationCookie",
        AccountLegend: "main fieldset legend",
        AccountHeader: "main .panel-heading .panel-title",
        AccountLinks: "main .container-fluid a.btn",
        AccountStatusMessage: "main .alert-success",
        AccountLabels: "main form label",
        AccountOldPassword: "#OldPassword",
        AccountNewPassword: "#NewPassword",
        AccountConfirmPassword: "#ConfirmPassword",
        AccountEmail: "#Email",
        AccountDisplayName: "#DisplayName",
        AccountSubmit: "main button[type=submit]",
        AccountBackLink: "main .panel-footer a",
        RegisterLink: "#registerLink",
        RegisterUserName: "#UserName",
        RegisterPassword: "#Password");

    /// <summary>
    /// The port's markup, which keeps the original's but for a field's validation message (Blazor's <c>ValidationMessage</c>); the
    /// session cookie is the API's (DEV-6).
    /// </summary>
    private static readonly ParitySelectors Port = Original with
    {
        FieldValidationErrors = "main .validation-message",
        SessionCookie = "TicketDesk.Session",
    };

    public static ParitySelectors For(ParityApplication application) =>
        application == ParityApplication.Original ? Original : Port;
}
