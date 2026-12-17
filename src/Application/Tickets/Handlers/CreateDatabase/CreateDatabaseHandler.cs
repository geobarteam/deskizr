using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.CreateDatabase;

/// <summary>The first-run setup's create-database (roadmap item P-024): the database and its schema.</summary>
public interface ICreateDatabaseHandler
{
    /// <summary>The demo settings for the seed that follows; not found with the setup off; a conflict once the database is ready (DEV-20).</summary>
    Task<Either<Error, CreatedDatabaseDto>> Handle(Contracts.Tickets.CreateDatabase command, CancellationToken cancellationToken);
}

/// <summary>
/// The first part of the original's <c>FirstRunSetupController.CreateDatabase</c> (<c>FirstRunSetupController.cs:168-182</c>): the database
/// brought to the current schema, by the migration scripts here (EF Core creates nothing). Guarded as the original's <c>WhenSetupEnabled</c>
/// guards it (the setup off: refused), and, unlike the original, refused once the database is ready (DEV-20), so that nobody takes an
/// account over through the setup of a running installation. The notification queue and delivery then read their settings again, as the
/// original's <c>Startup.ConfigurePushNotifications()</c> starts them after the schema.
/// </summary>
public sealed class CreateDatabaseHandler(IDatabaseSetupGateway database, INotificationSettingsGateway notifications, SetupSetting setting) : ICreateDatabaseHandler
{
    /// <summary>The original's password rule (<c>TicketDeskUserManager.cs:59-66</c>): at least 5 characters, nothing else required. Checked before anything is made (DEV-41).</summary>
    public const int MinimumPasswordLength = 5;

    public async Task<Either<Error, CreatedDatabaseDto>> Handle(Contracts.Tickets.CreateDatabase command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!setting.Enabled)
        {
            return Error.NotFound("The first-run setup is off.");
        }

        if ((await database.ReadStateAsync(cancellationToken)).IsReady)
        {
            return Error.Conflict("The database is ready: the first-run setup cannot create it again.");
        }

        if (command.Password.Length < MinimumPasswordLength)
        {
            return Error.Invalid(nameof(command.Password), $"Passwords must be at least {MinimumPasswordLength} characters.");
        }

        await database.CreateAsync(cancellationToken);
        notifications.Changed();
        return new CreatedDatabaseDto(setting.DemoMode, setting.ResetDemoData);
    }
}
