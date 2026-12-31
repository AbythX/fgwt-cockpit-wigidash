using System.Drawing;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>
/// The colours of one design. They are those of the website's dark theme (designs.css there); the panel has no light one.
/// </summary>
internal sealed class Theme
{
    private static readonly Theme Station = MakeStation();

    private static readonly Theme Glass = MakeGlass();

    private static readonly Theme Amber = MakeAmber();

    public Design Design { get; private set; }

    public Color Background { get; private set; }

    public Color Foreground { get; private set; }

    /// <summary>Gets the colour of text between <see cref="Foreground"/> and <see cref="Muted"/>.</summary>
    public Color Soft { get; private set; }

    public Color Muted { get; private set; }

    public Color Blue { get; private set; }

    public Color Green { get; private set; }

    public Color Yellow { get; private set; }

    public Color Orange { get; private set; }

    public Color Red { get; private set; }

    public Color Purple { get; private set; }

    public Color Primary { get; private set; }

    /// <summary>Gets the colour of titles.</summary>
    public Color Heading { get; private set; }

    /// <summary>Gets the quiet lines: between rows, around a key that cannot be used.</summary>
    public Color Track { get; private set; }

    /// <summary>Gets the edge of panels, keys and displays.</summary>
    public Color Edge { get; private set; }

    /// <summary>Gets the unlit part of a gauge.</summary>
    public Color Unlit { get; private set; }

    /// <summary>Gets what is sunk into a panel: the slot of a switch, a screen.</summary>
    public Color Recess { get; private set; }

    public Color CapTop { get; private set; }

    public Color CapBottom { get; private set; }

    /// <summary>Gets the edge of a switch's parts.</summary>
    public Color SwitchEdge { get; private set; }

    /// <summary>Gets the inside of drawings: ships, the ground, a planet.</summary>
    public Color Body { get; private set; }

    public static Theme Of(Design design) => design switch
    {
        Design.Glass => Glass,
        Design.Amber => Amber,
        _ => Station,
    };

    /// <summary>A colour over another.</summary>
    /// <param name="over">The colour.</param>
    /// <param name="under">What is below it.</param>
    /// <param name="share">How much of the upper one, 0 to 1.</param>
    /// <returns>The mixed colour; the panel has no transparency.</returns>
    public static Color Mix(Color over, Color under, double share)
    {
        int Part(byte upper, byte lower) => (int)Math.Round((upper * share) + (lower * (1 - share)));

        return Color.FromArgb(Part(over.R, under.R), Part(over.G, under.G), Part(over.B, under.B));
    }

    private static Theme MakeStation()
    {
        Color card = Rgb(0x020817), blue = Rgb(0x51A2FF);

        return new Theme
        {
            Design = Design.Station,
            Background = card,
            Foreground = Rgb(0xF8FAFC),
            Soft = Rgb(0xCBD5E1),
            Muted = Rgb(0x94A3B8),
            Blue = blue,
            Green = Rgb(0x05DF72),
            Yellow = Rgb(0xFDC700),
            Orange = Rgb(0xFF8904),
            Red = Rgb(0xFF6467),
            Purple = Rgb(0xC27AFF),
            Primary = Rgb(0x3B82F6),
            Heading = blue,
            Track = Mix(blue, card, 0.14),
            Edge = Mix(blue, card, 0.40),
            Unlit = Mix(blue, card, 0.14),
            Recess = Rgb(0x01040C),
            CapTop = Rgb(0x41557A),
            CapBottom = Rgb(0x131F38),
            SwitchEdge = Rgb(0x3A4A68),
            Body = Mix(blue, card, 0.32),
        };
    }

    private static Theme MakeGlass() => new()
    {
        Design = Design.Glass,
        Background = Rgb(0x07090D),
        Foreground = Rgb(0xF5F8FA),
        Soft = Rgb(0xF5F8FA),

        // Brighter than the website's 9FABB8: small labels have to be read from a distance.
        Muted = Rgb(0xC0CAD4),
        Blue = Rgb(0x7CC4F0),
        Green = Rgb(0x66D9A0),
        Yellow = Rgb(0xE9D27A),
        Orange = Rgb(0xF0B45A),
        Red = Rgb(0xF58A7C),
        Purple = Rgb(0xC3A6F0),
        Primary = Rgb(0x7CC4F0),
        Heading = Rgb(0xC0CAD4),
        Track = Rgb(0x2B323C),
        Edge = Rgb(0x39424E),
        Unlit = Rgb(0x3B434E),
        Recess = Rgb(0x07090D),
        CapTop = Rgb(0x10151C),
        CapBottom = Rgb(0x10151C),
        SwitchEdge = Rgb(0x9FABB8),
        Body = Mix(Rgb(0x7CC4F0), Rgb(0x07090D), 0.11),
    };

    private static Theme MakeAmber()
    {
        Color ink = Rgb(0x120B04), glow = Rgb(0xFFB347), dim = Rgb(0xD69A52), edge = Rgb(0xA8763A), faint = Rgb(0x4A3318);

        return new Theme
        {
            Design = Design.Amber,
            Background = ink,
            Foreground = glow,
            Soft = glow,
            Muted = dim,
            Blue = glow,
            Green = glow,
            Yellow = glow,
            Orange = glow,
            Red = glow,
            Purple = glow,
            Primary = glow,
            Heading = glow,
            Track = faint,
            Edge = edge,
            Unlit = faint,
            Recess = ink,
            CapTop = ink,
            CapBottom = ink,
            SwitchEdge = edge,
            Body = edge,
        };
    }

    private static Color Rgb(int value) => Color.FromArgb(value >> 16, (value >> 8) & 0xFF, value & 0xFF);
}
