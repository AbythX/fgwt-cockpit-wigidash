namespace FgwtCockpit.Widget.Layouts;

/// <summary>How a button looks and where it is tapped. A switch sends its input for on and its active input for off.</summary>
internal static class CellFace
{
    /// <summary>One key; the layout leaves the field out.</summary>
    public const string Push = "push";

    /// <summary>Two keys, one for each side: above each other, or side by side in a wide cell.</summary>
    public const string Rocker = "rocker";

    /// <summary>A small switch; a tap anywhere turns it over.</summary>
    public const string Slide = "slide";

    /// <summary>A lever as for the landing gear: off is up, on is down.</summary>
    public const string Lever = "lever";

    public static IReadOnlyList<string> All { get; } = [Push, Rocker, Slide, Lever];
}
