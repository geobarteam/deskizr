using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// P-011: the rules of a new ticket. The domain's part of the save (<c>TdDomainContext.PrePopulateNewTicket</c>,
/// <c>TicketDesk.Domain/TdDomainContext.cs:355-392</c>, with <c>Ticket.EnsureSubscribers</c> and <c>TicketTextUtility.GetTicketEventDescription</c>),
/// the check of an HTML text that holds nothing (<c>SummerNoteStringExtensions.StripHtmlWhenEmpty</c>), the number the form accepts, and
/// the application settings the form reads.
/// </summary>
public sealed class NewTicketsTests
{
    private const string Me = "me";
    private const string Other = "other";
    private static readonly DateTimeOffset s_now = new(2026, 12, 12, 9, 30, 0, TimeSpan.FromHours(1));

    [Theory]
    [Trait("Item", "P-011")]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("<p><br></p>", null)]
    [InlineData("<p>&nbsp;</p>\n<p> </p>", null)]
    [InlineData("<P>&NBSP;</P>", null)]
    [InlineData("It smokes", "It smokes")]
    [InlineData("<p>It <b>smokes</b></p>", "<p>It <b>smokes</b></p>")]
    [InlineData("<img src=\"x.png\">", null)]
    public void An_html_text_without_text_is_none(string? content, string? expected) =>
        NewTickets.StripHtmlWhenEmpty(content).ShouldBe(expected);

    [Theory]
    [Trait("Item", "P-011")]
    [InlineData("created the ticket on behalf of {0}", "Regular User", "created the ticket on behalf of Regular User")]
    [InlineData("created the ticket", "Regular User", "created the ticket")]
    [InlineData("created the ticket on behalf of {0}", null, "created the ticket on behalf of {0}")]
    [InlineData("created the ticket on behalf of {0}", "", "created the ticket on behalf of {0}")]
    public void The_event_names_the_user_when_there_is_one(string template, string? userName, string expected) =>
        NewTickets.EventDescription(template, userName).ShouldBe(expected);

    [Fact]
    [Trait("Item", "P-011")]
    public void A_ticket_created_for_another_user_is_theirs_and_assigned_with_both_subscribed()
    {
        var ticket = NewTickets.Create(Values() with { Owner = Other, AssignedTo = "helper", TagList = "printer, fire" }, Me, s_now, "on behalf of Other");

        (ticket.CreatedBy, ticket.Owner, ticket.AssignedTo, ticket.CurrentStatusSetBy, ticket.LastUpdateBy).ShouldBe((Me, Other, "helper", Me, Me));
        (ticket.CreatedDate, ticket.CurrentStatusDate, ticket.LastUpdateDate).ShouldBe((s_now, s_now, s_now));
        ticket.TicketStatus.ShouldBe(TicketStatus.Active);
        ticket.TagList.ShouldBe("printer, fire");
        ticket.TicketTags.Select(tag => tag.TagName).ShouldBe(["printer", "fire"]);
        ticket.TicketSubscribers.Select(subscriber => subscriber.SubscriberId).ShouldBe([Other, "helper"]);
        var created = ticket.TicketEvents.ShouldHaveSingleItem();
        (created.ForActivity, created.EventBy, created.EventDate, created.EventDescription, created.IsHtml, created.Comment)
            .ShouldBe((TicketActivity.CreateOnBehalfOf, Me, s_now, "on behalf of Other", false, (string?)null));
    }

    /// <summary>P-014: the create event notifies each subscriber, new and unread; the creator, when subscribed, has it read.</summary>
    [Theory]
    [Trait("Item", "P-014")]
    [InlineData(Other, "helper", "other new|helper new")]
    [InlineData(Me, "helper", "me read|helper new")]
    public void The_create_event_notifies_each_subscriber(string owner, string assignedTo, string expected)
    {
        var ticket = NewTickets.Create(Values() with { Owner = owner, AssignedTo = assignedTo }, Me, s_now, "created");

        string.Join('|', ticket.TicketEvents.Single().TicketEventNotifications
            .Select(n => $"{n.SubscriberId} {(n.IsNew, n.IsRead) switch { (true, false) => "new", (false, true) => "read", _ => "both" }}"))
            .ShouldBe(expected);
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void A_create_without_values_is_refused_by_name() =>
        Should.Throw<ArgumentNullException>(() => NewTickets.Create(null!, "me", DateTimeOffset.UnixEpoch, "created the ticket"))
            .ParamName.ShouldBe("values");

    [Fact]
    [Trait("Item", "P-011")]
    public void A_ticket_without_an_owner_is_the_creators_own_and_keeps_what_was_entered()
    {
        var ticket = NewTickets.Create(Values(), Me, s_now, "created");

        (ticket.Owner, ticket.AssignedTo, ticket.Priority, ticket.TagList).ShouldBe((Me, (string?)null, (string?)null, (string?)null));
        (ticket.ProjectId, ticket.Title, ticket.TicketType, ticket.Category, ticket.Details, ticket.IsHtml, ticket.AffectsCustomer)
            .ShouldBe((2, "Mouse", "Request", "Hardware", "Stuck", true, true));
        (ticket.DueDate, ticket.TargetDate, ticket.ResolutionDate, ticket.EstimatedDuration, ticket.ActualDuration)
            .ShouldBe((s_now.AddDays(1), s_now.AddDays(2), s_now.AddDays(3), 2.5m, 1m));
        ticket.TicketTags.ShouldBeEmpty();
        ticket.TicketSubscribers.Select(subscriber => subscriber.SubscriberId).ShouldBe([Me]);
        ticket.TicketEvents.ShouldHaveSingleItem().ForActivity.ShouldBe(TicketActivity.Create);
    }

    [Theory]
    [Trait("Item", "P-011")]
    [InlineData("", "", "", null, null)]
    [InlineData(Me, Me, "High", Me, "High")]
    public void An_empty_choice_is_none_and_an_owner_assigned_to_themself_is_subscribed_once(
        string owner, string assignedTo, string priority, string? expectedAssigned, string? expectedPriority)
    {
        var ticket = NewTickets.Create(Values() with { Owner = owner, AssignedTo = assignedTo, Priority = priority, TagList = string.Empty }, Me, s_now, "created");

        (ticket.Owner, ticket.AssignedTo, ticket.Priority, ticket.TagList).ShouldBe((Me, expectedAssigned, expectedPriority, (string?)null));
        ticket.TicketSubscribers.Select(subscriber => subscriber.SubscriberId).ShouldBe([Me]);
        ticket.TicketEvents.ShouldHaveSingleItem().ForActivity.ShouldBe(TicketActivity.Create);
    }

    /// <summary>The original's check of a number, in the language of the user and without a thousands separator (DEV-54).</summary>
    [Theory]
    [Trait("Item", "P-011")]
    [Trait("Deviation", "DEV-54")]
    [InlineData("en-US", null, true)]
    [InlineData("en-US", "", true)]
    [InlineData("en-US", "2", true)]
    [InlineData("en-US", "-2", true)]
    [InlineData("en-US", "2.5", true)]
    [InlineData("en-US", ".5", true)]
    [InlineData("en-US", "1,234.5", false)]
    [InlineData("en-US", "abc", false)]
    [InlineData("en-US", "x1", false)]
    [InlineData("en-US", "1,23", false)]
    [InlineData("en-US", "-", false)]
    [InlineData("en-US", "2.", false)]
    [InlineData("en-US", "2x5", false)]
    [InlineData("de-DE", "-2,5", true)]
    [InlineData("de-DE", "1.234,5", false)]
    [InlineData("pt-BR", ",5", true)]
    [InlineData("pt-BR", "2.5", false)]
    public void The_form_takes_a_number_of_the_user_s_language(string culture, string? value, bool valid)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(culture);

        new NumberAttribute().IsValid(value).ShouldBe(valid);
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void A_number_refused_is_named_by_its_field() =>
        new NumberAttribute().FormatErrorMessage("Estimated Duration").ShouldBe("The field Estimated Duration must be a number.");

    [Fact]
    [Trait("Item", "P-011")]
    public void The_settings_give_their_lists_permissions_and_editor()
    {
        var settings = new ApplicationSetting
        {
            ApplicationName = ApplicationSetting.TicketDesk,
            PermissionsSettingsJson = """{"AllowInternalUsersToEditPriority":true,"AllowInternalUsersToEditTags":false,"AllowInternalUsersToSetAssigned":true,"AllowInternalUsersToSetOwner":false}""",
            SelectListSettingsJson = """{"CategoryList":["A"],"PriorityList":["P1","P2"],"TicketTypesList":["T"]}""",
            ClientSettingsJson = """{"Settings":{"DefaultTextEditorType":"markdown"}}""",
        };

        settings.SelectLists().ShouldBe(new SelectListSetting(["A"], ["P1", "P2"], ["T"]), new SelectListSettingComparer());
        settings.Permissions().ShouldBe(new PermissionsSetting(AllowInternalUsersToEditPriority: true, AllowInternalUsersToEditTags: false, AllowInternalUsersToSetAssigned: true, AllowInternalUsersToSetOwner: false));
        settings.DefaultTextEditorType().ShouldBe("markdown");
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void Settings_never_written_are_the_defaults()
    {
        var settings = new ApplicationSetting { ApplicationName = ApplicationSetting.TicketDesk, ClientSettingsJson = """{"Settings":{}}""" };

        settings.SelectLists().ShouldBe(new SelectListSetting(["Software", "Hardware", "Network"], ["High", "Medium", "Low"], ["Problem", "Question", "Request"]), new SelectListSettingComparer());
        settings.Permissions().ShouldBe(new PermissionsSetting(AllowInternalUsersToEditPriority: false, AllowInternalUsersToEditTags: true, AllowInternalUsersToSetAssigned: false, AllowInternalUsersToSetOwner: false));
        settings.DefaultTextEditorType().ShouldBe("summernote");
        new ApplicationSetting { ApplicationName = ApplicationSetting.TicketDesk }.DefaultTextEditorType().ShouldBe("summernote");
    }

    private static NewTicketValues Values() => new(
        ProjectId: 2,
        Title: "Mouse",
        TicketType: "Request",
        Category: "Hardware",
        Priority: null,
        AffectsCustomer: true,
        DueDate: s_now.AddDays(1),
        TargetDate: s_now.AddDays(2),
        ResolutionDate: s_now.AddDays(3),
        EstimatedDuration: 2.5m,
        ActualDuration: 1m,
        TagList: null,
        Details: "Stuck",
        IsHtml: true,
        Owner: null,
        AssignedTo: null);

    /// <summary>Two lists' settings are the same when their lists hold the same names in the same order.</summary>
    private sealed class SelectListSettingComparer : IEqualityComparer<SelectListSetting>
    {
        public bool Equals(SelectListSetting? x, SelectListSetting? y) =>
            x is not null && y is not null
            && x.CategoryList.SequenceEqual(y.CategoryList) && x.PriorityList.SequenceEqual(y.PriorityList) && x.TicketTypesList.SequenceEqual(y.TicketTypesList);

        public int GetHashCode(SelectListSetting obj) => 0;
    }
}
