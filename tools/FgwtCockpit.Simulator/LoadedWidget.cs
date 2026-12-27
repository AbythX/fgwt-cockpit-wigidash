using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using WigiDashWidgetFramework;
using WigiDashWidgetFramework.WidgetUtility;

namespace FgwtCockpit.Simulator;

/// <summary>The widget's DLL loaded from its path, as WigiDash Manager does, with one cockpit and the pictures it draws.</summary>
internal sealed class LoadedWidget : IDisposable
{
    private readonly object _gate = new();

    private readonly string _folder;

    private Bitmap? _last;

    private int _frames;

    /// <summary>Loads the widget and starts a cockpit.</summary>
    /// <param name="dll">The DLL's full path.</param>
    /// <param name="folder">Where pictures are saved.</param>
    /// <param name="manager">Keeps the settings.</param>
    public LoadedWidget(string dll, string folder, FakeManager manager)
    {
        _folder = folder;
        Directory.CreateDirectory(folder);
        Type = Assembly.LoadFile(dll).GetTypes().Single(type => type.IsPublic && typeof(IWidgetObject).IsAssignableFrom(type));
        Widget = (IWidgetObject)Activator.CreateInstance(Type);
        Widget.WidgetManager = manager.Manager;
        Size = Widget.SupportedSizes.Single();
        Instance = Widget.CreateWidgetInstance(Size, Guid.NewGuid());
        Instance.WidgetUpdated += (_, update) => Take(update.WidgetBitmap);
    }

    public Type Type { get; }

    public IWidgetObject Widget { get; }

    public WidgetSize Size { get; }

    public IWidgetInstance Instance { get; }

    public int Frames => Volatile.Read(ref _frames);

    public Size PictureSize
    {
        get
        {
            lock (_gate)
                return _last?.Size ?? default;
        }
    }

    /// <summary>Taps the middle of a place in the grid.</summary>
    public void Tap(int column, int row, int columns, int rows, ClickType click = ClickType.Single) =>
        Instance.ClickEvent(click, (int)((column + 0.5) * 1016 / columns), 60 + (int)((row + 0.5) * 532 / rows));

    public void Save(string name)
    {
        lock (_gate)
            _last?.Save(Path.Combine(_folder, name + ".png"), ImageFormat.Png);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Instance.Dispose();

        lock (_gate)
            _last?.Dispose();
    }

    private void Take(Bitmap picture)
    {
        lock (_gate)
        {
            _last?.Dispose();
            _last = new Bitmap(picture);
        }

        Interlocked.Increment(ref _frames);
    }
}
