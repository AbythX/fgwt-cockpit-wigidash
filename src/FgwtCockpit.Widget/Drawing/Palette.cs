using System.Drawing;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>
/// The colours of the picture being drawn. Each cockpit has its own design and may draw while another one does, so the
/// design belongs to the thread that draws.
/// </summary>
internal static class Palette
{
    public static Design Design => Theme.Design;

    public static Color Background => Theme.Background;

    public static Color Foreground => Theme.Foreground;

    public static Color Soft => Theme.Soft;

    public static Color Muted => Theme.Muted;

    public static Color Blue => Theme.Blue;

    public static Color Green => Theme.Green;

    public static Color Yellow => Theme.Yellow;

    public static Color Orange => Theme.Orange;

    public static Color Red => Theme.Red;

    public static Color Heading => Theme.Heading;

    public static Color Track => Theme.Track;

    public static Color Edge => Theme.Edge;

    public static Color Unlit => Theme.Unlit;

    public static Color Recess => Theme.Recess;

    public static Color CapTop => Theme.CapTop;

    public static Color CapBottom => Theme.CapBottom;

    public static Color SwitchEdge => Theme.SwitchEdge;

    public static Color Body => Theme.Body;

    [field: ThreadStatic]
    private static Theme Theme
    {
        get => field ??= Theme.Of(Design.Station);
        set;
    }

    /// <summary>Chooses the design of the picture this thread draws next.</summary>
    public static void Use(Design design) => Theme = Theme.Of(design);

    /// <summary>A colour by the name a layout has for it; the text's colour for none.</summary>
    public static Color Of(string? name) => name switch
    {
        "primary" => Theme.Primary,
        "blue" => Blue,
        "green" => Green,
        "yellow" => Yellow,
        "orange" => Orange,
        "red" => Red,
        "purple" => Theme.Purple,
        _ => Foreground,
    };

    /// <summary>The colour of a supply: red when low, yellow when getting low.</summary>
    public static Color OfSupply(double? percent) => percent switch
    {
        < 25 => Red,
        < 50 => Yellow,
        _ => Blue,
    };

    /// <summary>The colour of shields and hull, in the website's steps.</summary>
    public static Color OfProtection(double? percent) => percent switch
    {
        null => Muted,
        > 75 => Blue,
        > 50 => Yellow,
        > 25 => Orange,
        _ => Red,
    };

    /// <summary>The colour of text on a key or a mark that is lit in a colour: amber fills it, the others only tint it.</summary>
    public static Color OnLit(Color tone) => Design == Design.Amber ? Background : tone;

    /// <summary>A name as the design writes it: in capitals but for glass.</summary>
    public static string Caption(string text) => Design == Design.Glass ? text : text.ToUpperInvariant().Replace("ß", "SS");

    /// <summary>A colour over the background.</summary>
    /// <param name="color">The colour.</param>
    /// <param name="share">How much of it, 0 to 1.</param>
    /// <returns>The mixed colour; the panel has no transparency.</returns>
    public static Color Mix(Color color, double share) => Theme.Mix(color, Background, share);
}
