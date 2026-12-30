using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Layout;
using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;

namespace Deskizr.Test.Integration;

/// <summary>
/// What the page tests that render the design system share (spec DesignSystem): the frame with its one theme provider around a page, and
/// the clean-up of MudBlazor's services, some of which can only be disposed asynchronously.
/// </summary>
public abstract class DesignSystemContext : BunitContext, IAsyncLifetime
{
    /// <summary>What the API answers while the database is not set up: the first-run setup stands in the place of every page.</summary>
    protected static readonly DatabaseStateDto EmptyDatabase = new(true, false, false, "Developer Edition (64-bit)", true, "localhost", null, false, "Deskizr", null, null);

    /// <summary>What the API answers once the database is ready (DEV-48).</summary>
    protected static readonly DatabaseStateDto ReadyDatabase = new(true, true, true, null, false, null, null, false, null, null, null);

    /// <summary>The first-run setup's API faked with the database's state (BR-13).</summary>
    protected IFirstRunSetupApi AddFakeSetupApi(DatabaseStateDto state)
    {
        var setup = Substitute.For<IFirstRunSetupApi>();
        setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(state);
        Services.RemoveAll<IFirstRunSetupApi>();
        Services.AddSingleton(setup);
        return setup;
    }

    /// <summary>The page inside the application's frame and its setup gate, as App.razor nests them.</summary>
    protected IRenderedComponent<AppFrame> RenderInFrame(RenderFragment page) =>
        Render<AppFrame>(frame => frame.AddChildContent<SetupGate>(gate => gate.Add(component => component.ChildContent, page)));

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();
}
