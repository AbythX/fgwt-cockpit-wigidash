using System.Globalization;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Editing;

/// <summary>When a cell lights up, and in which colour.</summary>
/// <param name="editor">What the fields change.</param>
/// <param name="fields">Where they are shown.</param>
internal sealed class BindingFields(LayoutEditor editor, FieldList fields)
{
    public void Show(JsonObject cell, LiveView now)
    {
        var binding = cell.Object("binding");
        string name = binding.Text("value") ?? "";
        fields.SearchableChoice("binding", "binding", Options.Values(now, name).Prepend(Options.None), name, editor.Bind);

        if (binding is null)
            return;

        var known = Catalog.Value(name);
        string? op = binding.Text("op");
        bool isNumber = op is "gt" or "lt" || (known is null ? JsonRead.Number(now.Value(name)) is not null : known.Type == "number");
        fields.Choice("op", "op", Options.Texts(isNumber ? Catalog.Ops : Catalog.Ops.Take(4)), op, value => editor.SetBinding("op", value));

        if (op is not ("truthy" or "falsy"))
            ShowCompare(name, binding.Get("compare"), known, isNumber);

        fields.Choice("glow", "glow", Options.Texts(Catalog.Colors), binding.Text("color") ?? "primary", value => editor.SetBinding("color", value));
    }

    private void ShowCompare(string name, object? compare, CatalogValue? known, bool isNumber)
    {
        if (known is { States.Count: > 0 })
        {
            var states = compare is string state ? known.States.Concat([state]) : known.States;
            var options = states.Distinct(StringComparer.Ordinal).Select(state => (state, ValueText.Of(state, name)));
            fields.Choice("compare", "compare", options, compare as string, value => editor.SetBinding("compare", value));
        }
        else if (known?.Type == "boolean")
        {
            fields.Choice("compare", "compare", Options.Texts("true", "false"), compare is true ? "true" : "false", value => editor.SetBinding("compare", value == "true"));
        }
        else
        {
            fields.Input("compare", "compare", Convert.ToString(compare, CultureInfo.CurrentCulture), 64, text => SetCompare(text, isNumber));
        }
    }

    private void SetCompare(string text, bool isNumber)
    {
        if (!isNumber)
            editor.SetBinding("compare", text);
        else if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal number))
            editor.SetBinding("compare", number);
    }
}
