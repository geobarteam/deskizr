using Deskizr.Application.Shared.Domain;

namespace Deskizr.Test.Integration;

/// <summary>The clock of the tests: it stands still until a test moves it.</summary>
public sealed class FakeClock : IClock
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public void Advance(TimeSpan by) => Now += by;
}
