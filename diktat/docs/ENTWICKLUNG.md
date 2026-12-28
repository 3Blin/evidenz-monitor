# Entwicklerdokumentation

## Aufbau

```
diktat/
├─ src/                    Windows-App (C#, .NET 8, Avalonia-Oberfläche)
│  ├─ Program.cs           Start, Einzelinstanz, Infobereich-Symbol, Hinweis-Fenster
│  ├─ Controller.cs        Ablauf: Kürzel → Aufnahme → Erkennung (Warteschlange) → Nachbearbeitung → Einfügen
│  ├─ Audio.cs             Mikrofon (NAudio/WinMM, 16 kHz mono) und Pausenerkennung (Energie-VAD)
│  ├─ Engines.cs           Erkennung: ParakeetEngine (sherpa-onnx), LocalWhisperEngine (Whisper.net), ServerEngine (HTTP), Modell-Download
│  ├─ TextProcessor.cs     Befehle, Füllwörter, Fantasietexte, Wiederholungen, Satzzeichen, Ersetzungen, Bausteine
│  ├─ Win32.cs             SendInput, Zwischenablage, Vordergrundfenster, RegisterHotKey, Töne, Autostart
│  ├─ Settings.cs          Einstellungen (JSON), Vorgaben der IT, gemeinsame Listen, Modellsuche
│  ├─ Keys.cs              Tastennamen und -codes
│  ├─ Overlay.cs           Mikrofon-Symbol (nimmt keinen Fokus: WS_EX_NOACTIVATE)
│  ├─ MainWindow.cs        Hauptfenster mit Reitern
│  └─ Log.cs               Betriebsprotokoll
├─ tests/                  xUnit-Tests (plattformunabhängig): Textverarbeitung, Pausenerkennung, Beispieldateien
└─ docs/                   Betrieb, Verfahren, Komponenten, Pilot, Beispiele
```

### Ablauf einer Äußerung
1. `HotkeyService` (eigener Thread mit Nachrichtenschleife) meldet das Kürzel. Im Modus *Halten/Automatisch* fragt der Controller mit `GetAsyncKeyState` ab, wann die Taste losgelassen wird.
2. `Recorder` sammelt 30-ms-Blöcke. Die Lautstärke wird gegen das laufend nachgeführte Grundrauschen verglichen. Nach einer Pause (Standard 1,2 s, mit mindestens 0,4 s Sprache) gibt er den Abschnitt aus, spätestens nach etwa 25–29 s.
3. Die Abschnitte kommen in eine `Channel`-Warteschlange und werden **der Reihe nach** erkannt. Dadurch bleibt die Reihenfolge erhalten, auch wenn eine Erkennung länger dauert.
4. `TextProcessor.Process` erzeugt `DictAction`s (Text, Taste, Löschen, Stopp, Hinweis).
5. `Controller.Execute` wartet, bis Strg/Alt/Umschalt losgelassen sind, ermittelt das Profil des Zielprozesses und tippt bzw. fügt ein.

### Bewusste Entscheidungen
- **Kein Low-Level-Tastatur-Hook** (`SetWindowsHookEx`): weniger auffällig für Virenscanner und kein Keylogger-Verdacht. Nachteil: Ein Kürzel muss über `RegisterHotKey` registrierbar sein.
- **Parakeet als Standard**: Auf der CPU ist es um ein Vielfaches schneller als Whisper large und erreicht im Test eine vergleichbare oder bessere Qualität. Messung auf 4 Kernen: Parakeet 0,1–0,5 s je Satz; Whisper large-v3-turbo-q5 rund 38 s, mit verkürztem Audio-Kontext 5–9 s.
- **Audio-Kontext verkürzen** (`FastShortAudio`, nur Whisper): Das beschleunigt Whisper stark, kann aber Wiederholungen erzeugen. Diese entfernt `TextProcessor`.
- **Veröffentlichung als Ordner** statt als gepackte Einzeldatei, damit Virenscanner seltener anschlagen. Fremdplattform-Bibliotheken werden beim Veröffentlichen entfernt (Target `TrimForeignRuntimes`).

## Bauen

Voraussetzung: .NET 8 SDK. Die Oberfläche (Avalonia) baut auch unter Linux.

```bash
dotnet test diktat/tests/Diktat.Tests.csproj
```

```bash
dotnet publish diktat/src/Diktat.csproj -c Release -r win-x64 -o out/Diktat
```

Der GitHub-Workflow `.github/workflows/diktat.yml` baut auf `windows-latest`, führt die Tests aus und erzeugt ein ZIP mit SHA-256-Prüfsummen.

Vorschau der Oberfläche unter Linux (ohne Tastenkürzel und Einfügen):

```bash
dotnet publish diktat/src/Diktat.csproj -c Release -r linux-x64 -p:PublishSingleFile=false -o /tmp/diktat-linux
```

```bash
DIKTAT_TAB=1 xvfb-run /tmp/diktat-linux/Diktat
```

`DIKTAT_TAB` wählt den Reiter: 0 = Diktat, 1 = Einstellungen, 2 = Wörterbuch, 3 = Hilfe.

## Änderungen sicher vornehmen
- Neue Sprachbefehle trägt man in `TextProcessor.Commands` ein. Das macht man am besten zusammen mit einem Test in `tests/TextProcessorTests.cs`. Befehle wirken nur, wenn die **ganze Äußerung** dem Befehl entspricht. So wird „Bitte die Anlage einfügen“ nicht zum Strg+V.
- Neue Einstellungen kommen in `Settings.cs` mit einem sinnvollen Standardwert. Alte JSON-Dateien bleiben dadurch lesbar.
- Bibliotheken aktualisieren: Versionen in `src/Diktat.csproj` und `tests/Diktat.Tests.csproj` anpassen, Tests laufen lassen und dann auf Windows mit LibreOffice und Citrix gegentesten (Testplan in [PILOT.md](PILOT.md)).
- Den Version-Eintrag in `Diktat.csproj` bei jeder Auslieferung erhöhen.
