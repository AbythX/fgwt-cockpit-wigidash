using System.Diagnostics;
using System.IO;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Connection;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Simulator;

/// <summary>Checks what the widget makes of telemetry frames and of the actions that can be held. All values are invented.</summary>
internal static class FrameCheck
{
    private const string Lamp = "telemetry.lightAmplification";

    private const string Fps = "telemetry.game.debug.fps";

    public static void Run(Report report)
    {
        CheckValues(report);
        CheckRedraw(report);
        CheckHoldable(report);
        CheckNames(report);
        Measure();
    }

    /// <summary>Reads a recorded frame: each of its values must be one the editor offers, of the type it says.</summary>
    /// <param name="file">A JSON object with the frame as <c>frame</c>, as in <c>deck.frame</c>.</param>
    /// <returns>The exit code.</returns>
    public static int Read(string file)
    {
        var report = new Report();
        var values = JsonText.Read(File.ReadAllText(file)).Object("frame") is { } frame ? FrameValues.Of(frame) : [];
        string[] unknown = [.. values.Keys.Where(name => Catalog.Value(name) is null)];
        string[] different = [.. values.Where(value => Catalog.Value(value.Key) is { } known && !IsOfType(value.Value, known)).Select(value => value.Key)];

        foreach (var value in values)
            Report.Info($"{value.Key} = {ValueText.Of(value.Value, value.Key)}");

        report.Verify($"{values.Count} values", values.Count > 0);
        report.Verify("the editor offers all of them " + string.Join(", ", unknown), unknown.Length == 0);
        report.Verify("they are of the type it says " + string.Join(", ", different), different.Length == 0);

        return report.Finish();
    }

    private static bool IsOfType(object? value, CatalogValue known) => known.Type switch
    {
        "number" => JsonRead.Number(value) is not null,
        "boolean" => value is bool,
        "state" => known.States.Contains(value as string, StringComparer.Ordinal),
        _ => value is string,
    };

    private static DeckState State(string cells) =>
        new(new Layout(JsonText.Read($$"""{"version":1,"pages":[{"id":"p","name":"P","cols":4,"rows":4,"cells":[{{cells}}]}]}""")!));

    private static bool Take(DeckState state, string message) => state.Take(JsonText.Read(message)!);

    private static bool TakeFrame(DeckState state, string frame) => Take(state, $$"""{"type":"deck.frame","at":"2026-12-28T15:00:00.000Z","frame":{{frame}}}""");

    private static string ShipLamp(string isOn) => """{"vehicle":{"state":{"flight":{"settings":{"flight_light_amplification":""" + isOn + "}}}}}";

    private static void CheckValues(Report report)
    {
        var state = State("");
        Take(state, """{"type":"deck.values","full":true,"values":{"telemetry.speed":5}}""");
        TakeFrame(
            state,
            """{"vehicle":{"state":{"master_mode":{"mode":"VEHICLE_MASTER_MODE_SCM","spooled":false},"#99":1}},"weapons":{"weapons":[{"name":"A"},{"name":"B"}],"countermeasures":[]}}""");
        report.Verify(
            "frame: fields, lists with their count, defaults",
            state.Value("telemetry.vehicle.state.master_mode.spooled") is false && state.Value("telemetry.weapons.weapons") is 2
                && state.Value("telemetry.weapons.weapons.1.name") is "B" && state.Value("telemetry.weapons.countermeasures") is 0);
        report.Verify("frame: unknown fields are left out, the app's own values stay", !state.Values.Keys.Any(name => name.Contains('#')) && state.Value("telemetry.speed") is 5);
        report.Verify("frame: a state in words", ValueText.Of(state.Value("telemetry.vehicle.state.master_mode.mode"), "telemetry.vehicle.state.master_mode.mode") == "SCM");

        TakeFrame(state, ShipLamp("true"));
        report.Verify("frame: replaces the one before", state.Value("telemetry.weapons.weapons") is null && state.Value(Lamp) is true);
        TakeFrame(state, """{"turret":{"light_amplification":false},"vehicle":{"state":{"flight":{"settings":{"flight_light_amplification":true}}}}}""");
        report.Verify("LAMP: the turret's counts first", state.Value(Lamp) is false);
        Take(state, """{"type":"deck.values","full":true,"values":{"telemetry.speed":6}}""");
        report.Verify("all named values anew: the frame's stay", state.Value(Lamp) is false && state.Value("telemetry.speed") is 6);
        TakeFrame(state, "{}");
        report.Verify("empty frame: only its values are gone", state.Value(Lamp) is null && state.Value("telemetry.speed") is 6);
        TakeFrame(state, ShipLamp("true"));
        state.Connected(false);
        report.Verify("disconnected: nothing is left", state.Values.Count == 0);
    }

