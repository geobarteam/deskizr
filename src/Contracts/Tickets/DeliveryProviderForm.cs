namespace Deskizr.Contracts.Tickets;

/// <summary>A provider's configuration posted: on or off, and each field's value by its name (a checkbox <c>true</c> or <c>false</c>).</summary>
public sealed record DeliveryProviderForm
{
    public bool IsEnabled { get; set; }

    public Dictionary<string, string?> Values { get; set; } = [];
}
