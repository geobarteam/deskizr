using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Deskizr.Application.Tickets.Domain;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using EmailStrings = Deskizr.Contracts.Localization.Views.Emails.Strings;

namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// The ticket e-mail rendered by the API (roadmap item P-022, DEV-16, in place of Postal): the HTML body by the platform's
/// <see cref="HtmlRenderer"/> from <see cref="TicketEmailHtml"/>, the original's <c>Views/Emails/Ticket.Html.cshtml</c>; the text body as the
/// original's <c>Views/Emails/Ticket.Text.cshtml</c> writes it, a plain text that needs no HTML encoding.
/// </summary>
public sealed class TicketEmailRenderer(IServiceProvider services, ILoggerFactory loggers) : ITicketEmailRenderer
{
    public async Task<RenderedTicketEmail> RenderAsync(TicketEmail email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);
        await using var renderer = new HtmlRenderer(services, loggers);
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<TicketEmailHtml>(ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TicketEmailHtml.Email)] = email })))
                .ToHtmlString());
        return new RenderedTicketEmail(html, TicketEmailText.Text(email));
    }
}

/// <summary>The texts of the ticket e-mail, shared by its two bodies.</summary>
public static partial class TicketEmailText
{
    private const string Rule = "----------------------------------------------------------------";

    /// <summary>A text of the e-mail views' resources in the language of the request that saved, its values put in.</summary>
    public static string Format(TicketEmail email, string name, params object?[] values)
    {
        ArgumentNullException.ThrowIfNull(email);
        var text = EmailStrings.ResourceManager.GetString(name, email.Language) ?? name;
        return values.Length == 0 ? text : string.Format(email.Formats, text, values);
    }

    /// <summary>The ticket's page: the site root without its trailing slash, then <c>/ticket/&lt;id&gt;</c>.</summary>
    public static string Link(TicketEmail email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return $"{email.SiteRootUrl.TrimEnd('/')}/ticket/{email.Ticket.TicketId.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>The priority's line part, empty without a priority (<c>Ticket.Html.cshtml:109</c>).</summary>
    public static string PriorityLine(TicketEmail email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return string.IsNullOrEmpty(email.Ticket.Priority) ? string.Empty : Format(email, "Priority", email.Ticket.Priority);
    }

    /// <summary>Who updated the ticket last, and when, the date and time in the server's culture (<c>Ticket.Html.cshtml:132</c>).</summary>
    public static string UpdatedBy(TicketEmail email)
    {
        ArgumentNullException.ThrowIfNull(email);
        var updated = email.Ticket.LastUpdateDate.DateTime;
        return Format(email, "UpdatedBy", email.Ticket.LastUpdateByName, updated.ToString("d", email.Formats), updated.ToString("t", email.Formats));
    }

    /// <summary>An event's day, written long in the server's culture.</summary>
    public static string LongDate(TicketEmail email, DateTimeOffset date)
    {
        ArgumentNullException.ThrowIfNull(email);
        return date.Date.ToString("D", email.Formats);
    }

    /// <summary>An event's time as the original writes it: the time of its day's start, since it writes the day's (<c>EventDate.Date</c>).</summary>
    public static string MidnightTime(TicketEmail email, DateTimeOffset date)
    {
        ArgumentNullException.ThrowIfNull(email);
        return date.Date.ToString("t", email.Formats);
    }

    /// <summary>The text body (<c>Views/Emails/Ticket.Text.cshtml</c>); the project line the original's view computes and never writes is left out too.</summary>
    public static string Text(TicketEmail email)
    {
        ArgumentNullException.ThrowIfNull(email);
        var ticket = email.Ticket;
        var text = new StringBuilder();
        text.Append('\n').Append(Rule).Append('\n');
        text.Append(Format(email, "Title", ticket.TicketId)).Append(" - ").Append(PriorityLine(email)).Append(' ').Append(ticket.Category).Append(' ').Append(ticket.TicketType).Append('\n');
        text.Append("    ").Append(ticket.Title).Append('\n');
        text.Append(Rule).Append('\n');
        text.Append(Format(email, "Status", ticket.StatusName)).Append('\n');
        text.Append(Format(email, "AssignedTo", ticket.AssignedToName)).Append('\n');
        text.Append(Format(email, "Owner", ticket.OwnerName)).Append('\n');
        text.Append(UpdatedBy(email)).Append('\n');
        text.Append(Format(email, "Details")).Append('\n');
        var details = Tags().Replace(ticket.DetailsHtml, string.Empty);
        if (details.Length > 100)
        {
            details = details[..100] + "\n\n...";
        }

        text.Append('\n').Append(details).Append('\n');
        text.Append(Rule).Append('\n').Append(Format(email, "Activity")).Append('\n').Append(Rule).Append("\n\n");
        foreach (var ticketEvent in ticket.Events)
        {
            text.Append("    ").Append(ticketEvent.EventByName).Append(' ').Append(ticketEvent.EventDescription).Append('\n');
            text.Append("        ").Append(LongDate(email, ticketEvent.EventDate)).Append(' ').Append(MidnightTime(email, ticketEvent.EventDate)).Append("\n\n");
            text.Append("    ").Append(Tags().Replace(ticketEvent.CommentHtml ?? string.Empty, string.Empty)).Append('\n');
            text.Append(Rule).Append("\n\n");
        }

        return text.ToString();
    }

    /// <summary>The original's <c>&lt;(.|\n)*?&gt;</c>: every tag taken out.</summary>
    [GeneratedRegex(@"<(.|\n)*?>")]
    private static partial Regex Tags();
}
