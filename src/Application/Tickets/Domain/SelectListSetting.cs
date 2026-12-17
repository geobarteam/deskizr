namespace Deskizr.Application.Tickets.Domain;

/// <summary>The select lists of the ticket forms (the original's <c>ApplicaitonSettingsModel/ApplicationSelectListSetting.cs</c>).</summary>
public sealed record SelectListSetting(string[] CategoryList, string[] PriorityList, string[] TicketTypesList);
