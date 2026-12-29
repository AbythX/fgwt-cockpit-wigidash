using System.Collections.ObjectModel;

namespace FgwtCockpit.Widget.Catalogs;

/// <summary>
/// The values of the whole telemetry frame an instrument shows, by their full names: a frame without a change in them
/// draws nothing anew. The named values (<c>telemetry.speed</c>) always do and are not listed.
/// </summary>
internal static class WidgetValues
{
    private const string Ship = "telemetry.vehicle.state.";

    private const string Force = Ship + "flight.instruments.g_meter.current";

    private const string MostForce = Ship + "flight.instruments.g_meter.max";

    private static readonly ReadOnlyDictionary<string, string[]> ByWidget = new(new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["flightDisplay"] = [Force, MostForce],
        ["gforce"] = [Force, MostForce],
        ["motion"] = [Force],
        ["checklist"] = [Ship + "power.shield_generators"],
        ["systems"] =
        [
            Ship + "power.powerplants", Ship + "power.coolers", Ship + "power.life_support",
            Ship + "power.gravity_generators", Ship + "power.sensors", Ship + "power.shield_emitters",
        ],
        ["quantum"] =
        [
            Ship + "quantum_travel.spool_ratio", Ship + "quantum_travel.calibration_ratio",
            Ship + "quantum_travel.eta_seconds", Ship + "quantum_travel.remaining_distance_m",
        ],
        ["connection"] =
        [
            "telemetry.game.debug.fps", "telemetry.game.debug.network.ping_ms",
            "telemetry.game.debug.server.fps", "telemetry.game.debug.network.packet_loss_percent",
        ],
        ["location"] = ["telemetry.actor.state.location.armistice_zone", "telemetry.actor.state.crime_stat"],
    });

    /// <summary>The frame's values of an instrument.</summary>
    /// <param name="widget">Its name, one of <see cref="Catalog.Widgets"/>.</param>
    public static IReadOnlyList<string> Of(string? widget) => widget is not null && ByWidget.TryGetValue(widget, out string[] names) ? names : [];
}
