using DbUp.Engine.Output;

namespace Deskizr.Migrations;

public static class Program
{
    private const string ConnectionStringVariable = "ConnectionStrings__Database";

    public static int Main(string[] args)
    {
        var connectionString = args.Length > 0 ? args[0] : Environment.GetEnvironmentVariable(ConnectionStringVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine($"migrations: no connection string: pass it as the first argument or set {ConnectionStringVariable}.");
            return 2;
        }

        var result = MigrationRunner.Run(connectionString, new ConsoleUpgradeLog());
        if (!result.Successful)
        {
            Console.Error.WriteLine($"migrations: failed at {result.ErrorScript?.Name ?? "the connection"}: {result.Error?.Message}");
            return 1;
        }

        Console.WriteLine($"migrations: {result.Scripts.Count()} script(s) run; the database is at the current schema.");
        return 0;
    }
}
