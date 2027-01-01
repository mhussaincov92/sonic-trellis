using SonicTrellis.Core.Audio;
using Xunit;

namespace SonicTrellis.Core.Tests;

public sealed class AudioSettingsValidatorTests
{
    [Fact]
    public void Validate_AcceptsACompleteEncoderDefaultConfiguration()
    {
        var result = Validate(new AudioEncodingSettings("libtest"));

        Assert.True(result.IsValid);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void Validate_MatchesEncoderIdsWithoutCaseSensitivity()
    {
        var result = Validate(new AudioEncodingSettings("LIBTEST"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ReportsMissingEncoderId()
    {
        var result = Validate(new AudioEncodingSettings(" "));

        AssertIssue(result, AudioSettingsIssueCode.InvalidEncoderId, nameof(AudioEncodingSettings.EncoderId));
    }

    [Fact]
    public void Validate_ReportsMismatchedEncoderId()
    {
        var result = Validate(new AudioEncodingSettings("other-encoder"));

        AssertIssue(result, AudioSettingsIssueCode.EncoderMismatch, nameof(AudioEncodingSettings.EncoderId));
    }

    [Fact]
    public void Validate_RejectsNullSettingsAndCapabilities()
    {
        Assert.Throws<ArgumentNullException>(() => AudioSettingsValidator.Validate(null!, CreateCapabilities()));
        Assert.Throws<ArgumentNullException>(() => AudioSettingsValidator.Validate(new AudioEncodingSettings("libtest"), null!));
    }

    [Fact]
    public void Validate_ReportsUnsupportedEncoderDefaultMode()
    {
        var capabilities = CreateCapabilities(bitrates: new BitrateCapabilities(
            supportsEncoderDefault: false,
            supportsConstantBitrate: true,
            supportsAverageBitrate: false,
            presetBitratesBps: [128_000]));

        var result = Validate(new AudioEncodingSettings("libtest"), capabilities);

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedBitrateMode, nameof(AudioEncodingSettings.BitrateMode));
    }

    [Fact]
    public void Validate_ReportsExtraneousBitrateAndQualityInEncoderDefaultMode()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest",
            BitrateMode.EncoderDefault,
            BitrateBps: 192_000,
            QualityValue: 5));

        AssertIssue(result, AudioSettingsIssueCode.UnexpectedBitrate, nameof(AudioEncodingSettings.BitrateBps));
        AssertIssue(result, AudioSettingsIssueCode.UnexpectedQuality, nameof(AudioEncodingSettings.QualityValue));
    }

