# Änderungen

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
