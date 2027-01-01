namespace SonicTrellis.Core.Audio;

/// <summary>
/// Inclusive range for an encoder-specific VBR quality or lossless compression value.
/// The scale is deliberately not assigned universal meanings; encoders define it.
/// </summary>
public sealed class QualityValueRange
{
    public QualityValueRange(int minimum, int maximum)
    {
        if (maximum < minimum)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximum),
                "The maximum quality value must be greater than or equal to the minimum.");
        }

        Minimum = minimum;
        Maximum = maximum;
    }

    public int Minimum { get; }

    public int Maximum { get; }

    public bool Contains(int value) => value >= Minimum && value <= Maximum;
}
