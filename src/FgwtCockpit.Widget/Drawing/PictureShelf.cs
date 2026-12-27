using System.Drawing;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>
/// Pictures given to WigiDash Manager: it may still read one it was just given, so each is let go a while later. The
/// last ones are left to the garbage collector.
/// </summary>
internal sealed class PictureShelf
{
    private static readonly TimeSpan KeepTime = TimeSpan.FromSeconds(3);

    private readonly Queue<(DateTime At, Bitmap Picture)> _pictures = new();

    public void Add(Bitmap picture)
    {
        _pictures.Enqueue((DateTime.UtcNow, picture));

        while (_pictures.Count > 1 && DateTime.UtcNow - _pictures.Peek().At > KeepTime)
            _pictures.Dequeue().Picture.Dispose();
    }
}
