using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>What a switch shows: which side is lit, which one was asked for, and the line that says what became of it.</summary>
internal sealed class SwitchLook
{
    private readonly Feedback? _feedback;

    /// <summary>Works out the look.</summary>
    /// <param name="state">The live values and what became of taps.</param>
    /// <param name="cell">The switch.</param>
    public SwitchLook(DeckState state, Cell cell)
    {
        string? hint = state.HintOf(cell);
        _feedback = state.FeedbackOf(cell);
        (Name, IsOn, IsDimmed) = (cell.Label, cell.IsOn(state.Values), hint is not null);
        IsLocked = state.IsLocked(cell);
        Doubt = hint is null ? state.DoubtOf(cell) : null;
        HasNoData = hint is null && cell.Binding is { } binding && state.Value(binding.Value) is null;
        On = SideOf(state, cell, isOn: true);
        Off = SideOf(state, cell, isOn: false);
        (Status, StatusColor) = hint is null ? StatusOf(state, cell) : (hint, Palette.Mix(Palette.Muted, 0.75));
        LabelColor = Palette.Mix(Palette.Foreground, IsDimmed ? 0.55 : Doubt is null ? 1 : 0.7);
    }

    public string Name { get; }

    /// <summary>Gets the side the game reports; null for neither or unknown.</summary>
    public bool? IsOn { get; }

    public SwitchSide On { get; }

    public SwitchSide Off { get; }

    public string Status { get; }

    public Color StatusColor { get; }

    public Color LabelColor { get; }

    /// <summary>Gets a value indicating whether it cannot be used now.</summary>
    public bool IsDimmed { get; }

    /// <summary>Gets a value indicating whether that is because of how things are in the game.</summary>
    public bool IsLocked { get; }

    /// <summary>Gets why it will probably do nothing; null when nothing speaks against it.</summary>
    public string? Doubt { get; }

    /// <summary>Gets a value indicating whether the value that tells its side does not come.</summary>
    public bool HasNoData { get; }

    /// <summary>Gets a line for a small switch, which has none for what is as usual; null for none.</summary>
    public string? Remark => Doubt ?? (HasNoData ? Catalog.T("Keine Daten") : null);

    /// <summary>Gets a value indicating whether the last tap came to nothing or waits for a second one.</summary>
    public bool IsRefused { get; private set; }

    /// <summary>Gets the edge of a small switch.</summary>
    public Color SlotBorder => _feedback?.IsWaiting == true ? Palette.Amber : IsOn == true ? On.Border : Off.Border;

    /// <summary>Gets the word inside a small switch.</summary>
    public string SlotText => _feedback switch
    {
        { IsWaiting: true } => Catalog.T("Sendet"),
        { Status: FeedbackStatus.Confirmed } => "OK",
        _ => IsOn == true ? On.Text : Off.Text,
    };

    public Color SlotColor => _feedback switch
    {
        { IsWaiting: true } => Palette.Amber,
        { Status: FeedbackStatus.Confirmed } => Palette.Green,
        _ => Palette.Foreground,
    };

    private SwitchSide SideOf(DeckState state, Cell cell, bool isOn)
    {
        var side = new SwitchSide { Text = isOn ? cell.OnText : cell.OffText, IsLit = !IsDimmed && IsOn == isOn };

        if (IsDimmed)
            (side.Top, side.Bottom, side.Light, side.TextColor) = (Palette.PanelBottom, Palette.PanelBottom, Palette.PanelBottom, Palette.Mix(Palette.Muted, 0.6));
        else if (side.IsLit)
            Paint(side, Doubt is null ? ToneOf(cell, isOn) : Palette.Mix(ToneOf(cell, isOn), 0.5));
        else if (cell.IsGuarded(isOn))
            Guard(side, state.IsArmed(cell));

        if (_feedback is { IsWaiting: true } && _feedback.Target == isOn && !side.IsLit)
            side.Border = Palette.Amber;

        return side;
    }

    private static Color ToneOf(Cell cell, bool isOn)
    {
        if (isOn)
            return Palette.Of(cell.Binding?.Color ?? "primary");

        return cell.OffColor is null or "default" ? Palette.Grey : Palette.Of(cell.OffColor);
    }

    private static void Guard(SwitchSide side, bool isArmed)
    {
        side.HasStripes = !isArmed;

        if (!isArmed)
            return;

        side.Text = Catalog.T("Sicher?");
        Paint(side, Palette.Red);
    }

    private static void Paint(SwitchSide side, Color tone) =>
        (side.Top, side.Bottom, side.Border, side.Light, side.TextColor) =
        (Palette.Mix(tone, 0.55), Palette.Mix(tone, 0.28), tone, Palette.Mix(Palette.Foreground, 0.75), Palette.Foreground);

    private (string Text, Color Color) StatusOf(DeckState state, Cell cell)
    {
        if (state.IsArmed(cell))
        {
            IsRefused = true;
            return (Catalog.T("Nochmal tippen"), Palette.Red);
        }

        object? value = state.Value(cell.Binding?.Value);
        bool isMoving = IsOn is null && value is not null;

        // On its way (the landing gear) says more than that the game took it.
        if (_feedback is { } feedback && !(isMoving && feedback.Status == FeedbackStatus.Confirmed))
        {
            IsRefused = feedback is { IsWaiting: false, Status: not FeedbackStatus.Confirmed };
            return FeedbackText.Of(feedback);
        }

        if (Doubt is not null)
            return (Doubt, Palette.Amber);

        if (IsOn is { } isOn)
            return (isOn ? cell.OnText : cell.OffText, Palette.Soft);

        if (HasNoData)
            return (Catalog.T("Keine Daten"), Palette.Soft);

        return (ValueText.Of(value, cell.Binding?.Value), isMoving ? Palette.Amber : Palette.Muted);
    }
}
