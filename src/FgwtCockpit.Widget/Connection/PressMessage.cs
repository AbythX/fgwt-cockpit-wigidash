using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Connection;

/// <summary>The message a tap on a button becomes.</summary>
internal static class PressMessage
{
    /// <summary>
    /// A press. WigiDash reports a finished touch, not finger down and up, so a hold button becomes one press of a set
    /// length.
    /// </summary>
    /// <param name="id">The id the app answers with.</param>
    /// <param name="cell">The button.</param>
    /// <param name="state">The state it was tapped in: a lit button may send something else.</param>
    /// <returns>The message.</returns>
    public static JsonObject Of(string id, Cell cell, DeckState state, bool? target = null)
    {
        var input = target is { } isOn ? cell.InputOf(isOn) : cell.InputFor(state.Values);
        var message = new JsonObject(StringComparer.Ordinal) { ["type"] = "deck.press", ["id"] = id, ["input"] = input };

        // The game refuses a hold time for an action that cannot be held (opening doors): that is a tap then.
        bool isHoldable = input.Text("kind") != "action" || Actions.IsHoldable(input.Text("action"), state.Holdable);
        int? hold = cell.HoldMs ?? (cell.IsHold ? ButtonFace.DefaultHoldMs : null);

        if (isHoldable && hold is not null)
            message["holdMs"] = hold;

        return message;
    }
}
