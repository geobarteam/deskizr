using System.Diagnostics;
using System.Text.RegularExpressions;
using Shouldly;

namespace Deskizr.Test.Architecture;

public sealed partial class RootEntriesTests
{
    private static readonly string[] s_allowedFiles =
    [
        "Directory.Build.props", "Directory.Packages.props", "global.json", ".editorconfig", ".gitignore", ".gitattributes",
        "README.md", "CLAUDE.md", "LICENSE", "LICENSE.md", "LICENSE.txt", "nuget.config", "NuGet.config", "NuGet.Config", ".dockerignore", ".mcp.json",
    ];

    private static readonly string[] s_allowedFolders = [".claude", ".github", ".config", ".vscode", ".idea", "_specs", "_docs", "_tools", "_port", "infrastructure", "src", "scripts"];

    private static readonly string[] s_notTracked = ["bin", "obj", ".git", ".vs", "artifacts", "TestResults", "node_modules"];

    [Fact]
    [Trait("Rule", "BR-1")]
    [Trait("Rule", "BR-3")]
    public void BR1_BR3_Every_root_entry_is_one_the_architecture_names()
    {
        RootEntries()
            .Where(entry => !SolutionFile().IsMatch(entry) && !s_allowedFiles.Contains(entry, StringComparer.Ordinal) && !s_allowedFolders.Contains(entry, StringComparer.Ordinal))
            .ShouldBeEmpty("BR-1, BR-3: an entry at the root is not one the architecture names");
    }

    [Fact]
    [Trait("Rule", "BR-1")]
    public void BR1_No_plans_qa_or_reviews_folder_and_every_underscore_folder_is_specs_docs_tools_or_port()
    {
        RootEntries()
            .Where(entry => entry.StartsWith('_') && !s_allowedFolders.Contains(entry, StringComparer.Ordinal))
            .ShouldBeEmpty("BR-1: a `_` folder at the root is not _specs, _docs, _tools or _port");
    }

    [Fact]
    [Trait("Rule", "BR-3")]
    public void BR3_No_image_log_database_key_or_credential_file_is_tracked_at_the_root()
    {
        RootEntries()
            .Where(entry => NotAtTheRoot().IsMatch(entry))
            .ShouldBeEmpty("BR-3: an image, a log, a database file, a key or a credential file is tracked at the root");
    }

    [GeneratedRegex(@"^[^/\\]+\.slnx?$")]
    private static partial Regex SolutionFile();

    [GeneratedRegex(@"\.(?:png|jpe?g|gif|bmp|svg|ico|log|db|mdf|ldf|sqlite|bak|pfx|p12|key|pem|cer|crt|zip)$|secret|credential|password", RegexOptions.IgnoreCase)]
    private static partial Regex NotAtTheRoot();

    /// <summary>The entries at the root: the first segment of every tracked path, or the file system's entries without build output where git does not answer.</summary>
    private static string[] RootEntries()
    {
        var root = SolutionRoot();
        var tracked = GitTrackedFiles(root);
        if (tracked is not null)
        {
            return tracked.Select(path => path.Split('/')[0]).Distinct(StringComparer.Ordinal).ToArray();
        }

        return new DirectoryInfo(root).EnumerateFileSystemInfos()
            .Select(entry => entry.Name)
            .Where(name => !s_notTracked.Contains(name, StringComparer.OrdinalIgnoreCase))
            .ToArray();
    }

    private static string[]? GitTrackedFiles(string root)
    {
        try
        {
            using var git = Process.Start(new ProcessStartInfo("git")
            {
                ArgumentList = { "ls-files" },
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            });
            if (git is null)
            {
                return null;
            }

            var output = git.StandardOutput.ReadToEnd();
            git.WaitForExit();
            return git.ExitCode == 0 ? output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Trim()).ToArray() : null;
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }

    private static string SolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !dir.EnumerateFiles("*.sln*").Any())
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("No solution file above the test's output folder.");
    }
}
