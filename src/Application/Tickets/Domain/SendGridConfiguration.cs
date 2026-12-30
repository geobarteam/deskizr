namespace Deskizr.Application.Tickets.Domain;

/// <summary>The SendGrid provider's configuration.</summary>
public sealed record SendGridConfiguration(string? ApiKey, string? FromAddress, string? FromDisplayName, bool EnableClickTracking, bool EnableOpenTracking);
