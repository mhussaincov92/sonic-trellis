namespace SonicTrellis.Core.Audio;

/// <summary>
/// A named, immutable starting point for new conversion jobs.
/// </summary>
public sealed class OutputProfile
{
    public OutputProfile(
        string id,
        string displayName,
        string description,
        AudioEncodingSettings settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(settings);

        Id = id.Trim();
        DisplayName = displayName.Trim();
        Description = description ?? string.Empty;
        Settings = settings;
    }

    public string Id { get; }

    public string DisplayName { get; }

    public string Description { get; }

    public AudioEncodingSettings Settings { get; }

    /// <summary>
    /// Captures the profile identity and current values for a job.
    /// Later selection of another profile cannot change this snapshot.
    /// </summary>
    public AudioJobSettingsSnapshot CaptureSnapshot()
    {
        return new AudioJobSettingsSnapshot(Id, Settings with { });
    }
}

public sealed record AudioJobSettingsSnapshot(
    string ProfileId,
    AudioEncodingSettings Settings);
