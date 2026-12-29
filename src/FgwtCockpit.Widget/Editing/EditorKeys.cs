using System.Windows.Controls;
using System.Windows.Input;

namespace FgwtCockpit.Widget.Editing;

/// <summary>The editor's keys: undo, redo, delete, and the arrows for the selected cell.</summary>
/// <param name="editor">What they change.</param>
/// <param name="panel">The panel's picture.</param>
/// <param name="fields">The fields; most keys belong to them while one is in use.</param>
internal sealed class EditorKeys(LayoutEditor editor, PanelView panel, FieldList fields)
{
    /// <summary>Whether a field that takes every key itself is in use: the one that records keys, and a list's filter.</summary>
    private static bool IsTaken => Keyboard.FocusedElement is TextBox { Tag: string tag } && (tag.EndsWith("-record", StringComparison.Ordinal) || tag.EndsWith("-search", StringComparison.Ordinal));

    /// <summary>Does what a key stands for.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">What is held with it.</param>
    /// <returns>False for a key that means nothing here.</returns>
    public bool Press(Key key, ModifierKeys modifiers)
    {
        if (IsTaken)
            return false;

        if (key == Key.Escape)
            return panel.CancelDrag();

        if (modifiers.HasFlag(ModifierKeys.Control))
            return PressWithControl(key, modifiers);

        return modifiers == ModifierKeys.None && !fields.Panel.IsKeyboardFocusWithin && PressForCell(key);
    }

    private bool PressWithControl(Key key, ModifierKeys modifiers)
    {
        bool isRedo = (key == Key.Y && modifiers == ModifierKeys.Control) || (key == Key.Z && modifiers == (ModifierKeys.Control | ModifierKeys.Shift));

        if (!isRedo && (key != Key.Z || modifiers != ModifierKeys.Control))
            return false;

        panel.CancelDrag();

        if (isRedo)
            editor.Redo();
        else
            editor.Undo();

        return true;
    }

    private bool PressForCell(Key key)
    {
        if (editor.Cell is null)
            return false;

        if (key == Key.Delete)
        {
            panel.CancelDrag();
            editor.DeleteCell();

            return true;
        }

        (int X, int Y)? step = key switch
        {
            Key.Left => (-1, 0),
            Key.Right => (1, 0),
            Key.Up => (0, -1),
            Key.Down => (0, 1),
            _ => null,
        };

        // On a button above the panel the arrows go to the next button.
        if (step is not var (dx, dy) || !panel.Image.IsKeyboardFocused)
            return false;

        panel.CancelDrag();
        editor.MoveCell(dx, dy);

        return true;
    }
}
