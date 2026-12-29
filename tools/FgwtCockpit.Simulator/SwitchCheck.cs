using System.IO;
using FgwtCockpit.Widget;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Simulator;

/// <summary>Makes switches in the editor and a key of one again, and leaves the layout as it was.</summary>
internal static class SwitchCheck
{
    private static readonly string[] SwitchFields = ["face", "onText", "offText", "offColor", "offCompare", "guard"];

    public static void Run(CockpitInstance instance, Report report, string folder)
    {
        using var editor = new EditorDriver(instance);
        editor.Editor.AddPage();
        editor.Refresh();
        editor.Type("name", "Schalter");
        MakeLever(editor, report);
        editor.Picture(Path.Combine(folder, "editor-switch.png"));
        MakeSlide(editor, report);
        MakeRocker(editor, report);
        CheckNeeds(editor, report);
        CheckSides(report);
        editor.Save();
        var saved = instance.LayoutJson;
        report.Verify("switches are saved, and valid", !editor.Editor.IsDirty && saved.Objects("pages").Last().Text("name") == "Schalter" && LayoutRules.ProblemsOf(saved).Count == 0);
        editor.Editor.DeletePage();
        editor.Save();
        report.Verify("closes after the page is gone again", !editor.Editor.IsDirty && editor.TryClose(System.Windows.MessageBoxResult.Cancel));
    }

    /// <summary>The landing gear: neither side while it moves.</summary>
    private static void MakeLever(EditorDriver editor, Report report)
    {
        MakeButton(editor, 0, "Fahrwerk", "v_deploy_landing_system");
        report.Verify("a key has no fields of a switch", !editor.Has("onText") && !editor.Has("guard"));
        editor.Pick("face", CellFace.Lever);
        report.Verify("a switch without a binding has no off value", editor.Has("onText") && !editor.Has("offCompare"));
        editor.Pick("binding", "telemetry.gear");
        editor.Pick("op", "eq");
        editor.Pick("compare", "deployed");
        editor.Pick("activeInput", "action");
        editor.Pick("activeInput-action", "v_retract_landing_system");
        editor.Pick("offCompare", "retracted");
        editor.Type("onText", "Unten");
        editor.Type("offText", "Oben");
        var cell = new Cell(editor.Cell);
        report.Verify(
            "lever: down, up, and neither while it moves",
            cell.IsSwitch && IsOn(cell, "deployed") == true && IsOn(cell, "retracted") == false && IsOn(cell, "deploying") is null);
        report.Verify("lever: each side sends its own", cell.InputOf(isOn: true).Text("action") == "v_deploy_landing_system" && cell.InputOf(isOn: false).Text("action") == "v_retract_landing_system");
    }

    private static void MakeSlide(EditorDriver editor, Report report)
    {
        MakeButton(editor, 1, "Licht", "v_lights_on");
        editor.Pick("face", CellFace.Slide);
        editor.Pick("binding", "telemetry.lights");
        editor.Pick("guard", "off");
        editor.Pick("offColor", "red");
        editor.Pick("offCompare", "false");
        report.Verify("slide: guarded when turned off only", new Cell(editor.Cell).IsGuarded(isOn: false) && !new Cell(editor.Cell).IsGuarded(isOn: true));
        report.Verify("slide: a yes/no value for off", editor.Cell.Get("offCompare") is false && editor.Cell.Text("offColor") == "red");
        editor.Pick("offCompare", "");
        report.Verify("the off value can be left empty again", !editor.Cell.ContainsKey("offCompare"));
        editor.Pick("offCompare", "false");
        editor.Pick("binding", "telemetry.speed");
        report.Verify("another value takes the off value with it", !editor.Cell.ContainsKey("offCompare"));
        editor.Type("offCompare", "20");
        report.Verify("a number for off", JsonRead.Number(editor.Cell.Get("offCompare")) is 20);
        editor.Type("offCompare", "");
        report.Verify("and none again", !editor.Cell.ContainsKey("offCompare"));
    }

    /// <summary>What a button needs comes from its action until something else is chosen.</summary>
    private static void CheckNeeds(EditorDriver editor, Report report)
    {
        report.Verify("needs: by the action", new Cell(editor.Cell).Needs.SequenceEqual([Needs.Seat]) && !editor.Cell.ContainsKey("needs"));
        editor.Pick("needs", Needs.Nothing);
        report.Verify("needs: none", new Cell(editor.Cell).Needs.Count == 0);
        editor.Pick("needs", "");
        report.Verify("needs: by the action again", !editor.Cell.ContainsKey("needs"));
        report.Verify(
            "needs: the pilot and power for VTOL, a seat for lights, nothing for the map and the torch",
            Needs.Of("v_vtol_on").SequenceEqual([Needs.Seat, Needs.Pilot, Needs.Power]) && Needs.Of("v_lights_on").SequenceEqual([Needs.Seat])
            && Needs.Of("v_starmap").Count == 0 && Needs.Of("toggle_flashlight").Count == 0 && Needs.Of(action: null).Count == 0);
    }

    /// <summary>With an older Companion app a slide switch does not know how it is: then its halves count.</summary>
    private static void CheckSides(Report report)
    {
        var cell = new Cell(new JsonObject(StringComparer.Ordinal) { ["face"] = CellFace.Slide });
        var area = new System.Drawing.RectangleF(100, 100, 100, 80);
        report.Verify(
            "slide: turns over anywhere; unknown, left is off and right is on",
            SwitchFace.SideAt(cell, area, 110, 140, now: false) && !SwitchFace.SideAt(cell, area, 190, 140, now: true)
            && !SwitchFace.SideAt(cell, area, 110, 140, now: null) && SwitchFace.SideAt(cell, area, 190, 140, now: null));
    }

    /// <summary>A rocker that becomes a key again.</summary>
    private static void MakeRocker(EditorDriver editor, Report report)
    {
        MakeButton(editor, 2, "Türen", "v_open_all_doors");
        editor.Pick("face", CellFace.Rocker);
        editor.Pick("binding", "telemetry.doorsOpen");
        editor.Type("onText", "Auf");
        editor.Pick("offColor", "blue");
        editor.Pick("offCompare", "false");
        editor.Pick("guard", "on");
        report.Verify("rocker: all of its fields", SwitchFields.Count(editor.Cell.ContainsKey) == SwitchFields.Length - 1);
        editor.Pick("face", CellFace.Push);
        report.Verify("a key again: nothing of a switch is left", !SwitchFields.Any(editor.Cell.ContainsKey) && editor.Cell.Object("binding") is not null);
    }

    private static void MakeButton(EditorDriver editor, int column, string label, string action)
    {
        editor.ClickPlace(column, 0);
        editor.Type("label", label);
        editor.Pick("input", "action");
        editor.Pick("input-action", action);
    }

    private static bool? IsOn(Cell cell, string value) => cell.IsOn(new JsonObject(StringComparer.Ordinal) { [cell.Binding!.Value] = value });
}
