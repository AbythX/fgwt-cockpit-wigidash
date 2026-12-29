using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Widget.Editing;

/// <summary>What a button triggers: a game action or keys, chosen or recorded.</summary>
/// <param name="editor">What the fields change.</param>
/// <param name="fields">Where they are shown.</param>
internal sealed class InputFields(LayoutEditor editor, FieldList fields)
{
    /// <summary>AltGr sends its two keys within this time.</summary>
    private static readonly TimeSpan AltGrTime = TimeSpan.FromMilliseconds(60);

    private DateTime _controlAt;

    /// <summary>Shows the fields.</summary>
    /// <param name="field"><c>input</c>, or <c>activeInput</c> for the one while the button is lit.</param>
    /// <param name="label">The key of its label.</param>
    /// <param name="input">What it is now; null for the same as while it is not lit.</param>
    /// <param name="now">What the Companion offers.</param>
    public void Show(string field, string label, JsonObject? input, LiveView now)
    {
        string[] kinds = field == "activeInput" ? ["same", "none", "action", "keys"] : ["none", "action", "keys"];
        fields.Choice(field, label, Options.Texts(kinds), input.Text("kind") ?? "same", kind => editor.SetInputKind(field, kind));

        switch (input.Text("kind"))
        {
            case "action":
                ShowActions(field, input.Text("action") ?? "", now.Actions);
                break;

            case "keys":
                ShowKeys(field, [.. input.List("keys").OfType<string>()]);
                break;
        }
    }

    private void ShowActions(string field, string chosen, IReadOnlyList<string>? offered)
    {
        List<string> names;

        if (offered is { Count: > 0 })
        {
            names = Sorted(offered.Where(Actions.IsAllowed));
        }
        else
        {
            names = Sorted(Actions.All.Select(action => action.Name));
            fields.Note(Catalog.T("Liste aus StarDeck von Cloud Imperium Games (Stand 18.12.2026). Läuft Star Citizen und sind Spielaktionen in der Companion App erlaubt, stehen hier die, die das Spiel wirklich anbietet."));
        }

        if (chosen.Length > 0 && !names.Contains(chosen))
        {
            fields.Note(Catalog.T("unavailable"));
            names.Insert(0, chosen);
        }

        fields.SearchableChoice(
            field + "-action", "action", names.Select(name => (name, Actions.Describe(name))).Prepend(Options.None), chosen, name => editor.SetAction(field, name));
    }

    private void ShowKeys(string field, IReadOnlyList<string> keys)
    {
        fields.Buttons(keys.Select(key => ("key-" + key, key + " ×", true, (Action)(() => editor.RemoveKey(field, key)))));

        if (keys.Count >= CellRules.MaxKeys)
            return;

        var record = new TextBox { IsReadOnly = true, Text = Catalog.T("record"), Tag = RecorderOf(field), Padding = new Thickness(6), Foreground = EditorBrushes.Quiet };
        record.PreviewKeyDown += (_, e) => Record(field, e);
        fields.Add(record);
        fields.SearchableChoice(field + "-keys", "keys", Catalog.Keys.Select(key => (key, key)).Prepend(Options.None), "", key => editor.AddKey(field, key));
    }

    /// <summary>Actions in the order of the text the list shows: by group, then by name.</summary>
    private static List<string> Sorted(IEnumerable<string> actions) => [.. actions.OrderBy(Actions.Describe, StringComparer.CurrentCulture)];

    private static string RecorderOf(string field) => field + "-record";

    private void Record(string field, KeyEventArgs e)
    {
        string? name = PhysicalKeys.NameOf(e);

        // Tab leaves the field.
        if (name == "Tab")
            return;

        e.Handled = true;

        if (e.IsRepeat || name is null)
            return;

        // AltGr arrives as left Ctrl and right Alt at once; only the key that was pressed is kept.
        if (name == "AltRight" && DateTime.UtcNow - _controlAt < AltGrTime)
            editor.RemoveKey(field, "ControlLeft");

        if (name == "ControlLeft" && !(editor.Cell?.Object(field)).List("keys").Contains(name))
            _controlAt = DateTime.UtcNow;

        editor.AddKey(field, name);
        fields.Rebuild();

        // The field was made anew: the next key of the combination goes there.
        fields.Panel.Children.OfType<TextBox>().FirstOrDefault(box => Equals(box.Tag, RecorderOf(field)))?.Focus();
    }
}
