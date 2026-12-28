using System.Collections.Concurrent;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Web.Script.Serialization;

namespace FgwtCockpit.Simulator;

/// <summary>Stands in for the Companion app: invented values, and presses that only change those values. Sends nothing to a game.</summary>
internal sealed class FakeCompanion : IDisposable
{
    private static readonly string[] Actions =
    [
        "v_deploy_landing_system", "v_retract_landing_system", "v_lights_on", "v_lights_off", "v_atc_request", "v_flightready",
        "v_master_mode_set_scm", "v_master_mode_set_nav", "v_open_all_doors", "v_close_all_doors", "v_toggle_all_doors", "v_toggle_qdrive_engagement",
        "v_light_amplification_toggle",
    ];

    /// <summary>What an action does to the invented values.</summary>
    private static readonly Dictionary<string, (string Name, object Value)> Effects = new(StringComparer.Ordinal)
    {
        ["v_deploy_landing_system"] = ("telemetry.gear", "deployed"),
        ["v_retract_landing_system"] = ("telemetry.gear", "retracted"),
        ["v_lights_on"] = ("telemetry.lights", true),
        ["v_lights_off"] = ("telemetry.lights", false),
        ["v_open_all_doors"] = ("telemetry.doorsOpen", true),
        ["v_close_all_doors"] = ("telemetry.doorsOpen", false),
    };

    private static readonly string[] Holdable = ["v_toggle_qdrive_engagement"];

    private readonly string _name;

    private readonly ConcurrentQueue<JsonObject> _received = new();

    private readonly object _gate = new();

    private NamedPipeServerStream? _pipe;

    private volatile bool _isStopped;

    /// <summary>Opens the pipe.</summary>
    /// <param name="name">The pipe's name.</param>
    public FakeCompanion(string name)
    {
        _name = name;
        new Thread(Run) { IsBackground = true }.Start();
    }

    public JsonObject Values { get; } = new(StringComparer.Ordinal)
    {
        ["telemetry.speed"] = 214,
        ["telemetry.altitude"] = 12480,
        ["telemetry.radarAltitude"] = 1932,
        ["telemetry.heading"] = 271,
        ["telemetry.hydrogenFuel"] = 78,
        ["telemetry.quantumFuel"] = 14,
        ["telemetry.boost"] = 100,
        ["telemetry.gear"] = "retracted",
        ["telemetry.lights"] = false,
        ["telemetry.engines"] = true,
        ["telemetry.health"] = 92,
        ["telemetry.oxygen"] = 100,
        ["telemetry.hunger"] = 64,
        ["telemetry.thirst"] = 51,
        ["telemetry.heartRate"] = 83,
        ["telemetry.breathable"] = false,
        ["telemetry.outsideTemperature"] = -12.4,
        ["telemetry.gravity"] = 0.98,
        ["telemetry.ship"] = "DRAK_Cutlass_Black",
        ["telemetry.balance"] = 1284500,
        ["telemetry.weaponsReady"] = 4,
        ["telemetry.decoys"] = 24,
        ["telemetry.noise"] = 6,
        ["telemetry.shields"] = 62,
        ["telemetry.hull"] = 97,
        ["telemetry.doorsOpen"] = false,
        ["telemetry.masterMode"] = "scm",
        ["telemetry.quantumState"] = "idle",
        ["telemetry.location"] = "Orison",
        ["telemetry.contractTitle"] = "Erfundener Auftrag: Bergung im Orbit",
        ["telemetry.contractGiver"] = "Erfundener Auftraggeber",
        ["telemetry.contractObjective"] = "Kisten sichern und zum Lager bringen",
        ["telemetry.contractCompleted"] = 1,
        ["telemetry.contractTotal"] = 3,
    };

    /// <summary>Gets or sets why presses are refused; null when they are not.</summary>
    public string? RejectReason { get; set; }

    public IReadOnlyList<JsonObject> Presses => [.. _received.Where(message => (string?)message["type"] == "deck.press")];

    public bool HasHello => _received.Any(message => (string?)message["type"] == "deck.hello");

    /// <summary>Gets a value indicating whether the widget asked for whole frames.</summary>
    public bool WantsFrames => _received.Any(message => (string?)message["type"] == "deck.hello" && message.TryGetValue("frame", out object? wants) && wants is true);

    public static string? ActionOf(JsonObject press) =>
        press["input"] is JsonObject input && input.TryGetValue("action", out object? action) ? action as string : null;

    public void Set(string name, object value)
    {
        Values[name] = value;
        Send(new { type = "deck.values", values = new JsonObject(StringComparer.Ordinal) { [name] = value } });
    }

    /// <summary>Sends a whole telemetry frame with night vision on or off, and a frame rate that no page of the starter layout shows.</summary>
    public void SendFrame(bool isLampOn, double fps) => Send(new
    {
        type = "deck.frame",
        at = DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
        frame = new
        {
            vehicle = new { state = new { type = "VEHICLE_TYPE_SPACESHIP", flight = new { settings = new { flight_light_amplification = isLampOn } } } },
            weapons = new { weapons = new[] { new { name = "Erfundene Waffe", ready_to_fire = true } } },
            game = new { debug = new { fps } },
        },
    });

    /// <inheritdoc />
    public void Dispose()
    {
        _isStopped = true;

        lock (_gate)
            _pipe?.Dispose();
    }

    private void Run()
    {
        while (!_isStopped)
        {
            try
            {
                Serve();
            }
            catch (Exception exception) when (_isStopped || exception is IOException)
            {
                // The widget went away, or this one is stopped.
            }
        }
    }

    private void Serve()
    {
        using var pipe = new NamedPipeServerStream(_name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

        lock (_gate)
            _pipe = pipe;

        pipe.WaitForConnection();
        using var reader = new StreamReader(pipe, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, 4096, leaveOpen: true);

        while (reader.ReadLine() is { } line)
            Take((JsonObject)new JavaScriptSerializer().DeserializeObject(line));
    }

    private void Send(object message)
    {
        byte[] line = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(message) + "\n");

        lock (_gate)
        {
            if (_pipe is { IsConnected: true })
                _pipe.Write(line, 0, line.Length);
        }
    }

    private void Take(JsonObject message)
    {
        _received.Enqueue(message);

        switch (message["type"])
        {
            case "deck.hello":
                Send(new { type = "deck.ready", companion = new { connected = true, capabilities = new { actions = Actions, holdable = Holdable, keys = true, game = "focused" } }, values = Values });

                if (WantsFrames)
                    SendFrame(isLampOn: false, fps: 60);

                break;

            case "deck.press":
                Send(new { type = "deck.result", id = message["id"], status = RejectReason is null ? "accepted" : "rejected", reason = RejectReason });

                if (RejectReason is null)
                    Play(ActionOf(message));

                break;
        }
    }

    private void Play(string? action)
    {
        if (action is null)
            return;

        if (action == "v_toggle_all_doors")
            Set("telemetry.doorsOpen", Values["telemetry.doorsOpen"] is not true);
        else if (Effects.TryGetValue(action, out var effect))
            Set(effect.Name, effect.Value);
    }
}
