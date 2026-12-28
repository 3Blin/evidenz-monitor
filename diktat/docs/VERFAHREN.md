# Verfahrensbeschreibung (Entwurf)

Dieser Entwurf soll der verantwortlichen Stelle als Vorlage dienen, etwa für das Verzeichnis der Verarbeitungstätigkeiten, die Freigabe durch die IT-Sicherheit und die Beteiligung von Personalrat und Schwerbehindertenvertretung. **Er ersetzt keine Prüfung durch diese Stellen.**

## Zweck
Spracheingabe als technische Arbeitshilfe an einem Inklusionsarbeitsplatz. Perspektivisch ist sie als allgemeines Werkzeug für alle Beschäftigten gedacht. Die App ersetzt die Tastatur bei der Texteingabe, sie bedient aber nicht den ganzen PC.

## Datenflüsse

```
Mikrofon ──► Arbeitsspeicher (Audio-Abschnitte von wenigen Sekunden)
                 │
                 ├─(Standard)─► Erkennung lokal auf demselben Rechner (Parakeet / Whisper)
                 │
                 └─(nur wenn „Server“ eingestellt)─► Erkennungsserver im eigenen Netz
                                    │
                 Text ◄─────────────┘
                 │
                 ▼
     Tastatureingabe in das aktive Programm (oder Zwischenablage + Strg+V, danach wird der alte Inhalt wiederhergestellt)
```

| Daten | Wo | Wie lange |
|---|---|---|
| Audio | nur Arbeitsspeicher | bis der Abschnitt erkannt ist (Sekunden); **wird nie gespeichert** |
| Erkannter Text | Zielprogramm; Verlauf im Arbeitsspeicher | Verlauf endet mit dem Beenden der App |
| Einstellungen, eigenes Wörterbuch, Ersetzungen, Textbausteine | `%APPDATA%\Diktat\einstellungen.json` | bis der Benutzer sie löscht |
| Technisches Protokoll (Zeitpunkte, Dauer, Fehler) | `%LOCALAPPDATA%\Diktat\protokoll.log` | rollierend, max. ca. 2 MB |
| Diktierte Texte im Protokoll | nur wenn ausdrücklich eingeschaltet (Fehlersuche) | wie Protokoll |

- Es gibt **keine Telemetrie** und keine Verbindung zu Cloud-Diensten.
- Personenbezogene Inhalte entstehen nur in dem, was die Person diktiert. Die App wertet nichts aus und speichert auch nichts dauerhaft.
- Die App liest **keine Bildschirminhalte** und keine Fensterinhalte aus. Sie ermittelt nur den **Prozessnamen** des aktiven Fensters, um die passende Einfügeart zu wählen.

## Technische Berechtigungen
- Mikrofonzugriff, nur solange das Diktat aktiv ist (rote Anzeige)
- Globales Tastenkürzel (Windows-Funktion `RegisterHotKey`)
- Senden von Tastatureingaben (`SendInput`)
- Kurzzeitiger Zugriff auf die Zwischenablage (nur im Modus „Einfügen“)
- Kein Administratorrecht, kein Dienst, kein Treiber

## Verantwortlichkeiten (vor dem Regelbetrieb festzulegen)

| Rolle | Aufgabe | Wer |
|---|---|---|
| Verfahrensverantwortung / Produktverantwortung | Entscheidung über Einsatz, Freigaben, Weiterentwicklung | *offen* |
| Fachbetreuung | Gemeinsames Wörterbuch und Textbausteine pflegen, Ansprechpartner für Nutzende | *offen* |
| 1st/2nd Level | Installation, Einstellungen, Mikrofon, Citrix-Richtlinien | IT-Service |
| 3rd Level / Entwicklung | Fehleranalyse im Code, Änderungen, Sicherheitsupdates der Komponenten, Build und Signatur | *offen* |
| Datenschutz / Informationssicherheit | Prüfung und Freigabe, insbesondere des Server-Modus | DSB / ISB |
| Beteiligung | Personalrat, Schwerbehindertenvertretung; Integrationsamt/Technischer Beratungsdienst bei Förderung | – |

**Hinweis zur Entstehung:** Der Code wurde mit Unterstützung eines KI-Assistenten (Claude Code) erstellt. Er ist vollständig lesbar und ohne verborgene Komponenten. Bevor er in den Regelbetrieb geht, sollte eine fachkundige Person im Haus oder ein Dienstleister ihn **prüfen** und dann die Verantwortung übernehmen.

## Pflege der Fremdkomponenten
Diktat nutzt quelloffene Bibliotheken, aufgeführt in [KOMPONENTEN.md](KOMPONENTEN.md). Mindestens halbjährlich und bei Sicherheitsmeldungen prüft die 3rd-Level-Stelle, ob es Updates gibt. Danach baut sie die App neu, testet sie und verteilt sie.
