using Bunit;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// P-004 (DEV-6): the session token in the browser's storage, on the client's real registrations with the browser's script module
/// and the clock faked: kept with its expiry, in local storage only with remember me, read back at the client's start, forgotten
/// at sign-out, and never sent once expired.
/// </summary>
public sealed class TicketDeskSessionTokenStoreTests : BunitContext
{
    private static readonly DateTimeOffset s_now = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);
    private readonly BunitJSModuleInterop _module;
    private readonly TimeProvider _time = Substitute.For<TimeProvider>();

    public TicketDeskSessionTokenStoreTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        _time.GetUtcNow().Returns(s_now);
        Services.RemoveAll<TimeProvider>();
        Services.AddSingleton(_time);
        _module = JSInterop.SetupModule("./js/session.js");
        _module.SetupVoid("save", _ => true).SetVoidResult();
        _module.SetupVoid("clear").SetVoidResult();
    }

    private ISessionTokenStore Store => Services.GetRequiredService<ISessionTokenStore>();

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_session_is_kept_with_its_expiry_and_whether_to_remember_it(bool persistent)
    {
        await Store.SaveAsync(new SessionDto("the-token", s_now.AddDays(14), persistent));

        Store.Token.ShouldBe("the-token");
        var saved = _module.Invocations["save"].ShouldHaveSingleItem();
        saved.Arguments.ShouldBe(["the-token 2026-03-15T09:00:00.0000000+00:00", persistent]);
    }

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData("the-token 2026-03-15T09:00:00.0000000+00:00", "the-token")]
    [InlineData("the-token 2026-03-01T09:00:00.0000000+00:00", null)]
    [InlineData("the-token 2026-02-28T09:00:00.0000000+00:00", null)]
    [InlineData("the-token", null)]
    [InlineData("the-token not-a-date", null)]
    [InlineData(null, null)]
    public async Task At_the_start_a_kept_token_is_read_back_and_sent_only_until_it_expires(string? stored, string? token)
    {
        _module.Setup<string?>("load").SetResult(stored);

        await Store.LoadAsync();

        Store.Token.ShouldBe(token);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Sign_out_forgets_the_token_in_the_page_and_in_the_storage()
    {
        await Store.SaveAsync(new SessionDto("the-token", s_now.AddDays(14), true));

        await Store.ClearAsync();

        Store.Token.ShouldBeNull();
        _module.Invocations["clear"].ShouldHaveSingleItem();
    }
}
