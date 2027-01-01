using System.IO;

namespace SonicTrellis.App.Models;

public sealed class QueuedAudioFile
{
    public QueuedAudioFile(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);

        FullPath = Path.GetFullPath(fullPath);
        FileName = Path.GetFileName(FullPath);

        if (string.IsNullOrEmpty(FileName) || Directory.Exists(FullPath))
        {
            throw new ArgumentException("The path must identify a file, not a directory.", nameof(fullPath));
        }

        Folder = Path.GetDirectoryName(FullPath) ?? string.Empty;

        var extension = Path.GetExtension(FullPath);
        var format = extension.TrimStart('.');
        Format = string.IsNullOrWhiteSpace(format)
            ? "Unknown"
            : format.ToUpperInvariant();
    }

    public string FullPath { get; }

    public string FileName { get; }

    public string Format { get; }

    public string Folder { get; }
}
