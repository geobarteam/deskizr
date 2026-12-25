using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Deskizr.Test.Integration;

/// <summary>
/// The integration tests' databases on their SQL Server: how they are named, how they are dropped, and the sweep that drops what a
/// killed run left behind.
/// </summary>
public static partial class TestDatabases
{
    /// <summary>The environment variable that names the SQL Server of the tests; without it the local instance `.` is used.</summary>
    private const string ServerVariable = "TEST_SQLSERVER";

    /// <summary>
    /// The environment variable that names a lane of runs side by side (the mutation check's parallel Stryker runs, <c>mutation&lt;n&gt;</c>):
    /// its letters and digits follow the class in the database's name, so two lanes running the same test class never share, nor drop, one
    /// database.
    /// </summary>
    private const string LaneVariable = "TEST_DATABASE_LANE";

    /// <summary>What the sweep did, one line per database, beside the test assembly.</summary>
    private static readonly string s_logFile = Path.Combine(AppContext.BaseDirectory, "test-databases.log");

    private static readonly Lazy<Task> s_sweep = new(SweepAsync);

    /// <summary>The sweep of this test process, made once, before its first database.</summary>
    public static Task SweepOnceAsync() => s_sweep.Value;

    public static string MasterConnectionString => new SqlConnectionStringBuilder
    {
        DataSource = Environment.GetEnvironmentVariable(ServerVariable) is { Length: > 0 } server ? server : ".",
        InitialCatalog = "master",
        IntegratedSecurity = true,
        TrustServerCertificate = true,
    }.ConnectionString;

    /// <summary>
    /// The name of a test class's database, ended by the test process's id: Stryker.NET runs mutants side by side in test processes of their
    /// own, each running the same test classes, and with one name per class each process dropped and re-created the database under the
    /// others' running tests, so tests failed at random and mutants that no test can kill were reported killed (P-020's mutation evidence).
    /// A name that does not follow <see cref="Pattern"/> is not swept.
    /// </summary>
    public static string NameFor(Type testClass)
    {
        ArgumentNullException.ThrowIfNull(testClass);
        var lane = Environment.GetEnvironmentVariable(LaneVariable) is { Length: > 0 } value ? $"_{Clean(value)}" : string.Empty;
        return $"Deskizr_Test_{Clean(testClass.Name)}{lane}_p{Environment.ProcessId}";
    }

