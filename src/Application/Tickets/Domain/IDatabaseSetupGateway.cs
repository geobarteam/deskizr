namespace Deskizr.Application.Tickets.Domain;

/// <summary>The gateway to the database server for the setup: the database's state, and the database and its schema made.</summary>
public interface IDatabaseSetupGateway
{
    Task<DatabaseState> ReadStateAsync(CancellationToken cancellationToken);

    /// <summary>Creates the database when it does not exist, then runs every migration script on it (EF Core creates nothing).</summary>
    Task CreateAsync(CancellationToken cancellationToken);

    /// <summary>The App Service's site name (<c>WEBSITE_SITE_NAME</c>), or none.</summary>
    string? AzureWebSiteName { get; }
}
