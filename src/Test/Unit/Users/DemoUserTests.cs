using Deskizr.Application.Users.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>DEV-46: the demo accounts user administration leaves alone in demo mode, whatever the case of the user name.</summary>
public sealed class DemoUserTests
{
    [Theory]
    [Trait("Item", "P-020")]
    [Trait("Deviation", "DEV-46")]
    [InlineData("admin@example.com", true)]
    [InlineData("staff@example.com", true)]
    [InlineData("user@example.com", true)]
    [InlineData("STAFF@Example.com", true)]
    [InlineData("owner@example.com", false)]
    [InlineData("staff@example.org", false)]
    [InlineData(null, false)]
    public void A_user_name_is_a_demo_account_only_for_the_three_demo_users(string? userName, bool expected) =>
        DemoUser.IsDemoAccount(userName).ShouldBe(expected);
}
