using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FgwtCockpit.Widget;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Simulator;

/// <summary>Changes the language in the settings and back; the player's own words must stay.</summary>
internal static class LanguageCheck
{
    /// <summary>Words of the start layout that are the same in both languages.</summary>
    private static readonly string[] Alike =
        ["VTOL", "Start", "Scan", "Quantum", "G-Safe", "Limit \u2212", "Limit +", "Wind", "ESP", "mobiGlas", "Ping", "LAMP", "HUD Plus", "Gimbal", "PIP-Fade"];

    public static void Run(CockpitInstance instance, FakeManager manager, Report report, string folder)
    {
        CheckWords(report);
        var layout = instance.LayoutJson;
        Button(layout, "ship", "VTOL")["label"] = "Senkrecht";
        report.Verify("a label of the player's own is saved", instance.SaveLayout(layout));
        string german = JsonText.Write(instance.LayoutJson);

        var control = instance.GetSettingsControl();
        var window = new Window { Content = control, Width = 900, Height = 220, Background = Brushes.White };
        EditorDriver.PutAside(window);
        window.Show();
        EditorDriver.Settle();
        Pick(control, Words.English);
        report.Verify("English: the settings", Texts(control).Contains("Text size") && manager.Settings["language"] == "en");
        SettingsPicture(control, folder);
        var english = instance.LayoutJson;
        report.Verify("English: the start layout's words, saved", Button(english, "ship", "Coupling") is not null && manager.Settings["layout"].Contains("\"Coupling\""));
        report.Verify("English: the player's own word stays", Button(english, "ship", "Senkrecht") is not null);
        EditorPicture(instance, folder);
        Pick(control, Words.German);
        report.Verify("German again: the same layout as before", JsonText.Write(instance.LayoutJson) == german && Texts(control).Contains("Schriftgröße"));
        window.Close();
        Button(layout, "ship", "Senkrecht")["label"] = "VTOL";
        report.Verify("as it was", instance.SaveLayout(layout));
    }

    /// <summary>Chooses a language on the settings screen.</summary>
    public static void Choose(CockpitInstance instance, string language)
    {
        var control = instance.GetSettingsControl();
        var window = new Window { Content = control, Width = 900, Height = 220 };
        EditorDriver.PutAside(window);
        window.Show();
        EditorDriver.Settle();
        Pick(control, language);
        window.Close();
    }

    /// <summary>Every word of the start layout, the rules and the switches' words has an English one.</summary>
    private static void CheckWords(Report report)
    {
        string[] german = WordsOf(Catalog.Starter());
        Words.Language = Words.English;
        string[] english = WordsOf(Catalog.Starter());
        bool hasRules = PageRules.All.All(rule => rule.Id == "quantum" || Catalog.T(rule.Name) != rule.Name);
        report.Verify("numbers are written the English way", Words.Numbers.NumberFormat.NumberDecimalSeparator == ".");
        Words.Language = Words.German;
        string[] missing = [.. german.Zip(english, (word, other) => word == other ? word : "").Where(word => word.Length > 0).Except(Alike, StringComparer.Ordinal).Distinct(StringComparer.Ordinal)];
        report.Verify("every word of the start layout has an English one: " + string.Join(", ", missing), missing.Length == 0 && hasRules);
    }

    private static string[] WordsOf(JsonObject layout) =>
        [.. layout.Objects("pages").SelectMany(page => page.Objects("cells").Select(cell => cell.Text("label")!).Prepend(page.Text("name")!))];

    private static JsonObject Button(JsonObject layout, string page, string label) =>
        layout.Objects("pages").Single(known => known.Text("id") == page).Objects("cells").First(cell => cell.Text("label") == label);

    private static void SettingsPicture(UserControl control, string folder)
    {
        control.Measure(new Size(control.ActualWidth, double.PositiveInfinity));
        Report.Info($"English settings need {control.DesiredSize.Height:0}, have {control.ActualHeight:0}");
        control.InvalidateMeasure();
        EditorDriver.Settle();
        EditorDriver.Picture(Path.Combine(folder, "settings-en.png"), control, Brushes.White);
    }

    private static void EditorPicture(CockpitInstance instance, string folder)
    {
        using var editor = new EditorDriver(instance);
        editor.Editor.SelectPage(1);
        editor.Refresh();
        editor.ClickPlace(2, 3);
        editor.Picture(Path.Combine(folder, "editor-en.png"));
    }

    private static void Pick(UserControl control, string language)
    {
        var box = EditorDriver.All(control).OfType<ComboBox>().ElementAt(1);
        box.SelectedItem = box.Items.OfType<ComboBoxItem>().Single(item => (string)item.Tag == language);
        EditorDriver.Settle();
    }

    private static string[] Texts(UserControl control) => [.. EditorDriver.All(control).OfType<TextBlock>().Select(text => text.Text)];
}
