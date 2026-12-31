using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using WigiDashWidgetFramework.WidgetUtility;

namespace FgwtCockpit.Simulator;

/// <summary>Loads the widget like WigiDash Manager and checks it against the fake Companion.</summary>
internal sealed class WidgetCheck : IDisposable
{
    private const string Where = "telemetry.locomotion";

    private const string Mode = "telemetry.actor.state.operator_mode";

    private readonly Report _report = new();

    private readonly FakeManager _manager = new();

    private readonly string _pipe = "fgwt-cockpit-check-" + Guid.NewGuid().ToString("N");

    private readonly string _dll;

    private readonly LoadedWidget _widget;

    private FakeCompanion _companion;

    /// <summary>Starts the widget first and the fake Companion after it.</summary>
    /// <param name="dll">The widget's DLL.</param>
    /// <param name="folder">Where pictures are saved.</param>
    public WidgetCheck(string dll, string folder)
    {
        _dll = dll;
        _manager.Settings["pipe"] = _pipe;

        _manager.Settings["language"] = Environment.GetEnvironmentVariable("COCKPIT_LANGUAGE") ?? "de";

        if (Environment.GetEnvironmentVariable("COCKPIT_TEXT") is { } text)
            _manager.Settings["text"] = text;

        if (Environment.GetEnvironmentVariable("COCKPIT_DESIGN") is { } design)
            _manager.Settings["design"] = design;

        _widget = new LoadedWidget(dll, folder, _manager);
        CheckLoading();
        _report.Verify("draws without a Companion", Report.Until(() => _widget.Frames > 0));
        _widget.Save("0-waiting");
        _companion = new FakeCompanion(_pipe);
    }

    public int Run()
    {
        _report.Verify("connects by itself and says hello", Report.Until(() => _companion.HasHello, 6000));
        Thread.Sleep(400);
        _report.Verify("picture has the panel's size", _widget.PictureSize == _widget.Size.ToSize());
        _widget.Save("1-start");

        CheckFrames();
        CheckPresses();
        CheckRefusals();
        CheckPages();
        CheckFollowing();
        MeasureSpeed();
        CheckSleep();
        CheckRestart();

        _widget.Dispose();
        _companion.Dispose();
        _report.Verify("the manager's log has the whole message", _manager.HasLogged("INFO FgwtCockpit: Connected to the Companion app"));
        _report.Verify("no errors in the log", !_manager.HasLogged("ERROR"));

        foreach (string line in _manager.Log)
            Console.WriteLine("log   " + line);

        return _report.Finish();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _widget.Dispose();
        _companion.Dispose();
    }

    private void CheckLoading()
    {
        bool isLoaded = _widget.Widget.Load(Path.GetDirectoryName(_dll)) == WidgetError.NO_ERROR;
        _report.Verify(
            "loads and is named after its GUID",
            isLoaded && string.Equals(Path.GetFileNameWithoutExtension(_dll), _widget.Widget.Guid.ToString(), StringComparison.OrdinalIgnoreCase));

        using var reader = new StreamReader(_widget.Type.Assembly.GetManifestResourceStream("starter.json"));
        var icons = (Dictionary<string, string[]>)_widget.Type.Assembly.GetType("FgwtCockpit.Widget.Drawing.IconData").GetField("Paths").GetValue(null);
        string[] missing =
        [
            .. Regex.Matches(reader.ReadToEnd(), "\"icon\": *\"(?<name>\\w+)\"", RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(1)).Cast<Match>()
                .Select(match => match.Groups["name"].Value).Where(name => !icons.ContainsKey(name)).Distinct(StringComparer.Ordinal),
        ];
        _report.Verify("has every icon of the starter layout " + string.Join(", ", missing), missing.Length == 0);
    }

