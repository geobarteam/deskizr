using Bunit;
using Deskizr.Host.TicketDesk.Client.Layout;
using Microsoft.AspNetCore.Components.Web;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>How the page tests fill in the new ticket's form as a user does: its lists are MudBlazor's, whose choices stand in the page while a list is open.</summary>
internal static class NewTicketForm
{
    /// <summary>The days of the month an open calendar shows, without those of the months beside it; MudBlazor marks them by nothing else.</summary>
    private const string Days = "button[style*='--day-id']:not(.mud-hidden)";

    /// <summary>The choices of a list, in their order.</summary>
    public static List<string> Options(this IRenderedComponent<AppFrame> cut, string list)
    {
        cut.Find(list).MouseDown();
        cut.WaitForAssertion(() => cut.FindAll($"#{cut.Find(list).GetAttribute("aria-controls")} [role=option]").ShouldNotBeEmpty());
        return cut.Texts($"#{cut.Find(list).GetAttribute("aria-controls")} [role=option]");
    }

    public static void Choose(this IRenderedComponent<AppFrame> cut, string list, string choice)
    {
        var index = cut.Options(list).IndexOf(choice);
        cut.FindAll($"#{cut.Find(list).GetAttribute("aria-controls")} [role=option]")[index].Click();
    }

    /// <summary>What a field shows.</summary>
    public static string? Shown(this IRenderedComponent<AppFrame> cut, string field) =>
        cut.FindAll($"main {field}").ShouldHaveSingleItem().GetAttribute("value");

    /// <summary>Opens the calendar of a date field by its button and picks a day of the month it opens on.</summary>
    public static void PickDay(this IRenderedComponent<AppFrame> cut, string field, int day)
    {
        cut.Find($"main [data-date]:has({field}) button").Click();
        cut.WaitForAssertion(() => cut.FindAll(Days).ShouldNotBeEmpty());
        cut.FindAll(Days).Single(button => button.TextContent.Trim() == $"{day}").Click();
    }

    /// <summary>Presses the keys on a field, one after the other, each alone or with Alt, as in "Alt+ArrowLeft".</summary>
    public static void Press(this IRenderedComponent<AppFrame> cut, string field, params string[] keys)
    {
        foreach (var key in keys)
        {
            cut.Find(field).KeyDown(new KeyboardEventArgs { Key = key[(key.IndexOf('+', StringComparison.Ordinal) + 1)..], AltKey = key.StartsWith("Alt+", StringComparison.Ordinal) });
        }
    }

    /// <summary>The texts of what <paramref name="selector"/> finds, the spaces collapsed.</summary>
    public static List<string> Texts(this IRenderedComponent<AppFrame> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];
}
