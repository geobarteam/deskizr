namespace Deskizr.Application.Tickets.Domain;

/// <summary>The rules of the project administration (roadmap item P-018; the original's <c>ProjectSettingsController</c>).</summary>
public static class ProjectSettings
{
    /// <summary>A form's text as ASP.NET MVC binds it: empty or white space only is null (<c>ConvertEmptyStringToNull</c>).</summary>
    public static string? Bound(string? text) => string.IsNullOrWhiteSpace(text) ? null : text;

    /// <summary>
    /// The name and description written into the project; true when one of them changed, as the original's save counts the changed rows
    /// and shows the edit page again when there is none.
    /// </summary>
    public static bool Change(Project project, string name, string? description)
    {
        ArgumentNullException.ThrowIfNull(project);
        var bound = Bound(description);
        var changed = !string.Equals(project.ProjectName, name, StringComparison.Ordinal) || !string.Equals(project.ProjectDescription, bound, StringComparison.Ordinal);
        project.ProjectName = name;
        project.ProjectDescription = bound;
        return changed;
    }

    /// <summary>A project may be removed only while another exists and the project its tickets move to exists.</summary>
    public static bool MayDelete(int projectCount, Project? reassignTo) => projectCount >= 2 && reassignTo is not null;
}
