using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Drawing;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Widget.State;

/// <summary>Everything a picture of the cockpit shows. Not safe to use from several threads: the instance holds a lock.</summary>
/// <param name="layout">The layout shown.</param>
internal sealed class DeckState(Layout layout)
{
    /// <summary>How long a tap waits for its value to change.</summary>
    private static readonly TimeSpan ConfirmTime = TimeSpan.FromSeconds(3);

    /// <summary>How long a tap's outcome is shown.</summary>
    private static readonly TimeSpan FeedbackTime = TimeSpan.FromSeconds(5.2);

    private readonly HashSet<string> _actions = [with(StringComparer.Ordinal)];

    private readonly Dictionary<string, Feedback> _feedback = [with(StringComparer.Ordinal)];

    /// <summary>The values the app names itself.</summary>
    private readonly JsonObject _named = [with(StringComparer.Ordinal)];

    /// <summary>The switch whose guarded side was tapped once, and when.</summary>
    private (string CellId, DateTime At)? _armed;

    /// <summary>The values of the latest telemetry frame.</summary>
    private JsonObject _frame = [with(StringComparer.Ordinal)];

    private bool _isKeysOn;

    private bool _hasCapabilities;

    public Layout Layout { get; private set; } = layout;

    public int PageIndex { get; private set; }

    public Page Page => Layout.Pages[PageIndex];

    public bool IsPipeConnected { get; private set; }

    public bool IsCompanionConnected { get; private set; }

    public bool IsOnline => IsPipeConnected && IsCompanionConnected;

    /// <summary>Gets where the game stands: <c>stopped</c>, <c>running</c> or <c>focused</c>.</summary>
    public string? Game { get; private set; }

