using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The first-run setup's API (roadmap item P-024; the original's <c>FirstRunSetupController</c>), anonymous as the original's; create-database
/// a JSON request (DEV-7), refused once the database is ready (DEV-20). The routes equal the controller's.
/// </summary>
public interface IFirstRunSetupApi
{
    /// <summary>The database's state.</summary>
    [Get("/api/first-run-setup")]
    Task<DatabaseStateDto> GetStateAsync(CancellationToken cancellationToken);

    /// <summary>The database, its schema and its first administrator; 204, 404 with the setup off, 409 on a ready database. As on the original, only the form's fields require their values.</summary>
    [Post("/api/first-run-setup/create-database")]
    Task CreateDatabaseAsync([Body] CreateDatabase form, CancellationToken cancellationToken);
}
