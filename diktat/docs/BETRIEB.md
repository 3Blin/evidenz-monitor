# Betriebshandbuch (IT)

## 1. Bestandteile

| Was | Wo |
|---|---|
| Programmordner (ca. 120 MB, enthält die .NET-Laufzeit) | frei wählbar, z. B. `C:\Programme\Diktat\` |
| Sprachmodell Parakeet V3 (ca. 670 MB entpackt) | `<Programmordner>\modelle\parakeet-tdt-0.6b-v3-int8\` **oder** `%LOCALAPPDATA%\Diktat\modelle\parakeet-tdt-0.6b-v3-int8\` |
| optional Whisper-Modelle (`ggml-*.bin`) | `<Programmordner>\modelle\` oder `%LOCALAPPDATA%\Diktat\modelle\` |
| Vorgaben der IT (optional) | `<Programmordner>\diktat-standard.json` |
| Gemeinsame Listen (optional) | `<Programmordner>\diktat-gemeinsam.json` oder ein Pfad aus den Vorgaben |
| Benutzereinstellungen | `%APPDATA%\Diktat\einstellungen.json` (wandert mit dem Roaming-Profil) |
| Protokoll | `%LOCALAPPDATA%\Diktat\protokoll.log` (max. 1 MB, danach `.alt`) |
| Autostart (wenn angehakt) | Verknüpfung `Diktat.lnk` im Autostart-Ordner des Benutzers, Parameter `--minimized` |

Die App braucht **keine Administratorrechte**, keinen Dienst und keinen Treiber. Sie schreibt nicht in die Registry, außer über die Autostart-Verknüpfung im Benutzerprofil.

### Sprachmodelle zentral bereitstellen (empfohlen)
Die Modelle stammen von Dritten:
- **Parakeet** liegt als Release-Datei im GitHub-Projekt *k2-fsa/sherpa-onnx*.
- **Whisper** liegt bei Hugging Face im Projekt *ggerganov/whisper.cpp*.

Ob es diese Quellen dauerhaft gibt, garantiert niemand. Deshalb sollte das Haus **eine eigene Kopie** führen und die App darauf zeigen lassen.

1. Dateien einmalig beschaffen und in eine **interne Ablage** legen (Softwareverteilung, Netzlaufwerk oder interner Webserver):
   ```
   \\server\software\Diktat\modelle\
   ├─ parakeet-tdt-0.6b-v3-int8\        (entpackter Ordner, 5 Dateien)
   │    encoder.int8.onnx, encoder.int8.weights, decoder.int8.onnx, joiner.int8.onnx, tokens.txt
   ├─ sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2   (alternativ: das Originalpaket)
   └─ ggml-small.bin, …                  (optional, Whisper)
   ```
2. In den Vorgaben (`diktat-standard.json`) `"ModelSource": "\\\\server\\software\\Diktat\\modelle"` setzen. Das kann auch eine `https://`-Adresse sein. Danach holt **„Modell herunterladen“** die Dateien von dort und nicht aus dem Internet.
3. Noch einfacher geht es, wenn man den Ordner `parakeet-tdt-0.6b-v3-int8` direkt in den **Programmordner** unter `modelle\` legt. Dann ist nichts herunterzuladen.

**Prüfsummen:** Die App prüft jede bereitgestellte Datei per SHA-256 und lehnt beschädigte oder veränderte Dateien ab. Die Sollwerte stehen im Code (`Settings.cs`) und in [KOMPONENTEN.md](KOMPONENTEN.md). Für die Prüfung von Hand:
```
Get-FileHash .\parakeet-tdt-0.6b-v3-int8\* -Algorithm SHA256
```

**Lizenz:** Parakeet steht unter CC-BY-4.0 und Whisper unter MIT. Beide dürfen intern kopiert und weitergegeben werden. Bei Parakeet ist die Namensnennung Pflicht; sie steht in der App.

**Silero VAD** (`modelle\silero_vad.onnx`, 0,6 MB, MIT) erkennt, *wann* gesprochen wird. Es wird mit dem Programm ausgeliefert und braucht keinen Download.

## 2. Netzwerk

Im Normalbetrieb mit **Parakeet oder Whisper lokal** baut die App **keine Netzwerkverbindung** auf.

Netzwerkzugriffe gibt es nur in drei Fällen:
- **Klick auf „Modell herunterladen“** ohne eingestellte Modellquelle: Parakeet über `github.com` und `release-assets.githubusercontent.com`, Whisper über `huggingface.co` und dessen Dateiserver (`*.hf.co`). Ist `ModelSource` gesetzt, wird nur diese interne Quelle verwendet.
- **Engine „Server im eigenen Netz“**: Die App schickt Audio als WAV an die eingestellte Adresse.
- Die **gemeinsame Listen-Datei** auf einem Netzlaufwerk (SMB) wird gelesen.

## 3. Einsatz mit Citrix

### a) Windows-PC mit Citrix Workspace App (empfohlen für den Pilot)
Diktat läuft **lokal** und tippt in das Citrix-Fenster. Den Text empfängt die Workspace App als Tastatureingabe.
- Prozessname der Workspace App: meist `wfica32`. In der App unter *Einfügen in Programme* bereits voreingestellt (Tippen, 2 ms Verzögerung).
- Citrix im **Browser** (HTML5-Client): Prozess ist der Browser (`msedge`, `chrome`, `firefox`). Bei Problemen mit Umlauten ein eigenes Profil anlegen, etwa `msedge | Tippen | 5`.
- Im **Vollbild** fängt die Workspace App Tastenkombinationen ab (Einstellung *Keyboard → Windows key combinations*). Dann eine einfache Taste wie **Pause** oder **F13** nehmen oder das Mikrofon-Symbol bzw. einen Fußschalter verwenden.
- Mit dem Button **„Testtext in 3 Sekunden einfügen“** prüft man Umlaute, `ß`, `€` und typografische Anführungszeichen.

### b) eLux-Thin-Client
Auf eLux laufen keine Windows-Programme. Diktat muss deshalb **in der Citrix-Sitzung** laufen (veröffentlichter Desktop oder als App auf dem VDA/Terminalserver installiert).
- **Mikrofon**: Die HDX-Audioumleitung (bidirektional) muss für das Headset am Thin Client aktiv sein. Richtlinie *Client audio redirection* und *Client microphone redirection* auf „Erlaubt“. Für Sprache die Audioqualität „Mittel/Hoch“ verwenden.
- **Rechenlast**: Parakeet braucht beim Erkennen kurz mehrere CPU-Kerne, etwa 0,5 s Rechenzeit pro Satz auf 4 Kernen. Bei wenigen Nutzern pro Server ist das tragbar, bei vielen gleichzeitig nicht. Dann den **Server-Modus** nutzen (siehe 4.). Die Zahl der Kerne pro Sitzung lässt sich unter *Einstellungen → Prozessorkerne* begrenzen.
- Modell zentral im Programmordner ablegen. So belegt es pro Benutzer keinen Profilplatz.
- **Arbeitsspeicher**: etwa 1 GB pro aktiver Sitzung mit geladenem Parakeet-Modell. Prüfen, ob das in der Sitzungsdichte des VDA einkalkuliert ist.

## 4. Server-Modus (in Prüfung)
Für Thin Clients und viele Nutzer ist ein zentraler Erkennungsserver im eigenen Netz sinnvoll, am besten mit GPU.
- Schnittstelle: OpenAI-kompatibel, `POST /v1/audio/transcriptions` mit multipart-Feldern `file` (WAV 16 kHz mono), `model`, `language`, `prompt`, `response_format=json`. Antwort: `{"text": "..."}`. Optional `Authorization: Bearer <Schlüssel>`.
- Passende quelloffene Server sind zum Beispiel *speaches* (faster-whisper) oder der Server von *whisper.cpp*.
- **Vor dem Einsatz** müssen Datenschutz und Informationssicherheit zustimmen, denn Audio verlässt dabei den Arbeitsplatz. Transport nur über HTTPS im internen Netz, ohne Speicherung von Audio auf dem Server.

## 5. Zentrale Vorgaben

- **`diktat-standard.json`** neben der Exe gilt für Benutzer, die noch keine eigenen Einstellungen haben. Am einfachsten erstellt man sie in der App mit *Einstellungen exportieren* (ohne Zugangsschlüssel). Ein Beispiel liegt in [beispiele/diktat-standard.json](beispiele/diktat-standard.json).
- **`diktat-gemeinsam.json`** enthält ein gemeinsames Wörterbuch, Ersetzungen und Textbausteine für alle. Die App liest sie bei jedem Start; Benutzer ergänzen sie, ändern sie aber nicht. Beispiel: [beispiele/diktat-gemeinsam.json](beispiele/diktat-gemeinsam.json). Den Pfad legt `SharedFile` in den Vorgaben fest, zum Beispiel auf einem Netzlaufwerk mit Leserecht für alle und Schreibrecht für die Fachbetreuung.

## 6. Virenscanner und Freigabe
Die App liest das Mikrofon, registriert ein globales Tastenkürzel (`RegisterHotKey`, **kein** Tastatur-Hook) und sendet Tastatureingaben (`SendInput`). Manche Scanner melden dieses Verhalten heuristisch.
- Die App wird bewusst **als Ordner** ausgeliefert, nicht als gepackte Einzeldatei, mit Versionsangaben in der Exe.
- Für die Freigabe gibt der Build eine SHA-256-Prüfsumme aus (`Diktat.exe.sha256`).
- Dringend empfohlen für den Regelbetrieb ist eine **Code-Signatur** mit dem Zertifikat des Hauses.

## 7. Fehlerbilder

| Beobachtung | Ursache / Abhilfe |
|---|---|
| „Tastenkürzel ist bereits belegt“ | Ein anderes Programm registriert dieselbe Kombination → anderes Kürzel wählen |
| Pegel bewegt sich nicht / „Mikrofon konnte nicht gestartet werden“ | Falsches Gerät, Mikrofon in Windows-Datenschutz gesperrt (*Einstellungen → Datenschutz → Mikrofon → Desktop-Apps*), in Citrix Audioumleitung fehlt |
| „Kein Sprachmodell“ | Modellordner fehlt oder ist unvollständig (alle 5 Dateien nötig) |
| Text landet im falschen Fenster | Fokus hat gewechselt. Die App fügt immer ins **gerade aktive** Fenster ein; beim Klick auf das Symbol ins zuletzt aktive |
| Erkennung sehr langsam | Whisper statt Parakeet eingestellt, oder zu wenig CPU in der Sitzung |
| Einzelne Zeichen fehlen in Citrix | Verzögerung im Profil `wfica32` auf 5–10 ms erhöhen |

Im Protokoll stehen Start, Engine, Ladezeit, Dauer jeder Erkennung und Fehlermeldungen. Diktierte Texte stehen dort nur, wenn „Diktierte Texte ins Protokoll schreiben“ ausdrücklich eingeschaltet ist.
