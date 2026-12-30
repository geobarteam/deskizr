namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>
/// Where the SendGrid client sends (roadmap item P-022): null for SendGrid's own API; a stand-in's address in the tests (the original has
/// no such setting, its client always calls SendGrid).
/// </summary>
public sealed record SendGridSetting(string? Host);
