using System.Text.RegularExpressions;
using Deque.AxeCore.Playwright;
using Deskizr.Test.Integration.Parity;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// Spec DesignSystem, slice 11: the upload area in a browser, out of demo mode, on Deskizr only (DEV-55): a large file, a file dropped, an
/// image's picture, and the keyboard. The files wait in the API's folder for a form that is never sent; the clean-up takes them away.
/// </summary>
[Collection(UploadParityGroup.Name)]
public sealed class UploadBrowserTests(UploadParityFixture fixture) : IAsyncLifetime
{
    private const string Area = "main [data-files]";

    private const string Choose = "main [data-file-choose]";

    private const int Phone = 390;

    private const int FiveMegabytes = 5 * 1024 * 1024;

    private static readonly DesignPageRow s_newTicket = new("/ticket/new", "/ticket/new", SignIn: true);

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        foreach (var file in Pending())
        {
            File.Delete(file);
        }
    }

    /// <summary>On a phone, and with a name as long as a file's may well be: the page does not get wider.</summary>
    [Fact]
    [Trait("AC", "AC-18")]
    [Trait("AC", "AC-38")]
    public async Task A_file_of_5_MB_is_accepted_whole()
    {
        var name = new string('M', 100) + ".bin";
        var page = await new DesignPages(fixture).OpenAsync(s_newTicket, width: Phone);
        await Assertions.Expect(page.Locator(Choose)).ToHaveCountAsync(1);

        await page.Locator(S.DropzoneInput).SetInputFilesAsync(new FilePayload { Name = name, MimeType = "application/octet-stream", Buffer = new byte[FiveMegabytes] });

        await Assertions.Expect(page.Locator(S.DropzoneDonePreviews)).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(S.DropzonePreviewNames)).ToHaveTextAsync(name);
        await Assertions.Expect(page.Locator(S.DropzonePreviewSizes)).ToHaveTextAsync("5.2 MB");
        new FileInfo(Pending().ShouldHaveSingleItem()).Length.ShouldBe(FiveMegabytes);
        (await DesignPages.ReadAsync(page)).DocumentWidth.ShouldBeLessThanOrEqualTo(Phone);
    }

    /// <summary>The browser's own drag of two files from outside, not an event made by a script; a second drop adds to the first.</summary>
    [Fact]
    [Trait("AC", "AC-18")]
    public async Task Files_dropped_on_the_area_are_sent()
    {
        var folder = Directory.CreateTempSubdirectory("deskizr-drop-");
        try
        {
            string[] files = [Path.Combine(folder.FullName, "notes.txt"), Path.Combine(folder.FullName, "plan.txt"), Path.Combine(folder.FullName, "list.txt")];
            await Task.WhenAll(files.Select(file => File.WriteAllTextAsync(file, "Some notes.")));
            var page = await new DesignPages(fixture).OpenAsync(s_newTicket);
            await Assertions.Expect(page.Locator(Choose)).ToHaveCountAsync(1);

            await DropAsync(page, files[..2]);
            await Assertions.Expect(page.Locator(S.DropzoneDonePreviews)).ToHaveCountAsync(2);
            await DropAsync(page, files[2..]);

            await Assertions.Expect(page.Locator(S.DropzoneDonePreviews)).ToHaveCountAsync(3);
            await Assertions.Expect(page.Locator(S.DropzonePreviewNames)).ToHaveTextAsync(["notes.txt", "plan.txt", "list.txt"]);
            Pending().Length.ShouldBe(3);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>An image shows its picture; one the browser cannot draw is sent like any file and shows none. The list keeps the rules of the scan in both modes.</summary>
    [Theory]
    [Trait("AC", "AC-18")]
    [Trait("AC", "AC-28")]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task An_image_shows_its_picture(string mode)
    {
        var page = await new DesignPages(fixture).OpenAsync(s_newTicket, mode);
        await Assertions.Expect(page.Locator(Choose)).ToHaveCountAsync(1);
        var image = await page.ScreenshotAsync();

        await page.Locator(S.DropzoneInput).SetInputFilesAsync(
        [
            new FilePayload { Name = "broken.png", MimeType = "image/png", Buffer = [1, 2, 3] },
            new FilePayload { Name = "photo.png", MimeType = "image/png", Buffer = image },
        ]);

        await Assertions.Expect(page.Locator(S.DropzoneDonePreviews)).ToHaveCountAsync(2);
        var picture = page.Locator(S.DropzonePreviews).Filter(new() { HasText = "photo.png" }).Locator("img");
        await Assertions.Expect(picture).ToHaveAttributeAsync("src", new Regex("^data:image/png;base64,"));
        (await picture.EvaluateAsync<bool>("async image => { await image.decode(); return image.naturalWidth > 1; }")).ShouldBeTrue();
        await Assertions.Expect(page.Locator($"{S.DropzonePreviews} img")).ToHaveCountAsync(1);
        (await page.Locator(Area).RunAxe()).Violations.Select(violation => violation.Id).ShouldBeEmpty();
    }

    /// <summary>The keyboard opens the browser's choice of files; a file taken away gives the focus back to the area.</summary>
    [Fact]
    [Trait("AC", "AC-18")]
    [Trait("AC", "AC-33")]
    public async Task Files_are_chosen_and_taken_away_with_the_keyboard()
    {
        var page = await new DesignPages(fixture).OpenAsync(s_newTicket);
        var choose = page.Locator(Choose);
        await Assertions.Expect(choose).ToHaveCountAsync(1);

        var chooser = await page.RunAndWaitForFileChooserAsync(() => choose.PressAsync("Enter"));
        await chooser.SetFilesAsync(new FilePayload { Name = "notes.txt", MimeType = "text/plain", Buffer = [1] });
        await Assertions.Expect(page.Locator(S.DropzoneDonePreviews)).ToHaveCountAsync(1);
        await page.Locator(S.DropzoneRemoveLinks).PressAsync("Enter");

        await Assertions.Expect(page.Locator(S.DropzonePreviews)).ToHaveCountAsync(0);
        await Assertions.Expect(choose).ToBeFocusedAsync();
        Pending().ShouldBeEmpty();
    }

    [Theory]
    [Trait("AC", "AC-33")]
    [InlineData(1440)]
    [InlineData(Phone)]
    public async Task The_keyboard_reaches_every_control_of_the_pages_out_of_demo_mode(int width)
    {
        var faults = await KeyboardWalk.FaultsAsync(fixture, DesignPageRules.OutOfDemo, width);

        DesignPages.Opened(DesignPageRules.OutOfDemo).ShouldNotBeEmpty();
        faults.ShouldBeEmpty();
    }

    /// <summary>Drags the files over the middle of the area and lets them go, through the browser's own input.</summary>
    private static async Task DropAsync(IPage page, string[] files)
    {
        var area = page.Locator(Choose);
        await area.ScrollIntoViewIfNeededAsync();
        var box = (await area.BoundingBoxAsync())!; // the area is shown
        var browser = await page.Context.NewCDPSessionAsync(page);
        Task SendAsync(string type) => browser.SendAsync("Input.dispatchDragEvent", new Dictionary<string, object>
        {
            ["type"] = type,
            ["x"] = box.X + (box.Width / 2),
            ["y"] = box.Y + (box.Height / 2),
            ["data"] = new { items = Array.Empty<object>(), files, dragOperationsMask = 1 },
        });

        await SendAsync("dragEnter");
        await SendAsync("dragOver");

        // MudBlazor lays its file field over the area while something is dragged there; the browser gives the files to that field.
        await Assertions.Expect(page.Locator($"{Area} input[type=file]:visible")).ToHaveCountAsync(1);
        await SendAsync("dragOver");
        await SendAsync("drop");
    }

    private string[] Pending() => Directory.Exists(fixture.PendingFolder()) ? Directory.GetFiles(fixture.PendingFolder()) : [];
}