    /// <summary>Page "start" does not show the frame rate.</summary>
    private void CheckFrames()
    {
        _report.Verify("asks for whole telemetry frames", _companion.WantsFrames);
        int before = _widget.Frames;

        for (int i = 0; i < 10; i++)
        {
            _companion.SetFrame("telemetry.game.debug.fps", 60 + i);
            Thread.Sleep(50);
        }

        Thread.Sleep(300);
        _report.Verify("frames without a value of the page: draws nothing", _widget.Frames == before);
        _companion.Set("telemetry.speed", 215);
        _report.Verify("a value of the page after them: draws", Report.Until(() => _widget.Frames > before));
    }

    /// <summary>The switches of page "start".</summary>
    private void CheckPresses()
    {
        _widget.Tap("start", "Fahrwerk", 0.7);
        _report.Verify("lever down: deploy", IsPress(1, "v_deploy_landing_system"));
        Thread.Sleep(400);
        _widget.Save("2-gear-down");
        _widget.Tap("start", "Fahrwerk", 0.7);
        Thread.Sleep(200);
        _report.Verify("lever down again: nothing to send", _companion.Presses.Count == 1);
        _widget.Tap("start", "Fahrwerk", 0.3);
        _report.Verify("lever up: retract", IsPress(2, "v_retract_landing_system"));
        _widget.Tap("start", "Türen", 0.3, ClickType.Long);
        _report.Verify("doors: one tap, no hold time the game would refuse", IsPress(3, "v_open_all_doors"));
        _widget.Tap("start", "Näherung", click: ClickType.Double);
        _report.Verify("double tap on a slide switch: one press, turned over", IsPress(4, "v_ifcs_proximity_assist_off"));
        CheckGuard();
    }

    /// <summary>A guarded side takes two taps, not too far apart.</summary>
    private void CheckGuard()
    {
        _widget.Tap("start", "Strom", 0.7);
        Thread.Sleep(300);
        _widget.Save("2-guard");
        _report.Verify("guarded side: the first tap sends nothing", _companion.Presses.Count == 4);
        Thread.Sleep(3200);
        _widget.Tap("start", "Strom", 0.7);
        Thread.Sleep(200);
        _report.Verify("guarded side: a tap much later is a first one again", _companion.Presses.Count == 4);
        _widget.Tap("start", "Strom", 0.7);
        _report.Verify("guarded side: the second tap sends", IsPress(5, "v_power_set_off"));
        _widget.Tap("start", "Strom", 0.3);
        _report.Verify("the other side: one tap", Report.Until(() => _companion.Presses.Count == 6));
    }

    /// <summary>Whether the newest press is this one, without a hold time.</summary>
    private bool IsPress(int count, string action) => Report.Until(() => _companion.Presses.Count == count)
        && FakeCompanion.ActionOf(_companion.Presses[count - 1]) == action && !_companion.Presses[count - 1].ContainsKey("holdMs");

    private void CheckRefusals()
    {
        _companion.RejectReason = "game_not_focused";
        _widget.Tap("start", "Landeanfrage");
        Report.Until(() => _companion.Presses.Count == 7);
        _widget.Tap("start", "Schwerkraft");
        Report.Until(() => _companion.Presses.Count == 8);
        Thread.Sleep(300);
        _widget.Save("3-rejected");
        _companion.RejectReason = null;

        // The fake game does not offer docking; the flight instruments; outside.
        _widget.Tap("start", "Andocken");
        _widget.Instance.ClickEvent(ClickType.Single, 300, 150);
        _widget.Instance.ClickEvent(ClickType.Single, -5, 9999);
        Thread.Sleep(300);
        _report.Verify("unavailable button, instrument and outside: no press", _companion.Presses.Count == 8);
    }

    private void CheckPages()
    {
        _widget.Instance.ClickEvent(ClickType.SwipeRight, 500, 300);

        for (int i = 1; i < 8; i++)
        {
            _widget.Instance.ClickEvent(ClickType.SwipeLeft, 500, 300);
            Thread.Sleep(250);
            _widget.Save($"page-{i}");
        }

        _widget.Instance.ClickEvent(ClickType.SwipeLeft, 500, 300);
        _report.Verify("pages by swipe, the last one is kept", Report.Until(() => IsPage("systems")) && _companion.Presses.Count == 8);
        _widget.TapPage(1);
        _report.Verify("page by its key", Report.Until(() => IsPage("ship")));
    }

