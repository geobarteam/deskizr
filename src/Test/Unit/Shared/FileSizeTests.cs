using System.Globalization;
using Deskizr.Host.TicketDesk.Client.Shared.Design;
using Shouldly;

namespace Deskizr.Test.Unit.Shared;

/// <summary>Slice 11 of the spec DesignSystem: a file's size as the original's upload area writes it (dropzone: steps of 1,000, one decimal, the next unit from a tenth on).</summary>
public sealed class FileSizeTests
{
    [Theory]
    [Trait("AC", "AC-18")]
    [InlineData("en-US", 0, "0 b")]
    [InlineData("en-US", 99, "99 b")]
    [InlineData("en-US", 100, "0.1 KB")]
    [InlineData("en-US", 99_999, "100 KB")]
    [InlineData("en-US", 100_000, "0.1 MB")]
    [InlineData("en-US", 5_242_880, "5.2 MB")]
    [InlineData("en-US", 2_000_000_000, "2 GB")]
    [InlineData("de-DE", 5_242_880, "5,2 MB")]
    [InlineData("pt-BR", 5_242_880, "5,2 MB")]
    public void A_size_is_written_in_its_unit_and_in_the_chosen_language(string culture, long bytes, string text)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

        FileSize.Text(bytes).ShouldBe(text);
    }
}
