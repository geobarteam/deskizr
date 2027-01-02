using Microsoft.AspNetCore.Components.Web;
using MudBlazor;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// MudBlazor's date picker with the keyboard as DEV-60 has it: the arrow down opens the calendar on the date in the field, and the arrows
/// then move from that date, or from today without one. MudBlazor itself does not open a field that can be typed in by an arrow, and starts
/// the arrows in the first week of the month when the date was typed.
/// </summary>
public sealed class TicketDatePicker : MudDatePicker
{
    /// <summary>True once an arrow moved the day in the open calendar.</summary>
    private bool _moved;

    protected override Task OnOpenedAsync()
    {
        _moved = false;
        return base.OnOpenedAsync();
    }

    protected override async Task OnHandleKeyDownAsync(KeyboardEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var isArrow = args.Key is "ArrowDown" or "ArrowUp" or "ArrowLeft" or "ArrowRight";
        if (isArrow && !Open)
        {
            if (args.Key == "ArrowDown")
            {
                // A text still being typed is taken only when the field loses the focus.
                await BlurAsync();
                await FocusAsync();
                await OpenAsync();
            }

            return;
        }

        if (isArrow && !_moved && !args.AltKey && CurrentView == OpenTo.Date)
        {
            // MudBlazor puts its first arrow at the start of the month; from then on it moves from the day highlighted.
            _moved = true;
            await base.OnHandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" });
            HighlightedDate = Date ?? DateTime.Today;
        }

        await base.OnHandleKeyDownAsync(args);
    }
}
