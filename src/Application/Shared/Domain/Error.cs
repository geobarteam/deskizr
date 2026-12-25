namespace Deskizr.Application.Shared.Domain;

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
