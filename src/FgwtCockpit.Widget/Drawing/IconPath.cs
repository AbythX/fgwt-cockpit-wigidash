using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Media;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>Icons for GDI+, which reads no SVG path data; WPF does, and gives back straight pieces.</summary>
internal static class IconPath
{
    private const double Tolerance = 0.02;

    /// <summary>An icon in its 24 x 24 box.</summary>
    /// <param name="name">Its name, one of <see cref="IconData"/>.</param>
    /// <returns>The path; the caller's to dispose.</returns>
    public static GraphicsPath Of(string name) => Of(IconData.Paths[name]);

    /// <summary>Any shape.</summary>
    /// <param name="shapes">SVG path data.</param>
    /// <returns>The path; the caller's to dispose.</returns>
    public static GraphicsPath Of(IEnumerable<string> shapes)
    {
        var path = new GraphicsPath();

        foreach (var figure in shapes.SelectMany(data => Geometry.Parse(data).GetFlattenedPathGeometry(Tolerance, ToleranceType.Absolute).Figures))
        {
            var points = PointsOf(figure).ToList();

            // A dot is a line of no length, which GDI+ would leave out.
            if (points.Count == 1)
                points.Add(new PointF(points[0].X + 0.01f, points[0].Y));

            path.StartFigure();
            path.AddLines(points.ToArray());

            if (figure.IsClosed)
                path.CloseFigure();
        }

        return path;
    }

    private static IEnumerable<PointF> PointsOf(PathFigure figure)
    {
        yield return PointOf(figure.StartPoint);

        foreach (var segment in figure.Segments)
        {
            IEnumerable<System.Windows.Point> points = segment switch
            {
                PolyLineSegment many => many.Points,
                LineSegment one => [one.Point],
                _ => [],
            };

            foreach (var point in points)
                yield return PointOf(point);
        }
    }

    private static PointF PointOf(System.Windows.Point point) => new((float)point.X, (float)point.Y);
}
