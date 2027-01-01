namespace SonicTrellis.Core.Audio;

/// <summary>
/// Immutable description of the output controls supported by one concrete encoder.
/// This is a capability contract, not a promise that every FFmpeg build includes it.
/// </summary>
public sealed class AudioEncoderCapabilities
{
    public const int MinimumSampleRateHz = 1_000;
    public const int MaximumSampleRateHz = 768_000;

    public AudioEncoderCapabilities(
        string encoderId,
        string containerId,
        string codecId,
        IEnumerable<int> supportedSampleRatesHz,
        bool supportsAnySampleRate,
        bool supportsSourceSampleRate,
        IEnumerable<OutputChannelLayout> supportedChannelLayouts,
        bool supportsSourceChannelLayout,
        BitrateCapabilities bitrate,
        QualityValueRange? variableQualityRange = null,
        QualityValueRange? losslessCompressionRange = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(encoderId);
        ArgumentException.ThrowIfNullOrWhiteSpace(containerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        ArgumentNullException.ThrowIfNull(supportedSampleRatesHz);
        ArgumentNullException.ThrowIfNull(supportedChannelLayouts);
        ArgumentNullException.ThrowIfNull(bitrate);

        var sampleRates = supportedSampleRatesHz.ToArray();
        if (sampleRates.Any(rate => rate < MinimumSampleRateHz || rate > MaximumSampleRateHz))
        {
            throw new ArgumentOutOfRangeException(
                nameof(supportedSampleRatesHz),
                $"Sample rates must be between {MinimumSampleRateHz} and {MaximumSampleRateHz} Hz.");
        }

        if (sampleRates.Distinct().Count() != sampleRates.Length)
        {
            throw new ArgumentException(
                "Supported sample rates must not contain duplicates.",
                nameof(supportedSampleRatesHz));
        }

        if (!supportsAnySampleRate && !supportsSourceSampleRate && sampleRates.Length == 0)
        {
            throw new ArgumentException(
                "The encoder must support a source sample rate, an explicit sample rate, or any valid sample rate.");
        }

        var channelLayouts = supportedChannelLayouts.ToArray();
        if (channelLayouts.Any(layout =>
            !Enum.IsDefined(layout) || layout == OutputChannelLayout.KeepSource))
        {
            throw new ArgumentException(
                "The explicit channel-layout list may contain only defined output layouts, not KeepSource.",
                nameof(supportedChannelLayouts));
        }

        if (channelLayouts.Distinct().Count() != channelLayouts.Length)
        {
            throw new ArgumentException(
                "Supported channel layouts must not contain duplicates.",
                nameof(supportedChannelLayouts));
        }

        if (!supportsSourceChannelLayout && channelLayouts.Length == 0)
        {
            throw new ArgumentException(
                "The encoder must support source channels or at least one explicit channel layout.",
                nameof(supportedChannelLayouts));
        }

        EncoderId = encoderId.Trim();
        ContainerId = containerId.Trim();
        CodecId = codecId.Trim();
        SupportedSampleRatesHz = Array.AsReadOnly(sampleRates.Order().ToArray());
        SupportsAnySampleRate = supportsAnySampleRate;
        SupportsSourceSampleRate = supportsSourceSampleRate;
        SupportedChannelLayouts = Array.AsReadOnly(
            channelLayouts.Order().ToArray());
        SupportsSourceChannelLayout = supportsSourceChannelLayout;
        Bitrate = bitrate;
        VariableQualityRange = variableQualityRange;
        LosslessCompressionRange = losslessCompressionRange;
    }

    public string EncoderId { get; }

    public string ContainerId { get; }

    public string CodecId { get; }

    public IReadOnlyList<int> SupportedSampleRatesHz { get; }

    public bool SupportsAnySampleRate { get; }

    public bool SupportsSourceSampleRate { get; }

    public IReadOnlyList<OutputChannelLayout> SupportedChannelLayouts { get; }

    public bool SupportsSourceChannelLayout { get; }

    public BitrateCapabilities Bitrate { get; }

    public QualityValueRange? VariableQualityRange { get; }

    public QualityValueRange? LosslessCompressionRange { get; }
}
