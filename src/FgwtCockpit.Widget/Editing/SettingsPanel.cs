using System.Windows;
using System.Windows.Controls;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Editing;

/// <summary>What WigiDash Manager shows as the widget's settings: the way into the editor, the size of the text, the design and the pages it turns to by itself.</summary>
internal sealed class SettingsPanel : UserControl
{
    private const double TextSize = 14;

    /// <summary>Five situations beside each other in WigiDash Manager's window.</summary>
    private const double RuleWidth = 160;

    private readonly Func<PanelSettings> _read;

    /// <summary>Builds the panel.</summary>
    /// <param name="read">The settings as they are now; asked again after a change of the language.</param>
    public SettingsPanel(Func<PanelSettings> read)
    {
        _read = read;
        Show();
    }

    private void Show()
    {
        var now = _read();
        var row = new WrapPanel();
        row.Children.Add(EditButton(now.Edit));
        row.Children.Add(Label(Catalog.T("Schriftgröße"), 16));
        row.Children.Add(SizeBox(now.TextScale, now.SetTextSize));
        row.Children.Add(Label(Catalog.T("language"), 16));
        row.Children.Add(LanguageBox(now.SetLanguage));
        row.Children.Add(Label(Catalog.T("design"), 16));
        row.Children.Add(DesignBox(now.Design, now.SetDesign));

        var content = new StackPanel { Margin = new Thickness(12, 4, 12, 4) };
        PlainStyles.Use(content.Resources);
        content.Children.Add(row);
        content.Children.Add(Pages(now));
        content.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 2, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Text = Catalog.T("Die erste Situation, die zutrifft, bestimmt die Seite. Für Live-Werte und Knopfdrücke muss die FGWT Companion App auf diesem PC laufen."),
        });
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content };
    }

    private static WrapPanel Pages(PanelSettings now)
    {
        var pages = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        StackPanel[] rules = [.. now.Rules.Select(rule => Rule(Catalog.T(rule.Name), rule.Choice))];

        foreach (var rule in rules)
            pages.Children.Add(rule);

        Allow(now.IsAuto);

        // In the room the last row of the rules leaves.
        pages.Children.Add(AutoBox(now.IsAuto, isOn =>
        {
            Allow(isOn);
            now.SetAuto(isOn);
        }));

        return pages;

        void Allow(bool isOn)
        {
            foreach (var rule in rules)
                rule.IsEnabled = isOn;
        }
    }

    private ComboBox LanguageBox(Action<string> setLanguage)
    {
        var box = Box();
        box.Width = 104;

        foreach (var (id, name) in Words.Languages)
            box.Items.Add(new ComboBoxItem { Content = name, Tag = id, IsSelected = id == Words.Language });

        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is not ComboBoxItem { Tag: string id } || id == Words.Language)
                return;

            setLanguage(id);
            _ = Dispatcher.BeginInvoke(Show);
        };

        return box;
    }

    private static Button EditButton(Action<Window?> edit)
    {
        var button = new Button
        {
            Content = Catalog.T("Cockpit bearbeiten …"),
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
            Content = Catalog.T("Seiten automatisch wechseln"),
            IsChecked = isAuto,
            FontSize = TextSize,
            Margin = new Thickness(0, 14, 0, 0),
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
        new() { Width = 120, Padding = new Thickness(8, 6, 8, 6), FontSize = TextSize, VerticalAlignment = VerticalAlignment.Center };

    private static ComboBox PageBox(PageChoice choice)
    {
        var box = Box();
        box.Width = RuleWidth;
        box.Items.Add(new ComboBoxItem { Content = Catalog.T("Nicht wechseln"), Tag = PageFollower.NoPage, IsSelected = true });

        // Selected last wins: a page that is no longer there leaves the entry before.
        if (choice.CanFallThrough)
            box.Items.Add(new ComboBoxItem { Content = Catalog.T("Wie sonst im Sitz"), Tag = PageFollower.LikeSeat, IsSelected = choice.Id != PageFollower.NoPage });

        foreach (var page in choice.Pages)
            box.Items.Add(new ComboBoxItem { Content = page.Name, Tag = page.Id, IsSelected = page.Id == choice.Id });

        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is ComboBoxItem { Tag: string id })
                choice.Choose(id);
        };

        return box;
    }

    private static ComboBox DesignBox(string? now, Action<string> setDesign)
    {
        var box = Box();
        box.Width = 104;

        foreach (var (_, id, name) in Designs.All)
            box.Items.Add(new ComboBoxItem { Content = Catalog.T(name), Tag = id, IsSelected = id == now });

        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is ComboBoxItem { Tag: string id })
                setDesign(id);
        };

        return box;
    }

    private static ComboBox SizeBox(float textScale, Action<int> setTextSize)
    {
        var box = Box();
        int now = (int)Math.Round(textScale * 100);

        foreach (var (percent, name) in TextSizes.All)
            box.Items.Add(new ComboBoxItem { Content = Catalog.T(name), Tag = percent, IsSelected = percent == now });

        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is ComboBoxItem { Tag: int percent })
                setTextSize(percent);
        };

        return box;
    }
}
