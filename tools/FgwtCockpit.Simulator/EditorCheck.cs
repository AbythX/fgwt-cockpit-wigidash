using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using FgwtCockpit.Widget;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Editing;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;
using WigiDashWidgetFramework.WidgetUtility;

namespace FgwtCockpit.Simulator;

/// <summary>Makes a page in the editor, taps what it made, and checks what is kept.</summary>
internal sealed class EditorCheck : IDisposable
{
    private const string ManagerFolder = @"C:\Program Files (x86)\G.SKILL\WigiDash Manager\";

    private static readonly int StarterPages = Catalog.Starter().List("pages").Length;

    private readonly Report _report = new();

    private readonly string _folder;

    private readonly FakeManager _manager = new();

    private readonly FakeCompanion _companion;

    private readonly CockpitWidget _widget;

    private readonly CockpitInstance _instance;

    private EditorCheck(string folder)
    {
        _folder = folder;
        Directory.CreateDirectory(folder);
        string pipe = "fgwt-cockpit-editor-" + Guid.NewGuid().ToString("N");
        _manager.Settings["pipe"] = pipe;
        _companion = new FakeCompanion(pipe);
        _companion.Values["custom.example"] = 7;
        _widget = new CockpitWidget { WidgetManager = _manager.Manager };
        _instance = Create();
    }

    /// <summary>Runs the check on a thread windows can live on.</summary>
    /// <param name="folder">Where pictures and the layout are saved.</param>
    /// <returns>The exit code.</returns>
    public static int Run(string folder)
    {
        int result = 1;
        var thread = new Thread(() =>
        {
            LoadManagerLook();
            using var check = new EditorCheck(folder);
            result = check.Run();
            Dispatcher.CurrentDispatcher.InvokeShutdown();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        return result;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _instance.Dispose();
        _companion.Dispose();
    }

    /// <summary>The look WigiDash Manager gives every control, as its App.xaml does; Windows' own where it is not installed.</summary>
    private static void LoadManagerLook()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        if (!File.Exists(ManagerFolder + "HandyControl.dll"))
        {
            Report.Info("WigiDash Manager is not installed: checked without its look");
            return;
        }

        var look = Assembly.LoadFrom(ManagerFolder + "HandyControl.dll");
        app.Resources.MergedDictionaries.Add((ResourceDictionary)Activator.CreateInstance(look.GetType("HandyControl.Themes.ThemeResources")));
        app.Resources.MergedDictionaries.Add((ResourceDictionary)Activator.CreateInstance(look.GetType("HandyControl.Themes.Theme")));
    }

    private int Run()
    {
        _report.Verify("connected", Report.Until(() => _instance.Live().IsOnline, 6000));
        _report.Verify("starter layout is valid", LayoutRules.ProblemsOf(Catalog.Starter()).Count == 0);
        FrameCheck.Run(_report);
        SettingsCheck.Run(_instance, _manager, _report, _folder);
        LanguageCheck.Run(_instance, _manager, _report, _folder);

        using (var editor = new EditorDriver(_instance))
        {
            _report.Verify("opens unchanged", !editor.Editor.IsDirty);
            MakeButton(editor);
            BindButton(editor);
            MoveButton(editor);
            RecordKeys(editor);
            MakeValue(editor);
            SaveAll(editor);
        }

        CheckTaps();
        SwitchCheck.Run(_instance, _report, _folder);
        MoveCheck.Run(_instance, _report, _folder);
        CheckClosing();
        CheckPages();
        CheckRestart();
        _report.Verify("no errors in the log", !_manager.HasLogged("ERROR"));

        return _report.Finish();
    }

    private CockpitInstance Create() => (CockpitInstance)_widget.CreateWidgetInstance(new WidgetSize(5, 4), Guid.NewGuid());

    /// <summary>A new page with a button in the middle of 3 x 4.</summary>
    private void MakeButton(EditorDriver editor)
    {
        editor.Editor.AddPage();
        editor.Refresh();
        editor.Type("name", "Eigene");
        editor.Pick("cols", "3");
        editor.ClickPlace(1, 1);
        _report.Verify("click on a free place adds a button there", editor.Cell.Int("x") == 1 && editor.Cell.Int("y") == 1);
        editor.Type("label", "Lampe");
        editor.Click("icon-Lightbulb");
        editor.Pick("color", "blue");
        editor.Pick("input", "action");
        var offered = editor.Options("input-action");
        _report.Verify("actions are the Companion's", offered.Contains("v_lights_on") && !offered.Contains("v_invoke_ping"));
        string[] texts = [.. offered.Where(name => name.Length > 0).Select(Actions.Describe)];
        _report.Verify("actions are sorted by their text", texts.SequenceEqual(texts.OrderBy(text => text, StringComparer.CurrentCulture)));
        editor.Save();
        _report.Verify("an action must be chosen before saving", editor.Editor.IsDirty && editor.Editor.Error == Catalog.T("actionHint"));
        string[] published = [.. Actions.All.Select(action => action.Name)];
        _report.Verify(
            "the published list has the toggles, not the blocked ones",
            published.Contains("v_toggle_all_doors") && published.Contains("v_toggle_landing_system") && !published.Any(name => name.StartsWith("v_eject", StringComparison.Ordinal)));
        editor.Pick("input-action", "v_lights_on");
    }

    /// <summary>The button lights up with the lights, and turns them off then.</summary>
    private void BindButton(EditorDriver editor)
    {
        var values = editor.Options("binding");
        _report.Verify("values: the catalog and what the Companion sends besides", values.Contains("telemetry.lights") && values.Contains("custom.example"));
        _report.Verify(
            "values: the frame's, those that come and those that do not",
            values.Contains("telemetry.lightAmplification") && values.Contains("telemetry.game.debug.fps") && values.Contains("telemetry.actor.state.crime_stat"));
        string[] named = [.. values.Where(name => name.Length > 0)];
        _report.Verify("values are sorted by name", named.SequenceEqual(named.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)));
        editor.Pick("binding", "telemetry.lights");
        editor.Pick("glow", "yellow");
        editor.Type("activeLabel", "Lampe aus");
        editor.Pick("activeInput", "action");
        editor.Pick("activeInput-action", "v_lights_off");
        editor.Pick("state", "telemetry.lights");
        editor.Type("holdMs", "9000");
        _report.Verify("hold time is limited", editor.Cell.Int("holdMs") == 5000);
        editor.Type("holdMs", "250");
        editor.Picture(Path.Combine(_folder, "editor-button.png"));
    }

