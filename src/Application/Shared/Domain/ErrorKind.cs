namespace Deskizr.Application.Shared.Domain;

/// <summary>The four kinds of expected failure (BR-9). The API maps them, in one place, to 404, 400, 409 and 403.</summary>
public enum ErrorKind
{
    NotFound,
    Invalid,
    Conflict,
    Forbidden,
}
