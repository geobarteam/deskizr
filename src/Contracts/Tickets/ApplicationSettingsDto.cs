namespace Deskizr.Contracts.Tickets;

/// <summary>The application settings page: the stored settings and every role.</summary>
public sealed record ApplicationSettingsDto(ApplicationSettingsForm Settings, RoleOptionDto[] Roles);
