namespace FgwtCockpit.Simulator;

/// <summary>Shows the widget what the Companion app itself sends, and taps one button on demand.</summary>
internal static class LiveCheck
{
    /// <summary>Lets the widget talk to the running Companion for a while.</summary>
    /// <param name="dll">The widget's DLL.</param>
    /// <param name="folder">Where pictures are saved.</param>
    /// <param name="isTapping">Whether to tap "Fahrwerk ausfahren" once; the Companion decides whether the game gets it.</param>
    /// <returns>The exit code: 0 when the widget connected.</returns>
    public static int Run(string dll, string folder, bool isTapping)
    {
        var manager = new FakeManager();
        var report = new Report();

        using (var widget = new LoadedWidget(dll, folder, manager))
        {
            report.Verify("connects to the Companion app", Report.Until(() => manager.HasLogged("INFO FgwtCockpit: Connected"), 10000));
            Thread.Sleep(1500);
            widget.Save("live-1");

            if (isTapping)
            {
                widget.Tap("start", "Fahrwerk", 0.7);
                Thread.Sleep(700);
                widget.Save("live-2-tapped");
            }
        }

        report.Verify("no errors in the log", !manager.HasLogged("ERROR") && !manager.HasLogged("WARN"));

        foreach (string line in manager.Log)
            Console.WriteLine("log   " + line);

        return report.Finish();
    }
}
