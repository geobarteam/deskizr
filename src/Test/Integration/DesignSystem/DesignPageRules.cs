using System.Globalization;
using System.Text.RegularExpressions;
using ProjectTexts = Deskizr.Contracts.Localization.Views.ProjectSettings.Edit;
using UserTexts = Deskizr.Contracts.Localization.Views.UserAdministration.Edit;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>The rules of the design pages test (spec DesignSystem, The design pages test): what a page's facts and the list's rows must be. No browser in here.</summary>
public static partial class DesignPageRules
{
    /// <summary>The starts a row may name.</summary>
    public const string Demo = "demo";
    public const string Registration = "registration";
    public const string OutOfDemo = "out-of-demo";
    public const string EmptyDatabase = "empty-database";

    private static readonly string[] s_states = [Demo, Registration, OutOfDemo, EmptyDatabase];

    /// <summary>Deskizr's texts for a delete, in its three languages.</summary>
    private static readonly string?[] s_deletes =
    [
        .. new[] { "en-US", "de-DE", "pt-BR" }.Select(CultureInfo.GetCultureInfo).SelectMany(culture => new[]
        {
            ProjectTexts.ResourceManager.GetString(nameof(ProjectTexts.DeleteOption), culture),
            UserTexts.ResourceManager.GetString(nameof(UserTexts.DeleteOption), culture),
        }),
    ];

    /// <summary>The faults of a page opened at <paramref name="address"/>.</summary>
    public static IReadOnlyList<string> OfPage(string address, DesignPageFacts facts)
    {
        var faults = new List<string>();
        if (facts.Address != address)
        {
            faults.Add($"landed on {facts.Address}");
        }

        if (facts.DocumentWidth > facts.WindowWidth)
        {
            faults.Add($"{facts.DocumentWidth} pixels wide in a window of {facts.WindowWidth}");
        }

        if (facts.MainHeadings.Count != 1)
        {
            faults.Add($"{facts.MainHeadings.Count} main headings: {string.Join(", ", facts.MainHeadings)}");
        }

        return [.. faults, .. OfButtons(facts)];
    }

    /// <summary>The faults of the buttons of a page or of a dialog.</summary>
    public static IReadOnlyList<string> OfButtons(DesignPageFacts facts)
    {
        var faults = new List<string>();
        var filled = facts.Buttons.Where(button => button.Background == facts.Primary).Select(button => button.Name).ToList();
        if (filled.Count > 1)
        {
            faults.Add($"{filled.Count} filled main buttons: {string.Join(", ", filled)}");
        }

        faults.AddRange(facts.Buttons
            .Where(button => facts.Errors.Contains(button.Background) || facts.Errors.Contains(button.Text))
            .Where(button => !s_deletes.Contains(button.Name))
            .Select(button => $"red button that is no delete: {button.Name}"));
        return faults;
    }

    /// <summary>The faults of the list of pages.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="pages">Each page's file and its text, by address pattern.</param>
    /// <param name="legacy">The files still on the list of old files.</param>
    public static IReadOnlyList<string> OfList(
        IReadOnlyList<DesignPageRow> rows, IReadOnlyDictionary<string, (string File, string Markup)> pages, IReadOnlyCollection<string> legacy)
    {
        var faults = new List<string>();
        foreach (var row in rows)
        {
            if (row.Skip is not null && pages.TryGetValue(row.Route, out var page) && !legacy.Contains(page.File) && PartOrControl().IsMatch(page.Markup))
            {
                faults.Add($"{row.Route} is skipped, but its page is converted: {page.File}");
            }

            faults.AddRange(row.OpenedIn.Except(s_states).Select(state => $"{row.Route} names the unknown start {state}"));
            if (row.OpenedIn.Count == 0)
            {
                faults.Add($"{row.Route} names no start");
            }
        }

        return faults;
    }

    [GeneratedRegex("<(Dv|Mud)[A-Z]")]
    private static partial Regex PartOrControl();
}
