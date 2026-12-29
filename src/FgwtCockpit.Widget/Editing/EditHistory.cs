namespace FgwtCockpit.Widget.Editing;

/// <summary>What can be undone and done again.</summary>
internal sealed class EditHistory
{
    /// <summary>How many steps back are kept.</summary>
    private const int MaxSteps = 100;

    /// <summary>Changes of one field that follow each other this fast are one step: a word, not its letters.</summary>
    private static readonly TimeSpan Together = TimeSpan.FromSeconds(1.5);

    private readonly List<EditStep> _undo = [];

    private readonly Stack<EditStep> _redo = new();

    private string? _field;

    private DateTime _changedAt;

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    /// <summary>Keeps how it was before a change.</summary>
    /// <param name="before">How it was.</param>
    /// <param name="field">The field that changes; null for a change that is a step of its own.</param>
    public void Remember(EditStep before, string? field)
    {
        bool isSameStep = field is not null && field == _field && DateTime.UtcNow - _changedAt < Together;
        (_field, _changedAt) = (field, DateTime.UtcNow);

        if (isSameStep)
            return;

        _redo.Clear();
        _undo.Add(before);

        if (_undo.Count > MaxSteps)
            _undo.RemoveAt(0);
    }

    /// <summary>One step back.</summary>
    /// <param name="now">How it is now, to come back to.</param>
    /// <returns>How it was; null when there is nothing to undo.</returns>
    public EditStep? Undo(EditStep now)
    {
        if (!CanUndo)
            return null;

        var step = _undo[_undo.Count - 1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Push(now);
        _field = null;

        return step;
    }

    /// <summary>One step forward again.</summary>
    /// <param name="now">How it is now, to come back to.</param>
    /// <returns>How it was before it was undone; null when nothing was.</returns>
    public EditStep? Redo(EditStep now)
    {
        if (!CanRedo)
            return null;

        _undo.Add(now);
        _field = null;

        return _redo.Pop();
    }
}
