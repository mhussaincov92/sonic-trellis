using System.IO;
using SonicTrellis.App.Models;
using Xunit;

namespace SonicTrellis.App.Tests.Models;

public sealed class QueuedAudioFileTests
{
    [Fact]
    public void Constructor_NormalizesTheFullPath()
    {
        var suppliedPath = Path.Combine(
            Path.GetTempPath(),
            "SonicTrellis-tests",
            "temporary",
            "..",
            "track.mp3");

        var item = new QueuedAudioFile(suppliedPath);

        Assert.Equal(Path.GetFullPath(suppliedPath), item.FullPath);
        Assert.True(Path.IsPathFullyQualified(item.FullPath));
    }

    [Fact]
    public void Constructor_ExtractsFileName()
    {
        var path = Path.Combine(Path.GetTempPath(), "music", "Album track.mp3");

        var item = new QueuedAudioFile(path);

        Assert.Equal("Album track.mp3", item.FileName);
    }

    [Fact]
    public void Constructor_ExtractsContainingFolder()
    {
        var path = Path.Combine(Path.GetTempPath(), "music", "track.flac");

        var item = new QueuedAudioFile(path);

        Assert.Equal(
            Path.GetFullPath(Path.Combine(Path.GetTempPath(), "music")),
            item.Folder);
    }

    [Theory]
    [InlineData("track.mp3", "MP3")]
    [InlineData("track.FLAC", "FLAC")]
    [InlineData("recording.final.mix.OpUs", "OPUS")]
    [InlineData("song.m4a", "M4A")]
    public void Constructor_UsesUppercaseFinalExtension(string fileName, string expectedFormat)
    {
        var item = new QueuedAudioFile(Path.Combine(Path.GetTempPath(), fileName));

        Assert.Equal(expectedFormat, item.Format);
    }

    [Theory]
    [InlineData("README")]
    [InlineData("recording")]
    [InlineData("extensionless-file")]
    public void Constructor_UsesUnknownForFilesWithoutExtension(string fileName)
    {
        var item = new QueuedAudioFile(Path.Combine(Path.GetTempPath(), fileName));

        Assert.Equal("Unknown", item.Format);
    }

    [Fact]
    public void Constructor_DoesNotRequireFileToExist()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"SonicTrellis-{Guid.NewGuid():N}.mp3");

        Assert.False(File.Exists(path));

        var item = new QueuedAudioFile(path);

        Assert.Equal(Path.GetFullPath(path), item.FullPath);
        Assert.False(File.Exists(item.FullPath));
    }

    [Fact]
    public void Constructor_PreservesSpacesInPath()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "folder with spaces",
            "a very long track name.flac");

        var item = new QueuedAudioFile(path);

        Assert.Equal("a very long track name.flac", item.FileName);
        Assert.Contains("folder with spaces", item.Folder, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_RejectsNullPath()
    {
        Assert.Throws<ArgumentNullException>(() => new QueuedAudioFile(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Constructor_RejectsEmptyOrWhitespacePath(string path)
    {
        Assert.Throws<ArgumentException>(() => new QueuedAudioFile(path));
    }

    [Fact]
    public void Constructor_RejectsAPathThatNamesOnlyARootDirectory()
    {
        var root = Path.GetPathRoot(Path.GetFullPath(Path.GetTempPath()));

        Assert.False(string.IsNullOrEmpty(root));
        Assert.Throws<ArgumentException>(() => new QueuedAudioFile(root!));
    }

    [Fact]
    public void Properties_AreReadOnly()
    {
        var item = new QueuedAudioFile(Path.Combine(Path.GetTempPath(), "track.mp3"));

        Assert.False(typeof(QueuedAudioFile).GetProperty(nameof(item.FullPath))!.CanWrite);
        Assert.False(typeof(QueuedAudioFile).GetProperty(nameof(item.FileName))!.CanWrite);
        Assert.False(typeof(QueuedAudioFile).GetProperty(nameof(item.Folder))!.CanWrite);
        Assert.False(typeof(QueuedAudioFile).GetProperty(nameof(item.Format))!.CanWrite);
    }
}