    private void MoveButton(EditorDriver editor)
    {
        editor.Pick("w", "5");
        _report.Verify("a cell outside the grid is refused", editor.Editor.Error == Catalog.T("invalid") && editor.Cell.Int("w") == 1);
        editor.Pick("w", "2");
        editor.Click("left");
        _report.Verify("wider and moved", editor.Cell.Int("w") == 2 && editor.Cell.Int("x") == 0);
    }

    private void RecordKeys(EditorDriver editor)
    {
        editor.ClickPlace(1, 0);
        editor.Pick("input", "keys");
        editor.Press("input-record", Key.LeftCtrl);
        editor.Press("input-record", Key.F5);
        _report.Verify("records a key combination", editor.Keys("input") == "ControlLeft+F5");
        editor.Click("key-F5");
        editor.Pick("input-keys", "N");
        _report.Verify("removes a key, takes one from the list", editor.Keys("input") == "ControlLeft+N");
        _report.Verify(
            "key names go by place",
            PhysicalKeys.NameOf(Key.LeftShift) == "ShiftLeft" && PhysicalKeys.NameOf(Key.Space) == "Space" && PhysicalKeys.NameOf(Key.D1) == "Digit1");
    }

    /// <summary>A live value with a condition on a number, copied and deleted again.</summary>
    private void MakeValue(EditorDriver editor)
    {
        editor.ClickPlace(0, 3);
        editor.Pick("kind", "value");
        editor.Pick("value", "telemetry.quantumFuel");
        _report.Verify("a value brings its unit", editor.Cell.Text("unit") == "%");
        editor.Pick("binding", "telemetry.quantumFuel");
        editor.Pick("op", "lt");
        editor.Type("compare", "20");
        editor.Pick("glow", "red");
        editor.Picture(Path.Combine(_folder, "editor-value.png"));
        const string VehicleType = "telemetry.vehicle.state.type";
        editor.Pick("value", VehicleType);
        editor.Pick("binding", VehicleType);
        editor.Pick("op", "eq");
        editor.Pick("compare", "VEHICLE_TYPE_SPACESHIP");
        editor.Picture(Path.Combine(_folder, "editor-frame.png"));
        _report.Verify("a value of the frame can be shown and compared", LayoutRules.ProblemsOf(editor.Editor.Draft).Count == 0);
        editor.Click("copy");
        _report.Verify("copies into a free place", editor.Editor.Cells.Length == 4);
        editor.Click("delete");
        _report.Verify("deletes", editor.Editor.Cells.Length == 3);
    }

