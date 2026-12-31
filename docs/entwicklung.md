# Entwicklung

## Aufbau

| Ordner in `src/FgwtCockpit.Widget` | Inhalt |
|---|---|
| `Catalogs`, `Resources` | Was der Editor anbietet: Werte, Tasten, Aktionen, Texte |
| `Layouts`, `Json` | Das Layout und seine Regeln |
| `State`, `Connection` | Zustand des Cockpits, Verbindung zur Companion App |
| `Drawing` | Das Bild auf dem Panel; die Farben der drei Designs stehen in `Theme.cs` |
| `Editing` | Editor und Einstellungen in WigiDash Manager |

`tools/FgwtCockpit.Simulator` spielt WigiDash Manager und die Companion App.

## Prüfen

```
dotnet build tools/FgwtCockpit.Simulator -c Release
cd tools\FgwtCockpit.Simulator\bin\Release\net472
FgwtCockpit.Simulator.exe check 05657287-E261-4365-9647-C1DFB4F12B67.dll <Bildordner>
FgwtCockpit.Simulator.exe editor <Bildordner>
```

- `check` lädt das Widget wie WigiDash Manager und prüft es gegen eine nachgestellte Companion App. `COCKPIT_TEXT=130` als
  Umgebungsvariable prüft mit größerer Schrift, `COCKPIT_DESIGN=glass` oder `amber` mit einem anderen Design.
- `editor` bedient das echte Editorfenster außerhalb des Bildschirms. Ist WigiDash Manager im
  Standardordner installiert, prüft es mit dessen Aussehen.
- `frame <Datei>` liest eine aufgezeichnete Telemetrie (`{"frame": …}`) und vergleicht sie mit dem, was der Editor anbietet.
- `live <DLL> <Bildordner>` verbindet das Widget mit der laufenden Companion App. Mit `tap` am Ende drückt es einmal
  „Fahrwerk“; läuft das Spiel, kommt das dort an.
- `serve` spielt die Companion App mit erfundenen Werten, um das Widget auf dem Gerät auszuprobieren.

## Workflow und Release

[`.github/workflows/build.yml`](../.github/workflows/build.yml) baut und prüft jeden Stand von `main` und jeden Pull Request.
`WigiDashWidgetFramework.dll` übersetzt es dafür aus dem
[Quelltext von ElmorLabs](https://github.com/ElmorLabs-WigiDash/WigiDashWidgetFramework) (fester Commit). Sie dient nur zum
Bauen und ist nicht im Download; das Widget nutzt die DLL aus WigiDash Manager.

Ein Release:

1. `Version` in `src/FgwtCockpit.Widget/FgwtCockpit.Widget.csproj` erhöhen und in `CHANGELOG.md` einen Abschnitt `## x.y.z` schreiben.
2. Nach `main` bringen, dann `git tag vx.y.z` und `git push origin vx.y.z`.

Der Workflow prüft, ob Tag und Version zusammenpassen, und veröffentlicht die ZIP-Datei mit dem Abschnitt aus dem Changelog.

## Schalter im Layout

Ein Schalter ist eine Zelle `kind: "button"` mit einem zusätzlichen Feld `face`. An ist er, wenn `binding` zutrifft; `input`
schaltet ein, `activeInput` schaltet aus. Fehlt `activeInput`, senden beide Seiten `input`.

| Feld | Werte | Bedeutung |
|---|---|---|
| `face` | `rocker`, `slide`, `lever` | Wippe, Schiebeschalter, Hebel; fehlt bei einer Taste |
| `onText`, `offText` | bis 12 Zeichen | Texte der Seiten; sonst „An“ und „Aus“ |
| `offColor` | wie `color` | Farbe der Aus-Seite; fehlt für Grau |
| `offCompare` | Text, Zahl, Ja/Nein | Aus nur bei diesem Wert, sonst keine Seite; fehlt: aus ist alles, was nicht an ist |
| `guard` | `on`, `off` | Diese Seite braucht einen zweiten Tipp |

Jeder Knopf, auch eine Taste, kann `needs` haben: `none`, `seat`, `pilot` oder `power`. Fehlt es, gilt, was `Catalogs/Needs.cs` für
die Aktion sagt; das ist nach Namen und Gruppe der Aktionen zugeordnet, nicht im Spiel geprüft. Ohne Sitz ist der Knopf
gesperrt, ohne Pilotenplatz oder Strom nur abgedunkelt (`State/Readiness.cs`).

Die Regeln stehen in `Layouts/CellRules.cs`. Die Seiten für den automatischen Wechsel stehen nicht im Layout, sondern in den
Einstellungen des Widgets. Ob die FGWT-Webseite diese Felder und die neuen Anzeigen annimmt, ist nicht geprüft.

## Erzeugte Dateien

```
node tools/generate-actions.mjs <actions.toml aus StarDeck> src/FgwtCockpit.Widget/Resources/actions.json
node tools/generate-frame.mjs <Ordner mit api.proto und types.proto aus StarDeck> src/FgwtCockpit.Widget/Resources/frame.json
node tools/generate-catalog.mjs <Quelltext der FGWT-Webseite> src/FgwtCockpit.Widget/Resources
node tools/generate-icons.mjs <lucide-static/icons> <symbols.ts der FGWT-Webseite> src/FgwtCockpit.Widget/Drawing/IconData.cs
```

Der Quelltext der Webseite ist nicht öffentlich; die erzeugten Dateien liegen deshalb hier.

Von Hand gepflegt sind in `Resources` nur `starter.json` (die Startvorlage), `own-texts.json` (Texte, die es auf der Webseite
nicht gibt) und `own-texts-en.json` (Englisch). Dort sind die Schlüssel Namen oder die deutschen Wörter; `Schloss/Zu` gilt nur für
„Zu“ am Knopf „Schloss“. Die Startvorlage der Webseite in `catalog.json` nutzt das Widget nicht.

## Pipe `fgwt-companion-deck`, Version 1

Ein JSON-Objekt je Zeile, UTF-8. Die Companion App öffnet die Pipe, beschränkt sie auf den eigenen Windows-Benutzer und prüft
jeden Druck selbst.

| Richtung | Nachricht | Inhalt |
|---|---|---|
| Widget → App | `deck.hello` | `role: panel`, `device`, `protocol: 1`, `frame: true` (bittet um `deck.frame`) |
| Widget → App | `deck.press` | `id`, `input`, `holdMs?` |
| App → Widget | `deck.companion` | `connected`, `capabilities` (`actions`, `holdable?`, `keys`, `game`) |
| App → Widget | `deck.values` | `values`, `full`; ein Wert `null` ist nicht mehr da |
| App → Widget | `deck.frame` | `at`, `frame`: die ganze Telemetrie, das Neueste jedes Teils; ersetzt die vorige, `{}` heißt keine |
| App → Widget | `deck.result` | `id`, `status`, `reason?` |

Aus `deck.frame` macht das Widget Werte mit dem Namen `telemetry.<Pfad>`. Eine Liste hat unter ihrem Pfad ihre Anzahl, ihre
Einträge stehen darunter ab 0. Fehlt `holdable`, gilt die Liste aus StarDeck.

Das Widget versteht auch `deck.ready` (`companion` und `values` in einer Nachricht); nur der Simulator sendet es.
