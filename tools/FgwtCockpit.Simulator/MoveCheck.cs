using System.IO;
using System.Windows.Input;
using FgwtCockpit.Widget;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Editing;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Simulator;

/// <summary>Moves cells in the editor, onto others too, and takes it back.</summary>
internal static class MoveCheck
{
    private const int Flight = 1;

    public static void Run(CockpitInstance instance, Report report, string folder)
    {
        CheckSizes(report);
        CheckMany(report);

        using var editor = new EditorDriver(instance);
        editor.Editor.SelectPage(Flight);
        editor.Refresh();
        string before = JsonText.Write(editor.Editor.Draft);
        report.Verify("nothing to undo at first", !editor.IsOn("undo") && !editor.IsOn("redo") && !editor.IsOn("delete-cell"));

        Drag(editor, (2, 3), (7, 4), isDropped: false);
        editor.Picture(Path.Combine(folder, "editor-drag.png"));
        report.Verify("while dragging: the layout is as it was", JsonText.Write(editor.Editor.Draft) == before);
        report.Verify("Escape leaves the cell where it was", editor.Window.Press(Key.Escape, ModifierKeys.None) && JsonText.Write(editor.Editor.Draft) == before && !editor.IsOn("undo"));

        Drag(editor, (2, 3), (7, 4));
        report.Verify("dragged onto another: they switch places", LabelAt(editor, 7, 4) == "Kopplung" && LabelAt(editor, 2, 3) == "Landeanfrage");
        Drag(editor, (0, 3), (4, 3));
        report.Verify("a tall one switches with two: " + LabelAt(editor, 4, 3), LabelAt(editor, 4, 3) == "Flugmodus" && LabelAt(editor, 0, 3) == "VTOL" && LabelAt(editor, 0, 4) == "Stabilität");
        editor.Picture(Path.Combine(folder, "editor-moved.png"));
        CheckHistory(editor, report, before);
        CheckDelete(editor, report);
        report.Verify("a layout with moved cells is valid", LayoutRules.ProblemsOf(editor.Editor.Draft).Count == 0);
    }

    private static void CheckHistory(EditorDriver editor, Report report, string before)
    {
        string after = JsonText.Write(editor.Editor.Draft);
        editor.Click("undo");
        editor.Window.Press(Key.Z, ModifierKeys.Control);
        report.Verify("undo, twice: as at first, and not to be saved", JsonText.Write(editor.Editor.Draft) == before && !editor.Editor.IsDirty && !editor.IsOn("undo"));
        editor.Click("redo");
        editor.Window.Press(Key.Z, ModifierKeys.Control | ModifierKeys.Shift);
        report.Verify("redo, twice: as moved", JsonText.Write(editor.Editor.Draft) == after && !editor.IsOn("redo"));

        editor.ClickPlace(3, 3);
        editor.Type("label", "G");
        editor.Type("label", "G-Schutz");
        editor.Click("undo");
        report.Verify("a word is one step", LabelAt(editor, 3, 3) == "G-Safe" && editor.Cell.Text("label") == "G-Safe");
        editor.Click("right");
        report.Verify("a new change: nothing to redo", !editor.IsOn("redo"));
    }

    private static void CheckDelete(EditorDriver editor, Report report)
    {
        int cells = editor.Editor.Cells.Length;
        editor.ClickPlace(6, 3);
        report.Verify("Delete takes the cell away", editor.Window.Press(Key.Delete, ModifierKeys.None) && editor.Editor.Cells.Length == cells - 1 && LabelAt(editor, 6, 3) is null);
        report.Verify("without a cell it does nothing", !editor.Window.Press(Key.Delete, ModifierKeys.None) && editor.Editor.Cells.Length == cells - 1);
        editor.Click("undo");
        report.Verify("undo brings it back", editor.Editor.Cells.Length == cells && LabelAt(editor, 6, 3) is not null);
        int pages = editor.Editor.Pages.Length;
        editor.Editor.DeletePage();
        editor.Window.Press(Key.Z, ModifierKeys.Control);
        report.Verify("a deleted page comes back too", editor.Editor.Pages.Length == pages && editor.Editor.PageIndex == Flight);
    }

