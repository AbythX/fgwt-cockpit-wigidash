using System.IO;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Catalogs;

/// <summary>The JSON files inside the widget.</summary>
internal static class Resource
{
    public static JsonObject Json(string name)
    {
        using var stream = typeof(Resource).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"{name} is missing in the widget");
        using var reader = new StreamReader(stream);

        return JsonText.Read(reader.ReadToEnd()) ?? throw new InvalidOperationException($"{name} is not a JSON object");
    }
}
