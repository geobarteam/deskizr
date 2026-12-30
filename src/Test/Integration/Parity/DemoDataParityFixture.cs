namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Both applications on their demo data, of their own (roadmap item P-025): its tests remove all data and create the demo data again, so
/// they get a start of their own and leave no other group a changed database.
/// </summary>
public sealed class DemoDataParityFixture : ParityFixture;
