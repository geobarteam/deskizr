namespace Deskizr.Application.Tickets.Domain;

/// <summary>A project tickets belong to (<c>dbo.Projects</c>, <c>TicketDesk.Domain/Model/Project.cs</c>).</summary>
public sealed class Project
{
    /// <summary>The name of the project every database has (<c>TicketDesk.Domain/Migrations/Configuration.cs:34-37</c>).</summary>
    public const string DefaultName = "Default";

    public int ProjectId { get; set; }

    public required string ProjectName { get; set; }

    public string? ProjectDescription { get; set; }

    /// <summary>The project a new database starts with.</summary>
    public static Project Default() => new() { ProjectName = DefaultName, ProjectDescription = "Default project" };
}
