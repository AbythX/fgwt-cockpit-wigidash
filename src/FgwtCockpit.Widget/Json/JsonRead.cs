using System.Globalization;

namespace FgwtCockpit.Widget.Json;

/// <summary>Reads JSON objects; a missing field or one of another type is null, never an exception.</summary>
internal static class JsonRead
{
    public static object? Get(this JsonObject? json, string key) => json is not null && json.TryGetValue(key, out object? value) ? value : null;

    public static string? Text(this JsonObject? json, string key) => json.Get(key) as string;

    public static JsonObject? Object(this JsonObject? json, string key) => json.Get(key) as JsonObject;

    public static bool Flag(this JsonObject? json, string key) => json.Get(key) is true;

    public static object?[] List(this JsonObject? json, string key) => json.Get(key) as object?[] ?? [];

    /// <summary>The objects of a list; anything else in it is passed over.</summary>
    public static JsonObject[] Objects(this JsonObject? json, string key) => [.. json.List(key).OfType<JsonObject>()];

    /// <summary>A whole number; -1 when there is none.</summary>
    public static int Int(this JsonObject? json, string key) => json.Get(key) is int number ? number : -1;

    public static double? Number(object? value) =>
        value is int or long or decimal or double ? Convert.ToDouble(value, CultureInfo.InvariantCulture) : null;
}
