using System.Collections.Concurrent;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Web.Script.Serialization;

namespace FgwtCockpit.Simulator;

/// <summary>Stands in for the Companion app: invented values, and presses that only change those values. Sends nothing to a game.</summary>
internal sealed class FakeCompanion : IDisposable
{
    private static readonly string[] Holdable = ["v_toggle_qdrive_engagement"];

    private readonly string _name;

    private readonly ConcurrentQueue<JsonObject> _received = new();

    private readonly ConcurrentDictionary<string, object> _frame = new(FakeGame.FrameStart(), StringComparer.Ordinal);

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
        ["telemetry.landed"] = false,
        ["telemetry.radiation"] = 0,
        ["telemetry.quantumDestination"] = "Hurston",
        ["telemetry.weaponPreset"] = "Gruppe 1",
        ["telemetry.verticalSpeed"] = -3.2,
        ["telemetry.coupled"] = true,
        ["telemetry.gimbalsLocked"] = false,
        ["telemetry.doorsLocked"] = true,
        ["telemetry.weapons"] = 6,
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

    /// <summary>Sends a whole telemetry frame with one value changed.</summary>
    /// <param name="name">The value's full name, one only a frame has.</param>
    /// <param name="value">What it is now.</param>
    public void SetFrame(string name, object value)
    {
        _frame[name] = value;
        SendFrame();
    }

    /// <summary>Sends an empty frame: like Companion 26.12.16, which sends none.</summary>
    public void DropFrame() => Send(new { type = "deck.frame", frame = new JsonObject(StringComparer.Ordinal) });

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
                Send(new { type = "deck.ready", companion = new { connected = true, capabilities = new { actions = FakeGame.Actions, holdable = Holdable, keys = true, game = "focused" } }, values = Values });

                if (WantsFrames)
                    SendFrame();

                break;

            case "deck.press":
                Send(new { type = "deck.result", id = message["id"], status = RejectReason is null ? "accepted" : "rejected", reason = RejectReason });

                if (RejectReason is null)
                    Play(ActionOf(message));

                break;
        }
    }

    private void SendFrame() => Send(new
    {
        type = "deck.frame",
        at = DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
        frame = FakeGame.FrameOf(_frame),
    });

    private void Play(string? action)
    {
        if (action is null)
            return;

        if (action == "v_toggle_all_doors")
            Set("telemetry.doorsOpen", Values["telemetry.doorsOpen"] is not true);
        else if (FakeGame.Effects.TryGetValue(action, out var effect) && _frame.ContainsKey(effect.Name))
            SetFrame(effect.Name, effect.Value);
        else if (effect.Name is not null)
            Set(effect.Name, effect.Value);
    }
}
