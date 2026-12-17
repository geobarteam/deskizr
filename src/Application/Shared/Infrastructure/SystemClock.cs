using Deskizr.Application.Shared.Domain;

namespace Deskizr.Application.Shared.Infrastructure;

/// <summary>The one place that reads the system clock (BR-4). Everything else takes IClock.</summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset Now => DateTimeOffset.UtcNow;
}