    [Fact]
    public void Validate_AcceptsAConstantBitratePreset()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.Constant, BitrateBps: 192_000));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_AcceptsAnAverageBitratePreset()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.Average, BitrateBps: 128_000));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(64_000)]
    [InlineData(512_000)]
    [InlineData(256_001)]
    public void Validate_AcceptsValuesInsideTheInclusiveCustomBitrateRange(int bitrate)
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.Constant, BitrateBps: bitrate));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(63_999)]
    [InlineData(512_001)]
    public void Validate_RejectsValuesOutsideTheCustomBitrateRangeWithoutChangingThem(int bitrate)
    {
        var settings = new AudioEncodingSettings(
            "libtest", BitrateMode.Constant, BitrateBps: bitrate);

        var result = Validate(settings);

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedBitrate, nameof(AudioEncodingSettings.BitrateBps));
        Assert.Equal(bitrate, settings.BitrateBps);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_RejectsNonPositiveTargetBitrates(int bitrate)
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.Constant, BitrateBps: bitrate));

        AssertIssue(result, AudioSettingsIssueCode.InvalidBitrate, nameof(AudioEncodingSettings.BitrateBps));
    }

    [Fact]
    public void Validate_ReportsMissingTargetBitrate()
    {
        var result = Validate(new AudioEncodingSettings("libtest", BitrateMode.Constant));

        AssertIssue(result, AudioSettingsIssueCode.MissingBitrate, nameof(AudioEncodingSettings.BitrateBps));
    }

    [Fact]
    public void Validate_ReportsUnsupportedConstantMode()
    {
        var capabilities = CreateCapabilities(bitrates: new BitrateCapabilities(
            supportsEncoderDefault: true,
            supportsConstantBitrate: false,
            supportsAverageBitrate: true,
            presetBitratesBps: [128_000]));

        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.Constant, BitrateBps: 128_000), capabilities);

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedBitrateMode, nameof(AudioEncodingSettings.BitrateMode));
    }

    [Fact]
    public void Validate_RejectsAnUnlistedPresetWhenCustomValuesAreNotSupported()
    {
        var capabilities = CreateCapabilities(bitrates: new BitrateCapabilities(
            supportsEncoderDefault: true,
            supportsConstantBitrate: true,
            supportsAverageBitrate: false,
            presetBitratesBps: [96_000, 128_000, 192_000]));

        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.Constant, BitrateBps: 160_000), capabilities);

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedBitrate, nameof(AudioEncodingSettings.BitrateBps));
    }

    [Fact]
    public void Validate_RejectsQualityValueInConstantBitrateMode()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.Constant, BitrateBps: 192_000, QualityValue: 5));

        AssertIssue(result, AudioSettingsIssueCode.UnexpectedQuality, nameof(AudioEncodingSettings.QualityValue));
    }

    [Fact]
    public void Validate_RejectsQualityValueInAverageBitrateMode()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.Average, BitrateBps: 192_000, QualityValue: 5));

        AssertIssue(result, AudioSettingsIssueCode.UnexpectedQuality, nameof(AudioEncodingSettings.QualityValue));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void Validate_AcceptsBothVbrQualityBoundaries(int quality)
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.VariableQuality, QualityValue: quality));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10)]
    public void Validate_RejectsVbrQualityOutsideTheDeclaredRange(int quality)
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.VariableQuality, QualityValue: quality));

        AssertIssue(result, AudioSettingsIssueCode.QualityOutOfRange, nameof(AudioEncodingSettings.QualityValue));
    }

    [Fact]
    public void Validate_ReportsMissingVbrQuality()
    {
        var result = Validate(new AudioEncodingSettings("libtest", BitrateMode.VariableQuality));

        AssertIssue(result, AudioSettingsIssueCode.MissingQuality, nameof(AudioEncodingSettings.QualityValue));
    }

    [Fact]
    public void Validate_RejectsVbrModeWhenEncoderHasNoVbrRange()
    {
        var capabilities = CreateCapabilities(includeVbrRange: false);

        var result = Validate(
            new AudioEncodingSettings("libtest", BitrateMode.VariableQuality, QualityValue: 5),
            capabilities);

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedQualityMode, nameof(AudioEncodingSettings.BitrateMode));
    }

    [Fact]
    public void Validate_RejectsFixedBitrateInVbrMode()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest",
            BitrateMode.VariableQuality,
            BitrateBps: 192_000,
            QualityValue: 5));

        AssertIssue(result, AudioSettingsIssueCode.UnexpectedBitrate, nameof(AudioEncodingSettings.BitrateBps));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    public void Validate_AcceptsBothLosslessCompressionBoundaries(int quality)
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.LosslessCompression, QualityValue: quality));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(13)]
    public void Validate_RejectsLosslessCompressionOutsideDeclaredRange(int quality)
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", BitrateMode.LosslessCompression, QualityValue: quality));

        AssertIssue(result, AudioSettingsIssueCode.QualityOutOfRange, nameof(AudioEncodingSettings.QualityValue));
    }

    [Fact]
    public void Validate_RejectsLosslessModeWhenEncoderHasNoCompressionControl()
    {
        var capabilities = CreateCapabilities(includeLosslessRange: false);

        var result = Validate(
            new AudioEncodingSettings("libtest", BitrateMode.LosslessCompression, QualityValue: 5),
            capabilities);

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedQualityMode, nameof(AudioEncodingSettings.BitrateMode));
    }

    [Fact]
    public void Validate_RejectsFixedBitrateInLosslessCompressionMode()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest",
            BitrateMode.LosslessCompression,
            BitrateBps: 192_000,
            QualityValue: 5));

        AssertIssue(result, AudioSettingsIssueCode.UnexpectedBitrate, nameof(AudioEncodingSettings.BitrateBps));
    }

    [Fact]
    public void Validate_ReportsUnknownBitrateMode()
    {
        var result = Validate(new AudioEncodingSettings("libtest", (BitrateMode)999));

        AssertIssue(result, AudioSettingsIssueCode.InvalidBitrateMode, nameof(AudioEncodingSettings.BitrateMode));
    }

    [Fact]
    public void Validate_AcceptsKeepSourceSampleRateWhenSupported()
    {
        var result = Validate(new AudioEncodingSettings("libtest"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ReportsUnsupportedKeepSourceSampleRate()
    {
        var capabilities = CreateCapabilities(supportsSourceSampleRate: false);
        var result = Validate(new AudioEncodingSettings("libtest"), capabilities);

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedSourceSampleRate, nameof(AudioEncodingSettings.SampleRateMode));
    }

    [Fact]
    public void Validate_ReportsSampleRateValueWhenKeepSourceIsSelected()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest",
            SampleRateMode: SampleRateMode.KeepSource,
            SampleRateHz: 48_000));

        AssertIssue(result, AudioSettingsIssueCode.UnexpectedSampleRate, nameof(AudioEncodingSettings.SampleRateHz));
    }

    [Theory]
    [InlineData(44_100)]
    [InlineData(48_000)]
    [InlineData(96_000)]
    public void Validate_AcceptsEachDeclaredSampleRate(int sampleRate)
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest",
            SampleRateMode: SampleRateMode.Explicit,
            SampleRateHz: sampleRate));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_AcceptsAnUndeclaredRateWhenEncoderExplicitlyAcceptsAnyValidRate()
    {
        var capabilities = CreateCapabilities(supportsAnySampleRate: true);
        var result = Validate(
            new AudioEncodingSettings(
                "libtest",
                SampleRateMode: SampleRateMode.Explicit,
                SampleRateHz: 12_345),
            capabilities);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_RejectsAnUndeclaredSampleRateWhenEncoderUsesAClosedList()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest",
            SampleRateMode: SampleRateMode.Explicit,
            SampleRateHz: 32_000));

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedSampleRate, nameof(AudioEncodingSettings.SampleRateHz));
    }

    [Fact]
    public void Validate_ReportsMissingExplicitSampleRate()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", SampleRateMode: SampleRateMode.Explicit));

        AssertIssue(result, AudioSettingsIssueCode.MissingSampleRate, nameof(AudioEncodingSettings.SampleRateHz));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    [InlineData(768_001)]
    [InlineData(-1)]
    public void Validate_RejectsSampleRatesOutsideTheSupportedGlobalRange(int sampleRate)
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest",
            SampleRateMode: SampleRateMode.Explicit,
            SampleRateHz: sampleRate));

        AssertIssue(result, AudioSettingsIssueCode.InvalidSampleRate, nameof(AudioEncodingSettings.SampleRateHz));
    }

    [Fact]
    public void Validate_ExplainsWhenOnlyTheSourceSampleRateIsSupported()
    {
        var result = Validate(
            new AudioEncodingSettings(
                "libtest",
                SampleRateMode: SampleRateMode.Explicit,
                SampleRateHz: 48_000),
            CreateSourceOnlyCapabilities());

        var issue = Assert.Single(result.Issues.Where(
            item => item.Code == AudioSettingsIssueCode.UnsupportedSampleRate));

        Assert.Contains("only supports keeping the source sample rate", issue.Message);
    }

    [Fact]
    public void Validate_ReportsUnknownSampleRateMode()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", SampleRateMode: (SampleRateMode)999));

        AssertIssue(result, AudioSettingsIssueCode.InvalidSampleRateMode, nameof(AudioEncodingSettings.SampleRateMode));
    }

    [Fact]
    public void Validate_AcceptsEachDeclaredChannelLayout()
    {
        foreach (var layout in new[]
        {
            OutputChannelLayout.Mono,
            OutputChannelLayout.Stereo
        })
        {
            var result = Validate(new AudioEncodingSettings("libtest", ChannelLayout: layout));
            Assert.True(result.IsValid);
        }
    }

    [Fact]
    public void Validate_AcceptsKeepSourceChannelsWhenSupported()
    {
        var result = Validate(new AudioEncodingSettings("libtest"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_RejectsKeepSourceChannelsWhenNotSupported()
    {
        var capabilities = CreateCapabilities(supportsSourceChannels: false);
        var result = Validate(new AudioEncodingSettings("libtest"), capabilities);

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedChannelLayout, nameof(AudioEncodingSettings.ChannelLayout));
    }

    [Fact]
    public void Validate_RejectsUnsupportedExplicitChannelLayout()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest", ChannelLayout: OutputChannelLayout.Surround51));

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedChannelLayout, nameof(AudioEncodingSettings.ChannelLayout));
    }

    [Fact]
    public void Validate_ExplainsWhenOnlyTheSourceChannelLayoutIsSupported()
    {
        var result = Validate(
            new AudioEncodingSettings("libtest", ChannelLayout: OutputChannelLayout.Stereo),
            CreateSourceOnlyCapabilities());

        var issue = Assert.Single(result.Issues.Where(
            item => item.Code == AudioSettingsIssueCode.UnsupportedChannelLayout));

        Assert.Contains("only supports keeping the source channel layout", issue.Message);
    }

    [Fact]
    public void Validate_ReportsUnknownChannelLayout()
    {
        var result = Validate(new AudioEncodingSettings("libtest", ChannelLayout: (OutputChannelLayout)999));

        AssertIssue(result, AudioSettingsIssueCode.InvalidChannelLayout, nameof(AudioEncodingSettings.ChannelLayout));
    }

    [Fact]
    public void Validate_AggregatesIndependentErrorsInStableOrder()
    {
        var result = Validate(new AudioEncodingSettings(
            "wrong",
            (BitrateMode)999,
            BitrateBps: 0,
            SampleRateMode: (SampleRateMode)999,
            ChannelLayout: (OutputChannelLayout)999));

        Assert.Collection(
            result.Issues,
            issue => Assert.Equal(AudioSettingsIssueCode.EncoderMismatch, issue.Code),
            issue => Assert.Equal(AudioSettingsIssueCode.InvalidBitrateMode, issue.Code),
            issue => Assert.Equal(AudioSettingsIssueCode.InvalidSampleRateMode, issue.Code),
            issue => Assert.Equal(AudioSettingsIssueCode.InvalidChannelLayout, issue.Code));
    }

    [Fact]
    public void Validate_ReturnsAReadOnlyIssueCollection()
    {
        var result = Validate(new AudioEncodingSettings(" "));

        var list = Assert.IsAssignableFrom<IList<AudioSettingsValidationIssue>>(result.Issues);
        Assert.Throws<NotSupportedException>(() => list.Add(
            new AudioSettingsValidationIssue(
                AudioSettingsIssueCode.InvalidEncoderId,
                "EncoderId",
                "Injected issue.")));
    }

    [Fact]
    public void Validate_ProvidesActionableMessagesAndPropertyNames()
    {
        var result = Validate(new AudioEncodingSettings(
            "libtest",
            BitrateMode.Constant,
            BitrateBps: 0));

        var issue = Assert.Single(result.Issues.Where(
            item => item.Code == AudioSettingsIssueCode.InvalidBitrate));

        Assert.Equal(nameof(AudioEncodingSettings.BitrateBps), issue.PropertyName);
        Assert.Contains("greater than zero", issue.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validate_DoesNotClampAnUnsupportedSampleRate()
    {
        const int requestedRate = 32_000;
        var settings = new AudioEncodingSettings(
            "libtest",
            SampleRateMode: SampleRateMode.Explicit,
            SampleRateHz: requestedRate);

        var result = Validate(settings);

        AssertIssue(result, AudioSettingsIssueCode.UnsupportedSampleRate, nameof(AudioEncodingSettings.SampleRateHz));
        Assert.Equal(requestedRate, settings.SampleRateHz);
    }

    [Fact]
    public void Validate_GeneratedBitrateValuesRespectTheClosedCustomRangeExactly()
    {
        const int minimum = 64_000;
        const int maximum = 512_000;

        for (var offset = -250; offset <= 250; offset++)
        {
            var lowValue = minimum + offset;
            var lowResult = Validate(new AudioEncodingSettings(
                "libtest", BitrateMode.Constant, BitrateBps: lowValue));
            Assert.Equal(lowValue >= minimum, lowResult.IsValid);

            var highValue = maximum + offset;
            var highResult = Validate(new AudioEncodingSettings(
                "libtest", BitrateMode.Constant, BitrateBps: highValue));
            Assert.Equal(highValue <= maximum, highResult.IsValid);
        }
    }

    [Fact]
    public void Validate_GeneratedQualityValuesRespectBothInclusiveBoundaries()
    {
        for (var quality = -2; quality <= 11; quality++)
        {
            var result = Validate(new AudioEncodingSettings(
                "libtest", BitrateMode.VariableQuality, QualityValue: quality));

            Assert.Equal(quality is >= 0 and <= 9, result.IsValid);
        }
    }

    private static AudioSettingsValidationResult Validate(
        AudioEncodingSettings settings,
        AudioEncoderCapabilities? capabilities = null)
    {
        return AudioSettingsValidator.Validate(settings, capabilities ?? CreateCapabilities());
    }

    private static AudioEncoderCapabilities CreateSourceOnlyCapabilities()
    {
        return new AudioEncoderCapabilities(
            encoderId: "libtest",
            containerId: "test-container",
            codecId: "test-codec",
            supportedSampleRatesHz: Array.Empty<int>(),
            supportsAnySampleRate: false,
            supportsSourceSampleRate: true,
            supportedChannelLayouts: Array.Empty<OutputChannelLayout>(),
            supportsSourceChannelLayout: true,
            bitrate: new BitrateCapabilities(
                supportsEncoderDefault: true,
                supportsConstantBitrate: false,
                supportsAverageBitrate: false,
                presetBitratesBps: Array.Empty<int>()),
            variableQualityRange: new QualityValueRange(0, 9),
            losslessCompressionRange: new QualityValueRange(0, 12));
    }

    private static void AssertIssue(
        AudioSettingsValidationResult result,
        AudioSettingsIssueCode expectedCode,
        string expectedProperty)
    {
        Assert.Contains(result.Issues, issue =>
            issue.Code == expectedCode && issue.PropertyName == expectedProperty);
        Assert.False(result.IsValid);
    }

    private static AudioEncoderCapabilities CreateCapabilities(
        BitrateCapabilities? bitrates = null,
        bool supportsAnySampleRate = false,
        bool supportsSourceSampleRate = true,
        bool supportsSourceChannels = true,
        bool includeVbrRange = true,
        bool includeLosslessRange = true)
    {
        return new AudioEncoderCapabilities(
            encoderId: "libtest",
            containerId: "test-container",
            codecId: "test-codec",
            supportedSampleRatesHz: [44_100, 48_000, 96_000],
            supportsAnySampleRate: supportsAnySampleRate,
            supportsSourceSampleRate: supportsSourceSampleRate,
            supportedChannelLayouts: [OutputChannelLayout.Mono, OutputChannelLayout.Stereo],
            supportsSourceChannelLayout: supportsSourceChannels,
            bitrate: bitrates ?? new BitrateCapabilities(
                supportsEncoderDefault: true,
                supportsConstantBitrate: true,
                supportsAverageBitrate: true,
                presetBitratesBps: [128_000, 192_000, 320_000],
                minimumCustomBitrateBps: 64_000,
                maximumCustomBitrateBps: 512_000),
            variableQualityRange: includeVbrRange ? new QualityValueRange(0, 9) : null,
            losslessCompressionRange: includeLosslessRange ? new QualityValueRange(0, 12) : null);
    }
}
