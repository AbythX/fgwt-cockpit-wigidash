using System.Drawing;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>How one side of a switch looks.</summary>
internal sealed class SwitchSide
{
    public string Text { get; set; } = "";

    /// <summary>Gets or sets a value indicating whether the game reports this side.</summary>
    public bool IsLit { get; set; }

    /// <summary>Gets or sets a value indicating whether it takes a second tap.</summary>
    public bool HasStripes { get; set; }

    public Color Top { get; set; } = Palette.DarkTop;

    public Color Bottom { get; set; } = Palette.DarkBottom;

    public Color Border { get; set; } = Palette.Edge;

    public Color Light { get; set; } = Palette.Background;

    public Color TextColor { get; set; } = Color.FromArgb(182, 194, 211);
}
