using Deskizr.Application;
using Deskizr.Host.TicketDesk.Api.CrossSite;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Host.TicketDesk.Api;

public sealed class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.AddApiCrossSite();

        var connectionString = builder.Configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("ConnectionStrings:Database is not configured: set it in appsettings.Development.json or in user secrets.");
        builder.Services.AddApplication(dataStore => dataStore.UseSqlServer(connectionString));

        builder.Services.AddControllers();
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<UnexpectedExceptionHandler>();

        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseApiCrossSite();
        app.MapControllers();
        app.Run();
    }
}
