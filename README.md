# FGWT Cockpit für das G.SKILL WigiDash

„Mein Cockpit“ von [FGWT](https://fgwt.pforge.de/) als Widget für das G.SKILL WigiDash: Live-Werte und Knöpfe für Star
Citizen auf dem Touchpanel, mit eigenem Editor in WigiDash Manager. Kein Browser und keine Anmeldung; das Widget spricht
nur mit der **[FGWT Companion App](https://github.com/PForgeDE/fgwt-Companion-app)** auf demselben PC.

![Das Cockpit mit erfundenen Werten](docs/bilder/cockpit.png)

*Bild aus dem Simulator, mit erfundenen Werten.*

> *English:* A widget for the G.SKILL WigiDash that shows live Star Citizen values and buttons through the
> [FGWT Companion app](https://github.com/PForgeDE/fgwt-Companion-app) on the same PC. Interface and documentation are
> in German.

**Inoffizielles Fanprojekt.** Unabhängig und kostenlos; weder von Cloud Imperium Games oder Roberts Space Industries noch
von G.SKILL unterstützt oder empfohlen.

## Stand

Prototyp, Version 0.2.0.

- **Die veröffentlichte FGWT Companion App (geprüft: 26.12.14) kann sich noch nicht mit dem Widget verbinden.** Die
  Gegenseite ist entwickelt, aber noch nicht erschienen. Bis dahin zeigt das Widget „Offline“; der Editor funktioniert.
- Es gibt noch keinen fertigen Download, das Widget muss selbst gebaut werden.
- Spielaktionen und Telemetrie im laufenden Spiel werden noch getestet.

## Funktionen

- Seiten mit Knöpfen, Live-Werten und fertigen Anzeigen (Flug, Schilde, Reserven, Vitalwerte, Auftrag …)
- Knöpfe lösen Spielaktionen oder Tasten aus und zeigen, was daraus wurde: angenommen, bestätigt oder abgelehnt
- Knöpfe leuchten nach Telemetriewerten und können dann etwas anderes auslösen
- Editor mit Vorschau; das Layout hat dasselbe Format wie auf der FGWT-Webseite und lässt sich dort im- und exportieren
- Schriftgröße von 85 bis 150 %

![Der Editor](docs/bilder/editor.png)

## Voraussetzungen

- G.SKILL WigiDash mit WigiDash Manager (geprüft mit 1.2.9519)
- [FGWT Companion App](https://github.com/PForgeDE/fgwt-Companion-app) mit eingeschaltetem Modul „Mein Cockpit“, für Werte
  auch „Telemetrie“
- Zum Bauen: ein aktuelles .NET SDK (C# 15) und ein installierter WigiDash Manager

## Installieren

1. Bauen:
   ```
   dotnet build src/FgwtCockpit.Widget -c Release
   ```
   Liegt WigiDash Manager nicht im Standardordner: `-p:WigiDashDir="<Ordner>"`.
2. WigiDash Manager beenden.
3. `05657287-E261-4365-9647-C1DFB4F12B67.dll` aus `src\FgwtCockpit.Widget\bin\Release\net472` hierhin kopieren (Ordner anlegen):
   ```
   %APPDATA%\G.SKILL\WigiDashManager\Widgets\05657287-E261-4365-9647-C1DFB4F12B67\
   ```
4. WigiDash Manager starten und „FGWT Cockpit“ (5×4) auf eine Seite legen.

Zum Entfernen das Widget von der Seite nehmen, WigiDash Manager beenden und den Ordner löschen.

## Bedienen

- Tab antippen: Seite des Cockpits wechseln. Ob Wischen im Cockpit oder zwischen den WigiDash-Seiten wechselt, entscheidet
  WigiDash Manager.
- Einstellungen des Widgets → „Cockpit bearbeiten …“: Seiten, Knöpfe, Aktionen, Tasten und Werte.
- Läuft das Spiel, bietet der Editor die Aktionen an, die es selbst meldet, sonst
  [die Liste aus StarDeck](#woher-die-spielaktionen-kommen).

## Grenzen

- WigiDash meldet nur fertige Berührungen. Ein Halten-Knopf hält die Eingabe deshalb 1 Sekunde; eine andere Dauer geht über
  „Tippen“ mit Haltedauer, sofern das Spiel sie für die Aktion annimmt.
- „Körper“ zeigt „Keine Daten“: Diese Werte gibt es nur auf der Webseite.
- „Auftrag“ füllt sich erst mit der nächsten Änderung, wenn das Spiel die Angaben schon vor dem Verbinden gesendet hat.
- Selbstzerstörung, Schleudersitz, Notausstieg und Abwerfen sind gesperrt.
- Ein Druck ist eine Aktion: keine Makros, keine Wiederholungen, nichts läuft von selbst.

## Daten

Das Widget öffnet keine Netzwerkverbindung und sammelt nichts. Es tauscht Werte und Knopfdrücke nur über eine lokale Named
Pipe mit der Companion App aus und behält Werte nur, solange es verbunden ist. Layout, Seite und Schriftgröße liegen im
WigiDash-Profil, Verbindungs- und Fehlermeldungen im Log von WigiDash Manager. Was die Companion App selbst liest und
sendet, steht in [ihrer Dokumentation](https://github.com/PForgeDE/fgwt-Companion-app).

## Hilfe und Kontakt

Fehler, Fragen zum Datenschutz und Wünsche: [Issues](https://github.com/AbythX/fgwt-cockpit-wigidash/issues). Sie sind
öffentlich, also keine persönlichen Daten hineinschreiben. Sicherheitslücken: [SECURITY.md](SECURITY.md).

Mitentwickeln: [CONTRIBUTING.md](CONTRIBUTING.md) · Technik und Pipe-Protokoll: [docs/entwicklung.md](docs/entwicklung.md)

## Woher die Spielaktionen kommen

Die Liste der Spielaktionen stammt aus **[StarDeck](https://github.com/cig-oss/sc-stardeck-plugin)**, dem Stream-Deck-Plugin für Star Citizen von
**Cloud Imperium Games**. Danke an CIG für die offene Liste!

- **Quelle:** [`actions.toml`](https://github.com/cig-oss/sc-stardeck-plugin/blob/e9b8b22dc3debed8b7192fe19f3cfff9122b87cc/actions.toml), Stand 18.12.2026 (Commit `e9b8b22`), © Cloud Imperium Games
- **Übernommen:** 193 Aktionen mit Name, Kategorie und der Angabe, ob sie sich halten lassen
- **Geändert:** in JSON umgewandelt, ohne Kommentare. Die deutschen Bezeichnungen sind von uns. Vier gefährliche Aktionen
  stehen in der Datei, das Widget bietet sie aber nicht an.
- **Nicht übernommen:** Code, Grafiken, Symbole und Schriften von StarDeck
- **Wozu:** Der Editor zeigt die Liste, solange das Spiel nicht läuft. Läuft es, gilt, was das Spiel selbst meldet.

Das Widget braucht StarDeck nicht und ist nicht damit verbunden. Die Symbole kommen von [Lucide](https://lucide.dev).

## Lizenz

Der eigene Code steht unter der [MIT-Lizenz](LICENSE). Davon **ausgenommen** sind Inhalte Dritter, siehe
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Insbesondere gilt für die Aktionsliste
`src/FgwtCockpit.Widget/Resources/actions.json` die
[Star Citizen Developer Terms and Licence](third-party/stardeck/LICENSE): nur für kostenlose, nicht kommerzielle
Star-Citizen-Projekte.
