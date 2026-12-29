using System.Drawing;
using FgwtCockpit.Widget.Catalogs;
using FgwtCockpit.Widget.State;

namespace FgwtCockpit.Widget.Drawing;

/// <summary>The ready-made instruments, by the names a layout uses. The panel under them and its title are not theirs.</summary>
internal sealed class Instruments
{
    private readonly Canvas _canvas;

    private readonly Dictionary<string, Action<DeckState, RectangleF>> _byName;

    /// <summary>Prepares the instruments.</summary>
    /// <param name="canvas">Where they are drawn; the caller's.</param>
    public Instruments(Canvas canvas)
    {
        _canvas = canvas;
        var parts = new InstrumentParts(canvas);
        var flight = new FlightInstruments(canvas, parts);
        var landing = new LandingInstruments(canvas, parts);
        var ship = new ShipInstruments(canvas, parts);
        var player = new PlayerInstruments(canvas, parts);
        _byName = new(StringComparer.Ordinal)
        {
            ["flight"] = flight.Flight,
            ["flightDisplay"] = new FlightDisplay(canvas, parts, flight).Draw,
            ["gforce"] = flight.Force,
            ["motion"] = flight.Motion,
            ["landing"] = landing.Landing,
            ["hover"] = landing.Hover,
            ["checklist"] = landing.Checklist,
            ["shields"] = ship.Status,
            ["shipStatus"] = ship.Status,
            ["reserves"] = ship.Reserves,
            ["weapons"] = ship.Weapons,
            ["systems"] = ship.Systems,
            ["connection"] = ship.Connection,
            ["vehicle"] = ship.Vehicle,
            ["warnings"] = ship.Warnings,
            ["quantum"] = new QuantumInstrument(canvas, parts).Draw,
            ["vitalRings"] = player.Rings,
            ["vitals"] = player.Vitals,
            ["environment"] = player.Air,
            ["contract"] = player.Contract,
            ["location"] = player.Location,
            ["clock"] = (_, area) => player.Clock(area),
        };
    }

    /// <summary>Draws an instrument.</summary>
    /// <param name="name">Its name; one without data here says so.</param>
    /// <param name="state">The values.</param>
    /// <param name="area">The room on its panel.</param>
    public void Draw(string? name, DeckState state, RectangleF area)
    {
        if (name is not null && _byName.TryGetValue(name, out var draw))
            draw(state, area);
        else
            _canvas.Text(Catalog.T("Keine Daten"), area, 19, isBold: false, Palette.Muted);
    }
}
