using SonicTrellis.Core.Audio;
using Xunit;

namespace SonicTrellis.Core.Tests;

public sealed class CapabilityContractTests
{
    [Fact]
    public void BitrateCapabilities_SortsAndCopiesPresetValues()
    {
        var presets = new[] { 320_000, 128_000, 192_000 };
        var capabilities = new BitrateCapabilities(
            supportsEncoderDefault: true,
            supportsConstantBitrate: true,
            supportsAverageBitrate: false,
            presetBitratesBps: presets);

        presets[0] = 1;

        Assert.Equal(new[] { 128_000, 192_000, 320_000 }, capabilities.PresetBitratesBps);
        Assert.False(capabilities.SupportsCustomBitrate);
    }

    [Fact]
    public void BitrateCapabilities_ExposesReadOnlyPresetCollection()
    {
        var capabilities = CreateBitrates();

        var list = Assert.IsAssignableFrom<IList<int>>(capabilities.PresetBitratesBps);
        Assert.Throws<NotSupportedException>(() => list[0] = 1);
    }

    [Fact]
    public void BitrateCapabilities_AcceptsBothInclusiveCustomRangeBoundaries()
    {
        var capabilities = CreateBitrates();

        Assert.True(capabilities.SupportsBitrateValue(64_000));
        Assert.True(capabilities.SupportsBitrateValue(512_000));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void BitrateCapabilities_RejectsNonPositivePresets(int bitrate)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BitrateCapabilities(
            true, true, false, [bitrate]));
    }

    [Fact]
    public void BitrateCapabilities_RejectsDuplicatePresets()
    {
        Assert.Throws<ArgumentException>(() => new BitrateCapabilities(
            true, true, false, [128_000, 128_000]));
    }

    [Fact]
    public void BitrateCapabilities_RejectsNullPresetCollection()
    {
        Assert.Throws<ArgumentNullException>(() => new BitrateCapabilities(
            true, true, false, null!));
    }

    [Fact]
    public void BitrateCapabilities_RequiresBothCustomRangeEndpoints()
    {
        Assert.Throws<ArgumentException>(() => new BitrateCapabilities(
            true, true, false, [128_000], minimumCustomBitrateBps: 64_000));
        Assert.Throws<ArgumentException>(() => new BitrateCapabilities(
            true, true, false, [128_000], maximumCustomBitrateBps: 512_000));
    }

    [Theory]
    [InlineData(0, 128000)]
    [InlineData(-1, 128000)]
    [InlineData(128000, 0)]
    [InlineData(128000, -1)]
    [InlineData(256000, 128000)]
    public void BitrateCapabilities_RejectsInvalidCustomRanges(int minimum, int maximum)
    {
        Assert.ThrowsAny<ArgumentException>(() => new BitrateCapabilities(
            true, true, false, Array.Empty<int>(), minimum, maximum));
    }

    [Fact]
    public void BitrateCapabilities_RejectsPresetsOutsideDeclaredCustomRange()
    {
        Assert.Throws<ArgumentException>(() => new BitrateCapabilities(
            true, true, false, [32_000, 128_000], 64_000, 256_000));
    }

    [Fact]
    public void BitrateCapabilities_RequiresAValueForTargetBitrateModes()
    {
        Assert.Throws<ArgumentException>(() => new BitrateCapabilities(
            true, true, false, Array.Empty<int>()));
    }

    [Fact]
    public void BitrateCapabilities_RejectsValuesWhenNoTargetBitrateModeExists()
    {
        Assert.Throws<ArgumentException>(() => new BitrateCapabilities(
            true, false, false, [128_000]));
    }

    [Theory]
    [InlineData(1_000)]
    [InlineData(8_000)]
    [InlineData(44_100)]
    [InlineData(48_000)]
    [InlineData(768_000)]
    public void EncoderCapabilities_AcceptsSampleRateDescriptorBoundaries(int sampleRate)
    {
        var capabilities = CreateEncoder(sampleRates: [sampleRate]);

        Assert.Contains(sampleRate, capabilities.SupportedSampleRatesHz);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(999)]
    [InlineData(768_001)]
    public void EncoderCapabilities_RejectsInvalidSampleRates(int sampleRate)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateEncoder(sampleRates: [sampleRate]));
    }

    [Fact]
    public void EncoderCapabilities_RejectsDuplicateSampleRates()
    {
        Assert.Throws<ArgumentException>(() => CreateEncoder(sampleRates: [44_100, 44_100]));
    }

    [Fact]
    public void EncoderCapabilities_RejectsDuplicateChannelLayouts()
    {
        Assert.Throws<ArgumentException>(() => CreateEncoder(
            channels: [OutputChannelLayout.Mono, OutputChannelLayout.Mono]));
    }

    [Fact]
    public void EncoderCapabilities_RejectsKeepSourceInExplicitChannelList()
    {
        Assert.Throws<ArgumentException>(() => CreateEncoder(
            channels: [OutputChannelLayout.KeepSource]));
    }

    [Fact]
    public void EncoderCapabilities_RejectsUnknownChannelLayout()
    {
        Assert.Throws<ArgumentException>(() => CreateEncoder(
            channels: [(OutputChannelLayout)999]));
    }

    [Fact]
    public void EncoderCapabilities_RequiresAtLeastOneSupportedSampleRateChoice()
    {
        Assert.Throws<ArgumentException>(() => CreateEncoder(
            sampleRates: [],
            supportsAnySampleRate: false,
            supportsSourceSampleRate: false));
    }

    [Fact]
    public void EncoderCapabilities_RequiresAtLeastOneSupportedChannelChoice()
    {
        Assert.Throws<ArgumentException>(() => CreateEncoder(
            channels: [],
            supportsSourceChannels: false));
    }

    [Fact]
    public void EncoderCapabilities_CopiesAndSortsItsCollections()
    {
        var rates = new[] { 96_000, 44_100 };
        var channels = new[] { OutputChannelLayout.Stereo, OutputChannelLayout.Mono };
        var capabilities = CreateEncoder(sampleRates: rates, channels: channels);

        rates[0] = 1;
        channels[0] = OutputChannelLayout.Surround71;

        Assert.Equal(new[] { 44_100, 96_000 }, capabilities.SupportedSampleRatesHz);
        Assert.Equal(
            new[] { OutputChannelLayout.Mono, OutputChannelLayout.Stereo },
            capabilities.SupportedChannelLayouts);
    }

    [Fact]
    public void EncoderCapabilities_RejectsBlankIdentifiers()
    {
        Assert.Throws<ArgumentException>(() => new AudioEncoderCapabilities(
            " ", "mp3", "mp3", [44_100], false, true,
            [OutputChannelLayout.Stereo], true, CreateBitrates()));
        Assert.Throws<ArgumentException>(() => new AudioEncoderCapabilities(
            "libmp3lame", "", "mp3", [44_100], false, true,
            [OutputChannelLayout.Stereo], true, CreateBitrates()));
        Assert.Throws<ArgumentException>(() => new AudioEncoderCapabilities(
            "libmp3lame", "mp3", " ", [44_100], false, true,
            [OutputChannelLayout.Stereo], true, CreateBitrates()));
    }

    [Fact]
    public void EncoderCapabilities_RejectsNullCapabilityDependencies()
    {
        Assert.Throws<ArgumentNullException>(() => new AudioEncoderCapabilities(
            "encoder", "container", "codec", null!, false, true,
            [OutputChannelLayout.Stereo], true, CreateBitrates()));
        Assert.Throws<ArgumentNullException>(() => new AudioEncoderCapabilities(
            "encoder", "container", "codec", [44_100], false, true,
            null!, true, CreateBitrates()));
        Assert.Throws<ArgumentNullException>(() => new AudioEncoderCapabilities(
            "encoder", "container", "codec", [44_100], false, true,
            [OutputChannelLayout.Stereo], true, null!));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, 4)]
    [InlineData(-9, -10)]
    public void QualityValueRange_RejectsMaximumBelowMinimum(int minimum, int maximum)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new QualityValueRange(minimum, maximum));
    }

    [Fact]
    public void QualityValueRange_IncludesBothBoundaries()
    {
        var range = new QualityValueRange(-2, 10);

        Assert.True(range.Contains(-2));
        Assert.True(range.Contains(10));
        Assert.False(range.Contains(-3));
        Assert.False(range.Contains(11));
    }

    private static BitrateCapabilities CreateBitrates()
    {
        return new BitrateCapabilities(
            supportsEncoderDefault: true,
            supportsConstantBitrate: true,
            supportsAverageBitrate: true,
            presetBitratesBps: [128_000, 192_000, 320_000],
            minimumCustomBitrateBps: 64_000,
            maximumCustomBitrateBps: 512_000);
    }

    private static AudioEncoderCapabilities CreateEncoder(
        IEnumerable<int>? sampleRates = null,
        bool supportsAnySampleRate = false,
        bool supportsSourceSampleRate = true,
        IEnumerable<OutputChannelLayout>? channels = null,
        bool supportsSourceChannels = true)
    {
        return new AudioEncoderCapabilities(
            "libtest",
            "test-container",
            "test-codec",
            sampleRates ?? [44_100, 48_000],
            supportsAnySampleRate,
            supportsSourceSampleRate,
            channels ?? [OutputChannelLayout.Mono, OutputChannelLayout.Stereo],
            supportsSourceChannels,
            CreateBitrates(),
            new QualityValueRange(0, 9),
            new QualityValueRange(0, 12));
    }
}
