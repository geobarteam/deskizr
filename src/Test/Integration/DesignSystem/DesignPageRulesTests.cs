using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>Spec DesignSystem, AC-40: the rules of the design pages test, in memory: each fault it must see, and none on a correct page.</summary>
public sealed class DesignPageRulesTests
{
    private const string Blue = "rgb(0, 0, 200)";
    private const string Red = "rgb(200, 0, 0)";
    private const string DarkRed = "rgb(120, 0, 0)";
    private const string White = "rgb(255, 255, 255)";
    private const string None = "rgba(0, 0, 0, 0)";
    private const string OldPage = "Pages/Old.razor";

    private static readonly DesignPageFacts s_correct = new(
        "/admin/project/1", 390, 390, ["Edit Project"], Blue, [Red, DarkRed], [new("Save", Blue, White), new("Back", None, Blue), new("Delete", Red, White)]);

    [Fact]
    [Trait("AC", "AC-40")]
    public void A_correct_page_has_no_fault()
    {
        DesignPageRules.OfPage("/admin/project/1", s_correct).ShouldBeEmpty();
    }

    [Theory]
    [Trait("AC", "AC-40")]
    [InlineData("/user/sign-in")]
    [InlineData("/admin/project/1?x=1")]
    public void A_page_that_landed_elsewhere_is_a_fault(string landed)
    {
        DesignPageRules.OfPage("/admin/project/1", s_correct with { Address = landed }).ShouldBe([$"landed on {landed}"]);
    }

    [Fact]
    [Trait("AC", "AC-5")]
    [Trait("AC", "AC-40")]
    public void A_page_wider_than_the_window_is_a_fault()
    {
        DesignPageRules.OfPage("/admin/project/1", s_correct with { DocumentWidth = 391 }).ShouldBe(["391 pixels wide in a window of 390"]);
    }

    [Theory]
    [Trait("AC", "AC-36")]
    [Trait("AC", "AC-40")]
    [InlineData(new string[0], "0 main headings: ")]
    [InlineData(new[] { "Projects", "Edit" }, "2 main headings: Projects, Edit")]
    public void A_page_without_one_main_heading_is_a_fault(string[] headings, string fault)
    {
        DesignPageRules.OfPage("/admin/project/1", s_correct with { MainHeadings = headings }).ShouldBe([fault]);
    }

    [Fact]
    [Trait("AC", "AC-37")]
    [Trait("AC", "AC-40")]
    public void Two_filled_main_buttons_are_a_fault()
    {
        DesignPageRules.OfPage("/admin/project/1", s_correct with { Buttons = [new("Save", Blue, White), new("New", Blue, White)] }).ShouldBe(["2 filled main buttons: Save, New"]);
    }

    /// <summary>Red as a fill and red as the text of an outlined button; a delete is known by its name in each language.</summary>
    [Theory]
    [Trait("AC", "AC-37")]
    [Trait("AC", "AC-40")]
    [InlineData("Log Off", Red, White, new[] { "red button that is no delete: Log Off" })]
    [InlineData("Cancel", None, DarkRed, new[] { "red button that is no delete: Cancel" })]
    [InlineData("Löschen", Red, White, new string[0])]
    public void A_red_button_that_is_no_delete_is_a_fault(string name, string background, string text, string[] faults)
    {
        DesignPageRules.OfButtons(s_correct with { Buttons = [new(name, background, text)] }).ShouldBe(faults);
    }

    /// <summary>A page off the list of old files is converted only when it holds a part or a control: the design check never listed some old pages.</summary>
    [Theory]
    [Trait("AC", "AC-40")]
    [InlineData("Pages/New.razor", "<DvPageHeader Title=\"New\" />", new[] { "/new is skipped, but its page is converted: Pages/New.razor" })]
    [InlineData("Pages/New.razor", "<MudAlert>New</MudAlert>", new[] { "/new is skipped, but its page is converted: Pages/New.razor" })]
    [InlineData("Pages/New.razor", "<h2>New</h2>", new string[0])]
    [InlineData(OldPage, "<MudAlert>Half converted</MudAlert>", new string[0])]
    public void A_converted_page_that_is_still_skipped_is_a_fault(string file, string markup, string[] faults)
    {
        var pages = new Dictionary<string, (string, string)> { ["/new"] = (file, markup) };

        DesignPageRules.OfList([new("/new", Skip: "not converted yet")], pages, [OldPage]).ShouldBe(faults);
    }

    /// <summary>A start no class knows would leave the page unopened without a word.</summary>
    [Fact]
    [Trait("AC", "AC-40")]
    public void A_row_that_names_an_unknown_start_or_none_is_a_fault()
    {
        DesignPageRow[] rows = [new("/a", "/a", States: ["demo", "regstration"]), new("/b", "/b", States: []), new("/c", "/c", States: ["empty-database"])];

        DesignPageRules.OfList(rows, new Dictionary<string, (string, string)>(), []).ShouldBe(["/a names the unknown start regstration", "/b names no start"]);
    }
}
