using System.Web.Script.Serialization;

namespace FgwtCockpit.Widget.Json;

/// <summary>JSON text and objects, with the size a layout may have.</summary>
internal static class JsonText
{
    public const int MaxLayoutBytes = 256 * 1024;

    private const int MaxLength = 4 * 1024 * 1024;

    // Not safe to share between threads.
    private static JavaScriptSerializer Serializer => new() { MaxJsonLength = MaxLength };

    public static string Write(object value) => Serializer.Serialize(value);

    /// <summary>Reads an object.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The object; null when the text is not one.</returns>
    public static JsonObject? Read(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return null;

        try
        {
            return Serializer.DeserializeObject(text) as JsonObject;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    public static JsonObject Clone(JsonObject value) => Read(Write(value))!;
}
