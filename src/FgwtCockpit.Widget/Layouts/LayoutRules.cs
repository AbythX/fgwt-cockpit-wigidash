using System.Globalization;
using System.Text;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Layouts;

/// <summary>Whether a layout is valid: the rules of the website's <c>deckLayoutSchema</c> (shared/deck/protocol.ts).</summary>
internal static class LayoutRules
{
    public const int MaxPages = 16;

    public const int MaxCells = 96;

    public const int MaxGrid = 12;

    /// <summary>How many problems are told at once.</summary>
    private const int MaxProblems = 10;

    /// <summary>The problems of a layout.</summary>
    /// <param name="layout">The layout; null for something that is no JSON object.</param>
    /// <returns>At most ten; none when it may be saved.</returns>
    public static IReadOnlyList<string> ProblemsOf(JsonObject? layout)
    {
        if (layout is null || layout.Int("version") != 1 || layout.Get("pages") is not object?[] { Length: >= 1 and <= MaxPages } pages)
            return [Catalog.T("invalid")];

        if (Encoding.UTF8.GetByteCount(JsonText.Write(layout)) > JsonText.MaxLayoutBytes)
            return [Catalog.T("large")];

        var problems = pages.SelectMany((page, index) => PageProblemsOf(page as JsonObject, index + 1)).ToList();

        if (HasDoubles(pages.OfType<JsonObject>()))
            problems.Add(Catalog.T("Doppelte Seite"));

        return [.. problems.Take(MaxProblems)];
    }

    /// <summary>The website's <c>validGrid</c>: sizes in range, nothing outside, nothing on top of each other.</summary>
    public static bool HasValidGrid(JsonObject page)
    {
        if (page.Int("cols") is < 1 or > MaxGrid || page.Int("rows") is < 1 or > MaxGrid || page.Get("cells") is not object?[] { Length: <= MaxCells } cells)
            return false;

        return cells.All(item => item is JsonObject cell && cell.Int("w") >= 1 && cell.Int("h") >= 1
            && Fits(page, cell.Int("x"), cell.Int("y"), cell.Int("w"), cell.Int("h"), cell));
    }

    /// <summary>Whether a cell of this size may be at this place.</summary>
    /// <param name="page">The page.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="w">How many columns it takes.</param>
    /// <param name="h">How many rows it takes.</param>
    /// <param name="ignore">The cell itself, when it is on the page already.</param>
    /// <returns>True when it is inside the page and on no other cell.</returns>
    public static bool Fits(JsonObject page, int x, int y, int w, int h, JsonObject? ignore = null)
    {
        bool isInside = x >= 0 && y >= 0 && x + w <= page.Int("cols") && y + h <= page.Int("rows");

        return isInside && !page.Objects("cells").Any(cell => cell != ignore
            && x < cell.Int("x") + cell.Int("w") && cell.Int("x") < x + w && y < cell.Int("y") + cell.Int("h") && cell.Int("y") < y + h);
    }

    /// <summary>The free places for a cell of this size, row by row.</summary>
    public static IEnumerable<(int X, int Y)> Slots(JsonObject page, int w = 1, int h = 1) =>
        from y in Enumerable.Range(0, page.Int("rows"))
        from x in Enumerable.Range(0, page.Int("cols"))
        where Fits(page, x, y, w, h)
        select (x, y);

    private static IEnumerable<string> PageProblemsOf(JsonObject? page, int number)
    {
        string where = $"{Catalog.T("page")} {number}: ";

        if (page is null || !FieldRules.IsId(page.Get("id")) || !FieldRules.IsText(page.Get("name"), 32) || !FieldRules.IsIcon(page.Get("icon")) || !HasValidGrid(page))
        {
            yield return where + Catalog.T("invalid");
            yield break;
        }

        if (string.IsNullOrWhiteSpace(page.Text("name")))
            yield return where + Catalog.T("badName");

        var cells = page.Objects("cells");

        for (int i = 0; i < cells.Length; i++)
        {
            if (CellRules.ProblemOf(cells[i]) is { } problem)
            {
                yield return Catalog.T("issue").Replace("{{page}}", number.ToString(CultureInfo.InvariantCulture))
                    .Replace("{{cell}}", (i + 1).ToString(CultureInfo.InvariantCulture)) + ": " + problem;
            }
        }

        if (HasDoubles(cells))
            yield return where + Catalog.T("doppelte Zelle");
    }

    private static bool HasDoubles(IEnumerable<JsonObject> items) =>
        items.GroupBy(item => item.Text("id"), StringComparer.Ordinal).Any(group => group.Skip(1).Any());
}
