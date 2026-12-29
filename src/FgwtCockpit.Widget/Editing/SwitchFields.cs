using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Widget.Editing;

/// <summary>What a switch has besides a button's fields: its two sides, and which of them takes a second tap.</summary>
/// <param name="editor">What the fields change.</param>
/// <param name="fields">Where they are shown.</param>
internal sealed class SwitchFields(LayoutEditor editor, FieldList fields)
{
    public static bool IsSwitch(JsonObject cell) => (cell.Text("face") ?? CellFace.Push) != CellFace.Push;

    /// <summary>The choice between a key and the switches.</summary>
    public void ShowFace(JsonObject cell)
    {
        fields.Choice("face", "face", Options.Texts(CellFace.All), cell.Text("face") ?? CellFace.Push, editor.SetFace);

        if (IsSwitch(cell) && cell.Object("binding") is null)
            fields.Note(Catalog.T("switchHint"));
    }

    /// <summary>The fields of the two sides; nothing for a key.</summary>
    public void Show(JsonObject cell, LiveView now)
    {
        if (!IsSwitch(cell))
            return;

        fields.Heading(Catalog.T("sides"));

        if (cell.Text("face") == CellFace.Lever)
            fields.Note(Catalog.T("leverHint"));

        Side("onText", cell);
        Side("offText", cell);
        fields.Choice("offColor", "offColor", Options.Texts(Catalog.Colors), cell.Text("offColor") ?? "default", value => editor.SetCell("offColor", value == "default" ? null : value));

        if (cell.Object("binding").Text("value") is { Length: > 0 } name)
        {
            new CompareField(fields, "offCompare", value => editor.SetCell("offCompare", value), isOptional: true).Show(name, cell.Get("offCompare"), Options.IsNumber(name, now));
            fields.Note(Catalog.T("offCompareHint"));
        }

        fields.Choice("guard", "guard", [("", Catalog.T("noGuard")), ("on", Catalog.T("guardOn")), ("off", Catalog.T("guardOff"))], cell.Text("guard") ?? "", value => editor.SetCell("guard", Options.TextOrNone(value)));
    }

    private void Side(string field, JsonObject cell) =>
        fields.Input(field, field, cell.Text(field), CellRules.MaxSideLength, text => editor.SetCell(field, Options.TextOrNone(text)));
}
