# FGWT Cockpit für das G.SKILL WigiDash

„Mein Cockpit“ von [FGWT](https://fgwt.pforge.de/) als Widget für das G.SKILL WigiDash: Live-Werte und Knöpfe für Star
Citizen auf dem Touchpanel, mit eigenem Editor in WigiDash Manager. Kein Browser und keine Anmeldung; das Widget spricht
nur mit der **[FGWT Companion App](https://github.com/PForgeDE/fgwt-Companion-app)** auf demselben PC.

![Das Cockpit mit erfundenen Werten](docs/bilder/cockpit.png)

*Bild aus dem Simulator, mit erfundenen Werten.*

> *English:* A widget for the G.SKILL WigiDash that shows live Star Citizen values and buttons through the
> [FGWT Companion app](https://github.com/PForgeDE/fgwt-Companion-app) on the same PC. The interface is
> available in English (choose it in the widget's settings); the documentation is in German.

**Inoffizielles Fanprojekt.** Unabhängig und kostenlos; weder von Cloud Imperium Games oder Roberts Space Industries noch
von G.SKILL unterstützt oder empfohlen.

**[Download](https://github.com/AbythX/fgwt-cockpit-wigidash/releases/latest)** ·
[Installieren](#installieren) · [Erste Schritte](#erste-schritte) · [Wenn etwas nicht klappt](#wenn-etwas-nicht-klappt)

## Stand

- **Das Widget braucht die FGWT Companion App ab Version 26.12.16.** Ältere Versionen können sich nicht mit ihm verbinden;
  das Widget zeigt dann „Offline“.
- **Die ganze Telemetrie und LAMP brauchen die Companion App ab Version 26.12.17, am besten 26.12.18:** 26.12.17 konnte auf
  ihrer Seite „Daten & Aktionen“ einfrieren. Mit 26.12.16 bleiben diese Werte leer. Das betrifft auch die Warnlampen, die
  meisten Schalterstellungen und den Wechsel zu Kampf, Bergbau und Bergung, siehe
  [Schalter und Seitenwechsel](#schalter-und-seitenwechsel). Mit einer Entwicklungsversion kamen die Werte von Schiff, Turm, Waffen
  und Spieler am 28.12.2026 aus dem laufenden Spiel an. LAMP war dabei nie eingeschaltet, und Force-Feedback-Werte sendete
  das Spiel nicht. Mit 26.12.18 ist das im laufenden Spiel noch nicht geprüft.
- Im laufenden Spiel bestätigt (28.12.2026, Widget 0.3.0): die Verbindung und der automatische Wechsel zwischen „Schiff“ und
  „Zu Fuß“. Knopfdrücke hat Star Citizen am 27.12.2026 mit einer Entwicklungsversion der Companion App angenommen. Nicht
  jeder Live-Wert und jede Aktion ist einzeln geprüft.
- **Neu in 0.5.0 und noch nicht im Spiel geprüft:** Schalter, Warnlampen, die neuen Seiten und ihr automatischer Wechsel.
  Welche Aktion zu welchem Live-Wert gehört, ist nach den Namen zugeordnet.

## Funktionen

- Startvorlage mit acht Seiten: Start, Flug, Quantum, Kampf, Abbau, Bergung, Zu Fuß, Systeme
- Seiten mit Knöpfen, Live-Werten und fertigen Anzeigen (Fluganzeige, Schutz, Reserven, Vitalwerte, Auftrag …)
- Schalter, die zeigen, was das Spiel meldet, auf Wunsch mit zweitem Tipp zur Sicherheit
- Zehn Warnlampen des Schiffs auf jeder Seite
- Knöpfe lösen Spielaktionen oder Tasten aus und zeigen, was daraus wurde: angenommen, bestätigt oder abgelehnt
- Knöpfe leuchten nach Telemetriewerten und können dann etwas anderes auslösen
- Editor mit Vorschau; das Layout hat dasselbe Format wie auf der FGWT-Webseite und lässt sich dort im- und exportieren
- Wechselt von selbst zur passenden Seite, zum Beispiel beim Aussteigen, Landen oder im Quantum-Modus
- Drei Designs: Leitstand, Glas und Bernstein
- Schriftgröße von 85 bis 150 %
- Deutsch und Englisch

![Der Editor](docs/bilder/editor.png)

## Voraussetzungen

- Windows mit G.SKILL WigiDash und WigiDash Manager (geprüft mit 1.2.9519)
- Die [FGWT Companion App](https://github.com/PForgeDE/fgwt-Companion-app) auf demselben PC, ab Version 26.12.16; für alle
  Werte 26.12.18

## Installieren

1. `FGWT-Cockpit-WigiDash-….zip` vom [neuesten Release](https://github.com/AbythX/fgwt-cockpit-wigidash/releases/latest)
   herunterladen, nicht „Source code“.
2. **Vor dem Entpacken zulassen:** Rechtsklick auf die ZIP-Datei → **Eigenschaften** → unten **Zulassen** anhaken → **OK**.
   Sonst blockiert Windows das Widget. Dann entpacken.
3. WigiDash Manager ganz beenden, auch im Infobereich neben der Uhr.
4. <kbd>Windows</kbd>+<kbd>R</kbd> drücken, diesen Pfad eingeben und **OK**:
   ```
   %APPDATA%\G.SKILL\WigiDashManager\Widgets
   ```
5. Den Ordner `05657287-E261-4365-9647-C1DFB4F12B67` aus der ZIP-Datei dort hineinkopieren.
6. WigiDash Manager starten.

**Aktualisieren:** genauso, den vorhandenen Ordner dabei ersetzen. Das Layout bleibt, es liegt im WigiDash-Profil. Die neuen
Seiten kommen deshalb nicht von selbst dazu: **Auf Startvorlage zurücksetzen** im Editor holt sie und ersetzt dabei das eigene
Layout; vorher am besten mit **JSON exportieren** sichern.

**Entfernen:** das Widget von der Seite nehmen, WigiDash Manager beenden und den Ordner löschen.

## Erste Schritte

1. In WigiDash Manager „FGWT Cockpit“ (5×4, eine ganze Seite) auf eine leere Seite legen. Es startet mit einer Vorlage.
2. In der Companion App das Modul **Mein Cockpit** einschalten, für Live-Werte auch **Telemetrie**. Für Knöpfe müssen dort
   Spielaktionen erlaubt sein, für Tastenknöpfe auch Tasten.
3. Star Citizen starten. Oben rechts auf dem Panel steht der Zustand:

   | Anzeige | Bedeutung |
   |---|---|
   | Offline | Keine Verbindung zur Companion App |
   | Kein Spiel | Verbunden, Star Citizen läuft nicht |
   | Spiel hinten | Das Spiel läuft, ist aber nicht im Vordergrund |
   | Bereit | Alles da |

4. Einen Knopf antippen. Darunter steht, was daraus wurde:

   | Anzeige | Bedeutung |
   |---|---|
   | Angenommen | Das Spiel hat die Aktion angenommen |
   | Bestätigt | Auch der zugehörige Live-Wert hat sich geändert |
   | Unbestätigt | Keine Antwort oder keine Änderung innerhalb von 3 Sekunden |
   | nicht verfügbar | Das Spiel bietet die Aktion gerade nicht an |

## Bearbeiten

In den Einstellungen des Widgets **Cockpit bearbeiten …** wählen; daneben stehen Schriftgröße, Sprache und Design.

**Design:** Drei Looks wie auf der FGWT-Webseite, immer dunkel. Die Auswahl gilt nur für dieses Cockpit, das Layout bleibt gleich.

- **Leitstand:** Tastenkappen mit Lichtbalken, am Anfang eingestellt
- **Glas:** feine Linien, wenig Flächen
- **Bernstein:** einfarbig; gefüllt heißt an, nur ein Rahmen heißt aus

**Sprache:** Deutsch oder Englisch, am Anfang wie Windows. Bei der Umstellung wechseln auch die Beschriftungen, die noch aus der
Startvorlage stammen; eigene bleiben. Texte aus dem Spiel, etwa Aufträge, kommen so, wie das Spiel sie sendet. Liegen mehrere
Cockpits auf dem WigiDash, gilt die Sprache für alle; Beschriftungen wechseln nur in dem, das umgestellt wird.

- Links auf ein freies Feld klicken legt einen Knopf an, auf eine Zelle klicken wählt sie aus. Rechts stehen ihre Felder:
  Beschriftung, Symbol, Farbe, Größe, Aktion oder Tasten.
- **Bindung** lässt die Zelle nach einem Live-Wert leuchten; ein leuchtender Knopf kann etwas anderes auslösen, zum Beispiel
  „Licht aus“ statt „Licht an“.
- **Verschieben:** Zelle mit der Maus an ihren neuen Platz ziehen, oder auswählen und die Pfeiltasten nehmen. Ist der Platz
  belegt, tauschen beide; ist der Tausch nicht möglich, rückt die andere auf den nächsten freien Platz. Das Bild zeigt schon beim
  Ziehen, wie es wird. <kbd>Esc</kbd> bricht ab.
- **Löschen** oder <kbd>Entf</kbd> entfernt die ausgewählte Zelle.
- **Rückgängig** (<kbd>Strg</kbd>+<kbd>Z</kbd>) und **Wiederholen** (<kbd>Strg</kbd>+<kbd>Y</kbd>) gelten für alle Änderungen,
  solange der Editor offen ist, bis zu 100 Schritte.
- **Speichern** zeigt das Layout sofort auf dem Panel.
- Ein Tab am linken Rand wechselt die Seite des Cockpits. Wischen kann WigiDash Manager selbst verwenden, um die WigiDash-Seite zu
  wechseln.
- Die Listen der Live-Werte enthalten auch die ganze Telemetrie des Spiels, mit den Namen des Spiels
  (`telemetry.vehicle.state…`). Das Feld **Filter** darunter sucht darin. Diese Werte brauchen die Companion App
  ab Version 26.12.17, sonst bleiben sie leer.
- Läuft das Spiel, bietet der Editor die Aktionen an, die es selbst meldet, sonst
  [die Liste aus StarDeck](#woher-die-spielaktionen-kommen).

## Schalter und Seitenwechsel

**Schalter** sind Knöpfe mit einer anderen **Bauart**: Wippe, Schiebeschalter oder Hebel.

- Die **Bindung** sagt, wann der Schalter an ist; ohne sie zeigt er keine Stellung. **Einschalten sendet** und **Ausschalten
  sendet** legen die beiden Aktionen fest.
- Die Stellung kommt immer vom Spiel, nicht vom Tippen.
- Ein Schiebeschalter schaltet um, egal wo man ihn berührt. Kommt sein Wert nicht an, zählt die Hälfte: links aus, rechts an.
- Mit **Aus, wenn der Wert so ist** leuchtet bei allem anderen keine Seite, zum Beispiel während das Fahrwerk fährt.
- **Zweiter Tipp nötig** schützt eine Seite: Sie wirkt erst beim zweiten Tipp innerhalb von 3 Sekunden.

**Gesperrt und abgedunkelt:** Tasten zeigen, ob sie gerade etwas bewirken können.

| Aussehen | Bedeutung | Antippen |
|---|---|---|
| Flach oder gestrichelt, mit Schloss | Geht jetzt nicht: „Nur im Sitz“, „nicht verfügbar“ oder „Tasten aus“ | sendet nichts |
| Abgedunkelt, gelber Text | Geht wahrscheinlich nicht: „Nur Pilot“ oder „Kein Strom“ | sendet trotzdem |
| Streifen am oberen Rand einer Schalterseite | Geht, braucht aber einen zweiten Tipp | zweimal |
| „Keine Daten“ oder „?“ an einem Schalter | Sein Wert kommt nicht an, die Stellung ist unbekannt | sendet trotzdem |

- Betrifft „Nur im Sitz“ die meisten Tasten einer Seite, steht der Grund einmal groß über einer Anzeige.
- Das Spiel meldet, ob man sitzt, nicht ob man an Bord ist. Auch wer im eigenen Schiff herumläuft, ist „Nicht im Sitz“.
- Was eine Taste braucht, richtet sich nach ihrer Aktion. **Geht nur** im Editor ändert das, zum Beispiel auf „Immer“.
- „Kein Strom“ braucht die Companion App ab Version 26.12.17.

**Automatisch wechseln:** In den Einstellungen des Widgets hat jede Situation ihre Seite. Die erste, die zutrifft, zählt:

| Situation | Seite der Startvorlage | Companion App |
|---|---|---|
| Zu Fuß oder im freien Raum | Zu Fuß | ab 26.12.16 |
| Quantum-Modus oder Quantum-Reise | Quantum | die Reise ab 26.12.16, der Modus ab 26.12.17 |
| Raketenmodus, Geschützturm | Kampf | der Platz des Schützen ab 26.12.16, die Modi ab 26.12.17 |
| Scan oder Bergbau | Abbau | ab 26.12.17 |
| Bergung | Bergung | ab 26.12.17 |
| Gelandet oder Fahrwerk nicht eingefahren | Start | ab 26.12.16 |
| Sonst im Sitz | Flug | ab 26.12.16 |

- Gewechselt wird nur, wenn eine andere Situation eintritt; eine selbst gewählte Seite bleibt bis dahin.
- Der Waffenmodus allein öffnet „Kampf“ nicht: Das Spiel meldet ihn auch beim normalen Fliegen im SCM-Modus.
- **Auto** unten links hält die Seite fest; dann steht dort **Fest**.
- **Wie sonst im Sitz** überspringt eine Situation, **Nicht wechseln** lässt die Seite, wie sie ist. Fehlt eine Seite im
  Layout, wird ihre Situation übersprungen.
- Alles davon braucht **Telemetrie** in der Companion App.

## Wenn etwas nicht klappt

- **Das Widget fehlt in WigiDash Manager:** meist wurde die ZIP-Datei nicht zugelassen. Rechtsklick auf die DLL im
  Widget-Ordner → **Eigenschaften** → **Zulassen**, dann WigiDash Manager neu starten. Der Ordner muss direkt unter
  `Widgets` liegen.
- **„Offline“:** läuft die Companion App, ist **Mein Cockpit** eingeschaltet, und ist es Version 26.12.16 oder neuer?
- **„Tasten aus“:** Tasten in der Companion App erlauben.
- **Überall „—“:** **Telemetrie** einschalten; viele Werte gibt es nur im Schiff.
- **„Keine Daten“ oder „?“ an einem Schalter:** Sein Wert kommt nicht an. Viele brauchen die Companion App ab Version
  26.12.17. Dort lässt sich unter „Daten & Aktionen“ auch einstellen, welche Werte Panels auf diesem PC bekommen.

Sonst: [Issue anlegen](https://github.com/AbythX/fgwt-cockpit-wigidash/issues), am besten mit den Zeilen zu „FgwtCockpit“ aus
`%APPDATA%\G.SKILL\WigiDashManager\Logs`.

## Grenzen

- WigiDash meldet nur fertige Berührungen. Ein Halten-Knopf hält die Eingabe deshalb 1 Sekunde; eine andere Dauer geht über
  „Tippen“ mit Haltedauer, sofern das Spiel sie für die Aktion annimmt.
- Den Helm auf- oder absetzen geht nur über einen Tastenknopf: FGWT nimmt nur Aktionsnamen in Kleinbuchstaben an, die des
  Spiels heißt `toggleEquipHelmet`.
- „Körper“ zeigt „Keine Daten“: Diese Werte gibt es nur auf der Webseite.
- Layouts mit den langen Wertnamen der ganzen Telemetrie nimmt die FGWT-Webseite noch nicht an.
- Ob sie Layouts mit Schaltern und den neuen Anzeigen annimmt, ist nicht geprüft. Die neue Startvorlage enthält beides und
  lange Wertnamen.
- „Auftrag“ füllt sich erst mit der nächsten Änderung, wenn das Spiel die Angaben schon vor dem Verbinden gesendet hat.
- Selbstzerstörung, Schleudersitz, Notausstieg und Abwerfen sind gesperrt.
- Ein Druck ist eine Aktion: keine Makros, keine Wiederholungen, nichts läuft von selbst.

## Daten

Das Widget öffnet keine Netzwerkverbindung und sammelt nichts. Es tauscht Werte und Knopfdrücke nur über eine lokale Named
Pipe mit der Companion App aus und behält Werte nur, solange es verbunden ist. Layout, Seite, Seitenwechsel, Schriftgröße und Design liegen im
WigiDash-Profil, Verbindungs- und Fehlermeldungen im Log von WigiDash Manager. Was die Companion App selbst liest und
sendet, steht in [ihrer Dokumentation](https://github.com/PForgeDE/fgwt-Companion-app).

## Hilfe und Kontakt

Fehler, Fragen zum Datenschutz und Wünsche: [Issues](https://github.com/AbythX/fgwt-cockpit-wigidash/issues). Sie sind
öffentlich, also keine persönlichen Daten hineinschreiben. Sicherheitslücken: [SECURITY.md](SECURITY.md).

Selbst bauen: ein .NET SDK 11 und `dotnet build src/FgwtCockpit.Widget -c Release`. Liegt WigiDash Manager nicht im
Standardordner, `-p:WigiDashDir="<Ordner>"` anhängen.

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
