using FgwtCockpit.Widget.Catalogs;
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

        string? op = binding.Text("op");
        bool isNumber = op is "gt" or "lt" || Options.IsNumber(name, now);
        fields.Choice("op", "op", Options.Texts(isNumber ? Catalog.Ops : Catalog.Ops.Take(4)), op, value => editor.SetBinding("op", value));

        if (op is not ("truthy" or "falsy"))
            new CompareField(fields, "compare", value => editor.SetBinding("compare", value!)).Show(name, binding.Get("compare"), isNumber);

        fields.Choice("glow", "glow", Options.Texts(Catalog.Colors), binding.Text("color") ?? "primary", value => editor.SetBinding("color", value));
    }
}
