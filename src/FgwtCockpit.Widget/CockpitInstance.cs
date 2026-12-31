using System.Drawing;
using System.Globalization;
using System.Windows.Controls;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Connection;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.Editing;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;
using FgwtCockpit.Widget.State;
using WigiDashWidgetFramework;
using WigiDashWidgetFramework.WidgetUtility;

namespace FgwtCockpit.Widget;

/// <summary>One cockpit on the panel: takes the Companion's messages and the taps, and draws when something changed.</summary>
public sealed class CockpitInstance : IWidgetInstance
{
    private const string DefaultPipe = "fgwt-companion-deck";

    /// <summary>At most ten pictures a second; how many the panel shows is not measured yet.</summary>
    /// <summary>What is kept for pages that do not turn by themselves.</summary>
    private const string Off = "0";

    private const int FrameMs = 100;

    private readonly WidgetHost _host;

    /// <summary>Guards the state, the layout and whether something changed.</summary>
    private readonly object _gate = new();

    /// <summary>Held while a picture is made and handed over.</summary>
    private readonly object _drawing = new();

    private readonly DeckState _state;

    private readonly PageFollower _follower = new();

    private readonly DeckRenderer _renderer;

    private readonly DeckPipe _pipe;

    private readonly Timer _timer;

    private readonly PictureShelf _shelf = new();

    private JsonObject _layout;

    private bool _isDirty = true;

    private volatile bool _isAsleep;

    private volatile bool _isDisposed;

    private int _drawnSecond = -1;

    /// <summary>Starts a cockpit with what was saved for it.</summary>
    /// <param name="widget">The widget it belongs to.</param>
    /// <param name="size">Its size in the panel's grid.</param>
    /// <param name="instanceGuid">Its id in the WigiDash profile.</param>
    public CockpitInstance(CockpitWidget widget, WidgetSize size, Guid instanceGuid)
    {
        (WidgetObject, WidgetSize, Guid) = (widget, size, instanceGuid);
        _host = new WidgetHost(widget, this);

        Catalog.Begin(_host.Load("language"), hasLayout: _host.Load("layout") is not null);

        _layout = LoadLayout();
        _state = new DeckState(new Layout(_layout)) { TextScale = TextSizes.Of(_host.Load("text")), DesignId = _host.Load("design") };
        _state.Use(_state.Layout, _host.Load("page"));
        _follower.IsAuto = _state.IsAuto = _host.Load("auto") != Off;

        foreach (var rule in PageRules.All)
            _follower.Choose(rule.Id, _host.Load(rule.Setting) ?? rule.DefaultPage);

        _renderer = new DeckRenderer(size.ToSize());
        _pipe = new DeckPipe(_host.Load("pipe") ?? DefaultPipe, Receive, Connected, exception => _host.Log(LogLevel.WARN, "Pipe: " + exception.Message));
        _timer = new Timer(_ => Tick(), null, FrameMs, FrameMs);
    }

    /// <inheritdoc />
    public event WidgetUpdatedEventHandler? WidgetUpdated;

