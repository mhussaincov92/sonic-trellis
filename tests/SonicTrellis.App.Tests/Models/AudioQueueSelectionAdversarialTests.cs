using System.Globalization;
using System.IO;
using SonicTrellis.App.Models;
using Xunit;

namespace SonicTrellis.App.Tests.Models;

public sealed class AudioQueueSelectionAdversarialTests
{
    [Fact]
    public void PrepareAdditions_DetectsAliasesContainingDotSegments()
    {
        var original = MakePath("album", "track.mp3");
        var alias = Path.Combine(
            Path.GetTempPath(),
            "SonicTrellis queue adversarial",
            "album",
            "temporary",
            ".",
            "..",
            "track.mp3");

        var result = AudioQueueSelection.PrepareAdditions(
            [original, alias],
            Array.Empty<QueuedAudioFile>());

        Assert.Single(result.AddedItems);
        Assert.Equal(1, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_DetectsAliasesUsingDifferentSeparatorCharacters()
    {
        var original = MakePath("album", "track.mp3");
        var alternateSeparators = original.Replace(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);

        var result = AudioQueueSelection.PrepareAdditions(
            [original, alternateSeparators],
            Array.Empty<QueuedAudioFile>());

        Assert.Single(result.AddedItems);
        Assert.Equal(1, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_DetectsCaseAliasesIndependentlyOfCurrentCulture()
    {
        var originalCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            var path = MakePath("Istanbul", "Music-I.mp3");
            var alternateCase = path.ToLowerInvariant();

            var result = AudioQueueSelection.PrepareAdditions(
                [path, alternateCase],
                Array.Empty<QueuedAudioFile>());

            Assert.Single(result.AddedItems);
            Assert.Equal(1, result.SkippedCount);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void PrepareAdditions_DoesNotConfuseSameFileNamesInDifferentFolders()
    {
        var first = MakePath("album-one", "track.mp3");
        var second = MakePath("album-two", "track.mp3");

        var result = AudioQueueSelection.PrepareAdditions(
            [first, second],
            Array.Empty<QueuedAudioFile>());

        Assert.Equal(2, result.AddedItems.Count);
        Assert.Equal(0, result.SkippedCount);
        Assert.NotEqual(result.AddedItems[0].FullPath, result.AddedItems[1].FullPath);
    }

    [Fact]
    public void PrepareAdditions_DoesNotCountDuplicateEntriesAlreadyInsideTheCurrentQueueAsNewSkips()
    {
        var existing = new QueuedAudioFile(MakePath("existing.mp3"));
        var currentQueue = new[] { existing, existing };

        var result = AudioQueueSelection.PrepareAdditions(
            [existing.FullPath],
            currentQueue);

        Assert.Empty(result.AddedItems);
        Assert.Equal(1, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_SkipsRootDirectoryAndNullCharacterPathsThenContinues()
    {
        var root = Path.GetPathRoot(Path.GetFullPath(Path.GetTempPath()));
        Assert.False(string.IsNullOrWhiteSpace(root));

        var invalidPath = Path.Combine(Path.GetTempPath(), "bad\0name.mp3");
        var validPath = MakePath("after-invalid.mp3");

        var result = AudioQueueSelection.PrepareAdditions(
            [root!, invalidPath, validPath],
            Array.Empty<QueuedAudioFile>());

        Assert.Single(result.AddedItems);
        Assert.Equal(Path.GetFullPath(validPath), result.AddedItems[0].FullPath);
        Assert.Equal(2, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_HandlesASelectionMadeEntirelyOfInvalidPaths()
    {
        var root = Path.GetPathRoot(Path.GetFullPath(Path.GetTempPath()));
        Assert.False(string.IsNullOrWhiteSpace(root));

        var result = AudioQueueSelection.PrepareAdditions(
            [null, "", " ", "\t", root!, "bad\0path.mp3", "."],
            Array.Empty<QueuedAudioFile>());

        Assert.Empty(result.AddedItems);
        Assert.Equal(7, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_AcceptsNonexistentPathsWithoutPerformingFileIo()
    {
        var path = MakePath("does-not-exist.mp3");
        Assert.False(File.Exists(path));

        var result = AudioQueueSelection.PrepareAdditions(
            [path],
            Array.Empty<QueuedAudioFile>());

        Assert.Single(result.AddedItems);
        Assert.False(File.Exists(result.AddedItems[0].FullPath));
    }

    [Fact]
    public void PrepareAdditions_DoesNotFilterByExtension()
    {
        var path = MakePath("future-container.xyz987");

        var result = AudioQueueSelection.PrepareAdditions(
            [path],
            Array.Empty<QueuedAudioFile>());

        Assert.Single(result.AddedItems);
        Assert.Equal("XYZ987", result.AddedItems[0].Format);
    }

    [Fact]
    public void PrepareAdditions_PreservesUnicodePathsExactlyAfterCanonicalization()
    {
        var path = MakePath("音楽 café 🎧", "曲-01.flac");

        var result = AudioQueueSelection.PrepareAdditions(
            [path],
            Array.Empty<QueuedAudioFile>());

        Assert.Single(result.AddedItems);
        Assert.Equal(Path.GetFullPath(path), result.AddedItems[0].FullPath);
        Assert.Contains("音楽 café 🎧", result.AddedItems[0].Folder, StringComparison.Ordinal);
    }

    [Fact]
    public void PrepareAdditions_ReturnsTheFirstOccurrenceAndSkipsEveryLaterAlias()
    {
        var first = MakePath("Album", "track.mp3");
        var aliases = new[]
        {
            first,
            first.ToUpperInvariant(),
            Path.Combine(Path.GetTempPath(), "SonicTrellis queue adversarial", "Album", "folder", "..", "track.mp3"),
            first.Replace(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
        };

        var result = AudioQueueSelection.PrepareAdditions(
            aliases,
            Array.Empty<QueuedAudioFile>());

        var added = Assert.Single(result.AddedItems);
        Assert.Equal(Path.GetFullPath(first), added.FullPath);
        Assert.Equal(aliases.Length - 1, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_UsesTheCurrentQueueAsTheInitialDuplicateSet()
    {
        var first = new QueuedAudioFile(MakePath("already.mp3"));
        var second = new QueuedAudioFile(MakePath("also-already.flac"));
        var newPath = MakePath("new.opus");

        var result = AudioQueueSelection.PrepareAdditions(
            [first.FullPath, newPath, second.FullPath, newPath],
            [first, second]);

        Assert.Collection(
            result.AddedItems,
            item => Assert.Equal(Path.GetFullPath(newPath), item.FullPath));
        Assert.Equal(3, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_EnumeratesSelectedPathsOnlyOnce()
    {
        var selected = new SingleEnumeration<string?>([MakePath("one.mp3"), MakePath("two.flac")]);

        var result = AudioQueueSelection.PrepareAdditions(
            selected,
            Array.Empty<QueuedAudioFile>());

        Assert.Equal(2, result.AddedItems.Count);
        Assert.Equal(1, selected.EnumerationCount);
    }

    [Fact]
    public void PrepareAdditions_EnumeratesCurrentQueueOnlyOnce()
    {
        var queue = new SingleEnumeration<QueuedAudioFile>(
            [new QueuedAudioFile(MakePath("existing.mp3"))]);

        var result = AudioQueueSelection.PrepareAdditions(
            [MakePath("new.mp3")],
            queue);

        Assert.Single(result.AddedItems);
        Assert.Equal(1, queue.EnumerationCount);
    }

    [Fact]
    public void PrepareAdditions_PropagatesUnexpectedExceptionsFromASelectedPathIterator()
    {
        var paths = YieldThenThrow(MakePath("first.mp3"));

        var exception = Assert.Throws<InvalidOperationException>(
            () => AudioQueueSelection.PrepareAdditions(
                paths,
                Array.Empty<QueuedAudioFile>()));

        Assert.Equal("Unexpected iterator failure.", exception.Message);
    }

    [Fact]
    public void PrepareAdditions_PropagatesUnexpectedExceptionsFromTheCurrentQueueIterator()
    {
        var queue = YieldThenThrow(new QueuedAudioFile(MakePath("existing.mp3")));

        var exception = Assert.Throws<InvalidOperationException>(
            () => AudioQueueSelection.PrepareAdditions(
                [MakePath("new.mp3")],
                queue));

        Assert.Equal("Unexpected iterator failure.", exception.Message);
    }

    [Fact]
    public void PrepareAdditions_ExposesAReadOnlyCollectionThroughEveryCommonCollectionInterface()
    {
        var result = AudioQueueSelection.PrepareAdditions(
            [MakePath("one.mp3"), MakePath("two.mp3")],
            Array.Empty<QueuedAudioFile>());

        var list = Assert.IsAssignableFrom<IList<QueuedAudioFile>>(result.AddedItems);
        var collection = Assert.IsAssignableFrom<ICollection<QueuedAudioFile>>(result.AddedItems);

        Assert.True(collection.IsReadOnly);
        Assert.Throws<NotSupportedException>(
            () => list[0] = new QueuedAudioFile(MakePath("replacement.mp3")));
        Assert.Throws<NotSupportedException>(
            () => list.Insert(0, new QueuedAudioFile(MakePath("inserted.mp3"))));
        Assert.Throws<NotSupportedException>(
            () => list.RemoveAt(0));
        Assert.Throws<NotSupportedException>(
            () => collection.Clear());
    }

    [Fact]
    public void PrepareAdditions_ReturnsASnapshotIndependentOfLaterInputCollectionChanges()
    {
        var selected = new List<string?> { MakePath("one.mp3") };
        var currentQueue = new List<QueuedAudioFile>();

        var result = AudioQueueSelection.PrepareAdditions(selected, currentQueue);

        selected.Add(MakePath("two.mp3"));
        currentQueue.Add(new QueuedAudioFile(MakePath("three.mp3")));

        Assert.Single(result.AddedItems);
        Assert.Equal(Path.GetFullPath(MakePath("one.mp3")), result.AddedItems[0].FullPath);
    }

    [Fact]
    public void PrepareAdditions_MaintainsInvariantsAcrossADeterministicAdversarialSelection()
    {
        const int uniquePathCount = 2048;
        var uniquePaths = Enumerable.Range(0, uniquePathCount)
            .Select(index => MakePath($"folder-{index % 19}", $"track-{index:D5}.mp3"))
            .ToArray();

        var selected = new List<string?>(uniquePathCount * 3);
        for (var index = 0; index < uniquePaths.Length; index++)
        {
            var path = uniquePaths[index];
            selected.Add(path);
            selected.Add(Path.Combine(
                Path.GetDirectoryName(path)!,
                "temporary",
                "..",
                Path.GetFileName(path)));

            if (index % 3 == 0)
            {
                selected.Add(path.ToUpperInvariant());
            }
        }

        var existingItems = uniquePaths.Take(73)
            .Select(path => new QueuedAudioFile(path))
            .ToArray();

        var result = AudioQueueSelection.PrepareAdditions(selected, existingItems);

        var expectedAdded = uniquePaths.Skip(73).Select(Path.GetFullPath).ToArray();
        Assert.Equal(expectedAdded, result.AddedItems.Select(item => item.FullPath));
        Assert.Equal(selected.Count - expectedAdded.Length, result.SkippedCount);
        Assert.Equal(
            result.AddedItems.Count,
            result.AddedItems.Select(item => item.FullPath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count());
        Assert.All(result.AddedItems, item => Assert.True(Path.IsPathFullyQualified(item.FullPath)));
    }

    [Fact]
    public void PrepareAdditions_HandlesFiveThousandUniqueFilesAndFiveThousandDuplicates()
    {
        const int itemCount = 5000;
        var selected = new List<string?>(itemCount * 2);

        for (var index = 0; index < itemCount; index++)
        {
            var path = MakePath("large-queue", $"track-{index:D5}.mp3");
            selected.Add(path);
            selected.Add(path);
        }

        var result = AudioQueueSelection.PrepareAdditions(
            selected,
            Array.Empty<QueuedAudioFile>());

        Assert.Equal(itemCount, result.AddedItems.Count);
        Assert.Equal(itemCount, result.SkippedCount);
        Assert.Equal(
            itemCount,
            result.AddedItems.Select(item => item.FullPath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count());
    }

    private static string MakePath(params string[] segments)
    {
        return Path.Combine(
            new[] { Path.GetTempPath(), "SonicTrellis queue adversarial" }
                .Concat(segments)
                .ToArray());
    }

    private static IEnumerable<T> YieldThenThrow<T>(T value)
    {
        yield return value;
        throw new InvalidOperationException("Unexpected iterator failure.");
    }

    private sealed class SingleEnumeration<T>(IEnumerable<T> items) : IEnumerable<T>
    {
        public int EnumerationCount { get; private set; }

        public IEnumerator<T> GetEnumerator()
        {
            EnumerationCount++;
            if (EnumerationCount > 1)
            {
                throw new InvalidOperationException("The sequence was enumerated more than once.");
            }

            return items.GetEnumerator();
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
