using Deskizr.Application;
using Deskizr.Application.Home.Domain;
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

        builder.Services.AddControllers();
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<UnexpectedExceptionHandler>();
        builder.Services.AddApiLocalization();

        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseApiCrossSite();
        app.UseRequestLocalization();
        app.UseApiIdentity();
        app.MapControllers();
        await app.SeedDatabaseAsync();
        await app.RunAsync();
    }
}
