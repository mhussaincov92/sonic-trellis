namespace SonicTrellis.Core.Audio;

public sealed record AudioSettingsValidationIssue(
    AudioSettingsIssueCode Code,
    string PropertyName,
    string Message);

public sealed class AudioSettingsValidationResult
{
    internal AudioSettingsValidationResult(IEnumerable<AudioSettingsValidationIssue> issues)
    {
        Issues = Array.AsReadOnly(issues.ToArray());
    }

    public IReadOnlyList<AudioSettingsValidationIssue> Issues { get; }

    public bool IsValid => Issues.Count == 0;
}

/// <summary>
/// Validates the entire settings combination against one encoder's declared capabilities.
/// It reports errors without altering, rounding, clamping or replacing user values.
/// </summary>
public static class AudioSettingsValidator
{
    public static AudioSettingsValidationResult Validate(
        AudioEncodingSettings settings,
        AudioEncoderCapabilities capabilities)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(capabilities);

        var issues = new List<AudioSettingsValidationIssue>();

        ValidateEncoder(settings, capabilities, issues);
        ValidateBitrateAndQuality(settings, capabilities, issues);
        ValidateSampleRate(settings, capabilities, issues);
        ValidateChannelLayout(settings, capabilities, issues);

        return new AudioSettingsValidationResult(issues);
    }

    private static void ValidateEncoder(
        AudioEncodingSettings settings,
        AudioEncoderCapabilities capabilities,
        ICollection<AudioSettingsValidationIssue> issues)
    {
        if (string.IsNullOrWhiteSpace(settings.EncoderId))
        {
            Add(
                issues,
                AudioSettingsIssueCode.InvalidEncoderId,
                nameof(settings.EncoderId),
                "Select an output encoder.");
            return;
        }

        if (!string.Equals(
            settings.EncoderId.Trim(),
            capabilities.EncoderId,
            StringComparison.OrdinalIgnoreCase))
        {
            Add(
                issues,
                AudioSettingsIssueCode.EncoderMismatch,
                nameof(settings.EncoderId),
                $"These settings are for encoder '{settings.EncoderId}', not '{capabilities.EncoderId}'.");
        }
    }

    private static void ValidateBitrateAndQuality(
        AudioEncodingSettings settings,
        AudioEncoderCapabilities capabilities,
        ICollection<AudioSettingsValidationIssue> issues)
    {
        var bitrate = capabilities.Bitrate;

        switch (settings.BitrateMode)
        {
            case BitrateMode.EncoderDefault:
                if (!bitrate.SupportsEncoderDefault)
                {
                    Add(
                        issues,
                        AudioSettingsIssueCode.UnsupportedBitrateMode,
                        nameof(settings.BitrateMode),
                        "This encoder does not offer an encoder-default bitrate mode.");
                }

                if (settings.BitrateBps.HasValue)
                {
                    AddUnexpectedBitrate(issues);
                }

                if (settings.QualityValue.HasValue)
                {
                    AddUnexpectedQuality(issues);
                }

                break;

            case BitrateMode.Constant:
                ValidateTargetBitrate(
                    settings,
                    bitrate,
                    bitrate.SupportsConstantBitrate,
                    "constant",
                    issues);

                if (settings.QualityValue.HasValue)
                {
                    AddUnexpectedQuality(issues);
                }

                break;

            case BitrateMode.Average:
                ValidateTargetBitrate(
                    settings,
                    bitrate,
                    bitrate.SupportsAverageBitrate,
                    "average",
                    issues);

                if (settings.QualityValue.HasValue)
                {
                    AddUnexpectedQuality(issues);
                }

                break;

            case BitrateMode.VariableQuality:
                ValidateQuality(
                    settings.QualityValue,
                    capabilities.VariableQualityRange,
                    "variable-bitrate quality",
                    issues);

                if (settings.BitrateBps.HasValue)
                {
                    AddUnexpectedBitrate(issues);
                }

                break;

            case BitrateMode.LosslessCompression:
                ValidateQuality(
                    settings.QualityValue,
                    capabilities.LosslessCompressionRange,
                    "lossless compression",
                    issues);

                if (settings.BitrateBps.HasValue)
                {
                    AddUnexpectedBitrate(issues);
                }

                break;

            default:
                Add(
                    issues,
                    AudioSettingsIssueCode.InvalidBitrateMode,
                    nameof(settings.BitrateMode),
                    "Select a supported bitrate or quality mode.");
                break;
        }
    }

    private static void ValidateTargetBitrate(
        AudioEncodingSettings settings,
        BitrateCapabilities capabilities,
        bool modeSupported,
        string modeName,
        ICollection<AudioSettingsValidationIssue> issues)
    {
        if (!modeSupported)
        {
            Add(
                issues,
                AudioSettingsIssueCode.UnsupportedBitrateMode,
                nameof(settings.BitrateMode),
                $"This encoder does not support {modeName} bitrate mode.");
        }

        if (!settings.BitrateBps.HasValue)
        {
            Add(
                issues,
                AudioSettingsIssueCode.MissingBitrate,
                nameof(settings.BitrateBps),
                $"Enter a {modeName} bitrate in bits per second.");
            return;
        }

        var value = settings.BitrateBps.Value;
        if (value <= 0)
        {
            Add(
                issues,
                AudioSettingsIssueCode.InvalidBitrate,
                nameof(settings.BitrateBps),
                "The bitrate must be greater than zero bits per second.");
            return;
        }

        if (modeSupported && !capabilities.SupportsBitrateValue(value))
        {
            var alternatives = capabilities.PresetBitratesBps.Count > 0
                ? $"Supported presets are {string.Join(", ", capabilities.PresetBitratesBps)} b/s"
                : "No discrete bitrate presets are available";

            if (capabilities.SupportsCustomBitrate)
            {
                alternatives += $" or a custom value from {capabilities.MinimumCustomBitrateBps} to {capabilities.MaximumCustomBitrateBps} b/s";
            }

            Add(
                issues,
                AudioSettingsIssueCode.UnsupportedBitrate,
                nameof(settings.BitrateBps),
                $"The encoder does not support {value} b/s. {alternatives}. The value was not changed.");
        }
    }

    private static void ValidateQuality(
        int? value,
        QualityValueRange? range,
        string controlName,
        ICollection<AudioSettingsValidationIssue> issues)
    {
        if (range is null)
        {
            Add(
                issues,
                AudioSettingsIssueCode.UnsupportedQualityMode,
                nameof(AudioEncodingSettings.BitrateMode),
                $"This encoder does not expose a {controlName} control.");
            return;
        }

        if (!value.HasValue)
        {
            Add(
                issues,
                AudioSettingsIssueCode.MissingQuality,
                nameof(AudioEncodingSettings.QualityValue),
                $"Enter a {controlName} value from {range.Minimum} to {range.Maximum}.");
            return;
        }

        if (!range.Contains(value.Value))
        {
            Add(
                issues,
                AudioSettingsIssueCode.QualityOutOfRange,
                nameof(AudioEncodingSettings.QualityValue),
                $"The {controlName} value must be between {range.Minimum} and {range.Maximum}, inclusive.");
        }
    }

    private static void ValidateSampleRate(
        AudioEncodingSettings settings,
        AudioEncoderCapabilities capabilities,
        ICollection<AudioSettingsValidationIssue> issues)
    {
        switch (settings.SampleRateMode)
        {
            case SampleRateMode.KeepSource:
                if (settings.SampleRateHz.HasValue)
                {
                    Add(
                        issues,
                        AudioSettingsIssueCode.UnexpectedSampleRate,
                        nameof(settings.SampleRateHz),
                        "Remove the explicit sample rate or choose Explicit mode.");
                }

                if (!capabilities.SupportsSourceSampleRate)
                {
                    Add(
                        issues,
                        AudioSettingsIssueCode.UnsupportedSourceSampleRate,
                        nameof(settings.SampleRateMode),
                        "This encoder cannot keep the source sample rate. Choose a supported explicit rate.");
                }

                break;

            case SampleRateMode.Explicit:
                if (!settings.SampleRateHz.HasValue)
                {
                    Add(
                        issues,
                        AudioSettingsIssueCode.MissingSampleRate,
                        nameof(settings.SampleRateHz),
                        "Enter an output sample rate in hertz.");
                    return;
                }

                var value = settings.SampleRateHz.Value;
                if (value < AudioEncoderCapabilities.MinimumSampleRateHz
                    || value > AudioEncoderCapabilities.MaximumSampleRateHz)
                {
                    Add(
                        issues,
                        AudioSettingsIssueCode.InvalidSampleRate,
                        nameof(settings.SampleRateHz),
                        $"The sample rate must be between {AudioEncoderCapabilities.MinimumSampleRateHz} and {AudioEncoderCapabilities.MaximumSampleRateHz} Hz.");
                    return;
                }

                if (!capabilities.SupportsAnySampleRate
                    && !capabilities.SupportedSampleRatesHz.Contains(value))
                {
                    var supported = capabilities.SupportedSampleRatesHz.Count > 0
                        ? $"Supported rates are {string.Join(", ", capabilities.SupportedSampleRatesHz)} Hz."
                        : "This encoder only supports keeping the source sample rate.";
                    Add(
                        issues,
                        AudioSettingsIssueCode.UnsupportedSampleRate,
                        nameof(settings.SampleRateHz),
                        $"This encoder does not support {value} Hz. {supported} The value was not changed.");
                }

                break;

            default:
                Add(
                    issues,
                    AudioSettingsIssueCode.InvalidSampleRateMode,
                    nameof(settings.SampleRateMode),
                    "Choose Keep source or an explicit supported sample rate.");
                break;
        }
    }

    private static void ValidateChannelLayout(
        AudioEncodingSettings settings,
        AudioEncoderCapabilities capabilities,
        ICollection<AudioSettingsValidationIssue> issues)
    {
        if (!Enum.IsDefined(settings.ChannelLayout))
        {
            Add(
                issues,
                AudioSettingsIssueCode.InvalidChannelLayout,
                nameof(settings.ChannelLayout),
                "Choose a valid output channel layout.");
            return;
        }

        if (settings.ChannelLayout == OutputChannelLayout.KeepSource)
        {
            if (!capabilities.SupportsSourceChannelLayout)
            {
                Add(
                    issues,
                    AudioSettingsIssueCode.UnsupportedChannelLayout,
                    nameof(settings.ChannelLayout),
                    "This encoder cannot keep the source channel layout. Choose a supported output layout.");
            }

            return;
        }

        if (!capabilities.SupportedChannelLayouts.Contains(settings.ChannelLayout))
        {
            var supported = capabilities.SupportedChannelLayouts.Count > 0
                ? $"Supported layouts are: {string.Join(", ", capabilities.SupportedChannelLayouts)}."
                : "This encoder only supports keeping the source channel layout.";
            Add(
                issues,
                AudioSettingsIssueCode.UnsupportedChannelLayout,
                nameof(settings.ChannelLayout),
                $"This encoder does not support {settings.ChannelLayout}. {supported}");
        }
    }

    private static void AddUnexpectedBitrate(ICollection<AudioSettingsValidationIssue> issues)
    {
        Add(
            issues,
            AudioSettingsIssueCode.UnexpectedBitrate,
            nameof(AudioEncodingSettings.BitrateBps),
            "Remove the fixed bitrate value; the selected mode does not use one.");
    }

    private static void AddUnexpectedQuality(ICollection<AudioSettingsValidationIssue> issues)
    {
        Add(
            issues,
            AudioSettingsIssueCode.UnexpectedQuality,
            nameof(AudioEncodingSettings.QualityValue),
            "Remove the quality value; the selected mode does not use one.");
    }

    private static void Add(
        ICollection<AudioSettingsValidationIssue> issues,
        AudioSettingsIssueCode code,
        string propertyName,
        string message)
    {
        issues.Add(new AudioSettingsValidationIssue(code, propertyName, message));
    }
}
