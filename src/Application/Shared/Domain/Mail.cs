namespace Deskizr.Application.Shared.Domain;

/// <summary>A mail to send: the address, the subject and the text.</summary>
public sealed record Mail(string To, string Subject, string Body);
