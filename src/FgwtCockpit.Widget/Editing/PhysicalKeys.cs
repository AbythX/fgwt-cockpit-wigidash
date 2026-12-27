using System.Runtime.InteropServices;
using System.Windows.Input;

namespace FgwtCockpit.Widget.Editing;

/// <summary>
/// The name of a pressed key by its place on the keyboard, as the Companion plays it: on a German keyboard the key
/// labelled Z is <c>Y</c>.
/// </summary>
internal static class PhysicalKeys
{
    private static readonly Dictionary<Key, string> Fixed = new()
    {
        [Key.LeftCtrl] = "ControlLeft",
        [Key.RightCtrl] = "ControlRight",
        [Key.LeftShift] = "ShiftLeft",
        [Key.RightShift] = "ShiftRight",
        [Key.LeftAlt] = "AltLeft",
        [Key.RightAlt] = "AltRight",
        [Key.Home] = "Home",
        [Key.End] = "End",
        [Key.PageUp] = "PageUp",
        [Key.PageDown] = "PageDown",
        [Key.Insert] = "Insert",
        [Key.Delete] = "Delete",
        [Key.Up] = "ArrowUp",
        [Key.Down] = "ArrowDown",
        [Key.Left] = "ArrowLeft",
        [Key.Right] = "ArrowRight",
        [Key.Add] = "NumPadAdd",
        [Key.Subtract] = "NumPadSubtract",
        [Key.Multiply] = "NumPadMultiply",
        [Key.Divide] = "NumPadDivide",
        [Key.Decimal] = "NumPadDecimal",
    };

    private static readonly Dictionary<uint, string> ByScanCode = Codes();

    public static string? NameOf(KeyEventArgs e) => NameOf(e.Key switch
    {
        Key.System => e.SystemKey,
        Key.DeadCharProcessed => e.DeadCharProcessedKey,
        Key.ImeProcessed => e.ImeProcessedKey,
        _ => e.Key,
    });

    public static string? NameOf(Key key)
    {
        if (Fixed.TryGetValue(key, out string name))
            return name;

        if (key >= Key.NumPad0 && key <= Key.NumPad9)
            return "NumPad" + (key - Key.NumPad0);

        return ByScanCode.TryGetValue(MapVirtualKey((uint)KeyInterop.VirtualKeyFromKey(key), 0), out name) ? name : null;
    }

    private static Dictionary<uint, string> Codes()
    {
        var codes = new Dictionary<uint, string>();

        void Row(uint first, params string[] names)
        {
            foreach (string name in names)
                codes[first++] = name;
        }

        string[] Letters(string letters) => letters.Select(letter => letter.ToString()).ToArray();

        Row(0x01, "Escape", "Digit1", "Digit2", "Digit3", "Digit4", "Digit5", "Digit6", "Digit7", "Digit8", "Digit9", "Digit0", "Minus", "Equal", "Backspace", "Tab");
        Row(0x10, Letters("QWERTYUIOP"));
        Row(0x1A, "BracketLeft", "BracketRight", "Enter");
        Row(0x1E, Letters("ASDFGHJKL"));
        Row(0x27, "Semicolon", "Quote", "Backquote");
        Row(0x2B, "Backslash");
        Row(0x2C, Letters("ZXCVBNM"));
        Row(0x33, "Comma", "Period", "Slash");
        Row(0x39, "Space", "CapsLock", "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10");
        Row(0x46, "ScrollLock");
        Row(0x56, "IntlBackslash", "F11", "F12");
        return codes;
    }

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint mapType);
}
