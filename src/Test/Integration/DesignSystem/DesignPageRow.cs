namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>A row of <c>_docs/design-system/pages.json</c>: a page's address pattern with the address to open and the starts that show it, or the reason it is skipped.</summary>
public sealed record DesignPageRow(string Route, string? Address = null, bool SignIn = false, string? Skip = null, IReadOnlyList<string>? States = null)
{
    /// <summary>The starts the page is opened in: the demo start when the row names none.</summary>
    public IReadOnlyList<string> OpenedIn => States ?? [DesignPageRules.Demo];
}
