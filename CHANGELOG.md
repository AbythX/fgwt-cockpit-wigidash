# Änderungen

## 0.6.0

- **Drei Designs wie auf der FGWT-Webseite:** Leitstand, Glas und Bernstein, wählbar in den Einstellungen des Widgets. Ohne
  Auswahl gilt Leitstand; das bisherige Aussehen gibt es nicht mehr. Layouts bleiben, wie sie sind.
- **Gesperrte Tasten** sind flach oder gestrichelt und tragen ein Schloss statt grauer Streifen. Streifen gibt es nur noch am
  oberen Rand einer Schalterseite, die einen zweiten Tipp braucht.
- **Glas** schreibt kräftiger und heller als die Webseite, in Bahnschrift, damit es auf dem Panel lesbar ist.
- Beschriftungen nebeneinander stehen jetzt genau auf einer Höhe, vorher je nach Wort bis zu 1 Pixel versetzt.
- **Schilde und Hülle** wechseln die Farbe wie auf der Webseite: bis 75 % gelb, bis 50 % orange, bis 25 % rot.

**Noch nicht geprüft:** Alle Seiten und Zustände in den drei Designs sind nur im Testprogramm geprüft, nicht einzeln im laufenden
Spiel.

**Installieren:** `FGWT-Cockpit-WigiDash-0.6.0.zip` unten herunterladen und der
[Anleitung](https://github.com/AbythX/fgwt-cockpit-wigidash#installieren) folgen. Vor dem Entpacken die ZIP-Datei in ihren
Eigenschaften „Zulassen“. Bei einem Update WigiDash Manager vorher ganz beenden und die alte DLL ersetzen.

## 0.5.1

- **Die Seite „Kampf“ öffnet sich nicht mehr bei jedem Flug.** Das Spiel meldet den Waffenmodus auch beim normalen Fliegen im
  SCM-Modus. Von selbst kommt „Kampf“ jetzt nur noch im Raketenmodus, im Geschützturm und auf dem Platz des Schützen; sonst
  kommt „Flug“ und mit ausgefahrenem Fahrwerk „Start“.
- **Editor:** Zellen lassen sich mit der Maus oder den Pfeiltasten verschieben und tauschen den Platz, wenn dort schon eine ist.
  Dazu Rückgängig, Wiederholen und Löschen, auch mit Strg+Z, Strg+Y und Entf.
- **Startvorlage, Seite „Flug“:** Landeanfrage und ein Schalter für alle Türen sind dazugekommen. Schwerkraft und Näherung
  stehen dafür nur noch auf „Start“ und „Abbau“, Näherung auch auf „Bergung“.

Vorhandene Layouts bleiben, wie sie sind. „Auf Startvorlage zurücksetzen“ im Editor holt die neue Vorlage und ersetzt dabei das
eigene Layout.

**Noch nicht geprüft:** Im Spiel der neue Wechsel zu „Flug“, „Start“ und „Kampf“ sowie die Tasten Landeanfrage und Türen. Im
Editor das Ziehen mit einer echten Maus und die Tastenkürzel; geprüft ist beides nur im Testprogramm.

**Installieren:** `FGWT-Cockpit-WigiDash-0.5.1.zip` unten herunterladen und der
[Anleitung](https://github.com/AbythX/fgwt-cockpit-wigidash#installieren) folgen. Vor dem Entpacken die ZIP-Datei in ihren
Eigenschaften „Zulassen“. Bei einem Update WigiDash Manager vorher ganz beenden und die alte DLL ersetzen.

## 0.5.0

- Neues Aussehen: Tabs am linken Rand, zehn Warnlampen des Schiffs am oberen, dazu Anzeigen und Tasten wie in einem Cockpit.
- **Schalter:** Ein Knopf kann jetzt Wippe, Schiebeschalter oder Hebel sein. Die Stellung kommt vom Spiel; einzelne Seiten
  lassen sich mit einem zweiten Tipp sichern.
- **Was gerade nicht geht, ist zu sehen:** Grau gestreifte Tasten sind gesperrt, zum Beispiel VTOL zu Fuß. Abgedunkelte Tasten
  („Nur Pilot“, „Kein Strom“) wirken wahrscheinlich nicht, lassen sich aber antippen.
- **Keine Daten:** Kommt der Wert eines Schalters nicht an, steht das jetzt dabei, bei großer Schrift als „?“ auf dem Schieber.
- **Englisch:** Panel, Editor und Einstellungen gibt es auch auf Englisch, wählbar in den Einstellungen des Widgets. Eigene
  Beschriftungen bleiben, wie sie sind.
- Das Log von WigiDash Manager enthält jetzt den Text der Meldungen; vorher stand dort nur „FgwtCockpit“.
- **Neue Startvorlage** mit acht Seiten: Start, Flug, Quantum, Kampf, Abbau, Bergung, Zu Fuß, Systeme.
- **Neue Anzeigen**, zum Beispiel Fluganzeige, Landeanflug, Startcheck, Quantum-Navigation, Waffen und Bordsysteme.
- **Automatischer Seitenwechsel** für sieben Situationen statt zwei. „Auto“ unten links hält die Seite fest.

**Vorhandene Layouts bleiben.** Die neuen Seiten kommen mit „Auf Startvorlage zurücksetzen“ im Editor; das ersetzt das eigene
Layout, vorher also exportieren. Enthält das eigene Layout schon Seiten wie „Kampf“ aus der alten Vorlage, kann das Cockpit
jetzt auch zu ihnen wechseln. In den Einstellungen lässt sich das ändern.

> **Wichtig:** Der Wechsel zu Kampf, Bergbau und Bergung nach dem Modus des Schiffs, die Warnlampen und die meisten
> Schalterstellungen brauchen die FGWT Companion App ab Version 26.12.17, am besten 26.12.18. Mit 26.12.16 funktioniert das
> Widget auch, dort steht an diesen Schaltern „Keine Daten“.

**Noch nicht im Spiel geprüft:** Schalter, Warnlampen und Seitenwechsel mit der Companion App 26.12.18. Welche Aktion zu welchem Live-Wert gehört, ist nach den Namen zugeordnet. Ob die FGWT-Webseite
Layouts mit Schaltern und den neuen Anzeigen annimmt, ist auch nicht geprüft.

**Installieren:** `FGWT-Cockpit-WigiDash-0.5.0.zip` unten herunterladen und der
[Anleitung](https://github.com/AbythX/fgwt-cockpit-wigidash#installieren) folgen. Vor dem Entpacken die ZIP-Datei in ihren
Eigenschaften „Zulassen“. Bei einem Update WigiDash Manager vorher ganz beenden und die alte DLL ersetzen.

## 0.4.0

- Der Editor bietet alle Telemetriewerte des Spiels an, zum Beispiel VTOL, G-Kraft, Energie, einzelne Waffen, Bildrate und
  Ping.
- Neuer Wert `telemetry.lightAmplification`: ob LAMP (Restlichtverstärker) an ist, im Schiff und im Geschützturm. Knöpfe mit
  den LAMP-Aktionen zeigen ihn von selbst. Eingeschaltet im Spiel noch nicht geprüft.
- Ob eine Aktion gehalten werden kann, kommt vom Spiel, wenn die Companion App es mitsendet.
- Werte und Aktionen sind im Editor sortiert; die Listen der Werte haben einen Filter.

> **Wichtig:** Die neuen Telemetriewerte, auch LAMP, und die Angabe zum Halten brauchen eine neuere FGWT Companion App als
> 26.12.16. Diese Version ist noch nicht veröffentlicht; bis dahin bleiben die neuen Werte leer. Alles andere funktioniert
> wie bisher ab Version 26.12.16.

**Hinweis:** Layouts mit den neuen, langen Wertnamen (`telemetry.vehicle.state…`) nimmt die FGWT-Webseite noch nicht an.

**Installieren:** `FGWT-Cockpit-WigiDash-0.4.0.zip` unten herunterladen und der
[Anleitung](https://github.com/AbythX/fgwt-cockpit-wigidash#installieren) folgen. Vor dem Entpacken die ZIP-Datei in ihren
Eigenschaften „Zulassen“. Bei einem Update WigiDash Manager vorher ganz beenden und die alte DLL ersetzen.

## 0.3.0

- Das Cockpit wechselt von selbst zum Tab „Schiff“, wenn man sich setzt, und zu „Zu Fuß“, wenn man aufsteht. Andere Tabs oder
  „Nicht wechseln“ stehen in den Einstellungen des Widgets. Braucht Telemetrie.

**Voraussetzung:** FGWT Companion App ab Version 26.12.16. Mit älteren Versionen zeigt das Widget „Offline“.

**Installieren:** `FGWT-Cockpit-WigiDash-0.3.0.zip` unten herunterladen und der
[Anleitung](https://github.com/AbythX/fgwt-cockpit-wigidash#installieren) folgen. Vor dem Entpacken die ZIP-Datei in ihren
Eigenschaften „Zulassen“. Bei einem Update WigiDash Manager vorher ganz beenden und die alte DLL ersetzen.

## 0.2.0

Erste öffentliche Version.

> **Wichtig:** Die veröffentlichte FGWT Companion App (geprüft: 26.12.14) kann sich noch nicht mit dem Widget verbinden.
> Bis zu einer Version mit dieser Verbindung zeigt das Panel „Offline“. Editor und Layout funktionieren schon.

- „Mein Cockpit“ auf dem G.SKILL WigiDash: Seiten mit Knöpfen, Live-Werten und fertigen Anzeigen
- Editor in WigiDash Manager mit Vorschau, Import und Export im Format der FGWT-Webseite
- Alle Aktionen, die das Spiel meldet; ohne laufendes Spiel die Liste aus
  [StarDeck](https://github.com/cig-oss/sc-stardeck-plugin) von Cloud Imperium Games
- Schriftgröße von 85 bis 150 %

**Installieren:** `FGWT-Cockpit-WigiDash-0.2.0.zip` unten herunterladen und der
[Anleitung](https://github.com/AbythX/fgwt-cockpit-wigidash#installieren) folgen. Vor dem Entpacken die ZIP-Datei in ihren
Eigenschaften „Zulassen“.
