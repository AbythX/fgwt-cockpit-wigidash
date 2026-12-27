# Entwicklung

## Aufbau

| Ordner in `src/FgwtCockpit.Widget` | Inhalt |
|---|---|
| `Catalogs`, `Resources` | Was der Editor anbietet: Werte, Tasten, Aktionen, Texte |
| `Layouts`, `Json` | Das Layout und seine Regeln |
| `State`, `Connection` | Zustand des Cockpits, Verbindung zur Companion App |
| `Drawing` | Das Bild auf dem Panel |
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
  Umgebungsvariable prüft mit größerer Schrift.
- `editor` bedient das echte Editorfenster außerhalb des Bildschirms. Es braucht `HandyControl.dll` aus dem Standardordner von
  WigiDash Manager.
- `live <DLL> <Bildordner>` verbindet das Widget mit der laufenden Companion App. Mit `tap` am Ende drückt es einmal
  „Fahrwerk“; läuft das Spiel, kommt das dort an.
- `serve` spielt die Companion App mit erfundenen Werten, um das Widget auf dem Gerät auszuprobieren.

Eine Prüfung auf GitHub gibt es nicht: Der Build braucht `WigiDashWidgetFramework.dll` aus WigiDash Manager, die G.SKILL gehört
und hier nicht liegt.

## Erzeugte Dateien

```
node tools/generate-actions.mjs <actions.toml aus StarDeck> src/FgwtCockpit.Widget/Resources/actions.json
node tools/generate-catalog.mjs <Quelltext der FGWT-Webseite> src/FgwtCockpit.Widget/Resources
node tools/generate-icons.mjs <lucide-static/icons> <symbols.ts der FGWT-Webseite> src/FgwtCockpit.Widget/Drawing/IconData.cs
```

Der Quelltext der Webseite ist nicht öffentlich; die erzeugten Dateien liegen deshalb hier.

## Pipe `fgwt-companion-deck`, Version 1

Ein JSON-Objekt je Zeile, UTF-8. Die Companion App öffnet die Pipe, beschränkt sie auf den eigenen Windows-Benutzer und prüft
jeden Druck selbst.

| Richtung | Nachricht | Inhalt |
|---|---|---|
| Widget → App | `deck.hello` | `role: panel`, `device`, `protocol: 1` |
| Widget → App | `deck.press` | `id`, `input`, `holdMs?` |
| App → Widget | `deck.companion` | `connected`, `capabilities` (`actions`, `keys`, `game`) |
| App → Widget | `deck.values` | `values`, `full`; ein Wert `null` ist nicht mehr da |
| App → Widget | `deck.result` | `id`, `status`, `reason?` |

Das Widget versteht auch `deck.ready` (`companion` und `values` in einer Nachricht); nur der Simulator sendet es.
