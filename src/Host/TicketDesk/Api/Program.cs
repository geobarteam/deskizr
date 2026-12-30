using Deskizr.Application;
using Deskizr.Application.Home.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Infrastructure;
using Deskizr.Host.TicketDesk.Api.CrossSite;
using Deskizr.Host.TicketDesk.Api.Hosting;
using Deskizr.Host.TicketDesk.Api.Identity;
using Deskizr.Host.TicketDesk.Api.Localization;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Host.TicketDesk.Api;

public sealed class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.AddApiCrossSite();
        builder.AddApiIdentity();

        var connectionString = builder.Configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("ConnectionStrings:Database is not configured: set it in appsettings.Development.json or in user secrets.");
        builder.Services.AddApplication(dataStore => dataStore.UseSqlServer(connectionString));
        builder.Services.AddSingleton<IHostingPlatform, AppServicePlatform>();

        // The settings the controllers and the hosted services read (coding rule C-9): TicketDesk:DemoModeEnabled and
        // TicketDesk:RegisterEnabled, off when not set, and the App Service's WEBSITE_SITE_NAME from the environment.
        builder.Services.AddOptions<TicketDeskOptions>().BindConfiguration(TicketDeskOptions.Section).ValidateOnStart();
        builder.Services.AddOptions<AppServiceOptions>().Bind(builder.Configuration).ValidateOnStart();

        // The first-run setup (roadmap item P-024): TicketDesk:SetupEnabled, on in appsettings.json as the original's Web.config has it, and the
        // demo settings the seed after create-database reads.
        builder.Services.AddSingleton(new SetupSetting(
            builder.Configuration.GetValue<bool>("TicketDesk:SetupEnabled"),
            builder.Configuration.GetValue<bool>("TicketDesk:DemoModeEnabled"),
            builder.Configuration.GetValue<bool>("TicketDesk:ResetDemoDataOnStartup")));

        // The attached files' folder (roadmap Q-5): TicketDesk:FileStorePath, else App_Data/filestore under the API's content root, as the
        // original keeps them under its App_Data (TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs:39).
        builder.Services.AddSingleton(new FileStoreSetting(
            builder.Configuration["TicketDesk:FileStorePath"] is { Length: > 0 } fileStore
                ? fileStore
                : Path.Combine(builder.Environment.ContentRootPath, "App_Data", "filestore")));

        // The search index's folder (roadmap Q-5): TicketDesk:SearchIndexPath, else App_Data/ticketdesk-searchindex under the API's content
        // root, where the original keeps its index (TicketDesk.Search.Lucene/LuceneSearchConnector.cs:33-44); rebuilt at start (DEV-12) and
        // kept up by the background queue (DEV-13).
        builder.Services.AddSingleton(SearchIndexSetting.From(builder.Configuration["TicketDesk:SearchIndexPath"], builder.Environment.ContentRootPath));
        builder.Services.AddHostedService<SearchIndexService>();
        builder.Services.AddHostedService<NotificationQueueService>();

        // The ticket e-mail rendered by the API (P-022, DEV-16) and delivered by its hosted service (DEV-17); SendGrid's own API unless
        // TicketDesk:SendGridHost names a stand-in.
        builder.Services.AddSingleton<ITicketEmailRenderer, TicketEmailRenderer>();
        builder.Services.AddSingleton(new SendGridSetting(builder.Configuration["TicketDesk:SendGridHost"]));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddHostedService<NotificationDeliveryService>();

        // The server's own culture, read before any request sets the visitor's: the dates of the tickets' e-mails are written in it (P-022).
        builder.Services.AddSingleton(new ServerCultureSetting(System.Globalization.CultureInfo.CurrentCulture));

        builder.Services.AddControllers();
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<UnexpectedExceptionHandler>();
        builder.Services.AddApiLocalization();

        var app = builder.Build();
        app.CheckDemoMode();
        app.UseSecurityHeaders();
        app.UseExceptionHandler();
        app.UseApiCrossSite();
        app.UseRequestLocalization();
        app.UseApiIdentity();
        app.MapControllers();
        await app.SeedDatabaseAsync();
        await app.RunAsync();
    }
}
