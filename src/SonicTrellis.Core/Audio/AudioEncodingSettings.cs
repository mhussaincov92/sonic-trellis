namespace SonicTrellis.Core.Audio;

/// <summary>
/// A user-selected output configuration. Values are not silently corrected;
/// AudioSettingsValidator reports unsupported or malformed combinations.
/// </summary>
public sealed record AudioEncodingSettings(
    string EncoderId,
    BitrateMode BitrateMode = BitrateMode.EncoderDefault,
    int? BitrateBps = null,
    int? QualityValue = null,
    SampleRateMode SampleRateMode = SampleRateMode.KeepSource,
    int? SampleRateHz = null,
    OutputChannelLayout ChannelLayout = OutputChannelLayout.KeepSource);
