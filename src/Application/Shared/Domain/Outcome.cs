namespace Deskizr.Application.Shared.Domain;

/// <summary>A use case's result where a failure cannot be answered to a caller (a task at the host's start).</summary>
public static class Outcome
{
    /// <summary>The value of a success; a failure ends the caller with an exception that names <paramref name="what"/> and the failure.</summary>
    public static T OrThrow<T>(this LanguageExt.Either<Error, T> result, string what) =>
        result.Match(Right: value => value, Left: error => throw new InvalidOperationException($"{what}: {error.Message}"));
}
