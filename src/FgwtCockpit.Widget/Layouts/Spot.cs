namespace FgwtCockpit.Widget.Layouts;

/// <summary>Which places of the grid a cell takes.</summary>
/// <param name="id">The cell's id.</param>
/// <param name="x">Its first column.</param>
/// <param name="y">Its first row.</param>
/// <param name="w">How many columns it takes.</param>
/// <param name="h">How many rows it takes.</param>
internal sealed class Spot(string id, int x, int y, int w, int h)
{
    public string Id { get; } = id;

    public int X { get; } = x;

    public int Y { get; } = y;

    public int W { get; } = w;

    public int H { get; } = h;

    /// <summary>The same cell somewhere else.</summary>
    public Spot At(int column, int row) => new(Id, column, row, W, H);

    public Spot MovedBy(int columns, int rows) => At(X + columns, Y + rows);

    public bool Overlaps(Spot other) => X < other.X + other.W && other.X < X + W && Y < other.Y + other.H && other.Y < Y + H;

    public bool Contains(Spot other) => other.X >= X && other.Y >= Y && other.X + other.W <= X + W && other.Y + other.H <= Y + H;

    /// <summary>How far away another cell starts, squared: only to compare.</summary>
    public int DistanceTo(Spot other) => ((X - other.X) * (X - other.X)) + ((Y - other.Y) * (Y - other.Y));
}
