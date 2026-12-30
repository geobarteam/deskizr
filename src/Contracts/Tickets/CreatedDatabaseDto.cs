namespace Deskizr.Contracts.Tickets;

/// <summary>What create-database made: whether the API runs in demo mode, so that the seed that follows the schema seeds the demo data too.</summary>
public sealed record CreatedDatabaseDto(bool DemoMode, bool ResetDemoData);
