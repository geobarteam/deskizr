namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// The headers the original's <c>Web.config:178-183</c> sends on every answer: no content type sniffing, no framing (security review of
/// 2026-12-20, F-8). Set when the answer starts, so an answer the exception handler rewrote carries them too.
/// </summary>
public static class SecurityHeaders
{
    public static void UseSecurityHeaders(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.XContentTypeOptions = "nosniff";
                context.Response.Headers.XFrameOptions = "DENY";
                return Task.CompletedTask;
            });
            await next(context);
        });
    }
}
