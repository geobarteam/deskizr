using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Localization.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.SeedTicketData;

/// <summary>Seeds the domain data at a start of the API (roadmap item P-003).</summary>
public interface ISeedTicketDataHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.SeedTicketData command, CancellationToken cancellationToken);
}

/// <summary>
/// As the original at its start: its migrations, which run on a new database only, seed the Default project and, in demo mode, the
/// demo data (<c>TicketDesk.Domain/Migrations/Configuration.cs:31-44</c>); with ResetDemoDataOnStartup the demo data is set up
/// again after them, on every start (<c>TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:60-63, 121-129</c>). Setting up the demo
/// data first removes all data but the Default project (<c>DemoDataManager.cs:24-42</c>). Dates are the clock's time in the server's local
/// offset, as the original reads the local time of its server.
/// </summary>
public sealed class SeedTicketDataHandler(ITicketDataRepository data, IUnitOfWork unitOfWork, IClock clock) : ISeedTicketDataHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.SeedTicketData command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await data.IsNewAsync(cancellationToken))
        {
            data.Add(Project.Default());
            if (command.DemoMode)
            {
                await SetUpDemoDataAsync(cancellationToken);
            }

            await unitOfWork.SaveAsync(cancellationToken);
        }

        if (command.ResetDemoData)
        {
            await SetUpDemoDataAsync(cancellationToken);
            await unitOfWork.SaveAsync(cancellationToken);
        }

        return Unit.Default;
    }

    private async Task SetUpDemoDataAsync(CancellationToken cancellationToken)
    {
        await data.RemoveAllDataAsync(cancellationToken);
        data.Add(ApplicationSetting.Default());
        await unitOfWork.SaveAsync(cancellationToken);
        var project = await data.FirstProjectAsync(cancellationToken) ?? throw new InvalidOperationException("The database holds no project to seed the demo tickets in.");
        data.Add(DemoData.Project());
        foreach (var ticket in DemoData.Tickets(project, clock.Now.ToLocalTime(), Strings.TicketActivityCreate))
        {
            data.Add(ticket);
        }
    }
}
