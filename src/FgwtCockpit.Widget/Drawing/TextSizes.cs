using System.Globalization;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>The sizes of text the player can choose, in percent of the design's.</summary>
internal static class TextSizes
{
    private const int Smallest = 85;

    private const int Largest = 150;

    public static IReadOnlyList<(int Percent, string Name)> All { get; } =
        [(Smallest, "Klein"), (100, "Normal"), (115, "Groß"), (130, "Sehr groß"), (Largest, "Riesig")];

    /// <summary>The factor of a saved size; 1 for none or one out of range.</summary>
    public static float Of(string? percent) =>
        int.TryParse(percent, NumberStyles.None, CultureInfo.InvariantCulture, out int value) && value is >= Smallest and <= Largest ? value / 100f : 1;
}
