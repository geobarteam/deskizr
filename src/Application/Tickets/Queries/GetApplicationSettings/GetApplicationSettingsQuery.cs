using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetRoles;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Queries.GetApplicationSettings;

/// <summary>The application settings page (roadmap item P-019).</summary>
public interface IGetApplicationSettingsQuery
{
    Task<Either<Error, ApplicationSettingsDto>> Execute(Contracts.Tickets.GetApplicationSettings query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>ApplicationSettingsController.Index</c> and its view (<c>Views/ApplicationSettings/Index.cshtml</c>): the stored
/// settings, the defaults while none are stored, the text editor <c>summernote</c> unless another is stored, and every role.
/// </summary>
public sealed class GetApplicationSettingsQuery(IReadOnlyDataStore store, IGetRolesQuery roles) : IGetApplicationSettingsQuery
{
    public async Task<Either<Error, ApplicationSettingsDto>> Execute(Contracts.Tickets.GetApplicationSettings query, CancellationToken cancellationToken)
    {
        var settings = await store.Query<ApplicationSetting>().SingleOrDefaultAsync(setting => setting.ApplicationName == ApplicationSetting.TicketDesk, cancellationToken)
            ?? ApplicationSetting.Default();
        var permissions = settings.Permissions();
        var lists = settings.SelectLists();
        var form = new ApplicationSettingsForm
        {
            AllowInternalUsersToEditPriority = permissions.AllowInternalUsersToEditPriority,
            AllowInternalUsersToEditTags = permissions.AllowInternalUsersToEditTags,
            AllowInternalUsersToSetOwner = permissions.AllowInternalUsersToSetOwner,
            AllowInternalUsersToSetAssigned = permissions.AllowInternalUsersToSetAssigned,
            DefaultTextEditorType = settings.DefaultTextEditorType(),
            TicketTypes = lists.TicketTypesList,
            Categories = lists.CategoryList,
            Priorities = lists.PriorityList,
            DefaultRoles = [.. settings.DefaultNewUserRoles()],
        };
        return (await roles.Execute(new GetRoles(), cancellationToken)).Map(options => new ApplicationSettingsDto(form, options));
    }
}
