using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The setup page (<c>Views/FirstRunSetup/Index.cshtml</c> and its partials, the original's <c>FirstRunSetupController</c>): the database's
/// state, the Create Database form while the database is neither ready nor (the Drop's) legacy, and Setup Complete once it is ready; with
/// the setup off, home (<c>WhenSetupEnabledAttribute</c>). The original signs the visitor out each time it shows the page
/// (<c>SetupCompleteInfo</c>). A password the rules refuse is named above the form (DEV-41); any other failed create-database shows the error page, as the original's failing action does.
/// </summary>
public interface IFirstRunSetupViewModel
{
    DatabaseStateDto? State { get; }

    string Email { get; set; }

    string Password { get; set; }

    string DisplayName { get; set; }

    /// <summary>The password rule's refusal of the last create-database, shown above the form (DEV-41); empty otherwise.</summary>
    IReadOnlyList<string> Refusals { get; }

    /// <summary>The server type as the original shows it: "LocalDb - " before the edition when the server answered its <c>IsLocalDB</c>.</summary>
    string ServerType { get; }

    /// <summary>The state read, and the visitor signed out; false when the setup is off and the page gives way to home.</summary>
    Task<bool> LoadAsync();

    Task CreateDatabaseAsync();
}
