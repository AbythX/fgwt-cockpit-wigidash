using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FgwtCockpit.Widget;

namespace FgwtCockpit.Simulator;

/// <summary>Shows the settings screen as WigiDash Manager does; its button's text must not be cut.</summary>
internal static class SettingsCheck
{
    public static void Run(CockpitInstance instance, Report report, string folder)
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
        report.Verify("offers the starter layout's pages for ship and foot", boxes.Count == 3 && boxes[1].SelectedIndex == 1 && boxes[2].SelectedIndex == 2);
        boxes[0].SelectedIndex = 2;
        EditorDriver.Picture(Path.Combine(folder, "settings.png"), control, Brushes.White);
        window.Close();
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
