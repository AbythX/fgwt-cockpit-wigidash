using System.Globalization;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Widget.Editing;

/// <summary>What the editor's lists offer: each value with its text.</summary>
internal static class Options
{
    public static readonly (string Value, string Text) None = ("", "—");

    /// <summary>The columns or rows a page or a cell may have.</summary>
    public static IEnumerable<(string Value, string Text)> Sizes { get; } =
        [.. Enumerable.Range(1, LayoutRules.MaxGrid).Select(size => (TextOf(size), TextOf(size)))];

    public static IEnumerable<(string Value, string Text)> Texts(params IEnumerable<string> keys) => keys.Select(key => (key, Catalog.T(key)));

    /// <summary>The known values and whatever else the Companion sends, by name, each with what it says now.</summary>
    public static IEnumerable<(string Value, string Text)> Values(LiveView now, string? chosen)
    {
        var names = Catalog.Values.Select(value => value.Name).Concat(now.Values.Keys);

        if (!string.IsNullOrEmpty(chosen))
            names = names.Concat([chosen!]);

        return names.Distinct(StringComparer.Ordinal).OrderBy(name => name, StringComparer.OrdinalIgnoreCase).Select(name => (name, now.Value(name) is { } value ? $"{name}  =  {ValueText.Of(value, name)}" : name));
    }

    /// <summary>Whether a value is a number, by the catalog or by what it is now.</summary>
    public static bool IsNumber(string name, LiveView now) =>
        Catalog.Value(name) is { } known ? known.Type == "number" : JsonRead.Number(now.Value(name)) is not null;

    public static string TextOf(int number) => number.ToString(CultureInfo.InvariantCulture);

    public static int NumberOf(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    /// <summary>A text field's content; null for an empty one, which takes the field out of the layout.</summary>
    public static string? TextOrNone(string text) => text.Length == 0 ? null : text;
}
