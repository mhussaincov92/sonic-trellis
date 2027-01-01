namespace SonicTrellis.Core.Audio;

public enum BitrateMode
{
    EncoderDefault,
    Constant,
    Average,
    VariableQuality,
    LosslessCompression
}

public enum SampleRateMode
{
    KeepSource,
    Explicit
}

public enum OutputChannelLayout
{
    KeepSource,
    Mono,
    Stereo,
    Surround51,
    Surround71
}

public enum AudioSettingsIssueCode
{
    InvalidEncoderId,
    EncoderMismatch,
    InvalidBitrateMode,
    UnsupportedBitrateMode,
    MissingBitrate,
    InvalidBitrate,
    UnsupportedBitrate,
    UnexpectedBitrate,
    UnsupportedQualityMode,
    MissingQuality,
    QualityOutOfRange,
    UnexpectedQuality,
    InvalidSampleRateMode,
    UnsupportedSourceSampleRate,
    MissingSampleRate,
    InvalidSampleRate,
    UnsupportedSampleRate,
    UnexpectedSampleRate,
    InvalidChannelLayout,
    UnsupportedChannelLayout
}