    /// <inheritdoc />
    public IWidgetObject WidgetObject { get; }

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "IWidgetInstance names it so.")]
    public Guid Guid { get; }

    /// <inheritdoc />
    public WidgetSize WidgetSize { get; }

    /// <summary>Gets a copy of the layout in use, as the editor and an export have it.</summary>
    internal JsonObject LayoutJson
    {
        get
        {
            lock (_gate)
                return JsonText.Clone(_layout);
        }
    }

    /// <inheritdoc />
    public void RequestUpdate()
    {
        lock (_gate)
            _isDirty = true;
    }

    /// <inheritdoc />
    public UserControl GetSettingsControl() => new SettingsPanel(ReadSettings);

    /// <inheritdoc />
    public void EnterSleep() => _isAsleep = true;

    /// <inheritdoc />
    public void ExitSleep()
    {
        _isAsleep = false;
        RequestUpdate();
    }

    /// <inheritdoc />
    public void ClickEvent(ClickType click_type, int x, int y)
    {
        lock (_gate)
        {
            switch (click_type)
            {
                case ClickType.SwipeLeft:
                    SelectPage(_state.PageIndex + 1);
                    break;

                case ClickType.SwipeRight:
                    SelectPage(_state.PageIndex - 1);
                    break;

                // One touch event is one press, never two.
                case ClickType.Single or ClickType.Double or ClickType.Long:
                    Tap(x, y);
                    break;
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        _timer.Dispose();
        _pipe.Dispose();

        lock (_drawing)
            _renderer.Dispose();
    }

    /// <summary>What the editor shows of the running cockpit.</summary>
    internal LiveView Live()
    {
        lock (_gate)
            return new LiveView(_state.IsOnline, _state.Actions, _state.Holdable, new JsonObject(_state.Values, StringComparer.Ordinal));
    }

    /// <summary>Keeps the layout with the WigiDash profile and shows it at once.</summary>
    /// <returns>False when it is not valid or could not be saved; the old one stays then.</returns>
    internal bool SaveLayout(JsonObject layout)
    {
        if (LayoutRules.ProblemsOf(layout).Count > 0 || !_host.Store("layout", JsonText.Write(layout)))
            return false;

        lock (_gate)
        {
            _layout = JsonText.Clone(layout);
            _state.Use(new Layout(_layout), _state.Page.Id);
            _isDirty = true;
        }

        return true;
    }

    private JsonObject LoadLayout()
    {
        if (SavedLayout() is { } layout)
            return layout;

        if (_host.Load("layout") is not null)
            _host.Log(LogLevel.WARN, "The saved layout is not valid; showing the starter layout");

        return Catalog.Starter();
    }

    /// <summary>The layout kept with the WigiDash profile; null when there is none, or none that is valid.</summary>
    private JsonObject? SavedLayout() =>
        _host.Load("layout") is { } saved && JsonText.Read(saved) is { } layout && LayoutRules.ProblemsOf(layout).Count == 0 ? layout : null;

    private PanelSettings ReadSettings() => new()
    {
        TextScale = _state.TextScale,
        SetTextSize = SetTextSize,
        Design = _state.DesignId,
        SetDesign = SetDesign,
        Edit = owner => new EditorWindow(LayoutJson, Live, SaveLayout, _state.TextScale, _state.DesignId) { Owner = owner }.ShowDialog(),
        Rules = [.. PageRules.All.Select(rule => (rule.Name, new PageChoice(_state.Layout.Pages, _follower.PageOf(rule.Id), rule.CanFallThrough, page => SetPage(rule, page))))],
        IsAuto = _state.IsAuto,
        SetAuto = SetAuto,
        SetLanguage = SetLanguage,
    };

    /// <summary>Changes the language, and the words of the layout that are still the starter layout's.</summary>
    private void SetLanguage(string language)
    {
        string layout;

        lock (_gate)
        {
            Catalog.Speak(language, _layout);
            _state.Use(new Layout(_layout), _state.Page.Id);
            _isDirty = true;
            layout = JsonText.Write(_layout);
        }

        _host.Store("language", language);

        // Without a layout of its own the cockpit goes on with the starter layout; one that cannot be read is left as it is.
        if (SavedLayout() is not null)
            _host.Store("layout", layout);
    }

    private void SetTextSize(int percent)
    {
        string size = percent.ToString(CultureInfo.InvariantCulture);

        lock (_gate)
        {
            _state.TextScale = TextSizes.Of(size);
            _isDirty = true;
        }

        _host.Store("text", size);
    }

    private void SetDesign(string design)
    {
        lock (_gate)
            (_state.DesignId, _isDirty) = (design, true);

        _host.Store("design", design);
    }

    private void SetPage(PageRule rule, string id)
    {
        lock (_gate)
            _follower.Choose(rule.Id, id);

        _host.Store(rule.Setting, id);
    }

    /// <summary>Lets pages turn by themselves, at once to the one for now, or keeps the page shown.</summary>
    private void SetAuto(bool isAuto)
    {
        lock (_gate)
        {
            (_follower.IsAuto, _state.IsAuto, _isDirty) = (isAuto, isAuto, true);

            if (isAuto)
                TurnTo(_follower.PageToShow);
        }

        ThreadPool.QueueUserWorkItem(_ => _host.Store("auto", _state.IsAuto ? "1" : Off));
    }

    private bool IsPage(string id) => _state.Layout.Pages.Any(page => page.Id == id);

    /// <summary>Turns to the page of a situation; stays when it has none.</summary>
    private void TurnTo(string? id)
    {
        if (id is not null && IsPage(id))
            SelectPage(_state.Layout.IndexOf(id));

        _state.IsByHand = false;
    }

    private void Tap(int x, int y)
    {
        int tab = _renderer.TabAt(_state, x, y);

        if (tab >= 0)
        {
            SelectPage(tab);
            return;
        }

        if (_renderer.IsAutoAt(_state, x, y))
        {
            SetAuto(!_state.IsAuto);
            return;
        }

        if (_renderer.CellAt(_state, x, y) is not { IsButton: true } cell)
            return;

        bool? target = _renderer.SideAt(_state, cell, x, y);

        if (target is null ? _state.HintOf(cell) is null : MayTurn(cell, target.Value))
            Press(cell, target);
    }

    /// <summary>Whether a tap on a switch's side sends something: not on the side it is on, and on a guarded one only the second time.</summary>
    private bool MayTurn(Cell cell, bool target)
    {
        bool wasArmed = _state.IsArmed(cell);
        _isDirty |= _state.Disarm();

        if (_state.HintOf(cell, cell.InputOf(target)) is not null || cell.IsOn(_state.Values) == target)
            return false;

        if (!cell.IsGuarded(target) || wasArmed)
            return true;

        _state.Arm(cell);
        _isDirty = true;

        return false;
    }

    private void Press(Cell cell, bool? target)
    {
        _ = _state.Disarm();
        string id = Guid.NewGuid().ToString("N");
        _state.Pressed(cell, id, _pipe.TrySend(PressMessage.Of(id, cell, _state, target)), target);
        _isDirty = true;
    }

    private void SelectPage(int index)
    {
        if (!_state.SelectPage(index))
            return;

        string page = _state.Page.Id;
        _isDirty = true;
        _state.IsByHand = _follower.Rule is not null && page != _follower.PageToShow;
        ThreadPool.QueueUserWorkItem(_ => _host.Store("page", page));
    }

    private void Connected(bool isConnected)
    {
        lock (_gate)
        {
            _state.Connected(isConnected);
            _isDirty = true;
        }

        _host.Log(LogLevel.INFO, isConnected ? "Connected to the Companion app" : "Connection to the Companion app ended");
    }

    private void Receive(JsonObject message)
    {
        lock (_gate)
        {
            _isDirty |= _state.Take(message);

            // A page that was deleted since is not found, and then nothing turns.
            var before = _follower.Rule;
            string? id = _follower.Follow(_state.Values, IsPage);

            if (_follower.Rule == before)
                return;

            (_state.Situation, _isDirty) = (_follower.Rule?.Name, true);
            TurnTo(id);
        }
    }

    private void Tick()
    {
        // A slow picture is not overtaken by the next one.
        if (_isAsleep || _isDisposed || !Monitor.TryEnter(_drawing))
            return;

        try
        {
            if (DrawIfChanged() is not { } picture)
                return;

            WidgetUpdated?.Invoke(this, new WidgetUpdatedEventArgs { WidgetBitmap = picture, Offset = Point.Empty, WaitMax = 1000 });
            _shelf.Add(picture);
        }
        catch (Exception exception)
        {
            _host.Log(LogLevel.ERROR, "Drawing: " + exception);
        }
        finally
        {
            Monitor.Exit(_drawing);
        }
    }

    private Bitmap? DrawIfChanged()
    {
        lock (_gate)
        {
            int second = DateTime.Now.Second;
            _isDirty |= _state.Expire();
            _isDirty |= second != _drawnSecond && _state.Page.Cells.Any(cell => cell.Widget == "clock");

            if (!_isDirty || _isDisposed)
                return null;

            _drawnSecond = second;
            _isDirty = false;

            return _renderer.Draw(_state);
        }
    }
}
