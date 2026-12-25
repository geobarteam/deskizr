namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Both applications on their demo data, of their own (roadmap item P-017, Q-11): on the original, removing the search index and populating
/// it again ends the process once enough tickets were saved since its start (DEV-51), so its tests get a fresh start, where no other test
/// saved a ticket, and no other group shares the application they leave behind.
/// </summary>
public sealed class SearchManagerParityFixture : ParityFixture;
