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

    /// <summary>Gets the side the game reports, or the one for off where it does not say.</summary>
    public SwitchSide Now => IsOn == true ? On : Off;

    /// <summary>Gets the edge of a small switch.</summary>
    public Color SlotBorder => _feedback?.IsWaiting == true ? Palette.Yellow : Palette.SwitchEdge;

    /// <summary>Gets the word inside a small switch.</summary>
    public string SlotText => _feedback switch
    {
        { IsWaiting: true } => Catalog.T("Sendet"),
        { Status: FeedbackStatus.Confirmed } => "OK",
        _ => Now.Text,
    };

    public Color SlotColor => _feedback switch
    {
        { IsWaiting: true } => Palette.Yellow,
        { Status: FeedbackStatus.Confirmed } => Palette.Green,
        _ => Now.Tone,
    };

    private SwitchSide SideOf(DeckState state, Cell cell, bool isOn)
    {
        var tone = ToneOf(cell, isOn);
        var side = new SwitchSide
        {
            Text = isOn ? cell.OnText : cell.OffText,
            IsOn = isOn,
            IsLit = !IsDimmed && IsOn == isOn,
            IsDimmed = IsDimmed,
            IsUnknown = HasNoData,
            Tone = Doubt is null ? tone : Palette.Mix(tone, 0.6),
        };
        side.IsWaiting = _feedback is { IsWaiting: true } && _feedback.Target == isOn && !side.IsLit;

        if (IsDimmed || side.IsLit || !cell.IsGuarded(isOn))
            return side;

        if (state.IsArmed(cell))
            (side.IsArmed, side.Text, side.Tone) = (true, Catalog.T("Sicher?"), Palette.Red);

        // Amber has no red for the open cover, so its stripes stay.
        side.HasCover = !side.IsArmed || Palette.Design == Design.Amber;

        return side;
    }

    private static Color ToneOf(Cell cell, bool isOn) =>
        isOn ? Palette.Of(cell.Binding?.Color ?? "primary") : Palette.Of(cell.OffColor);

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
            return (Doubt, Palette.Yellow);

        if (IsOn is { } isOn)
            return (isOn ? cell.OnText : cell.OffText, Palette.Soft);

        if (HasNoData)
            return (Catalog.T("Keine Daten"), Palette.Soft);

        return (ValueText.Of(value, cell.Binding?.Value), isMoving ? Palette.Yellow : Palette.Muted);
    }
}
