using Deskizr.Application.Shared.Domain;

namespace Deskizr.Test.Integration;

/// <summary>The mail sender of the tests: it sends nothing and keeps what was sent.</summary>
public sealed class FakeMailSender : IMailSender
{
    private readonly List<Mail> _sent = [];

    public IReadOnlyList<Mail> Sent => _sent;

    public Task SendAsync(Mail mail, CancellationToken cancellationToken)
    {
        _sent.Add(mail);
        return Task.CompletedTask;
    }
}
