using System.IO;
using System.Text;
using System.Windows;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.Json;
using Microsoft.Win32;

namespace FgwtCockpit.Widget.Editing;

/// <summary>Brings in another layout, or writes the draft to a file the website can import.</summary>
/// <param name="owner">The window the dialogs belong to.</param>
/// <param name="editor">The layout.</param>
/// <param name="confirm">Asks before the draft is replaced.</param>
internal sealed class EditorFiles(Window owner, LayoutEditor editor, Func<string, bool> confirm)
{
    private const string FileFilter = "JSON|*.json";

    public void Import()
    {
        var dialog = new OpenFileDialog { Filter = FileFilter };

        if (dialog.ShowDialog(owner) == true)
            editor.Replace(new FileInfo(dialog.FileName).Length > JsonText.MaxLayoutBytes ? null : JsonText.Read(File.ReadAllText(dialog.FileName)));
    }

    public void Export()
    {
        var dialog = new SaveFileDialog { Filter = FileFilter, FileName = "deck.json" };

        if (dialog.ShowDialog(owner) == true)
            File.WriteAllText(dialog.FileName, JsonText.Write(editor.Draft), new UTF8Encoding(false));
    }

    public void Reset()
    {
        if (confirm(Catalog.T("Standard-Cockpit laden? Es ersetzt dein Layout, sobald du speicherst.")))
            editor.Replace(Catalog.Starter());
    }
}
