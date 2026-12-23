# AllyStudio

**Lüfter und Leistung für dein ROG Xbox Ally.** Im Command Center wechselst du wie gewohnt zwischen Leise, Leistung, Turbo und Windows. Studio folgt deiner Auswahl. Im manuellen Modus übernimmt ASUS, bis du zurückwechselst.

**[Version 1.0.0 für Windows 11 x64 herunterladen](https://github.com/Dangerismo/AllyStudio/releases/download/v1.0.0/AllyStudio-v1.0.0-win-x64.zip)** · [English](README.md) · [☕ buy me a coffee](https://ko-fi.com/dangerismo)

## Eine Kurve für beide Lüfter

![Im Modus „Leistung“ sind beide Lüfterkurven um 800 U/min abgesenkt. Das ASUS-Verhältnis ist aktiviert.](docs/fans-de.png)

Die Voreinstellungen bilden die originalen ASUS-Lüfterkurven näherungsweise nach. Dafür habe ich Messwerte eines Xbox Ally X20 geglättet und fehlende Bereiche geschätzt, vor allem bei höheren Temperaturen. Die graue Linie zeigt die Ausgangskurve von Lüfter 1. Grün und Blau zeigen deine Ziele.

Mit **Leiser** oder **Kühler** verschiebst du beide Kurven um jeweils 50 U/min. Die Tasten rechts ändern einzelne Temperaturpunkte. **ASUS-Verhältnis** behält den geschätzten Drehzahlunterschied bei. Schaltest du es aus, bekommen beide Lüfter dasselbe Ziel. Du kannst alle Modi sowie Netz und Akku unabhängig voneinander koppeln.

## Leistung und Boosts

![Turbo im Netzbetrieb mit 30 W Dauerleistung, 40 W längerem Boost und 50 W für kurze Spitzen.](docs/power-de.png)

Lege Dauerleistung und beide Boosts unabhängig von der Lüftersteuerung fest. Für eine gemeinsame Obergrenze stellst du alle drei Werte gleich ein. Links siehst du die von AMD bestätigten Grenzen.

*Die Screenshots zeigen Beispielwerte.*

## Schnellstart

1. Entpacke die ZIP vollständig in einen dauerhaft beschreibbaren Ordner und öffne **AllyStudio.exe**. Unter **Languages** unten links kannst du Deutsch auswählen.
2. Wähle im Command Center deinen Modus. Aktiviere im gewünschten Editor oben die Studio-Steuerung. Schließe vorher andere Lüftertools.
3. Prüfe Temperatur und beide Drehzahlen zuerst im Leerlauf. Mit **Minimieren** läuft die Regelung im Infobereich weiter. **×** beendet die App und fordert die ASUS-Steuerung wieder an.

**Entwickelt für Xbox Ally Handhelds.** AllyStudio funktioniert möglicherweise auch auf älteren ROG Ally Handhelds. Getestet habe ich es bisher nur auf dem Xbox Ally X20.

Den Sicherheitshinweis bestätigst du einmal pro Steuerung und Windows-Konto. Er erscheint erst, wenn du die Lüfter- oder Wattsteuerung zum ersten Mal aktivierst.

AllyStudio ist nicht digital signiert. Bei der Einrichtung fragt die App vor dem Download von G-Helper Experimental und der gegebenenfalls nötigen PawnIO-Installation nach. Bestätige die Einrichtung mit demselben Windows-Administratorkonto.

<details>
<summary>Speichern, Autostart und Steuerkreuz</summary>

Bei aktiver Lüftersteuerung kannst du Änderungen sofort ausprobieren. Drücke **X**, um sie zu behalten. Änderungen an den Wattgrenzen übernimmst du mit **Speichern & anwenden**. Ein grüner Speicherknopf zeigt, dass die angezeigten Einstellungen gespeichert sind.

Mit **LB/RB** wechselst du den Editor. **A** wählt aus, **B** geht zurück. Halte Plus oder Minus gedrückt, um den Wert fortlaufend zu ändern.

**Mit Windows starten** lädt die gespeicherten Werte und die zuletzt bestätigten Schalter, sobald das Profil und die Sensoren bereit sind. Ein erneuter Start von AllyStudio.exe holt die App aus dem Infobereich.

</details>

<details>
<summary>Sicherheit und Deinstallation</summary>

Halte die Lüftungsöffnungen frei. Falls die Drehzahlen ausbleiben, ein Lüfter unerwartet stoppt oder die Temperatur ungewöhnlich schnell steigt, beende die Last, schalte beide Steuerungen aus und wähle den ASUS-Modus erneut aus. Die Rückgabe setzt voraus, dass Windows, Treiber und Firmware reagieren.

Zum Entfernen die App über das Tray beenden und in PowerShell im entpackten Ordner `.\AllyStudio.exe --entfernen | Out-String` ausführen. Die Profile und der gemeinsam genutzte PawnIO-Treiber bleiben erhalten.

</details>

[Ausführliche Anleitung auf Englisch](Guide.md) · [Komponenten](THIRD-PARTY.md) · [GPLv3](LICENSE)

## Sicherheit und Haftung

Zu niedrige Drehzahlen oder zu hohe Leistungsgrenzen können Überhitzung, Geräteschäden und Datenverlust verursachen. Prüfe zuerst im Leerlauf beide Drehzahlen und die Temperatur. Stoppt ein Lüfter unerwartet oder steigt die Temperatur rasch, beende die Last, schalte beide Steuerungen aus und wähle den ASUS-Modus erneut aus.

Die Nutzung erfolgt auf eigene Gefahr. Soweit gesetzlich zulässig, übernehmen die Mitwirkenden keine Gewährleistung und keine Haftung für Geräteschäden, Datenverlust oder sonstige Schäden. Ausgenommen sind Vorsatz, grobe Fahrlässigkeit, Schäden an Leben, Körper oder Gesundheit, die Verletzung wesentlicher Vertragspflichten und jede weitere gesetzlich zwingende Haftung.
