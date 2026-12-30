using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Deskizr.Host.TicketDesk.Api.CrossSite;

public static class ApiCrossSiteSetup
{
    public const string CorsPolicy = "Client";

    /// <summary>The tag of a health check of something the API depends on (the database, the storage).</summary>
    public const string ReadyTag = "ready";

    private static readonly string[] s_methods = ["GET", "POST", "PUT", "PATCH", "DELETE"];
    private static readonly string[] s_headers = ["Content-Type", "Authorization", "Accept"];
    private static readonly HashSet<string> s_stateChangingMethods = new(StringComparer.OrdinalIgnoreCase) { "POST", "PUT", "PATCH", "DELETE" };

    public static WebApplicationBuilder AddApiCrossSite(this WebApplicationBuilder builder)
    {
        // CORS: one policy, this one. The origins come from configuration (AllowedOrigins: the client's own domain,
        // the Static Web App's generated host name, the local client), the methods and the headers are listed, and
        // credentials are allowed, which the browser accepts only for origins that are named one by one.
        builder.Services.AddCors(options => options.AddPolicy(CorsPolicy, policy => policy
            .WithOrigins(AllowedOrigins(builder.Configuration))
            .WithMethods(s_methods)
            .WithHeaders(s_headers)
            .AllowCredentials()));

        // A check of something the API depends on is added by the project, with the tag ReadyTag.
        builder.Services.AddHealthChecks();
        return builder;
    }

    public static WebApplication UseApiCrossSite(this WebApplication app)
    {
        // The order: CORS, HTTPS redirection, the refusal of other origins, authentication, authorization.
        app.UseCors(CorsPolicy);
        app.UseHttpsRedirection();

        // A request that changes state is refused, before authentication, when its Origin header is present and is
        // not an allowed origin, and when it is a form post: every action that changes state takes a JSON body, so a
        // browser sends a preflight first.
        var allowedOrigins = new HashSet<string>(AllowedOrigins(app.Configuration), StringComparer.OrdinalIgnoreCase);
        app.Use(async (context, next) =>
        {
            if (s_stateChangingMethods.Contains(context.Request.Method))
            {
                var origin = context.Request.Headers.Origin.ToString();
                if (origin.Length > 0 && !allowedOrigins.Contains(origin))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }
                if (context.Request.HasFormContentType)
                {
                    context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
                    return;
                }
            }
            await next(context);
        });

        // Health: every check, the checks of what the API depends on, and no check; each answers as JSON.
        app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = WriteHealthAsync }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag), ResponseWriter = WriteHealthAsync }).AllowAnonymous();
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false, ResponseWriter = WriteHealthAsync }).AllowAnonymous();
        return app;
    }

    private static string[] AllowedOrigins(IConfiguration configuration) =>
        configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];

    private static Task WriteHealthAsync(HttpContext context, HealthReport report) =>
        context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(entry => new { name = entry.Key, status = entry.Value.Status.ToString() }),
        });
}

