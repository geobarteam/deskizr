namespace Deskizr.Application.Shared.Domain;

/// <summary>The time, so that a test can move it (BR-4). The only place that reads the system clock is its implementation.</summary>
public interface IClock
{
    DateTimeOffset Now { get; }
}
