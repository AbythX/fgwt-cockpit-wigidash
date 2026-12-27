using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Catalogs;

/// <summary>
/// What the editor offers besides the actions, and its German texts. Generated from the FGWT website
/// (tools/generate-catalog.mjs), so both editors offer the same.
/// </summary>
internal static class Catalog
{
    private static readonly JsonObject Source = Resource.Json("catalog.json");

    private static readonly JsonObject Texts = Resource.Json("texts.json");

    public static IReadOnlyList<string> Colors { get; } = ["default", "primary", "blue", "green", "yellow", "orange", "red", "purple"];

    /// <summary>Gets the conditions of a binding; the last two are for numbers only.</summary>
    public static IReadOnlyList<string> Ops { get; } = ["truthy", "falsy", "eq", "ne", "gt", "lt"];

    public static IReadOnlyList<string> Widgets { get; } =
    [
        "vitals", "vehicle", "location", "warnings", "clock", "flight", "shields", "reserves", "vitalRings", "body", "environment", "contract",
    ];

    public static IReadOnlyList<string> Keys { get; } = [.. Source.List("keys").OfType<string>()];

    public static IReadOnlyList<CatalogValue> Values { get; } =
    [
        .. Source.Objects("values").Select(value =>
            new CatalogValue(value.Text("name") ?? "", value.Text("type"), value.Text("unit"), [.. value.List("states").OfType<string>()])),
    ];

    /// <summary>The layout a new cockpit starts with.</summary>
    /// <returns>A copy of its own.</returns>
    public static JsonObject Starter() => JsonText.Clone(Source.Object("starter")!);

    public static CatalogValue? Value(string? name) => Values.FirstOrDefault(value => value.Name == name);

    /// <summary>The website's German text.</summary>
    /// <param name="key">Its key.</param>
    /// <returns>The text; the key itself when there is none.</returns>
    public static string T(string key) => Texts.Text(key) ?? key;

    public static bool HasText(string? key) => key is not null && Texts.ContainsKey(key);
}
