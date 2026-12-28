using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using WigiDashWidgetFramework.WidgetUtility;

namespace FgwtCockpit.Simulator;

/// <summary>Loads the widget like WigiDash Manager and checks it against the fake Companion.</summary>
internal sealed class WidgetCheck : IDisposable
{
    private const int Columns = 8;

    private const int Rows = 5;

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

        if (Environment.GetEnvironmentVariable("COCKPIT_TEXT") is { } text)
            _manager.Settings["text"] = text;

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
        _widget.Save("1-ship");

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

        using var reader = new StreamReader(_widget.Type.Assembly.GetManifestResourceStream("catalog.json"));
        var icons = (Dictionary<string, string[]>)_widget.Type.Assembly.GetType("FgwtCockpit.Widget.Drawing.IconData").GetField("Paths").GetValue(null);
        string[] missing =
        [
            .. Regex.Matches(reader.ReadToEnd(), "\"icon\": *\"(?<name>\\w+)\"", RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(1)).Cast<Match>()
                .Select(match => match.Groups["name"].Value).Where(name => !icons.ContainsKey(name)).Distinct(StringComparer.Ordinal),
        ];
        _report.Verify("has every icon of the starter layout " + string.Join(", ", missing), missing.Length == 0);
    }

    /// <summary>Page "ship" shows nothing that only a frame has.</summary>
    private void CheckFrames()
    {
        _report.Verify("asks for whole telemetry frames", _companion.WantsFrames);
        int before = _widget.Frames;

        for (int i = 0; i < 10; i++)
        {
            _companion.SendFrame(isLampOn: i % 2 == 0, fps: i);
            Thread.Sleep(50);
        }

        Thread.Sleep(300);
        _report.Verify("frames without a value of the page: draws nothing", _widget.Frames == before);
        _companion.Set("telemetry.speed", 215);
        _report.Verify("a value of the page after them: draws", Report.Until(() => _widget.Frames > before));
    }

    /// <summary>Page "ship" is 8 x 5; its buttons are in rows 3 and 4.</summary>
    private void CheckPresses()
    {
        _widget.Tap(0, 3, Columns, Rows);
        _report.Verify("landing gear: deploy", IsPress(1, "v_deploy_landing_system"));
        Thread.Sleep(400);
        _widget.Save("2-gear-down");
        _widget.Tap(0, 4, Columns, Rows);
        _report.Verify("landing gear lit: retract", IsPress(2, "v_retract_landing_system"));
        _widget.Tap(6, 3, Columns, Rows, ClickType.Long);
        _report.Verify("doors: one tap, no hold time the game would refuse", IsPress(3, "v_open_all_doors"));
        _widget.Tap(1, 3, Columns, Rows, ClickType.Double);
        _report.Verify("double tap: one press", IsPress(4, "v_lights_on"));
    }

    /// <summary>Whether the newest press is this one, without a hold time.</summary>
    private bool IsPress(int count, string action) => Report.Until(() => _companion.Presses.Count == count)
        && FakeCompanion.ActionOf(_companion.Presses[count - 1]) == action && !_companion.Presses[count - 1].ContainsKey("holdMs");

    private void CheckRefusals()
    {
        _companion.RejectReason = "game_not_focused";
        _widget.Tap(2, 3, Columns, Rows);
        Report.Until(() => _companion.Presses.Count == 5);
        Thread.Sleep(300);
        _widget.Save("3-rejected");
        _companion.RejectReason = null;

        // v_invoke_ping, which the fake Companion does not offer; an instrument; outside.
        _widget.Tap(5, 3, Columns, Rows);
        _widget.Tap(1, 1, Columns, Rows);
        _widget.Instance.ClickEvent(ClickType.Single, -5, 9999);
        Thread.Sleep(300);
        _report.Verify("unavailable button, instrument and outside: no press", _companion.Presses.Count == 5);
    }

    private void CheckPages()
    {
        _widget.Instance.ClickEvent(ClickType.SwipeRight, 500, 300);

        for (int i = 1; i < 7; i++)
        {
            _widget.Instance.ClickEvent(ClickType.SwipeLeft, 500, 300);
            Thread.Sleep(250);
            _widget.Save($"page-{i}");
        }

        _widget.Instance.ClickEvent(ClickType.SwipeLeft, 500, 300);
        _report.Verify("pages by swipe, the last one is kept", Report.Until(() => IsPage("common")) && _companion.Presses.Count == 5);
        _widget.Instance.ClickEvent(ClickType.Single, 40, 20);
        _report.Verify("page by tab", Report.Until(() => IsPage("ship")));
    }

    /// <summary>Turns the page when the player leaves or takes a seat, and only then.</summary>
    private void CheckFollowing()
    {
        const string Where = "telemetry.locomotion";
        _companion.Set(Where, "on_foot");
        _report.Verify("on foot: turns to its page", Report.Until(() => IsPage("foot")));
        _widget.Instance.ClickEvent(ClickType.SwipeLeft, 500, 300);
        Report.Until(() => IsPage("contract"));
        _companion.Set(Where, "eva");
        _companion.Set(Where, "on_foot");
        Thread.Sleep(400);
        _report.Verify("still on foot: the page turned to by hand stays", IsPage("contract"));
        _widget.Instance.EnterSleep();
        _companion.Set(Where, "seated");
        _report.Verify("seated, even asleep: turns to the ship's page", Report.Until(() => IsPage("ship")));
        _widget.Instance.ExitSleep();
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
        _widget.Tap(0, 3, Columns, Rows);
        _companion = new FakeCompanion(_pipe);
        _report.Verify("connects again after the Companion restarted", Report.Until(() => _companion.HasHello, 6000));
        Thread.Sleep(500);
        _report.Verify("a tap while offline is not sent later", _companion.Presses.Count == 0);
    }
}
