namespace Deskizr.Application.Tickets.Domain;

/// <summary>The ticket e-mail's two bodies.</summary>
public sealed record RenderedTicketEmail(string Html, string Text);
