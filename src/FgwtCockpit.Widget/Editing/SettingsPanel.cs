using System.Windows;
using System.Windows.Controls;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Editing;

/// <summary>What WigiDash Manager shows as the widget's settings: the way into the editor, the size of the text and the pages it turns to by itself.</summary>
internal sealed class SettingsPanel : UserControl
{
    private const double TextSize = 14;

    /// <summary>Builds the panel.</summary>
    /// <param name="textScale">The size of the text now.</param>
    /// <param name="setTextSize">Takes another size, in percent.</param>
    /// <param name="edit">Opens the editor over the given window.</param>
    /// <param name="seated">The page for a seat.</param>
    /// <param name="foot">The page for walking.</param>
    public SettingsPanel(float textScale, Action<int> setTextSize, Action<Window?> edit, PageChoice seated, PageChoice foot)
    {
        var button = new Button
        {
            Content = "Cockpit bearbeiten …",
            Padding = new Thickness(18, 9, 18, 9),
            FontSize = TextSize,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        button.Click += (_, _) => edit(Window.GetWindow(this));

        var row = new WrapPanel();
        row.Children.Add(button);
        row.Children.Add(Label("Schriftgröße", 24));
        row.Children.Add(SizeBox(textScale, setTextSize));

        var pages = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        pages.Children.Add(Label("Automatisch wechseln: im Schiff zu", 0));
        pages.Children.Add(PageBox(seated));
        pages.Children.Add(Label("zu Fuß zu", 16));
        pages.Children.Add(PageBox(foot));

        var content = new StackPanel { Margin = new Thickness(12) };
        PlainStyles.Use(content.Resources);
        content.Children.Add(row);
        content.Children.Add(pages);
        content.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 10, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Text = "Seiten, Knöpfe, Aktionen, Tasten und Telemetriewerte. Für Live-Werte und Knopfdrücke muss die FGWT Companion App auf diesem PC laufen.",
        });
        Content = content;
    }

    private static TextBlock Label(string text, double left) =>
        new() { Text = text, FontSize = TextSize, Margin = new Thickness(left, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };

    private static ComboBox Box() =>
        new() { Width = 150, Padding = new Thickness(8, 6, 8, 6), FontSize = TextSize, VerticalAlignment = VerticalAlignment.Center };

    private static ComboBox PageBox(PageChoice choice)
    {
        var box = Box();
        box.Items.Add(new ComboBoxItem { Content = "Nicht wechseln", Tag = PageFollower.NoPage, IsSelected = true });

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
