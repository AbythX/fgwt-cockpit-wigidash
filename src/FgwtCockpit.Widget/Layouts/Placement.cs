using FgwtCockpit.Widget.Json;

namespace FgwtCockpit.Widget.Layouts;

/// <summary>Finds out where cells go when one is moved: what is in the way switches places with it.</summary>
internal sealed class Placement
{
    private readonly int _columns;

    private readonly int _rows;

    private readonly Spot _cell;

    private readonly Spot[] _others;

    /// <summary>Prepares moving a cell.</summary>
    /// <param name="page">The page; it is not changed.</param>
    /// <param name="cell">The cell to move, one of the page's.</param>
    public Placement(JsonObject page, JsonObject cell)
    {
        (_columns, _rows, _cell) = (page.Int("cols"), page.Int("rows"), SpotOf(cell));
        _others = [.. page.Objects("cells").Where(other => other != cell).Select(SpotOf)];
    }

    /// <summary>Moves the cell to a place, or as near to it as the page's edge allows.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The cells that move, at their new places; none when it stays where it is; null when there is no way.</returns>
    public IReadOnlyList<Spot>? To(int x, int y)
    {
        var target = _cell.At(Math.Max(0, Math.Min(x, _columns - _cell.W)), Math.Max(0, Math.Min(y, _rows - _cell.H)));

        if (target.X == _cell.X && target.Y == _cell.Y)
            return [];

        Spot[] inTheWay = [.. _others.Where(target.Overlaps)];

        if (inTheWay.Length == 0)
            return [target];

        return Switch(target, inTheWay) ?? SwitchNear(target, inTheWay) ?? MoveAside(target, inTheWay) ?? SwitchBlocks(target, inTheWay);
    }

    private static Spot SpotOf(JsonObject cell) => new(cell.Text("id") ?? "", cell.Int("x"), cell.Int("y"), cell.Int("w"), cell.Int("h"));

    /// <summary>What is in the way goes exactly where the cell comes from.</summary>
    private Spot[]? Switch(Spot target, Spot[] inTheWay) =>
        IfFree([target, .. inTheWay.Select(other => other.MovedBy(_cell.X - target.X, _cell.Y - target.Y))]);

    /// <summary>Two cells of different sizes: each goes to where the other was, as well as it fits.</summary>
    private Spot[]? SwitchNear(Spot target, Spot[] inTheWay)
    {
        if (inTheWay.Length != 1)
            return null;

        var other = inTheWay[0];
        var ways = from mine in PlacesOf(_cell)
                   where mine.Overlaps(other)
                   from its in PlacesOf(other)
                   where its.Overlaps(_cell)
                   orderby mine.DistanceTo(target), its.DistanceTo(_cell)
                   select IfFree([mine, its]);

        return ways.FirstOrDefault(way => way is not null);
    }

    /// <summary>What is in the way goes to the nearest free places, the largest first.</summary>
    private Spot[]? MoveAside(Spot target, Spot[] inTheWay)
    {
        List<Spot> moved = [target, .. inTheWay];

        foreach (var other in inTheWay.OrderByDescending(other => other.W * other.H))
        {
            moved.Remove(other);
            var placed = moved.Except(inTheWay).ToList();
            var staying = _others.Except(inTheWay);

            if (PlacesOf(other).OrderBy(other.DistanceTo).FirstOrDefault(place => !placed.Concat(staying).Any(place.Overlaps)) is not { } free)
                return null;

            moved.Add(free);
        }

        return IfFree([.. moved]);
    }

    /// <summary>Whole blocks change places: a wide cell with two narrow ones, for example.</summary>
    private Spot[]? SwitchBlocks(Spot target, Spot[] inTheWay)
    {
        Spot[] all = [target, .. inTheWay];
        int left = all.Min(spot => spot.X), top = all.Min(spot => spot.Y);
        var there = new Spot("", left, top, all.Max(spot => spot.X + spot.W) - left, all.Max(spot => spot.Y + spot.H) - top);
        var ways = from here in PlacesOf(there)
                   where here.Contains(_cell) && !here.Overlaps(there)
                   let moved = _cell.MovedBy(there.X - here.X, there.Y - here.Y)
                   orderby moved.DistanceTo(target)
                   select IfFree([moved, .. Across(here, there), .. Across(there, here)]);

        return ways.FirstOrDefault(way => way is not null);
    }

    /// <summary>The cells that touch a block, moved to another; one that sticks out ends up on top of what stays there, or outside.</summary>
    private IEnumerable<Spot> Across(Spot from, Spot to) =>
        _others.Where(from.Overlaps).Select(other => from.Contains(other) ? other.MovedBy(to.X - from.X, to.Y - from.Y) : other.At(-1, -1));

    private IEnumerable<Spot> PlacesOf(Spot spot) =>
        from y in Enumerable.Range(0, Math.Max(0, _rows - spot.H + 1))
        from x in Enumerable.Range(0, Math.Max(0, _columns - spot.W + 1))
        select spot.At(x, y);

    /// <summary>The cells at their new places, if they are inside the page and on nothing.</summary>
    private Spot[]? IfFree(Spot[] moved)
    {
        var staying = _others.Where(other => !moved.Any(spot => spot.Id == other.Id)).ToList();
        bool isFree = moved.All(spot => spot.X >= 0 && spot.Y >= 0 && spot.X + spot.W <= _columns && spot.Y + spot.H <= _rows
            && !staying.Any(spot.Overlaps) && !moved.Any(other => other != spot && other.Overlaps(spot)));

        return isFree ? moved : null;
    }
}
