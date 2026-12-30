namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The attachments' rules (roadmap item P-015): which file names the store takes (DEV-35), the files Edit Attachments removes, the name a
/// file gets where the ticket has one already (<c>TicketDeskFileStorage.MoveFile</c>), and the comment of Edit Attachments' event
/// (<c>TicketActivityController.ModifyAttachments</c>).
/// </summary>
public static class TicketAttachments
{
    /// <summary>The line end of the original's <c>StringBuilder.AppendLine</c> on its Windows server, whatever the API runs on.</summary>
    private const string NewLine = "\r\n";

    /// <summary>
    /// DEV-35: a plain file name: not blank, not <c>.</c> or <c>..</c>, without a folder separator of either kind and without a character
    /// the file system refuses; any other name could reach outside its folder.
    /// </summary>
    public static bool IsPlainFileName(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name is not "." and not ".."
        && name.IndexOfAny(['/', '\\']) < 0
        && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    /// <summary>The attached files the form removed: the names between its commas, none for nothing (<c>deleteFiles.Split(',')</c>).</summary>
    public static IReadOnlyList<string> RemovedFiles(string? deleteFiles) =>
        string.IsNullOrEmpty(deleteFiles) ? [] : deleteFiles.Split(',');

    /// <summary>The name itself when free, otherwise the first <c>name(n).ext</c> that is (<c>TicketDeskFileStorage.cs:58-66</c>).</summary>
    public static string FreeName(string name, Func<string, bool> isTaken)
    {
        ArgumentNullException.ThrowIfNull(isTaken);
        var candidate = name;
        var count = 1;
        while (isTaken(candidate))
        {
            candidate = $"{Path.GetFileNameWithoutExtension(name)}({count++}){Path.GetExtension(name)}";
        }

        return candidate;
    }

    /// <summary>
    /// Edit Attachments' comment (<c>TicketActivityController.cs:169-200</c>): the comment as written, then the list of the removed files and
    /// the list of the new ones, each only when it names a file, as the original's <c>StringBuilder</c> writes them.
    /// </summary>
    public static string ModifiedComment(string? comment, IReadOnlyList<string> removed, IReadOnlyList<string> added, string removedTitle, string addedTitle)
    {
        ArgumentNullException.ThrowIfNull(removed);
        ArgumentNullException.ThrowIfNull(added);
        var text = new System.Text.StringBuilder(comment);
        foreach (var (files, title) in new[] { (removed, removedTitle), (added, addedTitle) }.Where(list => list.Item1.Count > 0))
        {
            text.Append(NewLine).Append("<dl><dt>").Append(NewLine).Append(title).Append(NewLine).Append("</dt>").Append(NewLine);
            foreach (var file in files)
            {
                text.Append("<dd>    ").Append(file).Append("</dd>").Append(NewLine);
            }

            text.Append("</dl>").Append(NewLine);
        }

        return text.ToString();
    }
}
