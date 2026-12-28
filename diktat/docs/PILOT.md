# Pilot: Stand, Rückmeldungen und bekannte Grenzen

## Was vorab geprüft wurde (Linux-Build-Umgebung, ohne Windows)
- 43 automatische Tests: Befehle, Füllwörter, Fantasietexte, Wiederholungen, Satzzeichen, Ersetzungen, Bausteine, Leerzeichen, Pausenerkennung, Beispieldateien.
- Echte Erkennung mit Parakeet auf deutschen Testaufnahmen. Ein Satz wird in 0,1–0,5 s erkannt (4 Kerne), fehlerfrei bei der Beispielaufnahme der Modellentwickler und bei einer synthetischen Stimme. „Neuer Absatz“ wurde als Befehl erkannt.
- Modell-Download und Entpacken über die App.
- Darstellung aller Reiter.

**Nicht geprüft** (geht nur unter Windows): Tastenkürzel, Mikrofon, Einfügen in LibreOffice und Citrix, Mikrofon-Symbol ohne Fokus, Autostart, Töne.

## Testplan am Arbeitsplatz
Die vollständigen Testfälle mit Bewertung, Fehlermeldungsvorlage und Standardtext stehen in [TESTSPEZIFIKATION.md](TESTSPEZIFIKATION.md), zum Ausfüllen in [Testprotokoll.xlsx](Testprotokoll.xlsx).

## Rückmeldungen aus dem Pilot
| Datum | Beobachtung | Ursache | Behoben in |
|---|---|---|---|
| 28.12.2026 | Bei allen Modellen kommt beim Sprechen zeitweise kein Text, dann plötzlich viel | Abschnitte wurden nur an Pausen ≥ 1,2 s geteilt, sonst erst nach etwa 25 s; die einfache Lautstärkeerkennung war zudem anfällig | 0.9.1: Silero VAD, Teilen an kurzen Pausen ab 4 s, spätestens nach 20 s |
| 28.12.2026 | Virenscanner meldet die App | noch offen (Fundname wird benötigt) | – |

## Bekannte Grenzen
- Mit **Parakeet** wirkt das Wörterbuch nicht. Fachbegriffe korrigiert man dort über **Ersetzungen**. Whisper nutzt das Wörterbuch, ist auf der CPU aber deutlich langsamer.
- Die App **bedient** Windows nicht per Sprache: keine Menüs, keine Klicks. Dafür gibt es den Windows-Sprachzugriff oder Dragon.
- „lösch das“ entfernt den letzten Text per Rücktaste. Hat man inzwischen den Cursor bewegt, löscht es an der falschen Stelle. Dann besser „rückgängig“ sagen.
- Stellt das Zielprogramm Text selbst um (Autokorrektur in LibreOffice), kann „lösch das“ ein Zeichen zu viel oder zu wenig löschen.
- Englische Begriffe mitten im deutschen Satz erkennt Parakeet meist richtig, die Großschreibung kann aber abweichen.
- Der Server-Modus ist eingebaut, aber ungetestet, solange kein Server bereitsteht.
