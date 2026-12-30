namespace Deskizr.Application.Shared.Domain;

/// <summary>The gateway to mail (BR-8), implemented by the host (BR-7); the integration tests fake it and keep what was sent (BR-13).</summary>
public interface IMailSender
{
    Task SendAsync(Mail mail, CancellationToken cancellationToken);
}
