using System.IO;
using System.IO.Pipes;
using System.Text;
using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Connection;

/// <summary>
/// The connection to the Companion app on this PC: a named pipe with one JSON object per line. It carries the messages
/// of FGWT's deck relay, so no token and no login are needed here. Connects again by itself.
/// </summary>
internal sealed class DeckPipe : IDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    private readonly string _name;

    private readonly Action<JsonObject> _received;

    private readonly Action<bool> _connected;

    private readonly Action<Exception> _failed;

    private readonly ManualResetEventSlim _stop = new();

    private readonly object _gate = new();

    private NamedPipeClientStream? _pipe;

    /// <summary>Starts connecting.</summary>
    /// <param name="name">The pipe's name.</param>
    /// <param name="received">Takes each message, on the pipe's thread.</param>
    /// <param name="connected">Hears when the connection opened and ended.</param>
    /// <param name="failed">Hears of an unexpected end.</param>
    public DeckPipe(string name, Action<JsonObject> received, Action<bool> connected, Action<Exception> failed)
    {
        (_name, _received, _connected, _failed) = (name, received, connected, failed);
        new Thread(Run) { IsBackground = true, Name = "FGWT Cockpit pipe" }.Start();
    }

    /// <summary>Sends a message now or not at all: a press is never kept for later.</summary>
    /// <param name="message">The message.</param>
    /// <returns>Whether it is on its way.</returns>
    public bool TrySend(JsonObject message)
    {
        byte[] line = Encoding.UTF8.GetBytes(JsonText.Write(message) + "\n");

        lock (_gate)
        {
            if (_pipe is not { IsConnected: true })
                return false;

            try
            {
                // Not waited for: a Companion that hangs must not hang WigiDash Manager.
                _ = _pipe.WriteAsync(line, 0, line.Length).ContinueWith(
                    write => _ = write.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);

                return true;
            }
            catch (Exception exception) when (exception is IOException or InvalidOperationException)
            {
                return false;
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _stop.Set();

        lock (_gate)
            _pipe?.Dispose();
    }

    private void Run()
    {
        do
        {
            try
            {
                Talk();
            }
            catch (TimeoutException)
            {
                // The Companion does not run or does not offer the pipe.
            }
            catch (Exception exception)
            {
                if (!_stop.IsSet)
                    _failed(exception);
            }
        }
        while (!_stop.Wait(RetryDelay));
    }

    /// <summary>One connection, until it ends.</summary>
    private void Talk()
    {
        using var pipe = new NamedPipeClientStream(".", _name, PipeDirection.InOut, PipeOptions.Asynchronous);
        pipe.Connect(0);

        lock (_gate)
            _pipe = pipe;

        if (_stop.IsSet)
            return;

        try
        {
            _connected(true);
            TrySend(new(StringComparer.Ordinal) { ["type"] = "deck.hello", ["role"] = "panel", ["device"] = "WigiDash", ["protocol"] = 1, ["frame"] = true });
            Read(pipe);
        }
        finally
        {
            lock (_gate)
                _pipe = null;

            if (!_stop.IsSet)
                _connected(false);
        }
    }

    private void Read(NamedPipeClientStream pipe)
    {
        using var reader = new StreamReader(pipe, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false, 4096, leaveOpen: true);

        while (reader.ReadLine() is { } line)
        {
            if (JsonText.Read(line) is { } message)
                _received(message);
        }
    }
}
