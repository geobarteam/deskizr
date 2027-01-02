namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>What the browser reads from an open page for <see cref="DesignPageRules"/>: every colour as the browser computes it.</summary>
/// <param name="Address">Where the browser landed: the path with its query.</param>
/// <param name="WindowWidth">The window's width in pixels.</param>
/// <param name="DocumentWidth">The width the document needs, in pixels.</param>
/// <param name="MainHeadings">The headings of level 1 that are shown.</param>
/// <param name="Primary">The theme's primary colour, the fill of the main button.</param>
/// <param name="Errors">The theme's error colours, as a fill and as a text.</param>
/// <param name="Buttons">The buttons shown, those of the navigation left out.</param>
public sealed record DesignPageFacts(
    string Address, int WindowWidth, int DocumentWidth, IReadOnlyList<string> MainHeadings, string Primary, IReadOnlyList<string> Errors, IReadOnlyList<DesignPageButton> Buttons);