    /// <summary>
    /// True for a database of the tests whose process is gone: its name follows the whole pattern, and no process has the id in it, or one
    /// that started after the database was created (Windows gives an id again). When in doubt the database stays.
    /// </summary>
    public static bool IsLeftBehind(TestDatabase database, Func<int, RunningProcess?> processOf)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(processOf);
        if (Pattern().Match(database.Name) is not { Success: true } match
            || !int.TryParse(match.Groups["process"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
        {
            return false;
        }

        return processOf(id) is not { } process || process.StartedUtc > database.CreatedUtc;
    }

    /// <summary>
    /// Drops every database <see cref="IsLeftBehind"/> names (<paramref name="drop"/> gives false for one that is gone already); one that
    /// does not drop is logged and never fails the run.
    /// </summary>
    public static async Task SweepAsync(IEnumerable<TestDatabase> found, Func<int, RunningProcess?> processOf, Func<TestDatabase, Task<bool>> drop, Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(found);
        ArgumentNullException.ThrowIfNull(drop);
        ArgumentNullException.ThrowIfNull(log);
        foreach (var database in found.Where(database => IsLeftBehind(database, processOf)))
        {
            try
            {
                log($"{(await drop(database) ? "dropped" : "already gone")}: {database.Name}");
            }
            catch (Exception error)
            {
                log($"not dropped: {database.Name}: {error.Message}");
            }
        }
    }

    /// <summary>
    /// The sweep on the tests' server, only when it runs on this machine: a process id says nothing about another one. Several test
    /// processes may sweep at once: a database another one dropped first is no failure.
    /// </summary>
    public static async Task SweepAsync()
    {
        try
        {
            if (await IsLocalServerAsync())
            {
                await SweepAsync(await FindAsync("Deskizr_Test_"), ProcessOf, DropLeftBehindAsync, Log);
            }
        }
        catch (Exception error)
        {
            Log($"no sweep: {error.Message}");
        }
    }

    /// <summary>
    /// Drops a test class's database and each one made beside it, whose name goes on after its name and an underscore (the first-run
    /// setup's odd names, whatever a mutant makes of them), the connections this process keeps open closed first. Each is tried; a failure
    /// is thrown after the last.
    /// </summary>
    public static async Task DropAllOfAsync(string name)
    {
        SqlConnection.ClearAllPools();
        var failures = new List<Exception>();
        foreach (var database in (await FindAsync(name)).Where(database => database.Name == name || database.Name.StartsWith(name + "_", StringComparison.Ordinal)))
        {
            try
            {
                await DropAsync(database.Name);
            }
            catch (SqlException error)
            {
                failures.Add(error);
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException($"A database of {name} did not drop.", failures);
        }
    }

    /// <summary>
    /// Drops a database when it exists: a plain DROP first, so a database whose files are gone (ALTER fails on it with Msg 5120) still
    /// drops; single-user mode, which rolls open connections back, only when that fails.
    /// </summary>
    public static async Task DropAsync(string name)
    {
        var drop = $"DROP DATABASE {Quoted(name)};";
        try
        {
            await ExecuteOnMasterAsync($"IF DB_ID(@name) IS NOT NULL {drop}", ("@name", name));
        }
        catch (SqlException)
        {
            await ExecuteOnMasterAsync(
                $"IF DB_ID(@name) IS NOT NULL BEGIN ALTER DATABASE {Quoted(name)} SET SINGLE_USER WITH ROLLBACK IMMEDIATE; {drop} END;", ("@name", name));
        }
    }

    public static Task CreateAsync(string name) => ExecuteOnMasterAsync($"CREATE DATABASE {Quoted(name)};");

    /// <summary>
    /// The whole name of a test database: the class, the mutation check's lane, the process, and the odd names of the first-run setup's
    /// tests, with the bracket or, as a mutant of the escaping makes them, without.
    /// </summary>
    [GeneratedRegex(@"\ADeskizr_Test_[A-Za-z0-9]+(?:_mutation[0-9]+)?_p(?<process>[0-9]+)(?:_Odd\]?Name'|_Empty\]?Odd'Name)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    /// <summary>The process with this id: null when none runs, without its start when Windows does not let it be read.</summary>
    private static RunningProcess? ProcessOf(int id)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            try
            {
                return new RunningProcess(process.StartTime.ToUniversalTime());
            }
            catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
            {
                return new RunningProcess(null);
            }
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static async Task<bool> IsLocalServerAsync()
    {
        await using var connection = new SqlConnection(MasterConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT CAST(SERVERPROPERTY('MachineName') AS nvarchar(128))";
        return string.Equals(await command.ExecuteScalarAsync() as string, Environment.MachineName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The databases whose name starts so. SQL Server keeps a creation time in its machine's local time.</summary>
    private static async Task<List<TestDatabase>> FindAsync(string start)
    {
        await using var connection = new SqlConnection(MasterConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name, create_date FROM sys.databases WHERE LEFT(name, LEN(@start)) = @start ORDER BY create_date";
        command.Parameters.AddWithValue("@start", start);
        await using var reader = await command.ExecuteReaderAsync();
        var found = new List<TestDatabase>();
        while (await reader.ReadAsync())
        {
            found.Add(new TestDatabase(reader.GetString(0), DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Local).ToUniversalTime()));
        }

        return found;
    }

    /// <summary>Drops a database of the sweep, unless one was made again under its name since it was found.</summary>
    private static async Task<bool> DropLeftBehindAsync(TestDatabase database)
    {
        if (!(await FindAsync(database.Name)).Contains(database))
        {
            return false;
        }

        await DropAsync(database.Name);
        return true;
    }

    private static void Log(string line)
    {
        try
        {
            File.AppendAllText(s_logFile, $"{DateTime.UtcNow:O} p{Environment.ProcessId} {line}{Environment.NewLine}");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Another test process writes its line at this moment, or the folder is read-only: this line is lost, the run goes on.
        }
    }

    private static string Clean(string name) => new(name.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());

    private static string Quoted(string name) => $"[{name.Replace("]", "]]", StringComparison.Ordinal)}]";

    private static async Task ExecuteOnMasterAsync(string sql, params (string Name, string Value)[] parameters)
    {
        await using var connection = new SqlConnection(MasterConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }
}
