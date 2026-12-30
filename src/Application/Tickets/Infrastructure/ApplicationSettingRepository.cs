using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>The application settings on the data store (roadmap item P-019).</summary>
public sealed class ApplicationSettingRepository(DataStore store) : IApplicationSettingRepository
{
    public Task<ApplicationSetting?> FindAsync(CancellationToken cancellationToken) =>
        store.Set<ApplicationSetting>().SingleOrDefaultAsync(setting => setting.ApplicationName == ApplicationSetting.TicketDesk, cancellationToken);

    public void Add(ApplicationSetting settings) => store.Add(settings);
}
