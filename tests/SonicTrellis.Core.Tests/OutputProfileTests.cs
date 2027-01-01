using SonicTrellis.Core.Audio;
using Xunit;

namespace SonicTrellis.Core.Tests;

public sealed class OutputProfileTests
{
    [Fact]
    public void Constructor_TrimsStableProfileIdentityAndDisplayName()
    {
        var profile = CreateProfile("  high-quality  ", "  High quality  ");

        Assert.Equal("high-quality", profile.Id);
        Assert.Equal("High quality", profile.DisplayName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_RejectsMissingProfileId(string? id)
    {
        Assert.Throws<ArgumentException>(() => new OutputProfile(
            id!, "High quality", "Description", CreateSettings()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_RejectsMissingDisplayName(string? name)
    {
        Assert.Throws<ArgumentException>(() => new OutputProfile(
            "high-quality", name!, "Description", CreateSettings()));
    }

    [Fact]
    public void Constructor_RejectsNullSettings()
    {
        Assert.Throws<ArgumentNullException>(() => new OutputProfile(
            "high-quality", "High quality", "Description", null!));
    }

    [Fact]
    public void Constructor_NormalizesNullDescriptionToEmptyText()
    {
        var profile = new OutputProfile(
            "high-quality", "High quality", null!, CreateSettings());

        Assert.Equal(string.Empty, profile.Description);
    }

    [Fact]
    public void CaptureSnapshot_PreservesProfileIdentityAndEverySetting()
    {
        var settings = CreateSettings();
        var profile = new OutputProfile("balanced", "Balanced", "Test", settings);

        var snapshot = profile.CaptureSnapshot();

        Assert.Equal("balanced", snapshot.ProfileId);
        Assert.Equal(settings, snapshot.Settings);
    }

    [Fact]
    public void CaptureSnapshot_IsIndependentOfLaterProfileSelection()
    {
        var firstProfile = CreateProfile("first", "First");
        var secondProfile = new OutputProfile(
            "second",
            "Second",
            "Different encoder",
            CreateSettings() with
            {
                EncoderId = "other-encoder",
                BitrateBps = 320_000
            });

        var runningJobSnapshot = firstProfile.CaptureSnapshot();
        var selectedProfile = secondProfile;

        Assert.Equal("second", selectedProfile.Id);
        Assert.Equal("first", runningJobSnapshot.ProfileId);
        Assert.Equal("libtest", runningJobSnapshot.Settings.EncoderId);
        Assert.Equal(192_000, runningJobSnapshot.Settings.BitrateBps);
    }

    [Fact]
    public void CaptureSnapshot_CreatesASeparateSettingsRecord()
    {
        var profile = CreateProfile("balanced", "Balanced");

        var snapshot = profile.CaptureSnapshot();

        Assert.NotSame(profile.Settings, snapshot.Settings);
        Assert.Equal(profile.Settings, snapshot.Settings);
    }

    private static OutputProfile CreateProfile(string id, string name)
    {
        return new OutputProfile(id, name, "A fixed test profile.", CreateSettings());
    }

    private static AudioEncodingSettings CreateSettings()
    {
        return new AudioEncodingSettings(
            "libtest",
            BitrateMode.Constant,
            BitrateBps: 192_000,
            SampleRateMode: SampleRateMode.Explicit,
            SampleRateHz: 48_000,
            ChannelLayout: OutputChannelLayout.Stereo);
    }
}
