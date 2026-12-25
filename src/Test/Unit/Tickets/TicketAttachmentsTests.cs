using Deskizr.Application.Tickets.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>Roadmap item P-015: the attachments' rules of the domain, each case its own row.</summary>
public sealed class TicketAttachmentsTests
{
    /// <summary>DEV-35: only a plain file name is taken; a separator of either kind, a dot name or nothing is refused.</summary>
    [Theory]
    [Trait("Item", "P-015")]
    [InlineData("notes.txt", true)]
    [InlineData("notes(1).txt", true)]
    [InlineData("..notes", true)]
    [InlineData("..", false)]
    [InlineData(".", false)]
    [InlineData("..\\notes.txt", false)]
    [InlineData("../notes.txt", false)]
    [InlineData("sub\\notes.txt", false)]
    [InlineData("sub/notes.txt", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(null, false)]
    [InlineData("no\0te", false)]
    public void Only_a_plain_file_name_is_taken(string? name, bool taken) =>
        TicketAttachments.IsPlainFileName(name).ShouldBe(taken);

    /// <summary>
    /// The event's comment (<c>TicketActivityController.cs:169-200</c>): the comment, then the removed files and the new files, each list
    /// only when it has a file, every line ended as the original's <c>StringBuilder.AppendLine</c> ends it on Windows.
    /// </summary>
    [Theory]
    [Trait("Item", "P-015")]
    [InlineData("Note", "", "", "Note")]
    [InlineData(null, "", "", "")]
    [InlineData("", "a.txt", "", "\r\n<dl><dt>\r\nRemoved:\r\n</dt>\r\n<dd>    a.txt</dd>\r\n</dl>\r\n")]
    [InlineData("Note", "", "b.txt|c.txt", "Note\r\n<dl><dt>\r\nNew:\r\n</dt>\r\n<dd>    b.txt</dd>\r\n<dd>    c.txt</dd>\r\n</dl>\r\n")]
    [InlineData("N", "a.txt", "b.txt", "N\r\n<dl><dt>\r\nRemoved:\r\n</dt>\r\n<dd>    a.txt</dd>\r\n</dl>\r\n\r\n<dl><dt>\r\nNew:\r\n</dt>\r\n<dd>    b.txt</dd>\r\n</dl>\r\n")]
    public void The_comment_lists_the_removed_and_the_new_files(string? comment, string removed, string added, string expected) =>
        TicketAttachments.ModifiedComment(comment, Files(removed), Files(added), "Removed:", "New:").ShouldBe(expected);

    /// <summary>The removed files as the form sends them: names joined by commas, none for nothing (<c>deleteFiles.Split(',')</c>).</summary>
    [Theory]
    [Trait("Item", "P-015")]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("a.txt", "a.txt")]
    [InlineData("a.txt,b c.txt", "a.txt|b c.txt")]
    public void The_removed_files_are_the_names_between_commas(string? deleteFiles, string names) =>
        TicketAttachments.RemovedFiles(deleteFiles).ShouldBe(Files(names));

    /// <summary>A name the ticket already has gets the first free number before its extension (<c>TicketDeskFileStorage.cs:58-66</c>).</summary>
    [Theory]
    [Trait("Item", "P-015")]
    [InlineData("notes.txt", "", "notes.txt")]
    [InlineData("notes.txt", "notes.txt", "notes(1).txt")]
    [InlineData("notes.txt", "notes.txt|notes(1).txt", "notes(2).txt")]
    [InlineData("README", "README", "README(1)")]
    [InlineData("a.b.txt", "a.b.txt", "a.b(1).txt")]
    public void A_taken_name_is_numbered(string name, string taken, string expected) =>
        TicketAttachments.FreeName(name, Files(taken).ToHashSet(StringComparer.OrdinalIgnoreCase).Contains).ShouldBe(expected);

    private static string[] Files(string names) => names.Length == 0 ? [] : names.Split('|');
}
