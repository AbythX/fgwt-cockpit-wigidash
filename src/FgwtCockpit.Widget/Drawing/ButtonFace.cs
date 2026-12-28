using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>What stands on a button: icon, label and the line that says how it is or what became of a tap.</summary>
/// <param name="canvas">Where to draw.</param>
internal sealed class ButtonFace(Canvas canvas)
{
    /// <summary>How long a hold button holds when the layout does not say.</summary>
    public const int DefaultHoldMs = 1000;

    /// <summary>The app's reasons in fewer words than the website's texts, which do not fit under a button.</summary>
    private static readonly Dictionary<string, string> Reasons = new(StringComparer.Ordinal)
    {
        ["game_not_running"] = "Spiel läuft nicht",
        ["game_not_focused"] = "Spiel nicht vorn",
        ["game_actions_disabled"] = "Aktionen aus",
        ["keys_disabled"] = "Tasten aus",
        ["blocked_action"] = "Gesperrt",
    };

    /// <summary>Draws a button's face.</summary>
    /// <param name="state">The state shown.</param>
    /// <param name="cell">The button.</param>
    /// <param name="area">The button's frame.</param>
    /// <param name="hint">Why it cannot be pressed; null when it can.</param>
    /// <param name="tone">The icon's colour.</param>
    public void Draw(DeckState state, Cell cell, RectangleF area, string? hint, Color tone)
    {
        // The text keeps its size; the icon takes the room that is left.
        float label = canvas.Scaled(25), status = canvas.Scaled(20);
        float icon = new[] { 48, area.Width * 0.36f, area.Height * 0.36f, Math.Max(14, area.Height - label - status - 14) }.Min();
        float top = area.Top + ((area.Height - icon - label - status - 5) / 2);
        string name = cell.IsLit(state.Values) && !string.IsNullOrEmpty(cell.ActiveLabel) ? cell.ActiveLabel! : cell.Label;

        canvas.Icon(cell.Icon, new RectangleF(area.Left + ((area.Width - icon) / 2), top, icon, icon), tone);
        canvas.Text(name, new RectangleF(area.Left + 4, top + icon + 5, area.Width - 8, label), 19, isBold: true, hint is null ? Palette.Foreground : Palette.Mix(Palette.Foreground, 0.55));

        var (text, color) = hint is null ? StatusOf(state, cell) : (hint, Palette.Mix(Palette.Muted, 0.75));
        canvas.Text(text, new RectangleF(area.Left + 4, top + icon + 5 + label, area.Width - 8, status), 15, isBold: true, color);
    }

    private static (string Text, Color Color) StatusOf(DeckState state, Cell cell)
    {
        if (state.FeedbackOf(cell) is { } feedback)
            return TextOf(feedback);

        if (state.StateNameOf(cell) is { } name)
            return (ValueText.Of(state.Value(name), name), Palette.Soft);

        bool holds = cell.IsHold && Actions.IsHoldable(cell.Action, state.Holdable);

        return holds ? ("Hält " + ValueText.Seconds(cell.HoldMs ?? DefaultHoldMs), Palette.Amber) : ("", Palette.Muted);
    }

    private static (string Text, Color Color) TextOf(Feedback feedback) => feedback.Status switch
    {
        FeedbackStatus.Sent => ("Gesendet", Palette.Blue),
        FeedbackStatus.Accepted => ("Angenommen", Palette.Blue),
        FeedbackStatus.Confirmed => ("Bestätigt", Palette.Green),
        FeedbackStatus.Unconfirmed => ("Unbestätigt", Palette.Amber),
        FeedbackStatus.Offline => ("Offline", Palette.Red),
        _ => (ReasonOf(feedback.Reason), Palette.Red),
    };

    private static string ReasonOf(string? reason)
    {
        if (reason is null)
            return "Abgelehnt";

        if (Reasons.TryGetValue(reason, out string text))
            return text;

        return Catalog.HasText(reason) ? Catalog.T(reason) : "Abgelehnt";
    }
}
