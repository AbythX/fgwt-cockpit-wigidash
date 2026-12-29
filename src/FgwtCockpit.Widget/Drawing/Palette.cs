using System.Drawing;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>The colours of the website's dark theme.</summary>
internal static class Palette
{
    public static readonly Color Background = Color.FromArgb(6, 11, 21);

    public static readonly Color Foreground = Color.FromArgb(248, 250, 252);

    public static readonly Color Soft = Color.FromArgb(203, 213, 225);

    public static readonly Color Muted = Color.FromArgb(148, 163, 184);

    public static readonly Color Blue = Color.FromArgb(96, 165, 250);

    public static readonly Color Amber = Color.FromArgb(250, 204, 21);

    public static readonly Color Green = Color.FromArgb(74, 222, 128);

    public static readonly Color Red = Color.FromArgb(248, 113, 113);

    public static readonly Color Track = Mix(Blue, 0.16);

    public static readonly Color Line = Mix(Blue, 0.40);

    /// <summary>The headings and scales of the instruments.</summary>
    public static readonly Color Cyan = Color.FromArgb(125, 211, 252);

    /// <summary>The lit part of a gauge.</summary>
    public static readonly Color Lit = Color.FromArgb(56, 189, 248);

    /// <summary>The unlit part of a gauge.</summary>
    public static readonly Color Unlit = Color.FromArgb(27, 45, 73);

    /// <summary>The glass of a display.</summary>
    public static readonly Color Glass = Color.FromArgb(5, 11, 22);

    /// <summary>The edge of a panel or a display.</summary>
    public static readonly Color Edge = Color.FromArgb(51, 73, 107);

    public static readonly Color PanelTop = Color.FromArgb(23, 35, 58);

    public static readonly Color PanelBottom = Color.FromArgb(10, 17, 30);

    public static readonly Color KeyTop = Color.FromArgb(49, 66, 95);

    public static readonly Color KeyBottom = Color.FromArgb(16, 26, 44);

    /// <summary>A key or a side that is not lit.</summary>
    public static readonly Color DarkTop = Color.FromArgb(38, 52, 76);

    public static readonly Color DarkBottom = Color.FromArgb(17, 27, 45);

    /// <summary>A side that is chosen but means off.</summary>
    public static readonly Color Grey = Color.FromArgb(148, 163, 184);

    private static readonly Dictionary<string, Color> ByName = new(StringComparer.Ordinal)
    {
        ["primary"] = Color.FromArgb(59, 130, 246),
        ["blue"] = Blue,
        ["green"] = Green,
        ["yellow"] = Amber,
        ["orange"] = Color.FromArgb(251, 146, 60),
        ["red"] = Red,
        ["purple"] = Color.FromArgb(192, 132, 252),
    };

    /// <summary>A colour by the name a layout has for it; the text's colour for none.</summary>
    public static Color Of(string? name) => name is not null && ByName.TryGetValue(name, out var color) ? color : Foreground;

    /// <summary>The colour of a gauge: red when low, yellow when getting low.</summary>
    public static Color OfLevel(double? percent) => percent switch
    {
        < 25 => Red,
        < 50 => Amber,
        _ => Lit,
    };

    /// <summary>A colour over the background.</summary>
    /// <param name="color">The colour.</param>
    /// <param name="share">How much of it, 0 to 1.</param>
    /// <returns>The mixed colour; the panel has no transparency.</returns>
    public static Color Mix(Color color, double share)
    {
        int Part(byte over, byte under) => (int)((over * share) + (under * (1 - share)));

        return Color.FromArgb(Part(color.R, Background.R), Part(color.G, Background.G), Part(color.B, Background.B));
    }
}
