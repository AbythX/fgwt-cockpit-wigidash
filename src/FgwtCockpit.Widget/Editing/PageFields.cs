using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Editing;

/// <summary>The fields of a page.</summary>
/// <param name="editor">What they change.</param>
/// <param name="fields">Where they are shown.</param>
/// <param name="icons">The icons to choose from.</param>
/// <param name="confirm">Asks before something is deleted.</param>
internal sealed class PageFields(LayoutEditor editor, FieldList fields, IconPicker icons, Func<string, bool> confirm)
{
    public void Show()
    {
        var page = editor.Page;
        fields.Heading(Catalog.T("page"));
        fields.Input("name", "name", page.Text("name"), 32, text => editor.SetPage("name", text));
        icons.Show(page.Text("icon"), name => editor.SetPage("icon", name));
        fields.Choice("cols", "cols", Options.Sizes, Options.TextOf(page.Int("cols")), value => editor.SetPage("cols", Options.NumberOf(value)));
        fields.Choice("rows", "rows", Options.Sizes, Options.TextOf(page.Int("rows")), value => editor.SetPage("rows", Options.NumberOf(value)));
        fields.Buttons(
        [
            ("page-left", "← " + Catalog.T("page"), editor.PageIndex > 0, () => editor.MovePage(-1)),
            ("page-right", Catalog.T("page") + " →", editor.PageIndex < editor.Pages.Length - 1, () => editor.MovePage(1)),
            ("page-delete", Catalog.T("delete"), editor.Pages.Length > 1, Delete),
        ]);
        fields.Note(Catalog.T("Klicke links auf eine Zelle, um sie zu ändern, oder auf ein freies Feld, um einen Knopf anzulegen. Ziehe eine Zelle, um sie zu verschieben; ist der Platz belegt, tauschen beide."));
    }

    private void Delete()
    {
        if (confirm(Catalog.T("remove")))
            editor.DeletePage();
    }
}
