using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Widget.Editing;

/// <summary>
/// The cockpit's editor in WigiDash Manager: left the panel as it will look, right the fields of the website's editor.
/// Written in code, not XAML: WigiDash Manager loads widgets in a way that XAML resources may not be found.
/// </summary>
internal sealed class EditorWindow : Window, IDisposable
{
    private readonly Func<LiveView> _live;

    private readonly Func<JsonObject, bool> _save;

    private readonly PanelView _panel;

    private readonly FieldList _fields;

    private readonly PageFields _pageFields;

    private readonly CellFields _cellFields;

    private readonly Button _saveButton;

    private readonly Button _addPage;

    private readonly Button _undo;

    private readonly Button _redo;

    private readonly Button _delete;

    private readonly EditorKeys _keys;

    private readonly EditorFrame _frame;

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    private LiveView _now;

    /// <summary>Prepares the window for a layout.</summary>
    /// <param name="layout">The layout; the editor works on a copy.</param>
    /// <param name="live">Tells what the running cockpit shows.</param>
    /// <param name="save">Saves the layout; false when that failed.</param>
    /// <param name="textScale">The size of the panel's text, 1 as designed.</param>
    /// <param name="design">The id of the panel's design; null for the first.</param>
    public EditorWindow(JsonObject layout, Func<LiveView> live, Func<JsonObject, bool> save, float textScale = 1, string? design = null)
    {
        (Editor, _live, _save, _now) = (new LayoutEditor(layout), live, save, live());
        _panel = new PanelView(Editor, textScale, design, Refresh, Redraw);
        _fields = new FieldList(Refresh, Redraw, message => Editor.Fail($"{Catalog.T("failed")}: {message}"));
        var icons = new IconPicker(_fields);
        _pageFields = new PageFields(Editor, _fields, icons, Confirm);
        _cellFields = new CellFields(Editor, _fields, icons);
        _saveButton = _fields.Button(Catalog.T("save"), Save);
        _addPage = _fields.Button("+ " + Catalog.T("new"), Editor.AddPage);
        _undo = Tool("undo", "↶ " + Catalog.T("Rückgängig"), "Strg+Z", Editor.Undo);
        _redo = Tool("redo", "↷ " + Catalog.T("Wiederholen"), "Strg+Y", Editor.Redo);
        _delete = Tool("delete-cell", Catalog.T("delete"), "Entf", Editor.DeleteCell);
        _keys = new EditorKeys(Editor, _panel, _fields);
        _frame = new EditorFrame([_saveButton, _undo, _redo, _delete, _addPage, .. Tools()], _panel.Image, _fields.Panel);

        SetLook();
        Content = _frame;

        Listen();
        Refresh();
    }

    public LayoutEditor Editor { get; }

    /// <summary>Gets or sets how to ask before something is lost; the check in tools/ answers by itself.</summary>
    public Func<string, MessageBoxButton, MessageBoxResult> Ask { get; set; } =
        (question, buttons) => MessageBox.Show(question, "FGWT Cockpit", buttons, MessageBoxImage.Question);

    /// <summary>A click on the panel's picture, in the panel's pixels.</summary>
    public void PanelClick(double x, double y)
    {
        _panel.Click(x, y);
        Refresh();
    }

    /// <summary>Drags what is at a point of the panel's picture to another, in the panel's pixels.</summary>
    /// <param name="from">Where the mouse goes down.</param>
    /// <param name="to">Where it goes.</param>
    /// <param name="isDropped">Whether it is let go there.</param>
    public void PanelDrag(Point from, Point to, bool isDropped = true)
    {
        PanelClick(from.X, from.Y);
        _panel.Drag(to.X, to.Y);

        if (isDropped && _panel.Drop())
            Refresh();
    }

    /// <summary>Does what a key stands for in the editor.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">What is held with it.</param>
    /// <returns>False for a key that belongs to a field, or means nothing here.</returns>
    public bool Press(Key key, ModifierKeys modifiers)
    {
        if (!_keys.Press(key, modifiers))
            return false;

        Refresh();

        return true;
    }

    public void Save()
    {
        if (!Editor.Check())
            return;

        if (_save(Editor.Draft))
            Editor.Saved();
        else
            Editor.Fail(Catalog.T("failed"));
    }

    /// <summary>Shows everything anew, the fields too.</summary>
    public void Refresh()
    {
        Redraw();
        _fields.Clear();

        if (Editor.Cell is { } cell)
            _cellFields.Show(cell, _now);
        else
            _pageFields.Show();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _timer.Stop();
        _panel.Dispose();
    }

    private void Listen()
    {
        _timer.Tick += (_, _) => LiveTick();
        _timer.Start();
        PreviewKeyDown += (_, e) => e.Handled = Press(e.Key, Keyboard.Modifiers);
        Loaded += (_, _) => _panel.Image.Focus();
        Closing += (_, e) => e.Cancel = !MayClose();
        Closed += (_, _) => Dispose();
    }

    private void SetLook()
    {
        PlainStyles.Use(Resources);
        Title = Catalog.T("FGWT Cockpit bearbeiten");
        (Width, Height) = (Math.Min(1480, SystemParameters.WorkArea.Width - 40), Math.Min(860, SystemParameters.WorkArea.Height - 40));
        (MinWidth, MinHeight) = (900, 560);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        (Background, Foreground, FontSize) = (EditorBrushes.Paper, EditorBrushes.Ink, 14);
    }

    private Button Tool(string tag, string text, string key, Action run)
    {
        var button = _fields.Button(text, run);
        (button.Tag, button.ToolTip) = (tag, Catalog.T(key));

        return button;
    }

    private IEnumerable<Button> Tools()
    {
        var files = new EditorFiles(this, Editor, Confirm);

        return
        [
            _fields.Button(Catalog.T("Seite einstellen"), () => Editor.SelectCell(null)),
            _fields.Button(Catalog.T("import"), files.Import),
            _fields.Button(Catalog.T("export"), files.Export),
            _fields.Button(Catalog.T("reset"), files.Reset),
        ];
    }

    private bool Confirm(string question) => Ask(question, MessageBoxButton.YesNo) == MessageBoxResult.Yes;

    private bool MayClose()
    {
        if (!Editor.IsDirty)
            return true;

        switch (Ask($"{Catalog.T("dirty")}. {Catalog.T("save")}?", MessageBoxButton.YesNoCancel))
        {
            case MessageBoxResult.Yes:
                Save();
                Refresh();
                return !Editor.IsDirty;

            case MessageBoxResult.No:
                return true;

            default:
                return false;
        }
    }

    private void LiveTick()
    {
        int? before = _now.Actions?.Count;
        _now = _live();
        Redraw();

        // The list of actions changed: not while a field is in use, that would close it.
        if (before != _now.Actions?.Count && !_fields.Panel.IsKeyboardFocusWithin)
            Refresh();
    }

    private void Redraw()
    {
        _panel.Draw(_now);
        _saveButton.IsEnabled = Editor.IsDirty;
        (_undo.IsEnabled, _redo.IsEnabled, _delete.IsEnabled) = (Editor.CanUndo, Editor.CanRedo, Editor.Cell is not null);
        _addPage.IsEnabled = Editor.Pages.Length < LayoutRules.MaxPages;
        _frame.Error = Editor.Error;
        _frame.Status = (Editor.IsDirty ? Catalog.T("dirty") + " · " : "") + Catalog.T(_now.IsOnline ? "online" : "companion_offline");
    }
}
