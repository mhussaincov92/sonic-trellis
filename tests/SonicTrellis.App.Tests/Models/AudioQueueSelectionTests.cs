using System.IO;
using SonicTrellis.App.Models;
using Xunit;

namespace SonicTrellis.App.Tests.Models;

public sealed class AudioQueueSelectionTests
{
    [Fact]
    public void PrepareAdditions_AddsAValidNewPath()
    {
        var path = MakePath("track.mp3");

        var result = AudioQueueSelection.PrepareAdditions(
            [path],
            Array.Empty<QueuedAudioFile>());

        var item = Assert.Single(result.AddedItems);
        Assert.Equal(Path.GetFullPath(path), item.FullPath);
        Assert.Equal(0, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_SkipsPathAlreadyInQueue()
    {
        var existing = new QueuedAudioFile(MakePath("track.mp3"));

        var result = AudioQueueSelection.PrepareAdditions(
            [existing.FullPath],
            [existing]);

        Assert.Empty(result.AddedItems);
        Assert.Equal(1, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_DetectsDuplicatesWithoutCaseSensitivity()
    {
        var path = MakePath("Track.MP3");
        var existing = new QueuedAudioFile(path);
        var alternateCase = existing.FullPath.ToUpperInvariant();

        var result = AudioQueueSelection.PrepareAdditions(
            [alternateCase],
            [existing]);

        Assert.Empty(result.AddedItems);
        Assert.Equal(1, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_SkipsDuplicatePathsWithinTheSameSelection()
    {
        var path = MakePath("track.mp3");

        var result = AudioQueueSelection.PrepareAdditions(
            [path, path, path],
            Array.Empty<QueuedAudioFile>());

        Assert.Single(result.AddedItems);
        Assert.Equal(2, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_NormalizesRelativeAndAbsoluteDuplicatePaths()
    {
        var absolutePath = MakePath("track.flac");
        var relativePath = Path.GetRelativePath(Environment.CurrentDirectory, absolutePath);

        var result = AudioQueueSelection.PrepareAdditions(
            [relativePath, absolutePath],
            Array.Empty<QueuedAudioFile>());

        Assert.Single(result.AddedItems);
        Assert.Equal(1, result.SkippedCount);
        Assert.Equal(Path.GetFullPath(absolutePath), result.AddedItems[0].FullPath);
    }

    [Fact]
    public void PrepareAdditions_PreservesTheOrderOfUniqueSelections()
    {
        var first = MakePath("first.mp3");
        var second = MakePath("second.flac");
        var third = MakePath("third.wav");

        var result = AudioQueueSelection.PrepareAdditions(
            [first, second, third],
            Array.Empty<QueuedAudioFile>());

        Assert.Collection(
            result.AddedItems,
            item => Assert.Equal(Path.GetFullPath(first), item.FullPath),
            item => Assert.Equal(Path.GetFullPath(second), item.FullPath),
            item => Assert.Equal(Path.GetFullPath(third), item.FullPath));
    }

    [Fact]
    public void PrepareAdditions_SkipsInvalidPathsAndContinuesWithLaterFiles()
    {
        var validPath = MakePath("valid.mp3");

        var result = AudioQueueSelection.PrepareAdditions(
            [null, string.Empty, " ", validPath],
            Array.Empty<QueuedAudioFile>());

        Assert.Single(result.AddedItems);
        Assert.Equal(Path.GetFullPath(validPath), result.AddedItems[0].FullPath);
        Assert.Equal(3, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_ReturnsEmptyResultForEmptySelection()
    {
        var result = AudioQueueSelection.PrepareAdditions(
            Array.Empty<string?>(),
            Array.Empty<QueuedAudioFile>());

        Assert.Empty(result.AddedItems);
        Assert.Equal(0, result.SkippedCount);
    }

    [Fact]
    public void PrepareAdditions_ReturnsReadOnlyAddedItems()
    {
        var result = AudioQueueSelection.PrepareAdditions(
            [MakePath("track.mp3")],
            Array.Empty<QueuedAudioFile>());

        var collection = Assert.IsAssignableFrom<IList<QueuedAudioFile>>(result.AddedItems);

        Assert.Throws<NotSupportedException>(
            () => collection.Add(new QueuedAudioFile(MakePath("other.mp3"))));
    }

    [Fact]
    public void PrepareAdditions_RejectsNullSelectionEnumerable()
    {
        Assert.Throws<ArgumentNullException>(
            () => AudioQueueSelection.PrepareAdditions(null!, Array.Empty<QueuedAudioFile>()));
    }

    [Fact]
    public void PrepareAdditions_RejectsNullCurrentQueue()
    {
        Assert.Throws<ArgumentNullException>(
            () => AudioQueueSelection.PrepareAdditions(Array.Empty<string?>(), null!));
    }

    [Fact]
    public void PrepareAdditions_DoesNotMutateTheExistingQueue()
    {
        var existing = new QueuedAudioFile(MakePath("existing.mp3"));
        var currentQueue = new List<QueuedAudioFile> { existing };

        _ = AudioQueueSelection.PrepareAdditions(
            [MakePath("new.mp3"), existing.FullPath],
            currentQueue);

        Assert.Single(currentQueue);
        Assert.Same(existing, currentQueue[0]);
    }

    [Fact]
    public void PrepareAdditions_ReportsOnlySkippedPaths()
    {
        var existing = new QueuedAudioFile(MakePath("existing.mp3"));

        var result = AudioQueueSelection.PrepareAdditions(
            [MakePath("new.mp3"), existing.FullPath, null],
            [existing]);

        Assert.Single(result.AddedItems);
        Assert.Equal(2, result.SkippedCount);
    }

    private static string MakePath(string fileName)
    {
        return Path.Combine(Path.GetTempPath(), "SonicTrellis queue tests", fileName);
    }
}
