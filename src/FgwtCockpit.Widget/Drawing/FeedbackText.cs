using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>What became of a tap, in words.</summary>
internal static class FeedbackText
{
    /// <summary>The app's reasons in fewer words than the website's texts, which do not fit under a button.</summary>
    private static readonly Dictionary<string, string> Reasons = new(StringComparer.Ordinal)
    {
        ["game_not_running"] = "Spiel läuft nicht",
        ["game_not_focused"] = "Spiel nicht vorn",
        ["game_actions_disabled"] = "Aktionen aus",
        ["keys_disabled"] = "Tasten aus",
        ["blocked_action"] = "Gesperrt",
    };

    public static (string Text, Color Color) Of(Feedback feedback) => feedback.Status switch
    {
        FeedbackStatus.Sent => (Catalog.T("Gesendet"), Palette.Blue),
        FeedbackStatus.Accepted => (Catalog.T("Angenommen"), Palette.Blue),
        FeedbackStatus.Confirmed => (Catalog.T("Bestätigt"), Palette.Green),
        FeedbackStatus.Unconfirmed => (Catalog.T("Unbestätigt"), Palette.Yellow),
        FeedbackStatus.Offline => ("Offline", Palette.Red),
        _ => (ReasonOf(feedback.Reason), Palette.Red),
    };

    private static string ReasonOf(string? reason)
    {
        if (reason is null)
            return Catalog.T("Abgelehnt");

        if (Reasons.TryGetValue(reason, out string text))
            return Catalog.T(text);

        return Catalog.HasText(reason) ? Catalog.T(reason) : Catalog.T("Abgelehnt");
    }
}
