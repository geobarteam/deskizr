namespace Deskizr.Application.Shared.Domain;

/// <summary>The time, so that a test can move it (BR-4). The only place that reads the system clock is its implementation.</summary>
public interface IClock
{
    DateTimeOffset Now { get; }
}

/// <summary>The four kinds of expected failure (BR-9). The API maps them, in one place, to 404, 400, 409 and 403.</summary>
public enum ErrorKind
{
    NotFound,
    Invalid,
    Conflict,
    Forbidden,
}

/// <summary>
/// An expected failure of a use case: its kind and a message for the caller, never exception text (BR-9); an invalid input may name the
/// field of the form it concerns.
/// </summary>
public sealed record Error(ErrorKind Kind, string Message, string? Field = null)
{
    public static Error NotFound(string message) => new(ErrorKind.NotFound, message);

    public static Error Invalid(string message) => new(ErrorKind.Invalid, message);

    /// <summary>An invalid value of one field of a form.</summary>
    public static Error Invalid(string field, string message) => new(ErrorKind.Invalid, message, field);

    public static Error Conflict(string message) => new(ErrorKind.Conflict, message);

    public static Error Forbidden(string message) => new(ErrorKind.Forbidden, message);
}

/// <summary>A use case's result where a failure cannot be answered to a caller (a task at the host's start).</summary>
public static class Outcome
{
    /// <summary>The value of a success; a failure ends the caller with an exception that names <paramref name="what"/> and the failure.</summary>
    public static T OrThrow<T>(this LanguageExt.Either<Error, T> result, string what) =>
        result.Match(Right: value => value, Left: error => throw new InvalidOperationException($"{what}: {error.Message}"));
}

/// <summary>Who makes the request, as the host knows it. A handler takes the user from here, never from the caller's input (BR-10).</summary>
public interface ICurrentUser
{
    /// <summary>The signed-in user's id, or null for an anonymous call.</summary>
    Guid? Id { get; }
}

/// <summary>A handler saves once, here, after it changed what it loaded through a repository (BR-6). Queries never save (BR-4).</summary>
public interface IUnitOfWork
{
    Task SaveAsync(CancellationToken cancellationToken);
}

/// <summary>The read-only view of the data store, for the queries (BR-4): no tracking, no saving. Shared/Infrastructure implements it.</summary>
public interface IReadOnlyDataStore
{
    IQueryable<T> Query<T>()
        where T : class;
}

/// <summary>A mail to send: the address, the subject and the text.</summary>
public sealed record Mail(string To, string Subject, string Body);

/// <summary>The gateway to mail (BR-8), implemented by the host (BR-7); the integration tests fake it and keep what was sent (BR-13).</summary>
public interface IMailSender
{
    Task SendAsync(Mail mail, CancellationToken cancellationToken);
}
