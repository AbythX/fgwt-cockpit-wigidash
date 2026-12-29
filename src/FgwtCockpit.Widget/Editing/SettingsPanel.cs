using System.Windows;
using System.Windows.Controls;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Editing;

/// <summary>What WigiDash Manager shows as the widget's settings: the way into the editor, the size of the text and the pages it turns to by itself.</summary>
internal sealed class SettingsPanel : UserControl
{
    private const double TextSize = 14;

    /// <summary>Five situations beside each other in WigiDash Manager's window.</summary>
    private const double RuleWidth = 160;

    /// <summary>Builds the panel.</summary>
    /// <param name="textScale">The size of the text now.</param>
    /// <param name="setTextSize">Takes another size, in percent.</param>
    /// <param name="edit">Opens the editor over the given window.</param>
    /// <param name="rules">The situations in the order they are looked at, each with its page.</param>
    /// <param name="isAuto">Whether the pages turn by themselves.</param>
    /// <param name="setAuto">Turns that on or off.</param>
    public SettingsPanel(
        float textScale, Action<int> setTextSize, Action<Window?> edit, IReadOnlyList<(string Name, PageChoice Choice)> rules, bool isAuto, Action<bool> setAuto)
    {
        var pages = new WrapPanel { Margin = new Thickness(0, 4, 0, 0), IsEnabled = isAuto };

        foreach (var (name, choice) in rules)
            pages.Children.Add(Rule(name, choice));

        var row = new WrapPanel();
        row.Children.Add(EditButton(edit));
        row.Children.Add(Label("Schriftgröße", 24));
        row.Children.Add(SizeBox(textScale, setTextSize));
        row.Children.Add(AutoBox(isAuto, isOn =>
        {
            pages.IsEnabled = isOn;
            setAuto(isOn);
        }));

        var content = new StackPanel { Margin = new Thickness(12, 4, 12, 4) };
        PlainStyles.Use(content.Resources);
        content.Children.Add(row);
        content.Children.Add(pages);
        content.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 2, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Text = "Die erste Situation, die zutrifft, bestimmt die Seite. Für Live-Werte und Knopfdrücke muss die FGWT Companion App auf diesem PC laufen.",
        });
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content };
    }

    private static Button EditButton(Action<Window?> edit)
    {
        var button = new Button
        {
            Content = "Cockpit bearbeiten …",
            Padding = new Thickness(18, 9, 18, 9),
            FontSize = TextSize,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        button.Click += (_, _) => edit(Window.GetWindow(button));

        return button;
    }

    private static CheckBox AutoBox(bool isAuto, Action<bool> setAuto)
    {
        var box = new CheckBox
        {
            Content = "Seiten automatisch wechseln",
            IsChecked = isAuto,
            FontSize = TextSize,
            Margin = new Thickness(24, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        box.Checked += (_, _) => setAuto(true);
        box.Unchecked += (_, _) => setAuto(false);

        return box;
    }

    private static StackPanel Rule(string name, PageChoice choice)
    {
        var rule = new StackPanel { Margin = new Thickness(0, 0, 12, 4) };
        rule.Children.Add(new TextBlock { Text = name, FontSize = 12, Margin = new Thickness(0, 0, 0, 2) });
        rule.Children.Add(PageBox(choice));

        return rule;
    }

    private static TextBlock Label(string text, double left) =>
        new() { Text = text, FontSize = TextSize, Margin = new Thickness(left, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };

    private static ComboBox Box() =>
        new() { Width = 150, Padding = new Thickness(8, 6, 8, 6), FontSize = TextSize, VerticalAlignment = VerticalAlignment.Center };

    private static ComboBox PageBox(PageChoice choice)
    {
        var box = Box();
        box.Width = RuleWidth;
        box.Items.Add(new ComboBoxItem { Content = "Nicht wechseln", Tag = PageFollower.NoPage, IsSelected = true });

        // Selected last wins: a page that is no longer there leaves the entry before.
        if (choice.CanFallThrough)
            box.Items.Add(new ComboBoxItem { Content = "Wie sonst im Sitz", Tag = PageFollower.LikeSeat, IsSelected = choice.Id != PageFollower.NoPage });

        foreach (var page in choice.Pages)
            box.Items.Add(new ComboBoxItem { Content = page.Name, Tag = page.Id, IsSelected = page.Id == choice.Id });

        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is ComboBoxItem { Tag: string id })
                choice.Choose(id);
        };

        return box;
    }

    private static ComboBox SizeBox(float textScale, Action<int> setTextSize)
    {
        var box = Box();
        int now = (int)Math.Round(textScale * 100);

        foreach (var (percent, name) in TextSizes.All)
            box.Items.Add(new ComboBoxItem { Content = name, Tag = percent, IsSelected = percent == now });

        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is ComboBoxItem { Tag: int percent })
                setTextSize(percent);
        };

        return box;
    }
}
