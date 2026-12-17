namespace Deskizr.Contracts.Tickets;

/// <summary>The create-database form of the first-run setup (<c>Views/FirstRunSetup/_NewDatabase.cshtml</c>): the first administrator.</summary>
public sealed record CreateDatabase
{
    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;
}
