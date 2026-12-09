using System.Text.RegularExpressions;
using Deskizr.Migrations;
using Shouldly;

namespace Deskizr.Test.Unit;

public sealed partial class MigrationScriptNameTests
{
    private const string ScriptsFolder = ".Scripts.";

    [GeneratedRegex(@"^\d{10}_[A-Z][A-Za-z0-9]*\.sql$")]
    private static partial Regex ScriptName();

    private static string[] Scripts() => typeof(MigrationRunner).Assembly.GetManifestResourceNames()
        .Where(name => name.EndsWith(".sql", StringComparison.Ordinal))
        .Select(name => name[(name.LastIndexOf(ScriptsFolder, StringComparison.Ordinal) + ScriptsFolder.Length)..])
        .ToArray();

    [Fact]
    [Trait("Rule", "BR-12")]
    public void Every_script_is_named_yyyyMMddNN_Description_sql()
    {
        var scripts = Scripts();
        scripts.ShouldNotBeEmpty("the Migrations project embeds no script: Scripts/**/*.sql is not an EmbeddedResource");
        scripts.Where(name => !ScriptName().IsMatch(name)).ShouldBeEmpty("a script is not named yyyyMMddNN_Description.sql");
    }

    [Fact]
    [Trait("Rule", "BR-12")]
    public void No_prefix_is_used_twice()
    {
        Scripts().Select(name => name[..10]).ShouldBeUnique();
    }
}
