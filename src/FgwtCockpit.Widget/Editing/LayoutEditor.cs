using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;
using FgwtCockpit.Widget.Layouts;

namespace FgwtCockpit.Widget.Editing;

/// <summary>
/// What the editor does with a layout, without the window: the logic of the website's DeckPage.tsx and Properties.tsx.
/// Works on the JSON itself, so an exported layout is what the website reads.
/// </summary>
/// <param name="layout">The layout; the editor works on a copy.</param>
internal sealed class LayoutEditor(JsonObject layout)
{
    /// <summary>What a cell keeps when it becomes another kind.</summary>
    private static readonly HashSet<string> CommonFields = [with(StringComparer.Ordinal), "id", "x", "y", "w", "h", "label", "icon", "color"];

    /// <summary>What only a switch has.</summary>
    private static readonly string[] SwitchFields = ["face", "onText", "offText", "offColor", "offCompare", "guard"];

    private readonly EditHistory _history = new();

    private string _saved = JsonText.Write(layout);

    public int PageIndex { get; private set; }

    /// <summary>Gets the selected cell's id; null when the page itself is selected.</summary>
    public string? SelectedId { get; private set; }

    public string Error { get; private set; } = "";

    public JsonObject Draft { get; private set; } = JsonText.Clone(layout);

    public bool IsDirty => JsonText.Write(Draft) != _saved;

    public bool CanUndo => _history.CanUndo;

    public bool CanRedo => _history.CanRedo;

    public JsonObject[] Pages => Draft.Objects("pages");

    public JsonObject Page => Pages[PageIndex];

    public JsonObject[] Cells => Page.Objects("cells");

    public JsonObject? Cell => Cells.FirstOrDefault(IsSelected);

    /// <summary>Gets where a copy of the selected cell would go; null when there is no room.</summary>
    public (int X, int Y)? PlaceForCopy
    {
        get
        {
            if (Cell is not { } cell || Cells.Length >= LayoutRules.MaxCells)
                return null;

            return LayoutRules.Slots(Page, cell.Int("w"), cell.Int("h")).Select(slot => ((int X, int Y)?)slot).FirstOrDefault();
        }
    }

    public void SelectPage(int index)
    {
        if (index >= 0 && index < Pages.Length)
            (PageIndex, SelectedId) = (index, null);
    }

    public void SelectCell(string? id) => SelectedId = id;

    /// <summary>Sets a field of the cell; null takes it away.</summary>
    public void SetCell(string field, object? value) => UpdateCell(cell => Set(cell, field, value), SelectedId + "/" + field);

    /// <summary>Sets a field of the page; null takes it away.</summary>
    public void SetPage(string field, object? value) => UpdatePage(page => Set(page, field, value), PageIndex + "/" + field);

    public void AddCell(int x, int y)
    {
        if (Cells.Length >= LayoutRules.MaxCells)
            return;

        Add(new(StringComparer.Ordinal)
        {
            ["x"] = x,
            ["y"] = y,
            ["w"] = 1,
            ["h"] = 1,
            ["id"] = NewId(),
            ["label"] = Catalog.T("button"),
            ["kind"] = "button",
            ["input"] = NoInput(),
            ["mode"] = "tap",
        });
    }

    public void CopyCell()
    {
        if (Cell is not { } cell || PlaceForCopy is not var (x, y))
            return;

        var copy = JsonText.Clone(cell);
        (copy["x"], copy["y"], copy["id"]) = (x, y, NewId());
        Add(copy);
    }

    public void DeleteCell()
    {
        if (Cell is null)
            return;

        UpdatePage(page => page["cells"] = ListOf(page.Objects("cells").Where(cell => !IsSelected(cell))));
        SelectedId = null;
    }

    public bool CanMoveCell(int dx, int dy) =>
        Cell is { } cell && new Placement(Page, cell).To(cell.Int("x") + dx, cell.Int("y") + dy) is { Count: > 0 };

    public void MoveCell(int dx, int dy)
    {
        if (Cell is { } cell)
            PlaceCell(cell.Int("x") + dx, cell.Int("y") + dy);
    }

    /// <summary>Moves the cell; what is in the way switches places with it.</summary>
    public void PlaceCell(int x, int y)
    {
        if (!UpdatePage(page => Place(page, x, y)))
            Error = Catalog.T("Hier ist kein Platz, auch nicht zum Tauschen.");
    }

    /// <summary>The layout as it would be with the selected cell somewhere else.</summary>
    /// <returns>A copy; null when it cannot go there.</returns>
    public JsonObject? DraftWithCellAt(int x, int y)
    {
        var draft = JsonText.Clone(Draft);

        return Place(draft.Objects("pages")[PageIndex], x, y) ? draft : null;
    }

