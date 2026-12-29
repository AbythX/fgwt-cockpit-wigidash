using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Layouts;

/// <summary>Takes a layout along to another language.</summary>
internal static class LayoutWords
{
    private static readonly string[] CellTexts = ["label", "onText", "offText"];

    /// <summary>Changes the words that are still those of the starter layout, and leaves what the player wrote.</summary>
    /// <param name="layout">The layout; it is changed.</param>
    /// <param name="before">The starter layout in the language so far.</param>
    /// <param name="after">The starter layout in the new language.</param>
    public static void Follow(JsonObject layout, JsonObject before, JsonObject after)
    {
        foreach (var (page, old, now) in Same(layout.Objects("pages"), before.Objects("pages"), after.Objects("pages")))
        {
            Change(page, old, now, "name");

            foreach (var (cell, oldCell, nowCell) in Same(page.Objects("cells"), old.Objects("cells"), now.Objects("cells")))
            {
                foreach (string text in CellTexts)
                    Change(cell, oldCell, nowCell, text);
            }
        }
    }

    /// <summary>The parts with one id in all three; the starter layouts differ in nothing but words.</summary>
    private static IEnumerable<(JsonObject Item, JsonObject Before, JsonObject After)> Same(JsonObject[] items, JsonObject[] before, JsonObject[] after) =>
        from item in items
        let at = Array.FindIndex(before, known => known.Text("id") == item.Text("id"))
        where at >= 0
        select (item, before[at], after[at]);

    private static void Change(JsonObject item, JsonObject before, JsonObject after, string field)
    {
        if (item.Text(field) is { } text && text == before.Text(field))
            item[field] = after.Text(field);
    }
}
