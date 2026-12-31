using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FgwtCockpit.Widget;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Simulator;

/// <summary>Shows the settings screen as WigiDash Manager does; its button's text must not be cut.</summary>
internal static class SettingsCheck
{
    private static readonly int Pages = Catalog.Starter().List("pages").Length;

    public static void Run(CockpitInstance instance, FakeManager manager, Report report, string folder)
    {
        ShowManagersOwn();

        var control = instance.GetSettingsControl();
        var window = Show(control, 900);
        var button = EditorDriver.All(control).OfType<Button>().Single();
        double text = Visuals(button).OfType<TextBlock>().First().ActualHeight;
        double room = button.ActualHeight - button.Padding.Top - button.Padding.Bottom;
        Report.Info($"button {button.ActualWidth:0}x{button.ActualHeight:0}, its text {text:0} high, room {room:0}");
        report.Verify("with WigiDash Manager's styles the button's text is not cut", room + 0.5 >= text);
        var boxes = EditorDriver.All(control).OfType<ComboBox>().ToList();
        var rules = boxes.Skip(3).ToList();
        CheckDesigns(boxes[2], manager, report);
        report.Verify("a page to choose for each situation", rules.Count == PageRules.All.Count);
        report.Verify("on foot and in a seat: the starter layout's pages", rules[0].Items.Count == Pages + 1 && IsStarterPage(rules[0], "foot") && IsStarterPage(rules[6], "ship"));
        report.Verify(
            "the others: their page, or as in a seat when there is none",
            rules.Skip(1).Take(5).Zip(PageRules.All.Skip(1), (box, rule) => box.Items.Count == Pages + 2 && IsStarterPage(box, rule.DefaultPage)).All(isRight => isRight));
        CheckAuto(control, rules, report);
        control.Measure(new Size(control.ActualWidth, double.PositiveInfinity));
        Report.Info($"settings {control.ActualWidth:0} wide need {control.DesiredSize.Height:0}, have {control.ActualHeight:0}");
        control.InvalidateMeasure();
        EditorDriver.Settle();
        boxes[0].SelectedIndex = 2;
        EditorDriver.Picture(Path.Combine(folder, "settings.png"), control, Brushes.White);
        window.Close();
    }

    private static void CheckAuto(UserControl control, List<ComboBox> rules, Report report)
    {
        var auto = EditorDriver.All(control).OfType<CheckBox>().Single();
        auto.IsChecked = false;
        report.Verify("turned off: no page can be chosen", rules.All(box => !box.IsEnabled));
        auto.IsChecked = true;
        report.Verify("turned on again: they can", rules.All(box => box.IsEnabled));
    }

    /// <summary>The three designs, each kept under the website's id; the first is there without a choice.</summary>
    private static void CheckDesigns(ComboBox box, FakeManager manager, Report report)
    {
        bool isFirst = box.SelectedIndex == 0 && !manager.Settings.ContainsKey("design");
        var kept = new List<string>();

        foreach (int index in new[] { 1, 2, 0 })
        {
            box.SelectedIndex = index;
            kept.Add(manager.Settings["design"]);
        }

        report.Verify("three designs to choose from, and the choice is kept", isFirst && box.Items.Count == 3 && kept.SequenceEqual(["glass", "amber", "station"]));
    }

    /// <summary>Whether a list shows a page of the starter layout, or for one it does not have the page for a seat.</summary>
    private static bool IsStarterPage(ComboBox box, string page)
    {
        bool isThere = Catalog.Starter().Objects("pages").Any(known => known.Text("id") == page);

        return (box.SelectedItem as ComboBoxItem)?.Tag as string == (isThere ? page : PageFollower.LikeSeat);
    }

    /// <summary>The same button with the manager's own style, to compare.</summary>
    private static void ShowManagersOwn()
    {
        var button = new Button
        {
            Content = "Cockpit bearbeiten …",
            Padding = new Thickness(16, 8, 16, 8),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var window = Show(button, 400);
        Report.Info($"the same button with the manager's own style: {button.ActualHeight:0} high");
        window.Close();
    }

    private static Window Show(UIElement content, double width)
    {
        var window = new Window { Content = content, Width = width, Height = 220, Background = Brushes.White };
        EditorDriver.PutAside(window);
        window.Show();
        EditorDriver.Settle();

        return window;
    }

    private static IEnumerable<DependencyObject> Visuals(DependencyObject parent) =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent)).Select(i => VisualTreeHelper.GetChild(parent, i)).SelectMany(child => Visuals(child).Prepend(child));
}
