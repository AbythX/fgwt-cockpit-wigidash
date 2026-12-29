using System.Globalization;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Widget.Editing;

/// <summary>The fields of a cell, those of the website's Properties.tsx.</summary>
/// <param name="editor">What they change.</param>
/// <param name="fields">Where they are shown.</param>
/// <param name="icons">The icons to choose from.</param>
internal sealed class CellFields(LayoutEditor editor, FieldList fields, IconPicker icons)
{
    private readonly InputFields _inputs = new(editor, fields);

    private readonly SwitchFields _switch = new(editor, fields);

    public void Show(JsonObject cell, LiveView now)
    {
        string? kind = cell.Text("kind");
        fields.Heading(Catalog.T("properties"));
        fields.Input("label", "label", cell.Text("label"), 32, text => editor.SetCell("label", text));
        icons.Show(cell.Text("icon"), name => editor.SetCell("icon", name));
        fields.Choice("kind", "kind", Options.Texts("button", "value", "widget"), kind, editor.ChangeKind);
        fields.Choice("color", "color", Options.Texts(Catalog.Colors), cell.Text("color") ?? "default", value => editor.SetCell("color", value));
        ShowPlace(cell);

        switch (kind)
        {
            case "button":
                ShowButton(cell, now);
                break;

            case "value":
                fields.SearchableChoice("value", "value", Options.Values(now, cell.Text("value")), cell.Text("value"), editor.SetValue);
                fields.Input("unit", "unit", cell.Text("unit"), 12, text => editor.SetCell("unit", Options.TextOrNone(text)));
                new BindingFields(editor, fields).Show(cell, now);
                break;

            default:
                fields.Choice("widget", "widget", Options.Texts(Catalog.Widgets), cell.Text("widget"), value => editor.SetCell("widget", value));
                break;
        }

        fields.Buttons([("copy", Catalog.T("copy"), editor.PlaceForCopy is not null, editor.CopyCell), ("delete", Catalog.T("delete"), true, editor.DeleteCell)]);
    }

    private void ShowPlace(JsonObject cell)
    {
        fields.Choice("w", "w", Options.Sizes, Options.TextOf(cell.Int("w")), value => editor.SetCell("w", Options.NumberOf(value)));
        fields.Choice("h", "h", Options.Sizes, Options.TextOf(cell.Int("h")), value => editor.SetCell("h", Options.NumberOf(value)));
        fields.Buttons([Move("left", "←", -1, 0), Move("up", "↑", 0, -1), Move("down", "↓", 0, 1), Move("right", "→", 1, 0)]);
    }

    private (string Tag, string Text, bool IsEnabled, Action Run) Move(string tag, string text, int dx, int dy) =>
        (tag, text, editor.CanMoveCell(dx, dy), () => editor.MoveCell(dx, dy));

    private void ShowButton(JsonObject cell, LiveView now)
    {
        bool isSwitch = SwitchFields.IsSwitch(cell);
        _switch.ShowFace(cell);
        fields.SearchableChoice(
            "state", "state", Options.Values(now, cell.Text("state")).Prepend(Options.None), cell.Text("state") ?? "", value => editor.SetCell("state", Options.TextOrNone(value)));
        _inputs.Show("input", isSwitch ? "onInput" : "input", cell.Object("input"), now);
        ShowMode(cell, now);
        fields.Choice(
            "needs", "needs", [("", Catalog.T("needsAuto")), .. Needs.All.Select(need => (need, Catalog.T("needs-" + need)))], cell.Text("needs") ?? "", value => editor.SetCell("needs", Options.TextOrNone(value)));
        new BindingFields(editor, fields).Show(cell, now);

        if (cell.Object("binding") is null)
        {
            _switch.Show(cell, now);
            return;
        }

        if (!isSwitch)
            fields.Input("activeLabel", "activeLabel", cell.Text("activeLabel"), 32, text => editor.SetCell("activeLabel", Options.TextOrNone(text)));

        _inputs.Show("activeInput", isSwitch ? "offInput" : "activeInput", cell.Object("activeInput"), now);
        _switch.Show(cell, now);
    }

    private void ShowMode(JsonObject cell, LiveView now)
    {
        string? mode = cell.Text("mode");
        var input = cell.Object("input");
        fields.Choice("mode", "mode", Options.Texts("tap", "hold"), mode, editor.SetMode);

        if (mode == "tap")
            fields.Input("holdMs", "duration", Convert.ToString(cell.Get("holdMs"), CultureInfo.InvariantCulture), 4, SetHoldTime);

        if (input.Text("kind") == "action" && !Actions.IsHoldable(input.Text("action"), now.Holdable))
            fields.Note(Catalog.T("Das Spiel nimmt für diese Aktion keine Haltedauer an; ein Tipp löst sie einmal aus."));
        else if (mode == "hold")
            fields.Note(Catalog.T("Auf dem WigiDash hält ein Tipp die Eingabe 1 Sekunde. Für eine andere Dauer: „Tippen“ mit Haltedauer."));
    }

    private void SetHoldTime(string text)
    {
        if (text.Length == 0)
            editor.SetCell("holdMs", null);
        else if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int time))
            editor.SetCell("holdMs", Math.Min(CellRules.MaxHoldMs, time));
    }
}
