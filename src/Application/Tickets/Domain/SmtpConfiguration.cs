namespace Deskizr.Application.Tickets.Domain;

/// <summary>The SMTP provider's configuration.</summary>
public sealed record SmtpConfiguration(string? Server, int Port, bool EnableSsl, string? UserName, string? Password, string? FromAddress, string? FromDisplayName);
