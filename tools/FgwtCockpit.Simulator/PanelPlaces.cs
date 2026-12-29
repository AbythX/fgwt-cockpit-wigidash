using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Simulator;

/// <summary>Where a layout's tabs and cells are on the panel, as the widget itself has them.</summary>
internal static class PanelPlaces
{
    private const int Step = 6;

    private static readonly Size Panel = new(1016, 592);

    /// <summary>The middle of a place in a page's grid.</summary>
    public static Point Cell(JsonObject layout, int page, int column, int row)
    {
        using var renderer = new DeckRenderer(Panel);
        var bounds = renderer.BoundsOf(new Layout(layout).Pages[page], column, row);

        return new Point((int)(bounds.Left + (bounds.Width / 2)), (int)(bounds.Top + (bounds.Height / 2)));
    }

    /// <summary>A cell of the starter layout, by its page and its German label, whatever language the panel speaks.</summary>
    public static RectangleF CellOf(string page, string label)
    {
        using var renderer = new DeckRenderer(Panel);
        var shown = new Layout(Resource.Json("starter.json")).Pages.Single(known => known.Id == page);
        var cell = shown.Cells.Single(known => known.Label == label && !(known.Kind == "widget"));

        return renderer.BoundsOf(shown, cell.X, cell.Y, cell.W, cell.H);
    }

    /// <summary>Clicks the middle of a place in the editor's shown page.</summary>
    public static void ClickPlace(this EditorDriver editor, int column, int row)
    {
        var place = Cell(editor.Editor.Draft, editor.Editor.PageIndex, column, row);
        editor.ClickPanel(place.X, place.Y);
    }

    /// <summary>A point on a page's tab.</summary>
    public static Point Tab(JsonObject layout, int page)
    {
        using var renderer = new DeckRenderer(Panel);
        var state = DeckState.Preview(new Layout(layout));
        var points = from y in Enumerable.Range(1, (Panel.Height / Step) - 1)
                     from x in Enumerable.Range(1, (Panel.Width / Step) - 1)
                     select new Point(x * Step, y * Step);

        return points.First(point => renderer.TabAt(state, point.X, point.Y) == page);
    }
}