    /// <summary>Turns the page when the player leaves or takes a seat, and only then.</summary>
    private void CheckFollowing()
    {
        _companion.Set(Where, "on_foot");
        _report.Verify("on foot: turns to its page", Report.Until(() => IsPage("foot")));
        _widget.Instance.ClickEvent(ClickType.SwipeLeft, 500, 300);
        Report.Until(() => IsPage("systems"));
        _companion.Set(Where, "eva");
        _companion.Set(Where, "on_foot");
        Thread.Sleep(400);
        _report.Verify("still on foot: the page turned to by hand stays", IsPage("systems"));
        _widget.Instance.EnterSleep();
        _companion.Set(Where, "seated");
        _report.Verify("seated, even asleep: turns to the ship's page", Report.Until(() => IsPage("ship")));
        _widget.Instance.ExitSleep();
        CheckSituations();
        CheckAuto();
        CheckLocks();
    }

    /// <summary>What the player does with the ship turns the page, too.</summary>
    private void CheckSituations()
    {
        foreach (var (mode, page) in new[] { ("MISSILE", "combat"), ("COMBAT", "ship"), ("MINING", "mining"), ("TURRET", "combat"), ("SALVAGE", "salvage"), ("QUANTUM_NAVIGATION", "quantum"), ("FLIGHT", "ship"), ("COMBAT", "ship") })
        {
            _companion.SetFrame(Mode, "ACTOR_OPERATOR_MODE_" + mode);
            _report.Verify($"{mode}: page {page}", Report.Until(() => IsPage(page)));
        }

        CheckFlightKeys();
        _companion.Set("telemetry.gear", "deploying");
        _report.Verify("landing gear comes out, in the mode a pilot usually has: page start", Report.Until(() => IsPage("start")));
        Thread.Sleep(300);
        _widget.Save("5-gear-moving");
        _companion.Set("telemetry.gear", "retracted");
        _report.Verify("landing gear is in: page ship", Report.Until(() => IsPage("ship")));
        Thread.Sleep(300);
        _widget.Save("5-ship");
    }

    /// <summary>The landing request and the doors are on the flight page.</summary>
    private void CheckFlightKeys()
    {
        int before = _companion.Presses.Count;
        _companion.Set("telemetry.doorsOpen", value: false);
        Thread.Sleep(200);
        _widget.Tap("ship", "Landeanfrage");
        _widget.Tap("ship", "Türen");
        _report.Verify("flight page: landing request and open all doors", Report.Until(() => _companion.Presses.Skip(before).Select(FakeCompanion.ActionOf).SequenceEqual(["v_atc_request", "v_open_all_doors"])));
        _companion.Set("telemetry.doorsOpen", value: false);
    }

    private void CheckAuto()
    {
        _widget.TapPage(8);
        _companion.SetFrame(Mode, "ACTOR_OPERATOR_MODE_MISSILE");
        _companion.SetFrame("telemetry.vehicle.state.annunciators.hit", "ANNUNCIATOR_STATE_MAJOR_ON");
        _companion.SetFrame("telemetry.vehicle.state.annunciators.shld", "ANNUNCIATOR_STATE_MINOR_ON");
        Thread.Sleep(400);
        _widget.Save("6-fixed");
        _report.Verify("pages fixed: stays", IsPage("ship") && _manager.Settings["auto"] == "0");
        _widget.TapPage(8);
        _report.Verify("pages turn again: at once to the one for now", Report.Until(() => IsPage("combat")));
        _companion.SetFrame(Mode, "ACTOR_OPERATOR_MODE_FLIGHT");
        Report.Until(() => IsPage("ship"));
    }

