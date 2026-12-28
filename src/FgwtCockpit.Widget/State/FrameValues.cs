using System.Globalization;

namespace FgwtCockpit.Widget.State;

/// <summary>
/// A whole telemetry frame as values by name, named as the Companion app names them: <c>telemetry.&lt;path&gt;</c>. A list
/// has its count at its own path and its entries below, from 0 on.
/// </summary>
internal static class FrameValues
{
    /// <summary>Night vision (LAMP), wherever the player sits: the game tells it for a turret and for the ship apart.</summary>
    public const string LightAmplification = "telemetry.lightAmplification";

    private const string Root = "telemetry";

    private const string OfTurret = "telemetry.turret.light_amplification";

    private const string OfShip = "telemetry.vehicle.state.flight.settings.flight_light_amplification";

    /// <summary>The Companion names a field its schema does not know <c>#</c> and its number; that says nothing to anyone.</summary>
    private const char Unknown = '#';

    /// <summary>The values of a frame.</summary>
    /// <param name="frame">The latest of each part; empty when no telemetry comes.</param>
    /// <returns>The values; what the game did not send is not there.</returns>
    public static JsonObject Of(JsonObject frame)
    {
        var values = new JsonObject(StringComparer.Ordinal);
        Add(values, Root, frame);

        // The turret's part comes only while the player operates one, so it counts first.
        if (values.TryGetValue(OfTurret, out object? isOn) || values.TryGetValue(OfShip, out isOn))
            values[LightAmplification] = isOn;

        return values;
    }

    private static void Add(JsonObject values, string path, object? node)
    {
        switch (node)
        {
            case null:
                break;

            case JsonObject fields:
                foreach (var field in fields.Where(field => field.Key.Length > 0 && field.Key[0] != Unknown))
                    Add(values, path + "." + field.Key, field.Value);

                break;

            case object?[] items:
                values[path] = items.Length;

                for (int i = 0; i < items.Length; i++)
                    Add(values, path + "." + i.ToString(CultureInfo.InvariantCulture), items[i]);

                break;

            default:
                values[path] = node;
                break;
        }
    }
}
