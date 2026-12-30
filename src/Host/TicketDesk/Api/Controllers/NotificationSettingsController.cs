using Deskizr.Application.Tickets.Handlers.UpdateDeliveryProviderConfiguration;
using Deskizr.Application.Tickets.Handlers.UpdateNotificationSettings;
using Deskizr.Application.Tickets.Queries.GetDeliveryProviderConfiguration;
using Deskizr.Application.Tickets.Queries.GetNotificationSettings;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Api.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The push notification settings (roadmap item P-023; the original's <c>PushNotificationSettingsController</c>, for administrators): the
/// page and its save, a provider's configuration and its save, JSON requests in place of the form posts (DEV-7). Demo mode is the original's
/// <c>ticketdesk:DemoModeEnabled</c>, in which the page shows only its alert.
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.Administrators)]
[Route("api/admin/push-notification-settings")]
public sealed class NotificationSettingsController(IOptions<TicketDeskOptions> options) : ControllerBase
{
    private bool DemoMode => options.Value.DemoModeEnabled;

    [HttpGet]
    public async Task<IActionResult> Get([FromServices] IGetNotificationSettingsQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetNotificationSettings(DemoMode), cancellationToken)).ToActionResult(this, Ok);

    [HttpPost]
    public async Task<IActionResult> Update(NotificationSettingsForm form, [FromServices] IUpdateNotificationSettingsHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new UpdateNotificationSettings(form, DemoMode), cancellationToken)).ToActionResult(this, Ok);

    [HttpGet("providers/{kind}")]
    public async Task<IActionResult> GetProvider(string kind, [FromServices] IGetDeliveryProviderConfigurationQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetDeliveryProviderConfiguration(kind), cancellationToken)).ToActionResult(this, Ok);

    [HttpPost("providers/{kind}")]
    public async Task<IActionResult> UpdateProvider(string kind, DeliveryProviderForm form, [FromServices] IUpdateDeliveryProviderConfigurationHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new UpdateDeliveryProviderConfiguration(kind, form), cancellationToken)).ToFormResult(this, _ => NoContent());
}