    /// <summary>Out of a seat the ship's buttons are locked.</summary>
    private void CheckLocks()
    {
        int before = _companion.Presses.Count;
        _companion.Set(Where, "on_foot");
        Report.Until(() => IsPage("foot"));
        Show(1, "ship", "7-no-seat");
        _widget.Tap("ship", "Kopplung");
        _widget.Tap("ship", "Limit +");
        Thread.Sleep(200);
        _report.Verify("no seat: the ship's switches and keys send nothing", _companion.Presses.Count == before);
        Show(2, "quantum", "7-no-seat-quantum");
        _widget.Tap("quantum", "Sternenkarte");
        _report.Verify("no seat: the map still opens", Report.Until(() => _companion.Presses.Count == before + 1));
        _companion.Set(Where, "seated");
        Report.Until(() => IsPage("ship"));
        CheckDoubts();
    }

    /// <summary>Without the pilot's seat or power buttons are only dimmed.</summary>
    private void CheckDoubts()
    {
        const string Role = "telemetry.crewRole", Power = "telemetry.vehicle.state.power.powerplants";
        int before = _companion.Presses.Count;
        _companion.Set(Role, "gunner");
        Report.Until(() => IsPage("combat"));
        Show(1, "ship", "7-gunner");
        _widget.Tap("ship", "Wind");
        _report.Verify("not the pilot: dimmed, but sent", Report.Until(() => _companion.Presses.Count == before + 1));
        _companion.Set(Role, "pilot");
        _companion.SetFrame(Power, value: false);
        Show(0, "start", "7-no-power");
        _companion.SetFrame(Power, value: true);
        CheckNoData();
    }

    /// <summary>Without the whole telemetry a switch says so, and its halves still work.</summary>
    private void CheckNoData()
    {
        int before = _companion.Presses.Count;
        _companion.DropFrame();
        Show(1, "ship", "8-no-data");
        Show(3, "combat", "8-no-data-combat");
        Show(1, "ship", "8-no-data");
        _widget.Tap("ship", "VTOL");
        _report.Verify("no data: a switch still sends", Report.Until(() => _companion.Presses.Count == before + 1));
        _companion.SetFrame(Mode, "ACTOR_OPERATOR_MODE_FLIGHT");
    }

    private void Show(int index, string page, string picture)
    {
        _widget.TapPage(index);
        Report.Until(() => IsPage(page));
        Thread.Sleep(300);
        _widget.Save(picture);
    }

    private bool IsPage(string id) => _manager.Settings.TryGetValue("page", out string page) && page == id;

    /// <summary>How fast it can draw while values pour in.</summary>
    private void MeasureSpeed()
    {
        int before = _widget.Frames;
        var processor = Process.GetCurrentProcess().TotalProcessorTime;
        var watch = Stopwatch.StartNew();

        while (watch.ElapsedMilliseconds < 5000)
        {
            _companion.Set("telemetry.speed", (int)(watch.ElapsedMilliseconds / 10));
            Thread.Sleep(20);
        }

        double seconds = watch.Elapsed.TotalSeconds;
        double load = (Process.GetCurrentProcess().TotalProcessorTime - processor).TotalSeconds / seconds * 100;
        Report.Info($"{(_widget.Frames - before) / seconds:0.0} pictures/s at 50 value changes/s, {load:0} % of one core (with simulator)");
    }

    private void CheckSleep()
    {
        _widget.Instance.EnterSleep();
        Thread.Sleep(300);
        int before = _widget.Frames;
        _companion.Set("telemetry.speed", 1);
        Thread.Sleep(500);
        _report.Verify("asleep: draws nothing", _widget.Frames == before);
        _widget.Instance.ExitSleep();
        _report.Verify("awake: draws again", Report.Until(() => _widget.Frames > before));
    }

    private void CheckRestart()
    {
        _companion.Dispose();
        Thread.Sleep(500);
        _widget.Save("4-offline");
        _widget.Tap("ship", "VTOL");
        _companion = new FakeCompanion(_pipe);
        _report.Verify("connects again after the Companion restarted", Report.Until(() => _companion.HasHello, 6000));
        Thread.Sleep(500);
        _report.Verify("a tap while offline is not sent later", _companion.Presses.Count == 0);
    }
}
