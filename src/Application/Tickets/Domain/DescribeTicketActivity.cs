namespace Deskizr.Application.Tickets.Domain;

/// <summary>The description of an activity's event: the activity recorded, the priority when it changed, the user assigned.</summary>
public delegate string DescribeTicketActivity(TicketActivity activity, string? newPriority, string? assignedTo);
