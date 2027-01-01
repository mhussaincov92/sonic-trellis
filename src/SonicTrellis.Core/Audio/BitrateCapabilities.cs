namespace SonicTrellis.Core.Audio;

/// <summary>
/// Describes the fixed/average bitrate controls an encoder actually accepts.
/// Bitrates are always expressed as bits per second.
/// </summary>
public sealed class BitrateCapabilities
{
    public BitrateCapabilities(
        bool supportsEncoderDefault,
        bool supportsConstantBitrate,
        bool supportsAverageBitrate,
        IEnumerable<int> presetBitratesBps,
        int? minimumCustomBitrateBps = null,
        int? maximumCustomBitrateBps = null)
    {
        ArgumentNullException.ThrowIfNull(presetBitratesBps);

        var presets = presetBitratesBps.ToArray();

        if (presets.Any(value => value <= 0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(presetBitratesBps),
                "Preset bitrates must be greater than zero bits per second.");
        }

        if (presets.Distinct().Count() != presets.Length)
        {
            throw new ArgumentException(
                "Preset bitrates must not contain duplicates.",
                nameof(presetBitratesBps));
        }

        if (minimumCustomBitrateBps.HasValue != maximumCustomBitrateBps.HasValue)
        {
            throw new ArgumentException(
                "A custom bitrate range must specify both its minimum and maximum.");
        }

        if (minimumCustomBitrateBps is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumCustomBitrateBps),
                "The minimum custom bitrate must be greater than zero.");
        }

        if (maximumCustomBitrateBps is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumCustomBitrateBps),
                "The maximum custom bitrate must be greater than zero.");
        }

        if (minimumCustomBitrateBps.HasValue
            && maximumCustomBitrateBps < minimumCustomBitrateBps)
        {
            throw new ArgumentException(
                "The maximum custom bitrate must be greater than or equal to the minimum.");
        }

        var supportsTargetBitrate = supportsConstantBitrate || supportsAverageBitrate;

        if ((presets.Length > 0 || minimumCustomBitrateBps.HasValue) && !supportsTargetBitrate)
        {
            throw new ArgumentException(
                "Preset and custom bitrates require constant or average bitrate support.");
        }

        if (supportsTargetBitrate
            && presets.Length == 0
            && !minimumCustomBitrateBps.HasValue)
        {
            throw new ArgumentException(
                "A target-bitrate mode must provide at least one preset or a custom range.");
        }

        if (minimumCustomBitrateBps.HasValue
            && presets.Any(value => value < minimumCustomBitrateBps.Value
                || value > maximumCustomBitrateBps!.Value))
        {
            throw new ArgumentException(
                "Preset bitrates must fall inside the declared custom bitrate range.",
                nameof(presetBitratesBps));
        }

        SupportsEncoderDefault = supportsEncoderDefault;
        SupportsConstantBitrate = supportsConstantBitrate;
        SupportsAverageBitrate = supportsAverageBitrate;
        PresetBitratesBps = Array.AsReadOnly(presets.Order().ToArray());
        MinimumCustomBitrateBps = minimumCustomBitrateBps;
        MaximumCustomBitrateBps = maximumCustomBitrateBps;
    }

    public bool SupportsEncoderDefault { get; }

    public bool SupportsConstantBitrate { get; }

    public bool SupportsAverageBitrate { get; }

    public IReadOnlyList<int> PresetBitratesBps { get; }

    public int? MinimumCustomBitrateBps { get; }

    public int? MaximumCustomBitrateBps { get; }

    public bool SupportsCustomBitrate => MinimumCustomBitrateBps.HasValue;

    public bool SupportsBitrateValue(int bitsPerSecond)
    {
        if (bitsPerSecond <= 0)
        {
            return false;
        }

        if (PresetBitratesBps.Contains(bitsPerSecond))
        {
            return true;
        }

        return MinimumCustomBitrateBps.HasValue
            && bitsPerSecond >= MinimumCustomBitrateBps.Value
            && bitsPerSecond <= MaximumCustomBitrateBps!.Value;
    }
}