    /// <summary>Cells of different sizes on small pages.</summary>
    private static void CheckSizes(Report report)
    {
        report.Verify("a free place: only the cell moves", Moved("AB./...", "A", 2, 1) == ".B./..A");
        report.Verify("onto one of the same size: they switch", Moved("ABC", "A", 2, 0) == "CBA");
        report.Verify("a small one onto a wide one: they switch", Moved("ABBC", "A", 1, 0) == "BBAC" && Moved("ABBC", "A", 2, 0) == "BBAC");
        report.Verify("a wide one, one step on", Moved("AAB", "A", 1, 0) == "BAA");
        report.Verify("a small one onto a wide one, with a neighbour: blocks switch", Moved("AC/BB", "A", 0, 1) == "BB/AC");
        report.Verify("a wide one onto two small ones", Moved("AA/BC", "A", 0, 1) == "BC/AA");
        report.Verify("a large one onto two small ones: they go where it was", Moved("ABB/CBB", "B", 0, 0) == "BBA/BBC" && Moved("AAB/CCB", "B", 0, 0) == "BAA/BCC");
        report.Verify("no way: refused", Moved("AAB/CDB", "A", 1, 0) is null);
        report.Verify("beyond the edge: as far as it goes", Moved("AB.", "A", 9, 9) == ".BA");
    }

    /// <summary>Random moves: always a valid page with the same cells.</summary>
    private static void CheckMany(Report report)
    {
        var random = new Random(610);
        var editor = new LayoutEditor(Catalog.Starter());
        int wrong = 0, moved = 0;

        for (int i = 0; i < 3000; i++)
        {
            editor.SelectPage(random.Next(editor.Pages.Length));
            string cells = CellsOf(editor);
            editor.SelectCell(editor.Cells[random.Next(editor.Cells.Length)].Text("id"));
            string before = JsonText.Write(editor.Page);
            editor.PlaceCell(random.Next(9), random.Next(7));
            moved += JsonText.Write(editor.Page) == before ? 0 : 1;
            wrong += LayoutRules.HasValidGrid(editor.Page) && CellsOf(editor) == cells ? 0 : 1;
        }

        report.Verify($"3000 random moves, {moved} of them possible: nothing lost, nothing on top of another", wrong == 0 && moved > 0);
    }

    private static string CellsOf(LayoutEditor editor) =>
        string.Join(";", editor.Cells.Select(cell => cell.Text("id") + cell.Int("w") + "x" + cell.Int("h")).OrderBy(text => text, StringComparer.Ordinal));

    /// <summary>Moves a cell on a page written as rows of letters; the same letters are one cell.</summary>
    private static string? Moved(string page, string id, int x, int y)
    {
        string[] rows = page.Split('/');
        var places = from row in Enumerable.Range(0, rows.Length)
                     from column in Enumerable.Range(0, rows[0].Length)
                     where rows[row][column] != '.'
                     group (column, row) by rows[row][column] into cell
                     select new JsonObject(StringComparer.Ordinal)
                     {
                         ["id"] = cell.Key.ToString(),
                         ["x"] = cell.Min(place => place.column),
                         ["y"] = cell.Min(place => place.row),
                         ["w"] = cell.Max(place => place.column) - cell.Min(place => place.column) + 1,
                         ["h"] = cell.Max(place => place.row) - cell.Min(place => place.row) + 1,
                     };
        JsonObject[] cells = [.. places];
        var json = new JsonObject(StringComparer.Ordinal) { ["cols"] = rows[0].Length, ["rows"] = rows.Length, ["cells"] = cells.ToArray<object?>() };

        if (new Placement(json, cells.Single(cell => cell.Text("id") == id)).To(x, y) is not { } moved)
            return null;

        foreach (var spot in moved)
        {
            var cell = cells.Single(known => known.Text("id") == spot.Id);
            (cell["x"], cell["y"]) = (spot.X, spot.Y);
        }

        return string.Join("/", Enumerable.Range(0, rows.Length).Select(row => string.Concat(Enumerable.Range(0, rows[0].Length).Select(column =>
            cells.FirstOrDefault(cell => IsAt(cell, column, row)).Text("id") ?? "."))));
    }

    private static void Drag(EditorDriver editor, (int X, int Y) from, (int X, int Y) to, bool isDropped = true)
    {
        var draft = editor.Editor.Draft;
        var (start, end) = (PanelPlaces.Cell(draft, Flight, from.X, from.Y), PanelPlaces.Cell(draft, Flight, to.X, to.Y));
        editor.Window.PanelDrag(new(start.X, start.Y), new(end.X, end.Y), isDropped);
    }

    private static string? LabelAt(EditorDriver editor, int x, int y) => editor.Editor.Cells.FirstOrDefault(cell => IsAt(cell, x, y)).Text("label");

    private static bool IsAt(JsonObject cell, int x, int y) =>
        x >= cell.Int("x") && x < cell.Int("x") + cell.Int("w") && y >= cell.Int("y") && y < cell.Int("y") + cell.Int("h");
}
