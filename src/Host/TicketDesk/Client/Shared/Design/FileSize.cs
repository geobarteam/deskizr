using System.Globalization;

namespace Deskizr.Host.TicketDesk.Client.Shared.Design;

/// <summary>A file's size as the original's upload area writes it: in steps of 1,000, with one decimal, in the next unit from a tenth of it on.</summary>
public static class FileSize
{
    private static readonly (decimal Bytes, string Name)[] s_units = [(1e12m, "TB"), (1e9m, "GB"), (1e6m, "MB"), (1e3m, "KB")];

    public static string Text(long bytes)
    {
        var (size, name) = s_units.FirstOrDefault(unit => bytes >= unit.Bytes / 10, (1, "b"));
        return $"{(bytes / size).ToString("0.#", CultureInfo.CurrentCulture)} {name}";
    }
}
