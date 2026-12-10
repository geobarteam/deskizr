using Deskizr.Contracts.Localization;
using Shouldly;

namespace Deskizr.Test.Unit.Localization;

/// <summary>
/// P-002: a culture's name is mapped to one TicketDesk implements, as the original's <c>CultureHelper.GetImplementedCulture</c>
/// does (<c>TicketDesk.Localization/CultureHelper.cs:72-127</c>), with en-US as the default (no globalization element in the
/// original's <c>Web.config</c>, so its default culture is en-US).
/// </summary>
public sealed class CultureHelperTests
{
    [Theory]
    [Trait("Item", "P-002")]
    [InlineData(null, "en-US")]
    [InlineData("", "en-US")]
    [InlineData("en-US", "en-US")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("de-DE", "de-DE")]
    [InlineData("de-de", "de-de")]
    [InlineData("de", "de-DE")]
    [InlineData("de-AT", "de-DE")]
    [InlineData("de-CH", "de-DE")]
    [InlineData("de-LI", "de-DE")]
    [InlineData("de-LU", "de-DE")]
    [InlineData("pt", "pt-BR")]
    [InlineData("pt-PT", "pt-BR")]
    [InlineData("en-GB", "en-US")]
    [InlineData("fr-FR", "en-US")]
    [InlineData("fr", "en-US")]
    [InlineData("DE-at", "en-US")]
    [InlineData("xx-YY", "en-US")]
    [InlineData("de-DE ", "en-US")]
    public void A_name_gives_the_implemented_culture_of_its_language_or_the_default(string? name, string implemented)
    {
        CultureHelper.GetImplementedCulture(name).ShouldBe(implemented);
    }
}