    /// <summary>Gets all values by name: those the app names itself and those of the telemetry frame.</summary>
    public Dictionary<string, object?> Values { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Gets the actions the game offers now; null while the app did not say.</summary>
    public IReadOnlyList<string>? Actions => _hasCapabilities ? [.. _actions.OrderBy(name => name, StringComparer.Ordinal)] : null;

    /// <summary>Gets or sets the actions that take a hold time; null when the app does not tell.</summary>
    public ICollection<string>? Holdable { get; set; }

    /// <summary>Gets or sets a value indicating whether pages turn by themselves.</summary>
    public bool IsAuto { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the page shown was turned to by hand.</summary>
    public bool IsByHand { get; set; }

    /// <summary>Gets or sets the situation the page was turned for; null until there is one.</summary>
    public string? Situation { get; set; }

    /// <summary>Gets the instrument that says for all buttons that the player is not in a seat; null while there is no need.</summary>
    public Cell? BannerPlace => IsOnline ? Readiness.BannerPlaceOf(Page, Values) : null;

    /// <summary>Gets or sets the size of the text, 1 as designed.</summary>
    public float TextScale { get; set; } = 1;

    /// <summary>Gets how the cockpit looks.</summary>
    public Design Design { get; private set; }

    /// <summary>Gets or sets the design by its id, as it is saved.</summary>
    public string? DesignId
    {
        get => Designs.IdOf(Design);
        set => Design = Designs.Of(value);
    }

    /// <summary>Gets or sets a value indicating whether this is the editor's picture: free places and the selected cell are shown.</summary>
    public bool IsEditing { get; set; }

    public string? SelectedId { get; set; }

    /// <summary>A state that shows a layout as if the app were there: for the editor and the widget's preview.</summary>
    public static DeckState Preview(Layout layout, int page = 0) =>
        new(layout) { PageIndex = page, IsPipeConnected = true, IsCompanionConnected = true };

    public object? Value(string? name) => name is not null && Values.TryGetValue(name, out object? value) ? value : null;

    public Feedback? FeedbackOf(Cell cell) => _feedback.TryGetValue(cell.Id, out var feedback) ? feedback : null;

    /// <summary>Shows another layout on the page with this id, or on its first.</summary>
    public void Use(Layout layout, string? pageId)
    {
        Layout = layout;
        PageIndex = layout.IndexOf(pageId);
        _feedback.Clear();
    }

    /// <summary>Turns to a page.</summary>
    /// <returns>False when there is no such page or it is shown already.</returns>
    public bool SelectPage(int index)
    {
        if (index < 0 || index >= Layout.Pages.Count || index == PageIndex)
            return false;

        PageIndex = index;
        _feedback.Clear();
        _armed = null;

        return true;
    }

    /// <summary>The value under a button's label: the chosen one, else the one its action is known to change, if it is there.</summary>
    public string? StateNameOf(Cell cell)
    {
        if (cell.State is not null)
            return cell.State;

        return ActionStates.Of(cell.Action) is { } name && Value(name) is not null ? name : null;
    }

    /// <summary>Why a button cannot be pressed now; null when it can. The order is that of the website's DeckButton.</summary>
    public string? HintOf(Cell cell)
    {
        // A switch that knows its side would send what leads to the other.
        return HintOf(cell, cell.IsSwitch ? cell.InputOf(cell.IsOn(Values) != true) : cell.InputFor(Values));
    }

    /// <summary>Why an input of a button cannot be sent now.</summary>
    public string? HintOf(Cell cell, JsonObject? input)
    {
        if (cell.HasNoInput || IsEmpty(input))
            return Catalog.T("none");

        if (!IsOnline)
            return "offline";

        // One banner says it for the whole page.
        if (Readiness.LacksSeat(cell, Values))
            return BannerPlace is null ? Catalog.T("Nur im Sitz") : "";

        if (!_hasCapabilities)
            return null;

        return input.Text("kind") switch
        {
            "action" when !_actions.Contains(input.Text("action")!) => Catalog.T("nicht verfügbar"),
            "keys" when !_isKeysOn => Catalog.T("Tasten aus"),
            _ => null,
        };
    }

    /// <summary>Whether a button cannot be used as things are in the game; a lost connection is not that.</summary>
    public bool IsLocked(Cell cell) => IsOnline && !cell.HasNoInput && HintOf(cell) is not null;

    /// <summary>Why a button will probably do nothing; null when nothing speaks against it.</summary>
    public string? DoubtOf(Cell cell) => IsOnline ? Readiness.DoubtOf(cell, Values) : null;

    /// <summary>Whether a guarded side of a switch waits for its second tap.</summary>
    public bool IsArmed(Cell cell) => _armed?.CellId == cell.Id;

    /// <summary>A guarded side was tapped once; the next tap within some seconds counts.</summary>
    public void Arm(Cell cell) => _armed = (cell.Id, DateTime.UtcNow);

    /// <summary>Another tap came, or nothing for too long.</summary>
    /// <returns>Whether a side was waiting for its second tap.</returns>
    public bool Disarm()
    {
        bool wasArmed = _armed is not null;
        _armed = null;

        return wasArmed;
    }

    /// <summary>A button was tapped.</summary>
    /// <param name="cell">The button.</param>
    /// <param name="pressId">The press' id.</param>
    /// <param name="wasSent">Whether it is on its way to the app.</param>
    /// <param name="target">The side of a switch that was tapped; null for a key.</param>
    public void Pressed(Cell cell, string pressId, bool wasSent, bool? target = null) =>
        _feedback[cell.Id] = new Feedback(pressId, Value(cell.Binding?.Value), target) { Status = wasSent ? FeedbackStatus.Sent : FeedbackStatus.Offline };

    /// <summary>The connection to the app opened or ended: nothing from before counts any more.</summary>
    public void Connected(bool isConnected)
    {
        IsPipeConnected = isConnected;
        IsCompanionConnected = _isKeysOn = _hasCapabilities = false;
        Game = null;
        Holdable = null;
        _actions.Clear();
        ClearValues();
        _feedback.Clear();
    }

    /// <summary>Takes a message of the app.</summary>
    /// <returns>Whether the picture may look different now.</returns>
    public bool Take(JsonObject message)
    {
        switch (message.Text("type"))
        {
            case "deck.ready":
                TakeCompanion(message.Object("companion"));
                TakeValues(message.Object("values"), isAll: true);
                return true;

            case "deck.companion":
                TakeCompanion(message);
                return true;

            case "deck.values":
                TakeValues(message.Object("values"), message.Flag("full"));
                return true;

            case "deck.frame":
                return message.Object("frame") is { } frame && TakeFrame(frame);

            case "deck.result":
                TakeResult(message);
                return true;

            default:
                return false;
        }
    }

    /// <summary>Lets go of outcomes shown long enough, and gives up on taps without one.</summary>
    /// <returns>Whether anything changed.</returns>
    public bool Expire()
    {
        bool hasChanged = DateTime.UtcNow - _armed?.At > ConfirmTime && Disarm();

        foreach (var entry in _feedback.ToList())
        {
            var age = DateTime.UtcNow - entry.Value.At;

            if (age > FeedbackTime)
            {
                hasChanged |= _feedback.Remove(entry.Key);
            }
            else if (age > ConfirmTime && entry.Value.Status is FeedbackStatus.Sent or FeedbackStatus.Accepted)
            {
                entry.Value.Status = FeedbackStatus.Unconfirmed;
                hasChanged = true;
            }
        }

        return hasChanged;
    }

    private static bool IsEmpty(JsonObject? input) => input.Text("kind") switch
    {
        "action" => string.IsNullOrEmpty(input.Text("action")),
        "keys" => input.List("keys").Length == 0,
        _ => true,
    };

    private void TakeCompanion(JsonObject? companion)
    {
        var capabilities = companion.Object("capabilities");
        IsCompanionConnected = companion.Flag("connected");
        _hasCapabilities = capabilities is not null;
        _isKeysOn = capabilities.Flag("keys");
        Game = capabilities.Text("game");
        _actions.Clear();
        _actions.UnionWith(capabilities.List("actions").OfType<string>());


        // While the game does not run both lists are empty: that says nothing about what can be held.
        Holdable = _actions.Count > 0 && capabilities.Get("holdable") is object?[] holdable ? new HashSet<string>(holdable.OfType<string>(), StringComparer.Ordinal) : null;

        if (IsCompanionConnected)
            return;

        ClearValues();
        _feedback.Clear();
    }

    private void TakeValues(JsonObject? values, bool isAll)
    {
        if (isAll)
            _named.Clear();

        if (values is not null)
        {
            foreach (var value in values)
                _named[value.Key] = value.Value;
        }

        ShowValues();
    }

    /// <summary>Takes a whole frame; it replaces the one before.</summary>
    /// <returns>Whether the page shows any of what changed: most of a frame is on no page.</returns>
    private bool TakeFrame(JsonObject frame)
    {
        object?[] before = ValuesOnPage();
        _frame = FrameValues.Of(frame);
        ShowValues();

        return !before.SequenceEqual(ValuesOnPage());
    }

    private object?[] ValuesOnPage() =>
        [.. Page.Cells.SelectMany(cell => new[] { cell.Value, cell.State, cell.Binding?.Value, ActionStates.Of(cell.Action) }.Concat(WidgetValues.Of(cell.Widget)))
            .Concat(WarningLamps.All.Select(lamp => lamp.Value)).Append(Readiness.PowerValue).Select(Value)];

    private void ClearValues()
    {
        _named.Clear();
        _frame.Clear();
        Values.Clear();
    }

    /// <summary>Puts the values together, the app's own names first, and confirms the taps they show the effect of.</summary>
    private void ShowValues()
    {
        Values.Clear();

        foreach (var value in _frame.Concat(_named))
            Values[value.Key] = value.Value;

        foreach (var cell in Page.Cells)
        {
            if (FeedbackOf(cell) is not { } feedback || DateTime.UtcNow - feedback.At > ConfirmTime)
                continue;

            object? now = Value(cell.Binding?.Value);

            if (now is null || feedback.Before is null || Binding.AreEqual(now, feedback.Before))
                continue;

            feedback.HasChanged = true;

            if (feedback.Status == FeedbackStatus.Accepted)
                feedback.Status = FeedbackStatus.Confirmed;
        }
    }

    private void TakeResult(JsonObject message)
    {
        string? id = message.Text("id");

        if (_feedback.Values.FirstOrDefault(entry => entry.PressId == id) is not { } feedback)
            return;

        string? status = message.Text("status");
        feedback.Reason = message.Text("reason") ?? status;

        if (status != "accepted")
            feedback.Status = FeedbackStatus.Rejected;
        else
            feedback.Status = feedback.HasChanged ? FeedbackStatus.Confirmed : FeedbackStatus.Accepted;
    }
}
