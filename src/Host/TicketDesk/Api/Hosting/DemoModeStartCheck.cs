using Microsoft.Extensions.Options;

namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// DEV-44 (security review of 2026-12-20): the demo accounts sign in with a password published in the original's code, so demo mode runs
/// outside the Development environment only when <c>TicketDesk:AllowDemoModeOutsideDevelopment</c> also says so, and then with a warning.
/// </summary>
public static partial class DemoModeStartCheck
{
    public static void CheckDemoMode(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var options = app.Services.GetRequiredService<IOptions<TicketDeskOptions>>().Value;
        if (!options.DemoModeEnabled || app.Environment.IsDevelopment())
        {
            return;
        }

        if (!options.AllowDemoModeOutsideDevelopment)
        {
            throw new InvalidOperationException(
                "TicketDesk:DemoModeEnabled is on outside the Development environment: set TicketDesk:AllowDemoModeOutsideDevelopment to true to allow it.");
        }

        LogDemoModeOutsideDevelopment(app.Logger);
    }

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Demo mode is on outside the Development environment: the demo accounts admin@example.com, staff@example.com and user@example.com sign in with the published demo password.")]
    private static partial void LogDemoModeOutsideDevelopment(ILogger logger);
}
