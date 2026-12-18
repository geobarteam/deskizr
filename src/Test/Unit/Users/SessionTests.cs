using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Application.Users.Handlers.AuthenticateSession;
using Deskizr.Application.Users.Handlers.SignOutSession;
using Deskizr.Application.Users.Infrastructure;
using Deskizr.Contracts.Users;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>P-004 (DEV-6): a session's rules, the request's authentication by its token, and sign-out.</summary>
public sealed class SessionTests
{
    private static readonly DateTimeOffset s_now = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly ISessionRepository _sessions = Substitute.For<ISessionRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly SessionTokenGateway _tokens = new();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly TicketDeskUser _user = new() { Id = "u1", UserName = "pat", DisplayName = "Pat", SecurityStamp = "stamp" };

    public SessionTests() => _clock.Now.Returns(s_now);

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(0, null, "stamp", true)]
    [InlineData(14 * 24 * 60 - 1, null, "stamp", true)]
    [InlineData(14 * 24 * 60, null, "stamp", false)]
    [InlineData(0, 0, "stamp", false)]
    [InlineData(0, null, "another", false)]
    public void A_session_is_valid_until_it_expires_is_signed_out_or_the_stamp_changes(int minutesLater, int? revokedAfter, string stamp, bool valid)
    {
        var session = UserSession.Start(_user, "hash", persistent: false, s_now);
        session.Revoked = revokedAfter is null ? null : s_now.AddMinutes(revokedAfter.Value);
        _user.SecurityStamp = stamp;

        session.IsValidFor(_user, s_now.AddMinutes(minutesLater)).ShouldBe(valid);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void A_session_needs_a_user() => Should.Throw<ArgumentNullException>(() => UserSession.Start(null!, "hash", persistent: false, s_now));

    [Fact]
    [Trait("Item", "P-004")]
    public void A_session_is_not_valid_for_another_user()
    {
        var session = UserSession.Start(_user, "hash", persistent: false, s_now);

        session.IsValidFor(new TicketDeskUser { Id = "u2", UserName = "kim", DisplayName = "Kim", SecurityStamp = "stamp" }, s_now).ShouldBeFalse();
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(59, false)]
    [InlineData(60, true)]
    public void A_session_slides_at_most_once_a_minute(int secondsLater, bool slides)
    {
        var session = UserSession.Start(_user, "hash", persistent: false, s_now);

        session.Slide(s_now.AddSeconds(secondsLater)).ShouldBe(slides);

        session.Expires.ShouldBe(s_now.AddSeconds(slides ? secondsLater : 0).AddDays(14));
        session.LastUsed.ShouldBe(s_now.AddSeconds(slides ? secondsLater : 0));
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void A_second_sign_out_keeps_the_first_time()
    {
        var session = UserSession.Start(_user, "hash", persistent: false, s_now);
        session.Revoke(s_now);

        session.Revoke(s_now.AddHours(1));

        session.Revoked.ShouldBe(s_now);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_valid_token_answers_its_user_with_the_roles_and_slides_the_session()
    {
        var session = Stored("token", s_now.AddMinutes(-5));
        _users.RoleNamesAsync("u1", Arg.Any<CancellationToken>()).Returns(["TdInternalUsers"]);

        var result = await Authenticate().Handle(new AuthenticateSession("token"), CancellationToken.None);

        result.ShouldBeRight().ShouldBeEquivalentTo(new SessionUserDto("u1", "pat", "Pat", ["TdInternalUsers"], false, s_now.AddDays(14)));
        session.LastUsed.ShouldBe(s_now);
        await _unitOfWork.Received(1).SaveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_session_used_within_the_minute_is_not_saved_again()
    {
        Stored("token", s_now.AddSeconds(-10));
        _users.RoleNamesAsync("u1", Arg.Any<CancellationToken>()).Returns([]);

        (await Authenticate().Handle(new AuthenticateSession("token"), CancellationToken.None)).IsRight.ShouldBeTrue();

        await _unitOfWork.DidNotReceive().SaveAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("unknown", false)]
    [InlineData("token", true)]
    public async Task An_unknown_token_or_a_session_without_its_user_is_no_session(string token, bool storedWithoutUser)
    {
        var session = UserSession.Start(_user, _tokens.HashOf("token"), persistent: false, s_now);
        _sessions.FindByTokenHashAsync(_tokens.HashOf("token"), Arg.Any<CancellationToken>()).Returns(storedWithoutUser ? session : null);

        (await Authenticate().Handle(new AuthenticateSession(token), CancellationToken.None)).ShouldBeLeft().Kind.ShouldBe(ErrorKind.NotFound);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_signed_out_session_is_no_session()
    {
        var session = Stored("token", s_now);
        session.Revoke(s_now);

        (await Authenticate().Handle(new AuthenticateSession("token"), CancellationToken.None)).ShouldBeLeft().Kind.ShouldBe(ErrorKind.NotFound);
        await _unitOfWork.DidNotReceive().SaveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Sign_out_revokes_the_session_of_the_token()
    {
        var session = Stored("token", s_now);

        (await new SignOutSessionHandler(_sessions, _tokens, _clock, _unitOfWork).Handle(new SignOutSession("token"), CancellationToken.None)).IsRight.ShouldBeTrue();

        session.Revoked.ShouldBe(s_now);
        await _unitOfWork.Received(1).SaveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Sign_out_of_an_unknown_token_is_not_found()
    {
        (await new SignOutSessionHandler(_sessions, _tokens, _clock, _unitOfWork).Handle(new SignOutSession("unknown"), CancellationToken.None))
            .ShouldBeLeft().ShouldBe(Error.NotFound("No such session."));
        await _unitOfWork.DidNotReceive().SaveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-004")]
    public void A_token_is_new_each_time_and_stored_as_the_hex_of_its_sha_256()
    {
        _tokens.NewToken().ShouldNotBe(_tokens.NewToken());
        _tokens.NewToken().Length.ShouldBe(43);
        _tokens.HashOf("abc").ShouldBe("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD");
    }

    private AuthenticateSessionHandler Authenticate() => new(_users, _sessions, _tokens, _clock, _unitOfWork);

    private UserSession Stored(string token, DateTimeOffset started)
    {
        var session = UserSession.Start(_user, _tokens.HashOf(token), persistent: false, started);
        _sessions.FindByTokenHashAsync(_tokens.HashOf(token), Arg.Any<CancellationToken>()).Returns(session);
        _users.FindByIdAsync("u1", Arg.Any<CancellationToken>()).Returns(_user);
        return session;
    }
}
