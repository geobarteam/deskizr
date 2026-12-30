namespace Deskizr.Application.Tickets.Domain;

/// <summary>A new ticket (roadmap item P-011): the domain's part of the original's save of a ticket added.</summary>
public static class NewTickets
{
    /// <summary>
    /// The original's <c>StripHtmlWhenEmpty</c> (<c>Infrastructure/Extensions/SummerNoteStringExtensions.cs:7-19</c>): an HTML text in
    /// which no text is left once its tags, its new lines and its non-breaking spaces are taken out is none.
    /// </summary>
    public static string? StripHtmlWhenEmpty(string? content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return content;
        }

        var text = s_tags.Replace(content, string.Empty).ToLowerInvariant();
        return text.Replace("\n", " ", StringComparison.Ordinal).Replace("&nbsp;", " ", StringComparison.Ordinal).Trim().Length > 0 ? content : null;
    }

    /// <summary>The original's <c>TicketTextUtility.GetTicketEventDescription</c>: the event's text with the user's name, when there is one.</summary>
    public static string EventDescription(string template, string? userName) =>
        string.IsNullOrEmpty(userName) ? template : string.Format(System.Globalization.CultureInfo.CurrentCulture, template, userName);

    /// <summary>
    /// The ticket as the original's save adds it (<c>TdDomainContext.PrePopulateNewTicket</c> and <c>PrePopulateModifiedTicket</c>):
    /// owned by the creator unless an owner was chosen, active, every date of the save <paramref name="now"/>, its tags, its create event
    /// described by <paramref name="eventDescription"/>, and its owner and assigned user subscribed.
    /// </summary>
    public static Ticket Create(NewTicketValues values, string userId, DateTimeOffset now, string eventDescription)
    {
        ArgumentNullException.ThrowIfNull(values);
        var owner = NoneWhenEmpty(values.Owner) ?? userId;
        var ticket = new Ticket
        {
            ProjectId = values.ProjectId,
            Title = values.Title,
            TicketType = values.TicketType,
            Category = values.Category,
            Priority = NoneWhenEmpty(values.Priority),
            AffectsCustomer = values.AffectsCustomer,
            DueDate = values.DueDate,
            TargetDate = values.TargetDate,
            ResolutionDate = values.ResolutionDate,
            EstimatedDuration = values.EstimatedDuration,
            ActualDuration = values.ActualDuration,
            TagList = NoneWhenEmpty(values.TagList),
            Details = values.Details,
            IsHtml = values.IsHtml,
            CreatedBy = userId,
            CreatedDate = now,
            Owner = owner,
            AssignedTo = NoneWhenEmpty(values.AssignedTo),
            TicketStatus = TicketStatus.Active,
            CurrentStatusDate = now,
            CurrentStatusSetBy = userId,
            LastUpdateBy = userId,
            LastUpdateDate = now,
        };
        if (ticket.TagList is { } tagList)
        {
            ticket.TicketTags.AddRange(tagList.Split(',').Select(tag => new TicketTag { TagName = tag.Trim() }));
        }

        ticket.TicketEvents.Add(new TicketEvent
        {
            ForActivity = CreatedActivity(owner, userId),
            EventBy = userId,
            EventDate = now,
            EventDescription = eventDescription,
            IsHtml = false,
        });

        // Ticket.EnsureSubscribers: the owner and the assigned user, each once.
        foreach (var subscriber in new[] { ticket.Owner, ticket.AssignedTo }.OfType<string>().Distinct())
        {
            ticket.TicketSubscribers.Add(new TicketSubscriber { SubscriberId = subscriber });
        }

        ticket.TicketEvents[0].CreateSubscriberEventNotifications(ticket.TicketSubscribers);
        return ticket;
    }

    /// <summary>Who a new ticket's event is by and for: the activity of a ticket created for <paramref name="owner"/> by <paramref name="userId"/>.</summary>
    public static TicketActivity CreatedActivity(string? owner, string userId) =>
        (NoneWhenEmpty(owner) ?? userId) == userId ? TicketActivity.Create : TicketActivity.CreateOnBehalfOf;

    /// <summary>An empty choice of a form is none, as MVC's binding of an empty value.</summary>
    private static string? NoneWhenEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    /// <summary>A tag of an HTML text (a plain expression: a generated one puts its types outside the module's folders, BR-5).</summary>
    private static readonly System.Text.RegularExpressions.Regex s_tags = new("<[^>]*>", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
}
