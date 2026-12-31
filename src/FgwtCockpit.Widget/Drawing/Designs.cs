namespace FgwtCockpit.Widget.Drawing;

/// <summary>The looks to choose from, by the ids the website uses, too.</summary>
internal static class Designs
{
    public static IReadOnlyList<(Design Design, string Id, string Name)> All { get; } =
        [(Design.Station, "station", "Leitstand"), (Design.Glass, "glass", "Glas"), (Design.Amber, "amber", "Bernstein")];

    /// <summary>The design with a saved id; the first for none or one that is not known.</summary>
    public static Design Of(string? id) => All.FirstOrDefault(known => known.Id == id).Design;

    public static string IdOf(Design design) => All.First(known => known.Design == design).Id;
}
