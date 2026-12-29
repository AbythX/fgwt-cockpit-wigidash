using System.Globalization;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Simulator;

/// <summary>
/// What the fake Companion's game offers and does: the actions of the starter layout, and for each switch in it the value
/// that shows its side. So it proves that the layout is consistent, not that the real game behaves so.
/// </summary>
internal static class FakeGame
{
    private const string ShipLamp = "telemetry.vehicle.state.flight.settings.flight_light_amplification";

    /// <summary>What the fake game does not offer, to see how the panel says so.</summary>
    private static readonly string[] Missing = ["v_invoke_ping", "v_toggle_docking_request", "v_set_refuel_mode"];

    private static readonly JsonObject[] Buttons = [.. Catalog.Starter().Objects("pages").SelectMany(page => page.Objects("cells")).Where(cell => cell.Text("kind") == "button")];

    public static IReadOnlyList<string> Actions { get; } =
    [
        .. Buttons.SelectMany(cell => new[] { cell.Object("input").Text("action"), cell.Object("activeInput").Text("action") }).OfType<string>()
            .Concat(["v_toggle_all_doors", "v_light_amplification_toggle"]).Except(Missing, StringComparer.Ordinal).Distinct(StringComparer.Ordinal),
    ];

    /// <summary>Gets what an action does to the invented values.</summary>
    public static IReadOnlyDictionary<string, (string Name, object Value)> Effects { get; } = FindEffects();

    /// <summary>Gets the values that come only with the whole frame, by their full names.</summary>
    public static Dictionary<string, object> FrameStart()
    {
        const string Ship = "telemetry.vehicle.state.", Flight = Ship + "flight.", Weapons = "telemetry.weapons.", Actor = "telemetry.actor.state.";
        var values = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [Ship + "type"] = "VEHICLE_TYPE_SPACESHIP",
            [Flight + "instruments.g_meter.current"] = 1.2,
            [Flight + "instruments.g_meter.max"] = 4.2,
            [Ship + "quantum_travel.state"] = "QUANTUM_TRAVEL_STATE_ALIGNING",
            [Ship + "quantum_travel.spool_ratio"] = 1.0,
            [Ship + "quantum_travel.calibration_ratio"] = 0.71,
            [Ship + "quantum_travel.destination.display_name"] = "Hurston",
            [Ship + "quantum_travel.eta_seconds"] = 204,
            [Ship + "quantum_travel.remaining_distance_m"] = 22.4e9,
            [Weapons + "preset_name"] = "Gruppe 1",
            [Actor + "location.armistice_zone"] = true,
            [Actor + "location.jurisdiction.display_name"] = "Erfundene Zone",
            [Actor + "crime_stat"] = 0,
            ["telemetry.actor.environment.ambient_radiation_rate"] = 0,
        };

        foreach (var value in Catalog.Values.Where(value => value.Type == "boolean" && (value.Name.StartsWith(Ship + "power.", StringComparison.Ordinal) || value.Name.StartsWith(Flight + "settings.", StringComparison.Ordinal) || value.Name.StartsWith(Weapons + "settings.", StringComparison.Ordinal))))
            values[value.Name] = value.Name != ShipLamp;

        foreach (var (_, lamp) in WarningLamps.All)
            values[lamp] = "ANNUNCIATOR_STATE_NOMINAL";

        foreach (var cell in Buttons.Where(cell => cell.Get("offCompare") is not null && cell.Object("binding").Text("value")!.StartsWith(Ship, StringComparison.Ordinal)))
            values[cell.Object("binding").Text("value")!] = cell.Get("offCompare")!;

        foreach (var (name, value) in new (string, object)[] { ("fps", 74), ("network.ping_ms", 32), ("network.packet_loss_percent", 0), ("server.fps", 28) })
            values["telemetry.game.debug." + name] = value;

        return values;
    }

    /// <summary>The frame as the Companion sends it: parts within parts.</summary>
    public static JsonObject FrameOf(IReadOnlyDictionary<string, object> values)
    {
        var frame = new JsonObject(StringComparer.Ordinal)
        {
            ["weapons"] = new JsonObject(StringComparer.Ordinal)
            {
                ["weapons"] = Enumerable.Range(1, 6).Select(number => (object?)new JsonObject(StringComparer.Ordinal)
                {
                    ["name"] = "Erfundene Waffe " + number.ToString(CultureInfo.InvariantCulture),
                    ["is_powered"] = true,
                    ["ready_to_fire"] = number < 6,
                }).ToArray(),
            },
        };

        foreach (var value in values)
            Put(frame, [.. value.Key.Split('.').Skip(1)], value.Value);

        return frame;
    }

    private static void Put(JsonObject at, string[] path, object value)
    {
        if (path.Length == 1)
        {
            at[path[0]] = value;
            return;
        }

        string[] rest = [.. path.Skip(1)];

        if (at.Object(path[0]) is { } below)
            Put(below, rest, value);
        else
            at[path[0]] = rest.Reverse().Aggregate(value, (inner, name) => new JsonObject(StringComparer.Ordinal) { [name] = inner });
    }

    private static Dictionary<string, (string Name, object Value)> FindEffects()
    {
        var effects = new Dictionary<string, (string Name, object Value)>(StringComparer.Ordinal);

        foreach (var cell in Buttons.Where(cell => cell.Object("binding") is not null))
        {
            var binding = cell.Object("binding");
            string name = binding.Text("value") is "telemetry.lightAmplification" ? ShipLamp : binding.Text("value")!;
            object on = binding.Get("compare") ?? (binding.Text("op") != "falsy");

            if (cell.Object("input").Text("action") is { } turnOn)
                effects[turnOn] = (name, on);

            if (cell.Object("activeInput").Text("action") is { } turnOff && turnOff != cell.Object("input").Text("action"))
                effects[turnOff] = (name, cell.Get("offCompare") ?? on is not true);
        }

        return effects;
    }
}
