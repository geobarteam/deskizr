namespace Deskizr.Test.Integration;

/// <summary>A process that runs on this machine: when it started, in UTC, or null when Windows does not let the tests read it.</summary>
public sealed record RunningProcess(DateTime? StartedUtc);
