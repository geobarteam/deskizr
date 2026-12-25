using System.Security.Claims;
using Deskizr.Application.Tickets.Handlers.CreateProject;
using Deskizr.Application.Tickets.Handlers.DeleteProject;
using Deskizr.Application.Tickets.Handlers.UpdateProject;
using Deskizr.Application.Tickets.Queries.GetProjectEdit;
using Deskizr.Application.Tickets.Queries.GetProjects;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The project administration (roadmap item P-018; the original's <c>ProjectSettingsController</c>, for administrators): the list, a new
/// project, a project's edit page and its change, and the delete that moves the tickets; JSON requests in place of the form posts (DEV-7).
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.Administrators)]
[Route("api/admin/projects")]
public sealed class ProjectSettingsController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetProjects([FromServices] IGetProjectsQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetProjects(), cancellationToken)).ToActionResult(this, Ok);

    [HttpPost]
    public async Task<IActionResult> Create(ProjectForm form, [FromServices] ICreateProjectHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        return (await handler.Handle(new CreateProject(form.ProjectName!, form.ProjectDescription), cancellationToken)).ToActionResult(this, _ => NoContent());
    }

    [HttpGet("{projectId:int}")]
    public async Task<IActionResult> GetProject(int projectId, [FromServices] IGetProjectEditQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetProjectEdit(projectId), cancellationToken)).ToActionResult(this, Ok);

    [HttpPost("{projectId:int}")]
    public async Task<IActionResult> Update(int projectId, ProjectForm form, [FromServices] IUpdateProjectHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        return (await handler.Handle(new UpdateProject(projectId, form.ProjectName!, form.ProjectDescription), cancellationToken)).ToActionResult(this, Ok);
    }

    [HttpPost("{projectId:int}/delete")]
    public async Task<IActionResult> Delete(int projectId, ReassignProject choice, [FromServices] IDeleteProjectHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return (await handler.Handle(new DeleteProject(projectId, choice.ReassignTo!.Value, User.FindFirstValue(ClaimTypes.NameIdentifier)!), cancellationToken)).ToActionResult(this, Ok);
    }
}