    private void SaveAll(EditorDriver editor)
    {
        editor.ClickPlace(2, 3);
        editor.Pick("kind", "widget");
        editor.Pick("widget", "clock");
        editor.Save();
        _report.Verify("saves", !editor.Editor.IsDirty && _manager.Settings.ContainsKey("layout"));
        File.WriteAllText(Path.Combine(_folder, "deck.json"), _manager.Settings["layout"]);
        _report.Verify("closes without asking when saved", editor.TryClose(MessageBoxResult.Cancel));
    }

    /// <summary>The panel has the new page at once: its button is tapped twice, then the one with keys.</summary>
    private void CheckTaps()
    {
        var layout = _instance.LayoutJson;
        int page = layout.Objects("pages").Length - 1;
        Tap(PanelPlaces.Tab(layout, page));
        Thread.Sleep(200);
        Tap(PanelPlaces.Cell(layout, page, 0, 1));
        _report.Verify(
            "the new button works, without a hold time the game would refuse",
            HasPresses(1) && FakeCompanion.ActionOf(_companion.Presses[0]) == "v_lights_on" && !_companion.Presses[0].ContainsKey("holdMs"));
        Report.Until(() => _instance.Live().Value("telemetry.lights") is true);
        Tap(PanelPlaces.Cell(layout, page, 0, 1));
        _report.Verify("lit, it sends its active input", HasPresses(2) && FakeCompanion.ActionOf(_companion.Presses[1]) == "v_lights_off");
        Tap(PanelPlaces.Cell(layout, page, 1, 0));
        _report.Verify("the key combination is sent", HasPresses(3) && _companion.Presses[2].Object("input").Text("kind") == "keys");
    }

    private void Tap(System.Drawing.Point at) => _instance.ClickEvent(ClickType.Single, at.X, at.Y);

    private bool HasPresses(int count) => Report.Until(() => _companion.Presses.Count == count);

    private void CheckClosing()
    {
        using var editor = new EditorDriver(_instance);
        editor.Editor.SelectPage(1);
        editor.Refresh();
        editor.Type("name", "Weg");
        _report.Verify("asks before changes are lost", !editor.TryClose(MessageBoxResult.Cancel));
        _report.Verify("closes when they may be lost", editor.TryClose(MessageBoxResult.No) && !_manager.Settings["layout"].Contains("Weg"));
    }

    /// <summary>Pages, import, and layouts the website would refuse.</summary>
    private void CheckPages()
    {
        var editor = new LayoutEditor(Catalog.Starter());
        string second = editor.Pages[1].Text("id")!;
        editor.MovePage(1);
        _report.Verify("moves a page", editor.PageIndex == 1 && editor.Pages[0].Text("id") == second);
        editor.DeletePage();
        _report.Verify("deletes a page", editor.Pages.Length == StarterPages - 1);

        var blocked = Catalog.Starter();
        blocked.Objects("pages")[0].Objects("cells").Last()["input"] = new JsonObject(StringComparer.Ordinal) { ["kind"] = "action", ["action"] = "v_eject_all" };
        _report.Verify("import with a blocked action is refused", !editor.Replace(blocked) && editor.Error.Contains(Catalog.T("blocked")) && editor.Pages.Length == StarterPages - 1);
        _report.Verify("import of something else is refused", !editor.Replace(null) && !editor.Replace(new JsonObject(StringComparer.Ordinal) { ["version"] = 2 }));
        _report.Verify("import of an export", editor.Replace(JsonText.Read(_manager.Settings["layout"])) && editor.Pages.Length == StarterPages + 1);
    }

    /// <summary>After a restart of WigiDash Manager.</summary>
    private void CheckRestart()
    {
        _instance.Dispose();

        using (var second = Create())
            _report.Verify("the layout is there after a restart", second.LayoutJson.List("pages").Length == StarterPages + 1);

        _manager.Settings["layout"] = "{ broken";

        using (var third = Create())
            _report.Verify("a broken layout: starter layout and a warning", third.LayoutJson.List("pages").Length == StarterPages && _manager.HasLogged("WARN"));

        CheckLanguageAtStart();
    }

    /// <summary>The language of a cockpit from before there was a choice, and what a change leaves alone.</summary>
    private void CheckLanguageAtStart()
    {
        using (var broken = Create())
        {
            LanguageCheck.Choose(broken, Words.English);
            _report.Verify("another language leaves a broken layout as it is", _manager.Settings["layout"] == "{ broken");
        }

        using (var english = Create())
            _report.Verify("English is there after a restart", Words.Language == Words.English && english.LayoutJson.Objects("pages")[1].Text("name") == "Flight");

        _manager.Settings.TryRemove("language", out _);

        using (Create())
            _report.Verify("a layout from before the choice: German", Words.Language == Words.German);
    }
}
