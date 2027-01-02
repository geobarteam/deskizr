using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using DesignStrings = Deskizr.Contracts.Localization.DesignSystem.Strings;

namespace Deskizr.Host.TicketDesk.Client.Shared.Design;

public sealed partial class FileDrop : IDisposable
{
    private MudButton? _choose;

    /// <summary>Something is dragged over the area.</summary>
    private bool _dragging;

    /// <summary>What the files are called, for a screen reader.</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = string.Empty;

    /// <summary>What the area says: drop a file, or click.</summary>
    [Parameter, EditorRequired]
    public string Instructions { get; set; } = string.Empty;

    /// <summary>The files of the form, which its view model starts and stops.</summary>
    [Inject]
    private IAttachmentUploader Uploader { get; set; } = default!; // set by the injection

    public void Dispose() => Uploader.Changed -= Show;

    protected override void OnInitialized() => Uploader.Changed += Show;

    private static string StateOf(UploadFile file) => file.State switch
    {
        UploadFileState.Attached => DesignStrings.FileAttached,
        UploadFileState.Sending => DesignStrings.FileSending,
        UploadFileState.Sent => DesignStrings.FileSent,
        _ => DesignStrings.FileNotSent,
    };

    private void Show() => _ = InvokeAsync(StateHasChanged);

    /// <summary>The files chosen or dropped, each sent on its own, so a large one holds no other back.</summary>
    private Task AddAsync(InputFileChangeEventArgs args) => Task.WhenAll(args.GetMultipleFiles(int.MaxValue).Select(Uploader.AddAsync));

    /// <summary>The button that took the file away goes with it, so the focus goes to the area.</summary>
    private async Task RemoveAsync(UploadFile file)
    {
        await Uploader.RemoveAsync(file);
        if (!Uploader.Files.Contains(file) && _choose is not null)
        {
            await _choose.FocusAsync();
        }
    }
}
