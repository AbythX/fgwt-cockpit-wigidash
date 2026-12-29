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

    /// <summary>Taps a cell of the starter layout.</summary>
    /// <param name="page">The page's id; it must be the one shown.</param>
    /// <param name="label">The cell's label.</param>
    /// <param name="height">How far down in the cell, from 0 to 1: a switch has its sides above each other.</param>
    /// <param name="click">The kind of touch.</param>
    public void Tap(string page, string label, double height = 0.5, ClickType click = ClickType.Single)
    {
        var place = PanelPlaces.CellOf(page, label);
        Instance.ClickEvent(click, (int)(place.Left + (place.Width / 2)), (int)(place.Top + (place.Height * height)));
    }

    /// <summary>Taps the key of a page of the starter layout; the one after the last is for turning by itself.</summary>
    public void TapPage(int index) => Instance.ClickEvent(ClickType.Single, 44, (int)((index + 0.5) * 592 / 9));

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
