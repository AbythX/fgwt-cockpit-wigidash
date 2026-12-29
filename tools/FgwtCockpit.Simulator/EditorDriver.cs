using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FgwtCockpit.Widget;
using FgwtCockpit.Widget.Editing;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Simulator;

/// <summary>Uses the editor's real window, outside the screen, through its fields as a player would.</summary>
internal sealed class EditorDriver : IDisposable
{
    /// <summary>Opens the editor of a cockpit.</summary>
    /// <param name="instance">The cockpit.</param>
    public EditorDriver(CockpitInstance instance)
    {
        Window = new EditorWindow(instance.LayoutJson, instance.Live, instance.SaveLayout, 1.15f);
        PutAside(Window);
        Window.Show();
        Settle();
    }

    /// <summary>Gets the window itself, for the mouse and the keys.</summary>
    public EditorWindow Window { get; }

    public LayoutEditor Editor => Window.Editor;

    /// <summary>Gets the selected cell.</summary>
    public JsonObject Cell => Editor.Cell ?? throw new InvalidOperationException("No cell is selected");

    /// <summary>Places a window outside the screen.</summary>
    public static void PutAside(Window window)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        (window.Left, window.Top) = (-20000, 0);
        (window.ShowInTaskbar, window.ShowActivated) = (false, false);
    }

    /// <summary>Lets the window finish what it has to do.</summary>
    public static void Settle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    public static IEnumerable<DependencyObject> All(DependencyObject parent) =>
        LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>().SelectMany(child => All(child).Prepend(child));

    public static void Picture(string path, FrameworkElement content, Brush background)
    {
        Settle();
        var area = new Rect(content.RenderSize);
        var visual = new DrawingVisual();

        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(background, null, area);
            context.DrawRectangle(new VisualBrush(content), null, area);
        }

        var picture = new RenderTargetBitmap((int)content.ActualWidth, (int)content.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        picture.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(picture));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    public void Picture(string path) => Picture(path, (FrameworkElement)Window.Content, Window.Background);

    public void ClickPanel(double x, double y) => Window.PanelClick(x, y);

    public bool IsOn(string tag) => Field<Button>(tag).IsEnabled;

    public bool Has(string tag) => All(Window).OfType<FrameworkElement>().Any(element => tag.Equals(element.Tag));

    public void Save() => Window.Save();

    public void Refresh() => Window.Refresh();

    /// <summary>Closes the window.</summary>
    /// <param name="answer">The answer if it asks.</param>
    /// <returns>Whether it closed.</returns>
    public bool TryClose(MessageBoxResult answer)
    {
        bool isClosed = false;
        Window.Ask = (_, _) => answer;
        Window.Closed += (_, _) => isClosed = true;
        Window.Close();

        return isClosed;
    }

    public void Type(string tag, string text) => Field<TextBox>(tag).Text = text;

    public IReadOnlyList<string> Options(string tag) => [.. Field<ComboBox>(tag).Items.OfType<ComboBoxItem>().Select(item => (string)item.Tag)];

    public void Pick(string tag, string value)
    {
        var box = Field<ComboBox>(tag);
        box.SelectedItem = box.Items.OfType<ComboBoxItem>().Single(item => (string)item.Tag == value);
        Settle();
    }

    public void Click(string tag)
    {
        var button = Field<Button>(tag);

        if (!button.IsEnabled)
            throw new InvalidOperationException(tag + " is off");

        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Settle();
    }

    public void Press(string tag, Key key)
    {
        Field<TextBox>(tag).RaiseEvent(
            new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(Window)!, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        Settle();
    }

    public string Keys(string field) => string.Join("+", Cell.Object(field).List("keys"));

    /// <inheritdoc />
    public void Dispose() => Window.Dispose();

    private T Field<T>(string tag)
        where T : FrameworkElement =>
        All(Window).OfType<T>().FirstOrDefault(element => tag.Equals(element.Tag)) ?? throw new InvalidOperationException("No field " + tag);
}
