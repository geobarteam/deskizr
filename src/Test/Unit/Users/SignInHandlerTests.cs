using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Application.Users.Handlers.SignIn;
using Deskizr.Application.Users.Infrastructure;
using NSubstitute;
using Shouldly;
using SignInCommand = Deskizr.Contracts.Users.SignIn;

namespace Deskizr.Test.Unit.Users;

/// <summary>
/// P-004: the sign-in on fakes at its interfaces, the real hasher and token gateway: ASP.NET Identity 2's <c>PasswordSignInAsync</c>
/// with lockout as the original's <c>UserController.SignIn</c> calls it, by user name and then by e-mail address.
/// </summary>
public sealed class SignInHandlerTests
{
    private static readonly DateTimeOffset s_now = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly ISessionRepository _sessions = Substitute.For<ISessionRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly PasswordHashGateway _passwords = new();
    private readonly SessionTokenGateway _tokens = new();
    private readonly IClock _clock = Substitute.For<IClock>();

    public SignInHandlerTests() => _clock.Now.Returns(s_now);

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("pat", "pat")]
    [InlineData("pat", "pat@example.com")]
    [InlineData("pat@example.com", "pat@example.com")]
    public async Task The_right_password_starts_a_session_found_by_user_name_or_e_mail(string userName, string signInAs)
    {
        var user = User(userName, "pat@example.com");

        var result = await Handler().Handle(new SignInCommand { UserNameOrEmail = signInAs, Password = "secret", RememberMe = true }, CancellationToken.None);

        var session = result.ShouldBeRight();
        session.Persistent.ShouldBeTrue();
        session.Expires.ShouldBe(s_now.AddDays(14));
        _sessions.Received(1).Add(Arg.Is<UserSession>(added =>
            added.UserId == user.Id && added.TokenHash == _tokens.HashOf(session.Token) && added.SecurityStamp == user.SecurityStamp && added.Persistent));
        await _unitOfWork.Received(1).SaveAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("pat", "pat", 1)]
    [InlineData("pat", "pat@example.com", 1)]
    [InlineData("pat@example.com", "pat@example.com", 2)]
    [InlineData("pat", "nobody", 0)]
    [InlineData("pat", "nobody@example.com", 0)]
    public async Task A_wrong_password_is_invalid_and_counts_one_failure_per_try(string userName, string signInAs, int failures)
    {
        var user = User(userName, "pat@example.com");

        var result = await Handler().Handle(new SignInCommand { UserNameOrEmail = signInAs, Password = "wrong" }, CancellationToken.None);

        result.ShouldBeLeft().ShouldBe(Error.Invalid("Invalid login attempt."));
        user.AccessFailedCount.ShouldBe(failures);
        _sessions.DidNotReceive().Add(Arg.Any<UserSession>());
        await _unitOfWork.Received(1).SaveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task The_fifth_failure_locks_out_and_the_right_password_is_then_refused()
    {
        var user = User("pat", "pat@example.com");
        user.AccessFailedCount = 4;
        var handler = Handler();

        (await handler.Handle(new SignInCommand { UserNameOrEmail = "pat", Password = "wrong" }, CancellationToken.None))
            .ShouldBeLeft().Kind.ShouldBe(ErrorKind.Forbidden);
        user.LockoutEndDateUtc.ShouldBe(s_now.UtcDateTime.AddMinutes(5));
        user.AccessFailedCount.ShouldBe(0);

        (await handler.Handle(new SignInCommand { UserNameOrEmail = "pat", Password = "secret" }, CancellationToken.None))
            .ShouldBeLeft().ShouldBe(Error.Forbidden("Your account has been locked out. Please wait a few minutes and try again."));
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_lockout_that_ended_lets_the_right_password_in_and_forgets_the_failures()
    {
        var user = User("pat", "pat@example.com");
        user.LockoutEndDateUtc = s_now.UtcDateTime.AddSeconds(-1);
        user.AccessFailedCount = 3;

        var result = await Handler().Handle(new SignInCommand { UserNameOrEmail = "pat", Password = "secret" }, CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        user.AccessFailedCount.ShouldBe(0);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_user_with_lockout_off_is_never_locked_out()
    {
        var user = User("pat", "pat@example.com");
        user.LockoutEnabled = false;
        user.AccessFailedCount = 4;

        (await Handler().Handle(new SignInCommand { UserNameOrEmail = "pat", Password = "wrong" }, CancellationToken.None))
            .ShouldBeLeft().Kind.ShouldBe(ErrorKind.Invalid);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_version_2_hash_is_replaced_by_one_in_the_current_format()
    {
        var user = User("pat", "pat@example.com");
        user.PasswordHash = new Microsoft.AspNetCore.Identity.PasswordHasher<object>(
            Microsoft.Extensions.Options.Options.Create(new Microsoft.AspNetCore.Identity.PasswordHasherOptions
            {
                CompatibilityMode = Microsoft.AspNetCore.Identity.PasswordHasherCompatibilityMode.IdentityV2,
            })).HashPassword(new object(), "secret");

        (await Handler().Handle(new SignInCommand { UserNameOrEmail = "pat", Password = "secret" }, CancellationToken.None)).IsRight.ShouldBeTrue();

        Convert.FromBase64String(user.PasswordHash!)[0].ShouldBe((byte)0x01);
        _passwords.Verify(user.PasswordHash, "secret").ShouldBe(PasswordCheck.Success);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Missing_values_are_an_invalid_login_attempt()
    {
        User("pat", "pat@example.com");

        (await Handler().Handle(new SignInCommand(), CancellationToken.None)).ShouldBeLeft().Kind.ShouldBe(ErrorKind.Invalid);
    }

    private SignInHandler Handler() => new(_users, _sessions, _passwords, _tokens, _clock, _unitOfWork);

    private TicketDeskUser User(string userName, string email)
    {
        var user = new TicketDeskUser { Id = Guid.NewGuid().ToString(), UserName = userName, Email = email, DisplayName = "Pat" };
        user.Create(_passwords.Hash("secret"));
        _users.FindByNameAsync(userName, Arg.Any<CancellationToken>()).Returns(user);
        _users.FindByEmailAsync(email, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }
}
