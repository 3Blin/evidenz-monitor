# Diktat – Spracheingabe für Windows (Pilot)

Diktat wandelt Sprache **auf dem eigenen Rechner** in Text um und schreibt ihn in das Programm, das gerade aktiv ist: LibreOffice, ein Citrix-Fenster (Workspace App oder Browser), E-Mail, Formulare.
Die Erkennung läuft standardmäßig mit Parakeet V3 auf dem normalen Prozessor. Eine Grafikkarte ist nicht nötig, und es geht nichts ins Internet.

> **Status: Pilotversion 0.9.1.** Gedacht für den Test an einem Inklusionsarbeitsplatz. Vor dem breiten Einsatz muss die verantwortliche Stelle im Haus feststehen (siehe [docs/VERFAHREN.md](docs/VERFAHREN.md)).

## Bedienung in 30 Sekunden

1. Cursor dorthin setzen, wo der Text hin soll.
2. **Pause-Taste** drücken (einstellbar) und sprechen.
   - **kurz drücken**: Das Diktat läuft, bis die Taste erneut gedrückt wird.
   - **gedrückt halten**: Die App nimmt auf, solange die Taste unten ist.
3. Nach jeder kurzen Sprechpause erscheint der Satz.

Das **Mikrofon-Symbol** am unteren Bildschirmrand zeigt den Zustand: blau = bereit, rot = hört zu, orange = verarbeitet. Ein Klick darauf startet oder stoppt das Diktat, ohne dem Zielprogramm den Fokus zu nehmen. Mit gedrückter Maustaste lässt es sich verschieben.

### Sprachbefehle (allein gesprochen)
| Sagen | Wirkung |
|---|---|
| „neuer Absatz“ / „neue Zeile“ | Absatz bzw. Zeilenumbruch, geht auch mitten im Satz |
| „lösch das“ | entfernt den zuletzt eingefügten Text |
| „rückgängig“, „wiederherstellen“ | Strg+Z / Strg+Y |
| „alles markieren“, „kopieren“, „ausschneiden“, „einfügen“, „speichern“ | Strg+A / C / X / V / S |
| „Tabulator“, „Eingabe“, „Rücktaste“, „Wort löschen“ | entsprechende Taste |
| „Baustein Grußformel“ | fügt einen Textbaustein ein |
| „Diktat beenden“ | stoppt die Aufnahme |

Die vollständige Liste steht im Programm unter **Befehle & Hilfe**.

### Wörterbuch, Ersetzungen, Bausteine
Diese Listen pflegst du im Reiter **Wörterbuch & Bausteine**:
- **Ersetzungen**: „erkannt => richtig“, zum Beispiel `S G B neun => SGB IX`.
- **Textbausteine**: `Name => Text`, mit `{datum}`, `{uhrzeit}`, `{wochentag}` und `\n` für eine neue Zeile.
- **Wörterbuch**: Begriffe, die Whisper richtig schreiben soll.
- Ein falsch erkanntes Wort kannst du im **Verlauf** korrigieren, markieren und mit **„Markiertes ins Wörterbuch“** übernehmen.

## Installation (Einzelplatz)

1. Den Ordner `Diktat` aus dem ZIP an einen festen Ort kopieren, zum Beispiel `C:\Programme\Diktat\` (IT) oder `%LOCALAPPDATA%\Programs\Diktat\`.
2. `Diktat.exe` starten. Eine Installation ist nicht nötig, Admin-Rechte auch nicht.
3. Beim ersten Start fehlt noch das Sprachmodell. Es ist nicht im Programm enthalten, weil es groß ist und bei vielen Rechnern besser einmal zentral bereitliegt. Unter **Einstellungen → Spracherkennung → „Parakeet-Modell herunterladen“** lädt die App es herunter (ca. 460 MB, danach 1–2 Minuten Entpacken). Ist der Download im Dienstnetz gesperrt, legt die IT das Modell bereit (siehe [docs/BETRIEB.md](docs/BETRIEB.md)).
4. Einmal **„Testtext in 3 Sekunden einfügen“** ausprobieren, in LibreOffice und im Citrix-Fenster. Erscheinen alle Umlaute und das „€“ richtig, passt alles. Gerade Citrix-Fenster und Browser behandeln Sonderzeichen unterschiedlich, deshalb lohnt der Test in jedem Programm.
5. Optional unter Einstellungen „Mit Windows starten“ anhaken.

## Wenn etwas nicht klappt

| Problem | Lösung |
|---|---|
| Taste reagiert nicht | Eine andere Anwendung belegt das Kürzel, oder Citrix fängt es im Vollbild ab. Ein anderes Kürzel wählen (z. B. F13/Fußschalter) oder das Mikrofon-Symbol anklicken. |
| Umlaute kommen in Citrix falsch an | Unter *Einfügen in Programme* für `wfica32` (oder den Browser) „Einfügen“ statt „Tippen“ eintragen bzw. die Verzögerung erhöhen. |
| Rauschen wird als Text erkannt | Die Empfindlichkeit senken. |
| Leises Sprechen wird nicht erkannt | Empfindlichkeit und Verstärkung erhöhen. Ein Headset hilft am meisten. |
| Beim Sprechen kommt lange kein Text | Ab Version 0.9.1 behoben. Leuchtet der Balken am Mikrofon-Symbol beim Sprechen nicht hell, Empfindlichkeit erhöhen. |
| Text kommt zu spät oder zu früh | Unter *Text* die „Pause bis Text erscheint“ anpassen. |

Ein technisches Protokoll ohne diktierte Inhalte liegt unter `%LOCALAPPDATA%\Diktat\protokoll.log`. Es lässt sich über **Einstellungen → Protokoll öffnen** aufrufen.

## Weitere Unterlagen
- [docs/BETRIEB.md](docs/BETRIEB.md): Verteilung, Citrix und eLux, zentrale Vorgaben, Netzwerk, Fehlerbilder (für die IT)
- [docs/VERFAHREN.md](docs/VERFAHREN.md): Verfahrensbeschreibung, Datenflüsse, Datenschutz, Verantwortlichkeiten
- [docs/ENTWICKLUNG.md](docs/ENTWICKLUNG.md): Aufbau des Codes, Bauen, Testen, Änderungen
- [docs/KOMPONENTEN.md](docs/KOMPONENTEN.md): Fremdkomponenten und Lizenzen
- [docs/TESTSPEZIFIKATION.md](docs/TESTSPEZIFIKATION.md): Testfälle für Pilotnutzende und IT, mit Protokollvorlage
- [docs/PILOT.md](docs/PILOT.md): Rückmeldungen aus dem Pilot und bekannte Grenzen
- [docs/ENTSCHEIDUNGEN.md](docs/ENTSCHEIDUNGEN.md): Grundsatzentscheidungen mit Begründung (ADRs)
- [docs/GLOSSAR.md](docs/GLOSSAR.md): Abkürzungen und Kurzvorstellung aller eingesetzten Lösungen
