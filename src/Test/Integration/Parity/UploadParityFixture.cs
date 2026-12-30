namespace Deskizr.Test.Integration.Parity;

/// <summary>Both applications out of demo mode (roadmap item P-015): uploads accepted, on the demo data.</summary>
public sealed class UploadParityFixture : ParityFixture
{
    protected override bool DemoMode => false;
}
