namespace Deskizr.Application.Tickets.Domain;

/// <summary>What the internal users may set on a ticket (the original's <c>ApplicaitonSettingsModel/ApplicationPermissionsSetting.cs</c>).</summary>
public sealed record PermissionsSetting(
    bool AllowInternalUsersToEditPriority, bool AllowInternalUsersToEditTags, bool AllowInternalUsersToSetAssigned, bool AllowInternalUsersToSetOwner);
