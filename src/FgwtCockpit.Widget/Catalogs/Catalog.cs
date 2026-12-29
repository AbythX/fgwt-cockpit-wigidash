using System.Text.RegularExpressions;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Catalogs;

/// <summary>
/// What the editor offers besides the actions, and its German texts. Generated from the FGWT website
/// (tools/generate-catalog.mjs), so both editors offer the same; the fields of the whole telemetry frame come from
/// StarDeck's schema (Copyright Cloud Imperium Games, see THIRD-PARTY-NOTICES.md; tools/generate-frame.mjs).
/// </summary>
internal static class Catalog
{
    private static readonly JsonObject Source = Resource.Json("catalog.json");

    private static readonly JsonObject Texts = Resource.Json("texts.json");

    /// <summary>The texts of what only this widget has.</summary>
    private static readonly JsonObject OwnTexts = Resource.Json("own-texts.json");

    private static readonly Regex ListIndex = new(@"\.[0-9]+(?=\.|\z)", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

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
    /// <returns>A copy of its own.</returns>
    public static JsonObject Starter() => Resource.Json("starter.json");

    /// <summary>What is known of a value. The catalog has the first entry of each list; the others are like it.</summary>
    public static CatalogValue? Value(string? name) =>
        name is not null && (ByName.TryGetValue(name, out var value) || ByName.TryGetValue(ListIndex.Replace(name, ".0"), out value)) ? value : null;

    /// <summary>The German text: the website's, or this widget's own.</summary>
    /// <param name="key">Its key.</param>
    /// <returns>The text; the key itself when there is none.</returns>
    public static string T(string key) => Texts.Text(key) ?? OwnTexts.Text(key) ?? key;

    public static bool HasText(string? key) => key is not null && (Texts.ContainsKey(key) || OwnTexts.ContainsKey(key));

    private static IEnumerable<CatalogValue> ValuesOf(JsonObject source) => source.Objects("values").Select(value =>
        new CatalogValue(value.Text("name") ?? "", value.Text("type"), value.Text("unit"), [.. value.List("states").OfType<string>()]));
}
