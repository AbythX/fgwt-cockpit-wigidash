using System.Drawing;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>How one side of a switch is.</summary>
internal sealed class SwitchSide
{
    public string Text { get; set; } = "";

    /// <summary>Gets or sets a value indicating whether it is the side for on.</summary>
    public bool IsOn { get; set; }

    /// <summary>Gets or sets a value indicating whether the game reports this side.</summary>
    public bool IsLit { get; set; }

    /// <summary>Gets or sets a value indicating whether it takes a second tap.</summary>
    public bool HasCover { get; set; }

    /// <summary>Gets or sets a value indicating whether it was tapped once and waits for the second tap.</summary>
    public bool IsArmed { get; set; }

    /// <summary>Gets or sets a value indicating whether the switch cannot be used now.</summary>
    public bool IsDimmed { get; set; }

    /// <summary>Gets or sets a value indicating whether nobody knows the switch's side.</summary>
    public bool IsUnknown { get; set; }

    /// <summary>Gets or sets a value indicating whether it was asked for and the game has not answered yet.</summary>
    public bool IsWaiting { get; set; }

    /// <summary>Gets or sets the colour it has when it is lit.</summary>
    public Color Tone { get; set; }

    /// <summary>Gets a value indicating whether the one colour of amber fills it: on is filled, off is a thick outline.</summary>
    public bool IsFilled => Palette.Design == Design.Amber && IsLit && IsOn;

    public Color TextColor => this switch
    {
        { IsDimmed: true } => Palette.Mix(Palette.Muted, 0.6),
        { IsFilled: true } => Palette.Background,
        { IsLit: true } or { IsArmed: true } => Tone,
        _ => Palette.Muted,
    };

    public Color Border => this switch
    {
        { IsDimmed: true } => Palette.Track,
        { IsLit: true } or { IsArmed: true } => Tone,
        { IsWaiting: true } => Palette.Yellow,
        _ => Palette.SwitchEdge,
    };
}
