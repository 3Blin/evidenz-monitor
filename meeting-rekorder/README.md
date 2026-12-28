# Meeting-Rekorder

Kleine Windows-App: **Meetings aufnehmen** (Skype, Teams, Browser-Tools, …) und **lokal transkribieren**
mit dem vorhandenen *Faster-Whisper-XXL*. Es verlässt nichts den PC.

## Was die App macht

1. **Aufnahme** von zwei getrennten Spuren gleichzeitig:
   - Mikrofon → „**Ich**“
   - PC-Ton (alles, was aus Lautsprecher/Headset kommt) → „**Andere**“
   Das funktioniert mit jedem Meeting-Programm, auch im Browser, unabhängig von Lizenzen.
2. Nach **Stopp** automatisch:
   - Gesamtaufnahme als MP3 speichern (Archiv)
   - beide Spuren mit `faster-whisper-xxl.exe` transkribieren (im Hintergrund, mit niedriger Priorität)
   - optional **Sprechererkennung** auf der „Andere“-Spur → „Sprecher 1“, „Sprecher 2“, …
   - Echo entfernen (falls ohne Headset gesprochen wird)
3. Ergebnis: `…_Transkript.txt` mit Zeitstempeln und Sprechern, z. B.

```
[00:12:34] Sprecher 1: Dann machen wir das bis Freitag.
[00:12:39] Ich: Passt, ich kümmere mich drum.
```

Vorhandene MP3s (z. B. alte Skype-Aufnahmen) lassen sich ebenfalls transkribieren:
Button „Audiodatei(en) transkribieren“, **per Drag & Drop** aufs Fenster oder per
**Rechtsklick → Senden an → Meeting-Rekorder** (einmalig in den Einstellungen einrichten).
Mehrere Dateien landen in einer Warteschlange.

## Einrichtung

1. `MeetingRekorder.exe` in einen beliebigen Ordner legen (keine Installation, **keine Admin-Rechte** nötig).
2. Starten → unter **Einstellungen** den Pfad zu `faster-whisper-xxl.exe` angeben (wird oft automatisch gefunden).
3. Modell wählen (`medium` wie bisher; `large-v3-turbo` ist meist genauer bei ähnlicher Geschwindigkeit).
4. Mikrofon und Lautsprecher auswählen (Standard = Windows-Standardgeräte).
   Die Pegelbalken zeigen während der Aufnahme, ob beide Spuren Ton bekommen.

Einstellungen liegen in `%APPDATA%\MeetingRekorder\settings.json`.
Aufnahmen standardmäßig in `Dokumente\Meetings\<Datum Uhrzeit Titel>\`.

## Hinweise

- **Rechtliches:** Alle Teilnehmenden vorher über die Aufnahme informieren und Einverständnis einholen (§ 201 StGB).
- **Sprechererkennung** (`--diarize pyannote_v3.1`) lädt beim ersten Mal ein Zusatzmodell herunter und
  macht die Transkription langsamer. Klappt das nicht, fällt die App automatisch auf „Andere“ zurück.
  Andere Methoden laut Faster-Whisper-XXL-Hilfe: `pyannote_v3.0`, `reverb_v2` …
- **Zusatzparameter** werden 1:1 an faster-whisper-xxl.exe übergeben (Standard: `--beep_off`).
  Meldet Whisper „unrecognized arguments“, den Parameter dort entfernen.
  Nützlich z. B.: `--num_speakers 3` (wenn die Zahl der anderen Sprecher bekannt ist).
- Abgebrochene/fehlgeschlagene Aufnahmen: Die Datei `…_ich.wav` erneut transkribieren lassen –
  die App erkennt die zweite Spur automatisch.
- Die Einzelspuren (WAV) werden nach erfolgreicher Transkription gelöscht, wenn die MP3 existiert (abschaltbar).

## Bauen (für Entwickler)

```
cd meeting-rekorder/src
dotnet publish -c Release -o ../publish
```

.NET 10, Avalonia (Oberfläche), NAudio (WASAPI-Aufnahme). Ergebnis ist eine einzelne, eigenständige
`MeetingRekorder.exe` (Windows 10/11, x64) – .NET muss auf dem Ziel-PC nicht installiert sein.
