namespace FgwtCockpit.Widget.Editing;

/// <summary>A cell being dragged on the editor's picture. The layout changes only when it is dropped.</summary>
/// <param name="editor">The layout.</param>
/// <param name="start">Where the mouse went down, in the panel's pixels.</param>
/// <param name="grip">Where in the cell that was, in columns and rows.</param>
internal sealed class CellDrag(LayoutEditor editor, (double X, double Y) start, (int X, int Y) grip)
{
    /// <summary>How far the mouse goes before a click becomes a drag.</summary>
    private const double MinDistance = 8;

    private (int X, int Y)? _place;

    /// <summary>Gets the layout as it would be; null when it would not change.</summary>
    public JsonObject? Preview { get; private set; }

    /// <summary>Gets a value indicating whether the cell cannot go where the mouse is.</summary>
    public bool IsRefused { get; private set; }

    public bool IsMoving { get; private set; }

    /// <summary>The mouse moved.</summary>
    /// <param name="at">Where to, in the panel's pixels.</param>
    /// <param name="place">The column and row there.</param>
    /// <returns>Whether there is something new to show.</returns>
    public bool MoveTo((double X, double Y) at, (int X, int Y) place)
    {
        IsMoving |= Math.Abs(at.X - start.X) + Math.Abs(at.Y - start.Y) >= MinDistance;
        (int X, int Y) target = (place.X - grip.X, place.Y - grip.Y);

        if (!IsMoving || target == _place)
            return false;

        _place = target;
        Preview = editor.DraftWithCellAt(target.X, target.Y);
        IsRefused = Preview is null;

        return true;
    }

    /// <summary>The mouse went up.</summary>
    public void Drop()
    {
        if (_place is var (x, y))
            editor.PlaceCell(x, y);
    }
}