    public void Undo() => Restore(_history.Undo(Now()));

    public void Redo() => Restore(_history.Redo(Now()));

    /// <summary>Makes the cell a button, a value or an instrument; it keeps place, label, icon and colour only.</summary>
    public void ChangeKind(string kind) => UpdateCell(cell =>
    {
        foreach (string field in cell.Keys.Where(field => !CommonFields.Contains(field)).ToList())
            cell.Remove(field);

        cell["kind"] = kind;

        switch (kind)
        {
            case "button":
                (cell["input"], cell["mode"]) = (NoInput(), "tap");
                break;

            case "widget":
                cell["widget"] = Catalog.Widgets[0];
                break;

            default:
                cell["value"] = Catalog.Values[0].Name;
                break;
        }
    });

    /// <summary>Makes a button a key or one of the switches; a key keeps nothing of a switch.</summary>
    public void SetFace(string face) => UpdateCell(cell =>
    {
        if (face == CellFace.Push)
        {
            foreach (string field in SwitchFields)
                cell.Remove(field);
        }
        else
        {
            cell["face"] = face;
        }
    });

    /// <summary>Chooses what an input is; <c>same</c> takes the active input away.</summary>
    public void SetInputKind(string field, string kind) => SetCell(field, kind switch
    {
        "same" => null,
        "keys" => KeysInput([]),
        "action" => ActionInput(""),
        _ => NoInput(),
    });

    public void SetAction(string field, string action) => SetCell(field, ActionInput(action));

    public void AddKey(string field, string key)
    {
        object?[] keys = KeysOf(field);

        if (Catalog.Keys.Contains(key, StringComparer.Ordinal) && keys.Length < CellRules.MaxKeys && !keys.Contains(key))
            SetCell(field, KeysInput([.. keys, key]));
    }

    public void RemoveKey(string field, string key) => SetCell(field, KeysInput([.. KeysOf(field).Where(known => !Equals(known, key))]));

    /// <summary>Chooses the value a cell shows; it brings its unit.</summary>
    public void SetValue(string name) => UpdateCell(cell =>
    {
        cell["value"] = name;
        Set(cell, "unit", Catalog.Value(name)?.Unit);
    });

    public void SetMode(string mode) => UpdateCell(cell =>
    {
        cell["mode"] = mode;
        cell.Remove("holdMs");
    });

    /// <summary>Lights the cell up with a value; an empty name ends that.</summary>
    public void Bind(string value) => UpdateCell(cell =>
    {
        Set(cell, "binding", value.Length == 0 ? null : new JsonObject(StringComparer.Ordinal) { ["value"] = value, ["op"] = "truthy" });

        // It was meant for the value before.
        cell.Remove("offCompare");
    });

    /// <summary>Changes a field of the binding; a new condition starts with a value of the right type to compare with.</summary>
    public void SetBinding(string field, object value) => UpdateCell(cell =>
    {
        if (cell.Object("binding") is not { } binding)
            return;

        binding[field] = value;

        if (field == "op")
            Set(binding, "compare", FirstCompare(value as string, Catalog.Value(binding.Text("value"))));
    });

    public void AddPage()
    {
        if (Pages.Length >= LayoutRules.MaxPages)
            return;

        var page = new JsonObject(StringComparer.Ordinal) { ["id"] = NewId(), ["name"] = Catalog.T("new"), ["cols"] = 4, ["rows"] = 4, ["cells"] = ListOf([]) };
        Remember();
        Draft["pages"] = ListOf(Pages.Append(page));
        SelectPage(Pages.Length - 1);
    }

    public void MovePage(int delta)
    {
        int target = PageIndex + delta;
        var pages = Pages.ToList();

        if (target < 0 || target >= pages.Count)
            return;

        Remember();
        var page = pages[PageIndex];
        pages.RemoveAt(PageIndex);
        pages.Insert(target, page);
        Draft["pages"] = ListOf(pages);
        PageIndex = target;
    }

    public void DeletePage()
    {
        if (Pages.Length == 1)
            return;

        Remember();
        Draft["pages"] = ListOf(Pages.Where((_, index) => index != PageIndex));
        SelectPage(0);
    }

    /// <summary>Takes another layout (an import, the starter layout) as the draft; it counts once it is saved.</summary>
    /// <param name="other">The layout; null for something that is none.</param>
    /// <returns>False when it is not valid; the draft stays then.</returns>
    public bool Replace(JsonObject? other)
    {
        Error = string.Join("\n", LayoutRules.ProblemsOf(other));

        if (other is null || Error.Length > 0)
            return false;

        Remember();
        Draft = JsonText.Clone(other);
        SelectPage(0);

        return true;
    }