    private static void CheckRedraw(Report report)
    {
        var state = State(
            """{"id":"a","kind":"button","x":0,"y":0,"w":1,"h":1,"label":"LAMP","mode":"tap","input":{"kind":"action","action":"v_light_amplification_toggle"}}""");
        TakeFrame(state, ShipLamp("false"));
        report.Verify("LAMP button shows its state by itself", state.StateNameOf(state.Page.Cells[0]) == Lamp);
        report.Verify("redraws for a value on the page", TakeFrame(state, ShipLamp("true")));
        report.Verify(
            "does not redraw for one that is not",
            !TakeFrame(state, """{"game":{"debug":{"fps":61.5}},"vehicle":{"state":{"flight":{"settings":{"flight_light_amplification":true}}}}}""") && JsonRead.Number(state.Value(Fps)) is 61.5);

        const string Lit = """{"id":"b","kind":"button","x":0,"y":0,"w":1,"h":1,"label":"LAMP","mode":"tap","input":{"kind":"action","action":"v_light_amplification_toggle"},"binding":{"value":"telemetry.lightAmplification","op":"truthy"}}""";
        var bound = State(Lit);
        TakeFrame(bound, ShipLamp("false"));
        var cell = bound.Page.Cells[0];
        bound.Pressed(cell, "1", wasSent: true);
        Take(bound, """{"type":"deck.result","id":"1","status":"accepted"}""");
        TakeFrame(bound, ShipLamp("true"));
        report.Verify("a frame lights a button and confirms its tap", cell.IsLit(bound.Values) && bound.FeedbackOf(cell)?.Status == FeedbackStatus.Confirmed);
    }

    private static void CheckHoldable(Report report)
    {
        // The published list has v_open_all_doors as one that cannot be held.
        var state = State(
            """{"id":"a","kind":"button","x":0,"y":0,"w":1,"h":1,"label":"A","mode":"hold","input":{"kind":"action","action":"v_open_all_doors"}},{"id":"b","kind":"button","x":1,"y":0,"w":1,"h":1,"label":"B","mode":"hold","input":{"kind":"keys","keys":["L"]}}""");

        bool Holds(int cell, string holdable)
        {
            Take(state, $$"""{"type":"deck.companion","connected":true,"capabilities":{"actions":["v_open_all_doors"],{{holdable}}"keys":true,"game":"focused"} }""");

            return PressMessage.Of("1", state.Page.Cells[cell], state).ContainsKey("holdMs");
        }

        report.Verify("hold: an older app, the published list counts", !Holds(0, ""));
        report.Verify("hold: what the game says counts", Holds(0, """ "holdable":["v_open_all_doors"], """));
        report.Verify("hold: none can be held, keys still can", !Holds(0, """ "holdable":[], """) && Holds(1, """ "holdable":[], """));
        Take(state, """{"type":"deck.companion","connected":true,"capabilities":{"actions":[],"holdable":[],"keys":true,"game":"stopped"}}""");
        report.Verify("hold: the game does not run, the published list counts", Actions.IsHoldable("v_invoke_ping", state.Holdable) && !Actions.IsHoldable("v_open_all_doors", state.Holdable));
    }

    private static void CheckNames(Report report)
    {
        string[] refused = [.. Catalog.Values.Select(value => value.Name).Where(name => !FieldRules.IsValueName(name))];
        report.Verify("a layout may have every value of the catalog " + string.Join(", ", refused), refused.Length == 0);
        report.Verify("but not just any text", !FieldRules.IsValueName("telemetry") && !FieldRules.IsValueName("telemetry..a") && !FieldRules.IsValueName("telemetry.a b"));
        report.Verify("other entries of a list are like its first", Catalog.Value("telemetry.weapons.countermeasures.3.type")?.States.Count == 3);
    }

    /// <summary>What a frame with every field costs.</summary>
    private static void Measure()
    {
        const int Times = 300;
        var frame = new JsonObject(StringComparer.Ordinal);

        foreach (var value in Catalog.Values.Where(value => value.Name.Count(letter => letter == '.') > 1 && !value.Name.Contains(".0")))
        {
            string[] path = value.Name.Split('.');
            var at = frame;

            foreach (string part in path.Skip(1).Take(path.Length - 2))
                at = at.Object(part) ?? (JsonObject)(at[part] = new JsonObject(StringComparer.Ordinal))!;

            at[path[path.Length - 1]] = value.Type switch { "number" => 123.456, "boolean" => true, "state" => value.States[0], _ => "Erfundener Text" };
        }

        string line = JsonText.Write(new JsonObject(StringComparer.Ordinal) { ["type"] = "deck.frame", ["frame"] = frame });
        var state = new DeckState(new Layout(Catalog.Starter()));
        Take(state, line);
        var watch = Stopwatch.StartNew();

        for (int i = 0; i < Times; i++)
            Take(state, line);

        Report.Info($"a frame of {line.Length} characters, {state.Values.Count} values: {watch.Elapsed.TotalMilliseconds / Times:0.00} ms to read");
    }
}
