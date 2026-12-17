using Deskizr.Application.Shared.Domain;
using LanguageExt;
using Shouldly;

namespace Deskizr.Test.Unit.Shared;

/// <summary>P-003: the API's start ends on a seed that fails, naming what failed; a seed that succeeds lets it go on.</summary>
public sealed class OutcomeTests
{
    [Fact]
    [Trait("Item", "P-003")]
    public void A_success_gives_its_value()
    {
        Either<Error, int> result = 42;

        result.OrThrow("The seed").ShouldBe(42);
    }

    [Fact]
    [Trait("Item", "P-003")]
    public void A_failure_ends_the_caller_naming_what_failed_and_why()
    {
        Either<Error, int> result = Error.Conflict("the database is not ready");

        Should.Throw<InvalidOperationException>(() => result.OrThrow("The domain data could not be seeded"))
            .Message.ShouldBe("The domain data could not be seeded: the database is not ready");
    }
}
