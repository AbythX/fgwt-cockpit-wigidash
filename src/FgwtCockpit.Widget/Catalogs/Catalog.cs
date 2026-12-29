using System.Text.RegularExpressions;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Catalogs;

/// <summary>
/// What the editor offers besides the actions, and its texts. Generated from the FGWT website
/// (tools/generate-catalog.mjs), so both editors offer the same; the fields of the whole telemetry frame come from
/// StarDeck's schema (Copyright Cloud Imperium Games, see THIRD-PARTY-NOTICES.md; tools/generate-frame.mjs).
/// </summary>
internal static class Catalog
{
    private static readonly JsonObject Source = Resource.Json("catalog.json");

    private static readonly Regex ListIndex = new(@"\.[0-9]+(?=\.|\z)", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    private static readonly string[] SideTexts = ["onText", "offText"];

    public static IReadOnlyList<string> Colors { get; } = ["default", "primary", "blue", "green", "yellow", "orange", "red", "purple"];

    /// <summary>Gets the conditions of a binding; the last two are for numbers only.</summary>
    public static IReadOnlyList<string> Ops { get; } = ["truthy", "falsy", "eq", "ne", "gt", "lt"];

    public static IReadOnlyList<string> Widgets { get; } =
    [
        "vitals", "vehicle", "location", "warnings", "clock", "flight", "shields", "reserves", "vitalRings", "body", "environment", "contract",
        "flightDisplay", "shipStatus", "landing", "hover", "checklist", "quantum", "weapons", "gforce", "motion", "systems", "connection",
    ];

    public static IReadOnlyList<string> Keys { get; } = [.. Source.List("keys").OfType<string>()];

    public static IReadOnlyList<CatalogValue> Values { get; } =
    [
        .. ValuesOf(Source),
        new CatalogValue(FrameValues.LightAmplification, "boolean", null, []),
        .. ValuesOf(Resource.Json("frame.json")),
    ];

    private static readonly Dictionary<string, CatalogValue> ByName = Values.ToDictionary(value => value.Name, StringComparer.Ordinal);

    /// <summary>The layout a new cockpit starts with; this widget's own, not the website's.</summary>
    /// <returns>A copy of its own, in the language chosen.</returns>
    public static JsonObject Starter()
    {
        var layout = Resource.Json("starter.json");

        foreach (var page in layout.Objects("pages"))
        {
            page["name"] = T(page.Text("name")!);

            foreach (var cell in page.Objects("cells"))
            {
                string label = cell.Text("label")!;

                foreach (string side in SideTexts.Where(cell.ContainsKey))
                    cell[side] = Words.Of(label, cell.Text(side)!);

                cell["label"] = T(label);
            }
        }

        return layout;
    }

    /// <summary>Takes the language kept with the WigiDash profile.</summary>
    /// <param name="language">The language; null when none was chosen yet, then it stays that of Windows.</param>
    /// <param name="hasLayout">Whether there is a layout. One from before there was a choice is German, and so is the rest then.</param>
    public static void Begin(string? language, bool hasLayout)
    {
        if (language is not null || hasLayout)
            Words.Language = language ?? Words.German;
    }

    /// <summary>Changes the language, and with it the words of a layout that are still the starter layout's.</summary>
    /// <param name="language">One of <see cref="Words.Languages"/>.</param>
    /// <param name="layout">The layout; null for none.</param>
    public static void Speak(string language, JsonObject? layout = null)
    {
        var before = Starter();
        Words.Language = language;

        if (layout is not null)
            LayoutWords.Follow(layout, before, Starter());
    }

    /// <summary>What is known of a value. The catalog has the first entry of each list; the others are like it.</summary>
    public static CatalogValue? Value(string? name) =>
        name is not null && (ByName.TryGetValue(name, out var value) || ByName.TryGetValue(ListIndex.Replace(name, ".0"), out value)) ? value : null;

    /// <summary>A text in the language chosen.</summary>
    /// <param name="key">Its key, or its German words.</param>
    /// <returns>The text; the key itself when there is none.</returns>
    public static string T(string key) => Words.Of(key);

    public static bool HasText(string? key) => key is not null && Words.Has(key);

    private static IEnumerable<CatalogValue> ValuesOf(JsonObject source) => source.Objects("values").Select(value =>
        new CatalogValue(value.Text("name") ?? "", value.Text("type"), value.Text("unit"), [.. value.List("states").OfType<string>()]));
}
