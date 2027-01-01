using System.Globalization;

namespace SonicTrellis.Core.Audio;

/// <summary>
/// Parses the UI's kb/s value into the core's explicit bits-per-second unit.
/// The parser accepts invariant decimal notation and never rounds or clamps.
/// </summary>
public static class BitrateValueParser
{
    public static bool TryParseKilobitsPerSecond(
        string? text,
        out int bitsPerSecond,
        out string? error)
    {
        bitsPerSecond = 0;
        error = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "Enter a bitrate in kb/s.";
            return false;
        }

        if (!decimal.TryParse(
            text.Trim(),
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out var kilobitsPerSecond))
        {
            error = "Enter a number using digits and an optional decimal point, for example 192 or 192.5.";
            return false;
        }

        if (kilobitsPerSecond <= 0)
        {
            error = "The bitrate must be greater than zero.";
            return false;
        }

        decimal converted;
        try
        {
            converted = kilobitsPerSecond * 1_000m;
        }
        catch (OverflowException)
        {
            error = "The bitrate is too large.";
            return false;
        }

        if (converted > int.MaxValue)
        {
            error = "The bitrate is too large to represent in bits per second.";
            return false;
        }

        if (converted != decimal.Truncate(converted))
        {
            error = "The value must resolve to a whole number of bits per second; no rounding will be applied.";
            return false;
        }

        bitsPerSecond = decimal.ToInt32(converted);
        return true;
    }
}
