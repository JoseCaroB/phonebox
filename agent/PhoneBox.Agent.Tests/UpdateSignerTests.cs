using PhoneBox.Agent;
using Xunit;
using Sig = PhoneBox.Agent.UpdateService.WindowsSignature;

/// <summary>Which Windows updates may replace the running agent (UpdateService.UpdateSignerProblem).</summary>
public sealed class UpdateSignerTests
{
    private static readonly Sig Signed = new("Valid", "CN=Me", "CN=Some CA");
    private static readonly Sig OtherSigner = new("Valid", "CN=Someone else", "CN=Some CA");
    private static readonly Sig SameNameOtherCa = new("Valid", "CN=Me", "CN=Another CA");
    private static readonly Sig Unsigned = new("NotSigned", "", "");
    private static readonly Sig Tampered = new("HashMismatch", "CN=Me", "CN=Some CA");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheSameSignerIsAccepted(bool automatic) => Assert.Null(UpdateService.UpdateSignerProblem(Signed, Signed, automatic));

    [Fact]
    public void AnotherSignerIsRefused() => Assert.NotNull(UpdateService.UpdateSignerProblem(Signed, OtherSigner, false));

    [Fact]
    public void TheSameNameFromAnotherCaIsRefused() => Assert.NotNull(UpdateService.UpdateSignerProblem(Signed, SameNameOtherCa, false));

    [Fact]
    public void AnUnsignedUpdateOfASignedAgentIsRefused() => Assert.NotNull(UpdateService.UpdateSignerProblem(Signed, Unsigned, false));

    [Fact]
    public void ATamperedUpdateIsRefused() => Assert.NotNull(UpdateService.UpdateSignerProblem(Signed, Tampered, false));

    [Fact]
    public void AnUnsignedAgentNeverUpdatesItself() => Assert.NotNull(UpdateService.UpdateSignerProblem(Unsigned, Signed, automatic: true));

    [Fact]
    public void AnUnsignedAgentUpdatesWhenTheOwnerAsks() => Assert.Null(UpdateService.UpdateSignerProblem(Unsigned, Unsigned, automatic: false));

    [Fact]
    public void ARunningAgentWithABrokenSignatureRefuses() => Assert.NotNull(UpdateService.UpdateSignerProblem(Tampered, Signed, false));

    [Fact]
    public void TheSignatureLinesAreRead()
    {
        var s = UpdateService.ParseWindowsSignature("Valid\r\nCN=Me, O=Me\r\nCN=Some CA");
        Assert.True(s.Valid);
        Assert.Equal("CN=Me, O=Me", s.Subject);
        Assert.Equal("CN=Some CA", s.Issuer);
        Assert.True(UpdateService.ParseWindowsSignature("NotSigned\n\n").Unsigned);
    }

    [Fact]
    public void UpdatesAreOffByDefault() => Assert.False(new UpdateConfig().Auto);
}
