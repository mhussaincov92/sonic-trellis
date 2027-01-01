using System.IO;

namespace SonicTrellis.App.Models;

public sealed class QueuedAudioFile
{
    public QueuedAudioFile(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);

        FullPath = Path.GetFullPath(fullPath);
        FileName = Path.GetFileName(FullPath);

        if (string.IsNullOrEmpty(FileName))
        {
            throw new ArgumentException("The path must identify a file.", nameof(fullPath));
        }

        Folder = Path.GetDirectoryName(FullPath) ?? string.Empty;

        var extension = Path.GetExtension(FullPath);
        Format = string.IsNullOrWhiteSpace(extension)
            ? "Unknown"
            : extension.TrimStart('.').ToUpperInvariant();
    }

    public string FullPath { get; }

    public string FileName { get; }

    public string Format { get; }

    public string Folder { get; }
}
