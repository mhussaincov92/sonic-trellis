using SonicTrellis.Core.Audio;
using Xunit;

namespace SonicTrellis.Core.Tests;

public sealed class BitrateValueParserTests
{
    [Theory]
    [InlineData("128", 128_000)]
    [InlineData("192.5", 192_500)]
    [InlineData("0.001", 1)]
    [InlineData("320.000", 320_000)]
    [InlineData("  256.25  ", 256_250)]
    [InlineData("2147483.647", int.MaxValue)]
    public void TryParseKilobitsPerSecond_ConvertsWithoutRounding(string input, int expected)
    {
        var parsed = BitrateValueParser.TryParseKilobitsPerSecond(
            input, out var actual, out var error);

        Assert.True(parsed, error);
        Assert.Equal(expected, actual);
        Assert.Null(error);
    }


    [Fact]
    public void TryParseKilobitsPerSecond_UsesInvariantDecimalPointRegardlessOfWindowsCulture()
    {
        var originalCulture = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture =
                System.Globalization.CultureInfo.GetCultureInfo("fr-FR");

            var parsed = BitrateValueParser.TryParseKilobitsPerSecond(
                "192.5", out var actual, out var error);

            Assert.True(parsed, error);
            Assert.Equal(192_500, actual);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void TryParseKilobitsPerSecond_RejectsMissingInput(string? input)
    {
        var parsed = BitrateValueParser.TryParseKilobitsPerSecond(
            input, out var actual, out var error);

        Assert.False(parsed);
        Assert.Equal(0, actual);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("128kbps")]
    [InlineData("1,5")]
    [InlineData("1.2.3")]
    [InlineData("1e2")]
    [InlineData("+128")]
    [InlineData("-128")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void TryParseKilobitsPerSecond_RejectsMalformedOrNonInvariantValues(string input)
    {
        Assert.False(BitrateValueParser.TryParseKilobitsPerSecond(
            input, out var actual, out var error));
        Assert.Equal(0, actual);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.0")]
    [InlineData("0.000")]
    public void TryParseKilobitsPerSecond_RejectsZero(string input)
    {
        Assert.False(BitrateValueParser.TryParseKilobitsPerSecond(
            input, out _, out var error));
        Assert.Contains("greater than zero", error!, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("0.0001")]
    [InlineData("0.0009")]
    [InlineData("1.2345")]
    public void TryParseKilobitsPerSecond_RejectsValuesThatWouldRequireRounding(string input)
    {
        Assert.False(BitrateValueParser.TryParseKilobitsPerSecond(
            input, out _, out var error));
        Assert.Contains("no rounding", error!, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("2147483.648")]
    [InlineData("999999999999999999999999")]
    public void TryParseKilobitsPerSecond_RejectsOverflow(string input)
    {
        Assert.False(BitrateValueParser.TryParseKilobitsPerSecond(
            input, out var actual, out var error));
        Assert.Equal(0, actual);
        Assert.Contains("large", error!, StringComparison.OrdinalIgnoreCase);
    }
}
