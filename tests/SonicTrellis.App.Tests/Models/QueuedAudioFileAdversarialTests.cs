using System.Globalization;
using System.IO;
using SonicTrellis.App.Models;
using Xunit;

namespace SonicTrellis.App.Tests.Models;

public sealed class QueuedAudioFileAdversarialTests
{
    [Fact]
    public void Constructor_CollapsesDotAndParentDirectorySegments()
    {
        var expected = Path.Combine(Path.GetTempPath(), "SonicTrellis", "album", "track.flac");
        var supplied = Path.Combine(
            Path.GetTempPath(),
            "SonicTrellis",
            "album",
            "subfolder",
            ".",
            "..",
            "track.flac");

        var item = new QueuedAudioFile(supplied);

        Assert.Equal(Path.GetFullPath(expected), item.FullPath);
    }

    [Fact]
    public void Constructor_ResolvesRelativePathsFromTheCurrentDirectory()
    {
        var relative = Path.Combine("SonicTrellis-relative-tests", "album", "track.mp3");

        var item = new QueuedAudioFile(relative);

        Assert.Equal(Path.GetFullPath(relative), item.FullPath);
        Assert.True(Path.IsPathFullyQualified(item.FullPath));
    }

    [Fact]
    public void Constructor_PreservesUnicodeAndCombiningCharacters()
    {
        var fileName = "音楽 café e\u0301 🎧.flac";
        var item = new QueuedAudioFile(Path.Combine(Path.GetTempPath(), fileName));

        Assert.Equal(fileName, item.FileName);
        Assert.Equal("FLAC", item.Format);
    }

    [Fact]
    public void Constructor_PreservesA255CharacterFileNameWithoutTouchingTheDisk()
    {
        var fileName = new string('a', 251) + ".mp3";
        var path = Path.Combine(Path.GetTempPath(), fileName);

        var item = new QueuedAudioFile(path);

        Assert.Equal(fileName, item.FileName);
        Assert.Equal("MP3", item.Format);
        Assert.False(File.Exists(item.FullPath));
    }

    [Theory]
    [InlineData(".hidden", "Unknown")]
    [InlineData("README", "Unknown")]
    [InlineData("track.", "Unknown")]
    [InlineData("track.mp3", "MP3")]
    public void Constructor_ProducesANonEmptyFormatLabel(string fileName, string expectedFormat)
    {
        var item = new QueuedAudioFile(Path.Combine(Path.GetTempPath(), fileName));

        Assert.Equal(expectedFormat, item.Format);
        Assert.False(string.IsNullOrWhiteSpace(item.Format));
    }

    [Fact]
    public void Constructor_UsesOnlyTheFinalExtension()
    {
        var item = new QueuedAudioFile(
            Path.Combine(Path.GetTempPath(), "recording.original.backup.OpUs"));

        Assert.Equal("OPUS", item.Format);
    }

    [Fact]
    public void Constructor_UsesInvariantExtensionCasing()
    {
        var originalCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            var item = new QueuedAudioFile(
                Path.Combine(Path.GetTempPath(), "recording.mp3"));

            Assert.Equal("MP3", item.Format);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void Constructor_RejectsAPathEndingInADirectorySeparator()
    {
        var directoryPath = Path.Combine(
            Path.GetTempPath(),
            "SonicTrellis-directory-only") + Path.DirectorySeparatorChar;

        Assert.Throws<ArgumentException>(() => new QueuedAudioFile(directoryPath));
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData(@"folder\..")]
    [InlineData(@"folder\.")]
    public void Constructor_RejectsExplicitDirectoryMarkers(string path)
    {
        Assert.Throws<ArgumentException>(() => new QueuedAudioFile(path));
    }

    [Fact]
    public void Constructor_CanonicalizesUncPathsWithoutOpeningTheShare()
    {
        const string suppliedPath = @"\\nonexistent-test-server\share\album\track.flac";

        var item = new QueuedAudioFile(suppliedPath);

        Assert.Equal(Path.GetFullPath(suppliedPath), item.FullPath);
        Assert.Equal("track.flac", item.FileName);
        Assert.Equal("FLAC", item.Format);
        Assert.StartsWith(@"\\", item.FullPath, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructor_RejectsAPathContainingANullCharacter()
    {
        var invalidPath = Path.Combine(Path.GetTempPath(), "bad\0track.mp3");

        Assert.Throws<ArgumentException>(() => new QueuedAudioFile(invalidPath));
    }

    [Fact]
    public void Constructor_DoesNotRestrictExtensionsToTheCurrentFilePickerFilter()
    {
        var item = new QueuedAudioFile(
            Path.Combine(Path.GetTempPath(), "future-format.xyz987"));

        Assert.Equal("XYZ987", item.Format);
    }

    [Fact]
    public void Constructor_ExtractsRootFolderForAFileDirectlyUnderTheDriveRoot()
    {
        var root = Path.GetPathRoot(Path.GetFullPath(Path.GetTempPath()));
        Assert.False(string.IsNullOrWhiteSpace(root));

        var item = new QueuedAudioFile(Path.Combine(root!, "track.mp3"));

        Assert.Equal(root, item.Folder);
        Assert.Equal("track.mp3", item.FileName);
    }

    [Fact]
    public void Properties_AreNotSettableEvenThroughReflection()
    {
        var item = new QueuedAudioFile(Path.Combine(Path.GetTempPath(), "track.mp3"));

        foreach (var property in typeof(QueuedAudioFile).GetProperties())
        {
            Assert.NotNull(property.GetMethod);
            Assert.Null(property.SetMethod);
        }
    }
}
