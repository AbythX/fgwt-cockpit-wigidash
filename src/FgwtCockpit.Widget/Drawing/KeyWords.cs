using System.Drawing;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>The two lines on a key.</summary>
internal readonly struct KeyWords(string label, Color labelColor, string status, Color statusColor)
{
    public string Label { get; } = label;

    public Color LabelColor { get; } = labelColor;

    /// <summary>Gets the line below the label; empty for none.</summary>
    public string Status { get; } = status;

    public Color StatusColor { get; } = statusColor;
}
