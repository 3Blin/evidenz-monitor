# Pilot: Testplan und bekannte Grenzen

## Was vorab geprüft wurde (Linux-Build-Umgebung, ohne Windows)
- 43 automatische Tests: Befehle, Füllwörter, Fantasietexte, Wiederholungen, Satzzeichen, Ersetzungen, Bausteine, Leerzeichen, Pausenerkennung, Beispieldateien.
- Echte Erkennung mit Parakeet auf deutschen Testaufnahmen. Ein Satz wird in 0,1–0,5 s erkannt (4 Kerne), fehlerfrei bei der Beispielaufnahme der Modellentwickler und bei einer synthetischen Stimme. „Neuer Absatz“ wurde als Befehl erkannt.
- Modell-Download und Entpacken über die App.
- Darstellung aller Reiter.

**Nicht geprüft** (geht nur unter Windows): Tastenkürzel, Mikrofon, Einfügen in LibreOffice und Citrix, Mikrofon-Symbol ohne Fokus, Autostart, Töne.

## Testplan am Arbeitsplatz
| # | Test | Erwartung |
|---|---|---|
| 1 | App starten, Modell herunterladen oder bereitstellen | Status „Bereit“, Erkennung „Lokal: Parakeet V3“ |
| 2 | LibreOffice Writer: Pause kurz drücken, zwei Sätze mit Pause sprechen | Beide Sätze erscheinen nacheinander, mit Leerzeichen dazwischen |
| 3 | Pause gedrückt halten, sprechen, loslassen | Text erscheint nach dem Loslassen |
| 4 | „neuer Absatz“, „lösch das“, „Baustein Grußformel“ | Absatz, Löschen des letzten Textes, Baustein |
| 5 | Testtext in LibreOffice **lokal** und **in Citrix (Workspace App)** | `Test: äöü ÄÖÜ ß € – „Anführung“ 123` erscheint unverändert |
| 6 | Wie 5, aber Citrix im **Browser** | ebenso, sonst Profil für den Browser anlegen |
| 7 | Citrix-Vollbild: Kürzel drücken | Diktat startet, sonst F13/Pause oder Symbol verwenden |
| 8 | Klick auf das Mikrofon-Symbol, während LibreOffice aktiv ist | Text landet in LibreOffice |
| 9 | Leise sprechen / Großraumbüro | Empfindlichkeit und Verstärkung einstellen |
| 10 | 5 Minuten Fließtext | Kein Text geht verloren, Reihenfolge stimmt |
| 11 | Autostart anhaken, neu anmelden | Symbol erscheint, Diktat ist bereit |
| 12 | eLux / Citrix-Sitzung (falls möglich) | Mikrofon kommt an (Pegel), Erkennungszeit akzeptabel |

Zu jedem Test bitte notieren, ob er geklappt hat und welche Auffälligkeiten es gab. Hilfreich sind auch Erkennungsfehler, die oft vorkommen; daraus lassen sich Ersetzungen ableiten.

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
