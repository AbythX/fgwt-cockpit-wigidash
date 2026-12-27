using System.Diagnostics;

namespace FgwtCockpit.Simulator;

/// <summary>What a check found, one line each on the console.</summary>
internal sealed class Report
{
    private int _failed;

    public void Verify(string what, bool isOk)
    {
        Console.WriteLine((isOk ? "ok    " : "FAIL  ") + what);

        if (!isOk)
            _failed++;
    }

    public static void Info(string text) => Console.WriteLine("info  " + text);

    /// <summary>Waits for something to become true.</summary>
    /// <returns>Whether it did in time.</returns>
    public static bool Until(Func<bool> isDone, int milliseconds = 2000)
    {
        for (var watch = Stopwatch.StartNew(); watch.ElapsedMilliseconds < milliseconds; Thread.Sleep(20))
        {
            if (isDone())
                return true;
        }

        return isDone();
    }

    /// <summary>Says how it went.</summary>
    /// <returns>The program's exit code.</returns>
    public int Finish()
    {
        Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");

        return _failed == 0 ? 0 : 1;
    }
}
