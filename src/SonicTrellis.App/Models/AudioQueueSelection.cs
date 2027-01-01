using System.IO;
using System.Security;

namespace SonicTrellis.App.Models;

public sealed record QueueAddResult(
    IReadOnlyList<QueuedAudioFile> AddedItems,
    int SkippedCount);

/// <summary>
/// Applies the queue's path and duplicate rules without depending on WPF.
/// Keeping these rules outside the window makes them straightforward to test.
/// </summary>
public static class AudioQueueSelection
{
    public static QueueAddResult PrepareAdditions(
        IEnumerable<string?> selectedPaths,
        IEnumerable<QueuedAudioFile> currentQueue)
    {
        ArgumentNullException.ThrowIfNull(selectedPaths);
        ArgumentNullException.ThrowIfNull(currentQueue);

        var knownPaths = new HashSet<string>(
            currentQueue.Select(item => item.FullPath),
            StringComparer.OrdinalIgnoreCase);

        var addedItems = new List<QueuedAudioFile>();
        var skippedCount = 0;

        foreach (var selectedPath in selectedPaths)
        {
            try
            {
                var item = new QueuedAudioFile(selectedPath ?? string.Empty);

                if (!knownPaths.Add(item.FullPath))
                {
                    skippedCount++;
                    continue;
                }

                addedItems.Add(item);
            }
            catch (Exception exception) when (IsExpectedPathFailure(exception))
            {
                skippedCount++;
            }
        }

        return new QueueAddResult(addedItems.AsReadOnly(), skippedCount);
    }

    private static bool IsExpectedPathFailure(Exception exception)
    {
        return exception is ArgumentException
            or IOException
            or UnauthorizedAccessException
            or NotSupportedException
            or SecurityException;
    }
}
