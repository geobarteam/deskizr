using Deskizr.Application.Shared.Domain;
using LanguageExt;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>The value of a use case's result, failing the test when it is the other side.</summary>
public static class EitherAssertions
{
    public static T ShouldBeRight<T>(this Either<Error, T> result) =>
        result.Match(Right: value => value, Left: error => throw new ShouldAssertException($"Expected a success, got {error}"));

    public static Error ShouldBeLeft<T>(this Either<Error, T> result) =>
        result.Match(Right: value => throw new ShouldAssertException($"Expected an error, got {value}"), Left: error => error);
}
