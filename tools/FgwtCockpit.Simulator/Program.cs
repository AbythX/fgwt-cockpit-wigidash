using System.IO;
using FgwtCockpit.Widget.Catalogs;

namespace FgwtCockpit.Simulator;

/// <summary>Checks the widget without a WigiDash.</summary>
internal static class Program
{
    private const string Usage = """
        check <widget.dll> <picture folder>        loads the widget like WigiDash Manager and checks it against the fake Companion
        editor <picture folder>                    drives the editor window and checks what it saves
        frame <frame.json>                         reads a recorded telemetry frame and compares it with what the editor offers
        serve                                      the fake Companion on the real pipe name, to try the widget on the device
        live <widget.dll> <picture folder> [tap]   the widget with the running Companion app; "tap" presses "Fahrwerk ausfahren" once
        """;

    private static int Main(string[] args)
    {
        // The checks name buttons by their German labels, whatever Windows speaks.
        Catalog.Speak(Words.German);
        string mode = args.FirstOrDefault() ?? "";
        string[] paths = [.. args.Skip(1).Take(2).Select(Path.GetFullPath)];

        switch (mode, args.Length)
        {
            case ("serve", 1):
                return Serve();

            case ("check", 3):
                using (var check = new WidgetCheck(paths[0], paths[1]))
                    return check.Run();

            case ("editor", 2):
                return EditorCheck.Run(paths[0]);

            case ("frame", 2):
                return FrameCheck.Read(paths[0]);

            case ("live", 3 or 4):
                return LiveCheck.Run(paths[0], paths[1], args.Contains("tap", StringComparer.Ordinal));

            default:
                Console.Error.WriteLine(Usage);
                return 2;
        }
    }

    private static int Serve()
    {
        using var companion = new FakeCompanion("fgwt-companion-deck");
        using var timer = new Timer(_ => companion.Set("telemetry.speed", 200 + DateTime.Now.Second), null, 1000, 250);
        Console.WriteLine("Fake Companion with invented values. Presses reach no game. Enter ends it.");
        Console.ReadLine();

        return 0;
    }
}
