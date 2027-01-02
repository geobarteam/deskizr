using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Services;
using DesignStrings = Deskizr.Contracts.Localization.DesignSystem.Strings;

namespace Deskizr.Host.TicketDesk.Client.Shared.Design;

public sealed partial class TagInput : IAsyncDisposable
{
    /// <summary>From how many characters on suggestions are asked, as in the original's picker.</summary>
    private const int SuggestFrom = 2;

    private static readonly char[] s_ends = [',', ' '];

    /// <summary>The remove buttons, by their tag.</summary>
    private readonly Dictionary<string, MudIconButton> _buttons = [];

    private ElementReference _field;

    private string _text = string.Empty;

    private IReadOnlyList<string> _suggestions = [];

    /// <summary>The suggestion the arrows stand on, -1 for the text as typed.</summary>
    private int _active = -1;

    /// <summary>Counts what was typed and closed, so an answer that comes too late is known.</summary>
    private int _asked;

    /// <summary>The tag held with the mouse, and the one it is over.</summary>
    private string? _held;

    private string? _over;

    /// <summary>What is read out after a tag moved.</summary>
    private string? _moved;

    /// <summary>The tag whose button gets the focus once it stands in its new place.</summary>
    private string? _focus;

    /// <summary>The id of the text field; the ids of the other parts start with it.</summary>
    [Parameter, EditorRequired]
    public string Id { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string Label { get; set; } = string.Empty;

    /// <summary>The tags, in their order.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<string> Tags { get; set; } = [];

    [Parameter]
    public EventCallback<IReadOnlyList<string>> TagsChanged { get; set; }

    /// <summary>Gives the tags that start with what is typed.</summary>
    [Parameter, EditorRequired]
    public Func<string, Task<IReadOnlyList<string>>> Suggest { get; set; } = _ => Task.FromResult<IReadOnlyList<string>>([]);

    [Inject]
    private IKeyInterceptorService Keys { get; set; } = default!; // set by the injection

    private string FieldId => $"{Id}-field";

    private string HintId => $"{Id}-hint";

    private string ListId => $"{Id}-list";

    private bool IsOpen => _suggestions.Count > 0;

    public async ValueTask DisposeAsync()
    {
        await Keys.UnsubscribeAsync(FieldId);
        await Keys.UnsubscribeAsync(Id);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            // What the browser would do with these keys: go back or forward a page, move the cursor, send the form.
            await Keys.SubscribeAsync(FieldId, new KeyInterceptorOptions(new KeyOptions("ArrowLeft", preventDown: "key+alt"), new KeyOptions("ArrowRight", preventDown: "key+alt")), KeyObserver.KeyDownIgnore());
            await Keys.SubscribeAsync(Id, new KeyInterceptorOptions(new KeyOptions("ArrowUp", preventDown: "key+none"), new KeyOptions("ArrowDown", preventDown: "key+none"), new KeyOptions("Enter", preventDown: "key+none")), KeyObserver.KeyDownIgnore());
        }

        if (_focus is { } tag)
        {
            _focus = null;
            await _buttons[tag].FocusAsync();
        }
    }

    private static string Text(string format, params object[] values) => string.Format(CultureInfo.CurrentCulture, format, values);

    private string OptionId(int index) => $"{Id}-option-{index}";

    private string ClassOf(string tag) => (tag == _held, tag == _over) switch
    {
        (true, _) => "tag held",
        (_, true) => "tag over",
        _ => "tag",
    };

    /// <summary>Takes what was typed or pasted: each part that a comma or a space ends is a tag, the rest stays in the field and is asked for.</summary>
    private async Task TypeAsync(string? typed)
    {
        var parts = (typed ?? string.Empty).Split(s_ends);
        _text = parts[^1];
        Close();
        if (parts.Length > 1)
        {
            await GiveAsync(parts[..^1]);
        }

        await SuggestAsync();
    }

    private async Task SuggestAsync()
    {
        if (_text.Length < SuggestFrom)
        {
            return;
        }

        var asked = ++_asked;
        var found = await Suggest(_text);
        if (asked == _asked)
        {
            _suggestions = [.. found.Except(Tags)];
        }
    }

    private void Close()
    {
        _asked++;
        _suggestions = [];
        _active = -1;
    }

    private Task AddAsync(string tag)
    {
        _text = string.Empty;
        Close();
        return GiveAsync([tag]);
    }

    /// <summary>Adds the tags at the end; a blank one is none, and one the ticket has already stays where it is.</summary>
    private Task GiveAsync(IEnumerable<string> tags) =>
        TagsChanged.InvokeAsync([.. Tags.Concat(tags.Where(tag => !string.IsNullOrWhiteSpace(tag))).Distinct()]);

    private async Task RemoveAsync(string tag)
    {
        await TagsChanged.InvokeAsync([.. Tags.Where(other => other != tag)]);
        _buttons.Remove(tag);
        await _field.FocusAsync();
    }

    /// <summary>A key in the text field (DEV-60).</summary>
    private async Task PressAsync(KeyboardEventArgs args)
    {
        switch (args.Key)
        {
            case "Enter":
                await AddAsync(_active < 0 ? _text : _suggestions[_active]);
                break;
            case "Escape":
                Close();
                break;
            case "ArrowDown" when IsOpen:
                _active = Math.Min(_active + 1, _suggestions.Count - 1);
                break;
            case "ArrowDown":
                await SuggestAsync();
                break;
            case "ArrowUp":
                _active = Math.Max(_active - 1, -1);
                break;
            case "Backspace" when _text.Length == 0 && Tags.Count > 0 && !args.Repeat:
                await TagsChanged.InvokeAsync([.. Tags.SkipLast(1)]);
                break;
            case "ArrowLeft" when _text.Length == 0 && Tags.Count > 0:
                await MoveByKeyAsync(Tags[^1], args);
                break;
        }
    }

    /// <summary>The field is left: text that nothing ended is no tag, as in the original's picker.</summary>
    private void Leave()
    {
        _text = string.Empty;
        Close();
    }

    /// <summary>Alt with the left or the right arrow moves the tag by one place; it keeps the focus.</summary>
    private async Task MoveByKeyAsync(string tag, KeyboardEventArgs args)
    {
        var place = Tags.ToList().IndexOf(tag) + (args.Key switch { "ArrowLeft" => -1, "ArrowRight" => 1, _ => 0 });
        if (args.AltKey && place >= 0 && place < Tags.Count && Tags[place] != tag)
        {
            _focus = tag;
            await MoveAsync(tag, place);
        }
    }

    private Task MoveAsync(string tag, int place)
    {
        List<string> tags = [.. Tags];
        tags.Remove(tag);
        tags.Insert(place, tag);
        _moved = Text(DesignStrings.TagMoved, tag, place + 1, tags.Count);
        return TagsChanged.InvokeAsync(tags);
    }

    private void Take(string tag, PointerEventArgs args) => _held = args.Button == 0 ? tag : null;

    /// <summary>The mouse comes over a tag; one let go outside the tags is held no longer.</summary>
    private void Pass(string tag, PointerEventArgs args)
    {
        _held = (args.Buttons & 1) == 1 ? _held : null;
        _over = _held is null ? null : tag;
    }

    private void LeaveTags() => _over = null;

    /// <summary>The tag let go takes the place of the one it is over.</summary>
    private async Task DropAsync()
    {
        var (held, over) = (_held, _over);
        (_held, _over) = (null, null);
        if (held is not null && over is not null && held != over)
        {
            await MoveAsync(held, Tags.ToList().IndexOf(over));
        }
    }
}
