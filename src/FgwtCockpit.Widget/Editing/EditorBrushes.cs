using System.Windows.Media;

namespace FgwtCockpit.Widget.Editing;

/// <summary>The editor's own colours, light like WigiDash Manager.</summary>
internal static class EditorBrushes
{
    public static readonly Brush Ink = Frozen(0x11, 0x18, 0x27);

    public static readonly Brush Paper = Frozen(0xF3, 0xF4, 0xF6);

    public static readonly Brush Problem = Frozen(0xB9, 0x1C, 0x1C);

    public static readonly Brush Quiet = Frozen(0x4B, 0x55, 0x63);

    private static SolidColorBrush Frozen(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze();

        return brush;
    }
}