    /// <summary>Whether the draft may be saved; if not, selects the first page or cell that is wrong.</summary>
    public bool Check()
    {
        for (int i = 0; i < Pages.Length; i++)
        {
            if (ProblemOf(Pages[i]) is not var (id, problem))
                continue;

            (PageIndex, SelectedId, Error) = (i, id, problem);

            return false;
        }

        Error = string.Join("\n", LayoutRules.ProblemsOf(Draft));

        return Error.Length == 0;
    }

    /// <summary>Tells what went wrong outside the layout.</summary>
    public void Fail(string error) => Error = error;

    /// <summary>The draft was saved: it counts as unchanged from here.</summary>
    public void Saved() => _saved = JsonText.Write(Draft);

    /// <summary>What a condition compares with at first; null when it needs nothing.</summary>
    private static object? FirstCompare(string? op, CatalogValue? value)
    {
        if (op is "truthy" or "falsy")
            return null;

        if (op is "gt" or "lt")
            return 0;

        return value?.Type switch
        {
            "number" => 0,
            "boolean" => true,
            _ => value?.States.FirstOrDefault() ?? "",
        };
    }

    /// <summary>What the player has to fill in on a page before it can be saved.</summary>
    private static (string? CellId, string Problem)? ProblemOf(JsonObject page)
    {
        if (string.IsNullOrWhiteSpace(page.Text("name")))
            return (null, Catalog.T("badName"));

        foreach (var cell in page.Objects("cells").Where(cell => cell.Text("kind") == "button"))
        {
            if (CellRules.InputsProblemOf(cell) is { } problem)
                return (cell.Text("id"), problem);
        }

        return null;
    }

    private static string NewId() => Guid.NewGuid().ToString();

    private static JsonObject NoInput() => new(StringComparer.Ordinal) { ["kind"] = "none" };

    private static JsonObject ActionInput(string action) => new(StringComparer.Ordinal) { ["kind"] = "action", ["action"] = action };

    private static JsonObject KeysInput(object?[] keys) => new(StringComparer.Ordinal) { ["kind"] = "keys", ["keys"] = keys };

    /// <summary>A list as the serializer has it.</summary>
    private static object?[] ListOf(IEnumerable<JsonObject> items) => [.. items];

    private static void Set(JsonObject json, string field, object? value)
    {
        if (value is null)
            json.Remove(field);
        else
            json[field] = value;
    }

    private bool IsSelected(JsonObject cell) => cell.Text("id") == SelectedId;

    private object?[] KeysOf(string field) => Cell.Object(field).List("keys");

    private void Add(JsonObject cell)
    {
        if (UpdatePage(page => page["cells"] = ListOf(page.Objects("cells").Append(cell))))
            SelectedId = cell.Text("id");
    }

    private EditStep Now() => new(JsonText.Write(Draft), PageIndex, SelectedId);

    private void Remember(string? field = null) => _history.Remember(Now(), field);

    private void Restore(EditStep? step)
    {
        if (step is null || JsonText.Read(step.Layout) is not { } layout)
            return;

        (Draft, PageIndex, SelectedId, Error) = (layout, step.Page, step.Cell, "");
    }

    /// <summary>Moves the selected cell on a page and what is in the way with it.</summary>
    private bool Place(JsonObject page, int x, int y)
    {
        var cells = page.Objects("cells");

        if (cells.FirstOrDefault(IsSelected) is not { } cell || new Placement(page, cell).To(x, y) is not { } moved)
            return false;

        foreach (var spot in moved)
        {
            var item = cells.First(known => known.Text("id") == spot.Id);
            (item["x"], item["y"]) = (spot.X, spot.Y);
        }

        return true;
    }

    private void UpdateCell(Action<JsonObject> change, string? field = null) => UpdatePage(
        page =>
        {
            if (page.Objects("cells").FirstOrDefault(IsSelected) is { } cell)
                change(cell);
        },
        field);

    private bool UpdatePage(Action<JsonObject> change, string? field = null) => UpdatePage(
        page =>
        {
            change(page);

            return true;
        },
        field);

    /// <summary>Changes the page, or says why not and leaves it as it was.</summary>
    /// <param name="change">Changes a copy; false when it cannot.</param>
    /// <param name="field">The field that changes; null for a change that is a step of its own.</param>
    /// <returns>Whether the page is as wanted now.</returns>
    private bool UpdatePage(Func<JsonObject, bool> change, string? field = null)
    {
        var page = JsonText.Clone(Page);

        if (!change(page) || !LayoutRules.HasValidGrid(page))
        {
            Error = Catalog.T("invalid");

            return false;
        }

        Error = "";

        if (JsonText.Write(page) == JsonText.Write(Page))
            return true;

        Remember(field);
        var pages = Pages;
        pages[PageIndex] = page;
        Draft["pages"] = ListOf(pages);

        return true;
    }
}
