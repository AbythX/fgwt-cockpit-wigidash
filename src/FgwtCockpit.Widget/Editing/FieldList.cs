using System.Windows;
using System.Windows.Controls;
using FgwtCockpit.Widget.Catalogs;

namespace FgwtCockpit.Widget.Editing;

/// <summary>The fields on the editor's right side. Each carries its name as its tag, for the check in tools/.</summary>
/// <param name="rebuild">Shows the fields anew: another choice may bring other fields.</param>
/// <param name="redraw">Shows the picture and the error anew; the fields stay, and with them the cursor.</param>
/// <param name="failed">Tells what went wrong with a file.</param>
internal sealed class FieldList(Action rebuild, Action redraw, Action<string> failed)
{
    public StackPanel Panel { get; } = new() { Margin = new Thickness(14) };

    public void Clear() => Panel.Children.Clear();

    /// <summary>Shows the fields anew.</summary>
    public void Rebuild() => rebuild();

    public void Heading(string text) => Add(new TextBlock { Text = text, FontSize = 18, FontWeight = FontWeights.SemiBold });

    public void Note(string text) => Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = EditorBrushes.Quiet });

    /// <summary>A list to choose from.</summary>
    /// <param name="tag">The field's name.</param>
    /// <param name="label">The key of its label.</param>
    /// <param name="options">What there is to choose.</param>
    /// <param name="chosen">What is chosen now.</param>
    /// <param name="change">Takes another choice.</param>
    /// <returns>The list.</returns>
    public ComboBox Choice(string tag, string label, IEnumerable<(string Value, string Text)> options, string? chosen, Action<string> change)
    {
        var box = new ComboBox { Tag = tag, Padding = new Thickness(6, 5, 6, 5), MaxDropDownHeight = 420 };

        foreach (var (value, text) in options)
            box.Items.Add(new ComboBoxItem { Content = text, Tag = value, IsSelected = value == chosen });

        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is not ComboBoxItem { Tag: string value } || value == chosen)
                return;

            change(value);

            // Later: the list is still closing.
            _ = box.Dispatcher.BeginInvoke(rebuild);
        };
        Labelled(Catalog.T(label), box);

        return box;
    }

    /// <summary>A long list with a field that finds its entries by any part of their text, not only by its start.</summary>
    public void SearchableChoice(string tag, string label, IEnumerable<(string Value, string Text)> options, string? chosen, Action<string> change)
    {
        var box = Choice(tag, label, options, chosen, change);
        box.IsTextSearchEnabled = false;

        var filter = new TextBox { Padding = new Thickness(6), Tag = tag + "-search", ToolTip = Catalog.T("Liste filtern") };
        filter.TextChanged += (_, _) =>
        {
            foreach (var item in box.Items.OfType<ComboBoxItem>())
                item.Visibility = ((string)item.Content).IndexOf(filter.Text, StringComparison.OrdinalIgnoreCase) >= 0 ? Visibility.Visible : Visibility.Collapsed;

            box.IsDropDownOpen = filter.Text.Length > 0 && filter.IsKeyboardFocused;
            filter.Focus();
        };
        Labelled("Filter", filter);
    }

    /// <summary>A text field: every letter counts at once.</summary>
    /// <param name="tag">The field's name.</param>
    /// <param name="label">The key of its label.</param>
    /// <param name="text">What it holds now.</param>
    /// <param name="maxLength">How long the text may be.</param>
    /// <param name="change">Takes the new text.</param>
    public void Input(string tag, string label, string? text, int maxLength, Action<string> change)
    {
        var box = new TextBox { Text = text ?? "", MaxLength = maxLength, Tag = tag, Padding = new Thickness(6) };
        box.TextChanged += (_, _) =>
        {
            change(box.Text);
            redraw();
        };
        Labelled(Catalog.T(label), box);
    }

    public void Buttons(IEnumerable<(string Tag, string Text, bool IsEnabled, Action Run)> buttons)
    {
        var row = new WrapPanel();

        foreach (var (tag, text, isEnabled, run) in buttons)
        {
            var button = Button(text, run);
            (button.IsEnabled, button.Tag) = (isEnabled, tag);
            row.Children.Add(button);
        }

        Add(row);
    }

    /// <summary>A button that does something and shows the fields anew; the caller places it.</summary>
    public Button Button(object content, Action run)
    {
        var button = new Button { Content = content, Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 6, 6) };
        button.Click += (_, _) =>
        {
            try
            {
                run();
                rebuild();
            }
            catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException)
            {
                failed(exception.Message);
                redraw();
            }
        };

        return button;
    }

    public void Add(FrameworkElement element)
    {
        if (element.Margin == default)
            element.Margin = new Thickness(0, 6, 0, 2);

        Panel.Children.Add(element);
    }

    private void Labelled(string label, FrameworkElement field)
    {
        Add(new TextBlock { Text = label, FontSize = 12, Foreground = EditorBrushes.Quiet, Margin = new Thickness(0, 4, 0, -5) });
        Add(field);
    }
}
