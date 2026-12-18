using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Queries.GetApplicationSettings;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UpdateApplicationSettings;

/// <summary>
/// The original's <c>ApplicationSettingsController.Index</c> post: the stored settings (the defaults when none are stored) changed and
/// saved, then the page read again.
/// </summary>
public sealed class UpdateApplicationSettingsHandler(IApplicationSettingRepository settings, IUnitOfWork unitOfWork, IGetApplicationSettingsQuery page)
    : IUpdateApplicationSettingsHandler
{
    public async Task<Either<Error, ApplicationSettingsDto>> Handle(Contracts.Tickets.UpdateApplicationSettings command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var form = command.Settings;
        var setting = await settings.FindAsync(cancellationToken);
        if (setting is null)
        {
            setting = ApplicationSetting.Default();
            settings.Add(setting);
        }

        setting.Change(
            new PermissionsSetting(form.AllowInternalUsersToEditPriority, form.AllowInternalUsersToEditTags, form.AllowInternalUsersToSetAssigned, form.AllowInternalUsersToSetOwner),
            new SelectListSetting(form.Categories, form.Priorities, form.TicketTypes),
            form.DefaultRoles,
            form.DefaultTextEditorType);
        await unitOfWork.SaveAsync(cancellationToken);
        return await page.Execute(new GetApplicationSettings(), cancellationToken);
    }
}
