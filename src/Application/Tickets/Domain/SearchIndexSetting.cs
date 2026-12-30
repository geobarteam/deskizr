namespace Deskizr.Application.Tickets.Domain;

/// <summary>Where the API keeps its search index: its data folder (roadmap Q-5).</summary>
public sealed record SearchIndexSetting(string Path)
{
    /// <summary>The folder the setting names, else <c>App_Data/ticketdesk-searchindex</c> under the content root.</summary>
    public static SearchIndexSetting From(string? configured, string contentRoot) =>
        new(string.IsNullOrEmpty(configured) ? System.IO.Path.Combine(contentRoot, "App_Data", "ticketdesk-searchindex") : configured);
}
