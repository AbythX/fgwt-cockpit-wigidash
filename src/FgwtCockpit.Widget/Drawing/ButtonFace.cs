using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>A push button: a raised key with icon, label and the line that says how it is or what became of a tap.</summary>
internal sealed class ButtonFace(Canvas canvas)
{
    /// <summary>How long a hold button holds when the layout does not say.</summary>
    public const int DefaultHoldMs = 1000;

    /// <summary>A key this many times wider than high has its icon beside its label.</summary>
    private const float WideShare = 1.8f;

    /// <summary>Draws a button.</summary>
    /// <param name="state">What to show.</param>
    /// <param name="cell">The button.</param>
    /// <param name="area">Its cell.</param>
    public void Draw(DeckState state, Cell cell, RectangleF area)
    {
        string? hint = state.HintOf(cell);
        bool isLit = cell.IsLit(state.Values);
        DrawKey(cell, area, isLit, hint is not null);

        var tone = isLit ? Palette.Foreground : cell.Color is null or "default" ? Palette.Cyan : Palette.Of(cell.Color);
        var name = isLit && !string.IsNullOrEmpty(cell.ActiveLabel) ? cell.ActiveLabel! : cell.Label;
        var (text, color) = hint is null ? StatusOf(state, cell) : (hint, Palette.Mix(Palette.Muted, 0.75));
        var words = new KeyWords(name, hint is null ? Palette.Foreground : Palette.Mix(Palette.Foreground, 0.55), text, color);

        if (hint is not null)
            tone = Palette.Mix(Palette.Muted, 0.6);

        if (area.Width > area.Height * WideShare)
            DrawBeside(cell.Icon, words, area, tone);
        else
            DrawBelow(cell.Icon, words, area, tone);

        // A small ring: the game tells nothing about this one.
        if (hint is null && !cell.HasNoInput && cell.Binding is null && state.StateNameOf(cell) is null)
            canvas.Circle(new RectangleF(area.Right - 14, area.Top + 7, 7, 7), null, Palette.Muted, 1.5f);
    }

    private static (string Text, Color Color) StatusOf(DeckState state, Cell cell)
    {
        if (state.FeedbackOf(cell) is { } feedback)
            return FeedbackText.Of(feedback);

        if (state.StateNameOf(cell) is { } name)
            return (ValueText.Of(state.Value(name), name), Palette.Soft);

        bool holds = cell.IsHold && Actions.IsHoldable(cell.Action, state.Holdable);

        return holds ? ("Hält " + ValueText.Seconds(cell.HoldMs ?? DefaultHoldMs), Palette.Amber) : ("", Palette.Muted);
    }

    private void DrawKey(Cell cell, RectangleF area, bool isLit, bool isDimmed)
    {
        var tone = Palette.Of(cell.Binding?.Color ?? "primary");

        if (isDimmed)
        {
            canvas.Box(area, Palette.Background, Palette.Background, Palette.Mix(Palette.Edge, 0.6), 1, 8);
        }
        else if (isLit)
        {
            canvas.Glow(area, tone);
            canvas.Key(area, Palette.Mix(tone, 0.5), Palette.Mix(tone, 0.25), tone, 2);
        }
        else
        {
            canvas.Key(area, Palette.KeyTop, Palette.KeyBottom, Palette.Edge);
        }
    }

    /// <summary>The text keeps its size; the icon takes the room that is left.</summary>
    private void DrawBelow(string? icon, KeyWords words, RectangleF area, Color tone)
    {
        float label = canvas.Scaled(area.Height > 120 ? 25 : 20), status = words.Status.Length > 0 ? canvas.Scaled(18) : 0;
        float size = new[] { 46, area.Width * 0.4f, area.Height * 0.36f, Math.Max(14, area.Height - label - status - 12) }.Min();
        float top = area.Top + ((area.Height - size - label - status - 4) / 2);
        canvas.Icon(icon, new RectangleF(area.Left + ((area.Width - size) / 2), top, size, size), tone);
        canvas.Text(words.Label, new RectangleF(area.Left + 5, top + size + 4, area.Width - 10, label), area.Height > 120 ? 18 : 15, isBold: true, words.LabelColor);
        canvas.Text(words.Status, new RectangleF(area.Left + 4, top + size + 4 + label, area.Width - 8, status), 14, isBold: true, words.StatusColor);
    }

    private void DrawBeside(string? icon, KeyWords words, RectangleF area, Color tone)
    {
        const float LabelSize = 18, Space = 13;
        float size = Math.Min(32, area.Height * 0.5f), label = canvas.Scaled(24), status = words.Status.Length > 0 ? canvas.Scaled(18) : 0;
        float width = Math.Min(area.Width - size - Space - 16, Math.Max(canvas.WidthOf(words.Label, LabelSize), canvas.WidthOf(words.Status, 14)) + 4);
        float left = area.Left + ((area.Width - size - Space - width) / 2), top = area.Top + ((area.Height - label - status) / 2);
        canvas.Icon(icon, new RectangleF(left, area.Top + ((area.Height - size) / 2), size, size), tone);
        canvas.Text(words.Label, new RectangleF(left + size + Space, top, width, label), LabelSize, isBold: true, words.LabelColor, StringAlignment.Near);
        canvas.Text(words.Status, new RectangleF(left + size + Space, top + label, width, status), 14, isBold: true, words.StatusColor, StringAlignment.Near);
    }
}
