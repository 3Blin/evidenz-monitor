# Glossar und eingesetzte Lösungen

Diese Datei erklärt die Abkürzungen und Fachbegriffe, die in den Unterlagen vorkommen, und stellt jede eingesetzte Fremdlösung kurz vor. Lizenzen und Versionen stehen in [KOMPONENTEN.md](KOMPONENTEN.md).

## Teil 1: Abkürzungen und Begriffe

### Projekt und Dokumentation
| Begriff | Bedeutung |
|---|---|
| **ADR** | *Architecture Decision Record*, eine Architekturentscheidung. Ein kurzes Dokument zu je einer Grundsatzentscheidung: Ausgangslage, Entscheidung, Begründung, Folgen. Es hält fest, *warum* etwas so gebaut ist, damit spätere Betreuer die Gründe kennen und nicht aus Versehen etwas Gewolltes „reparieren“. Für Diktat siehe [ENTSCHEIDUNGEN.md](ENTSCHEIDUNGEN.md). |
| **Repo, Repository** | Ablage des Quellcodes samt vollständiger Änderungsgeschichte, hier bei GitHub. |
| **Branch** | Ein Entwicklungszweig im Repository. Änderungen entstehen dort und werden erst nach Prüfung in den Hauptzweig (`main`) übernommen. |
| **Commit** | Eine gespeicherte Änderung mit Beschreibung, Autor und Zeitpunkt. Jeder Commit ist eindeutig und lässt sich jederzeit nachvollziehen oder zurücknehmen. |
| **PR** | *Pull Request*, ein Antrag, die Änderungen eines Branches in den Hauptzweig zu übernehmen. Dort finden Prüfung (Review) und automatische Tests statt. |
| **CI** | *Continuous Integration*: Bei jeder Änderung baut und testet ein Server das Programm automatisch, hier über **GitHub Actions** (Workflow `diktat.yml`). |
| **Workflow** | Die Ablaufbeschreibung für die CI: welche Schritte auf welcher Maschine laufen. |
| **Artefakt** | Das Ergebnis eines CI-Laufs zum Herunterladen, hier das ZIP mit dem fertigen Programm und den Prüfsummen. |
| **SBOM** | *Software Bill of Materials*, die Stückliste aller Fremdkomponenten mit Version und Lizenz. Mit ihr lässt sich bei einer Sicherheitsmeldung schnell prüfen, ob man betroffen ist. |
| **Pilot** | Erprobung unter echten Bedingungen mit wenigen Personen, bevor man entscheidet, ob und wie das Programm in den Regelbetrieb geht. |

### Spracherkennung und Audio
| Begriff | Bedeutung |
|---|---|
| **ASR, STT** | *Automatic Speech Recognition* bzw. *Speech-to-Text*: automatische Umwandlung von Sprache in Text. |
| **Modell** | Die Datei mit dem „gelernten Wissen“ eines neuronalen Netzes. Das Programm ist die Maschine, das Modell sozusagen ihr Fachwissen. Ohne Modell erkennt Diktat nichts. |
| **Engine** | Das Verfahren zur Erkennung, das in der App eingestellt ist: *Parakeet*, *Whisper* oder *Server*. |
| **VAD** | *Voice Activity Detection*, die Sprach- bzw. Pausenerkennung. Sie entscheidet laufend: Spricht gerade jemand oder ist Pause? Daran schneidet Diktat die Aufnahme in Abschnitte. |
| **Abschnitt (Chunk)** | Ein Stück Aufnahme von einigen Sekunden, das am Stück erkannt wird. Kurze Abschnitte liefern den Text schneller, zu kurze zerschneiden den Satz. |
| **Halluzination** | Text, den ein Modell „erfindet“, obwohl er nicht gesprochen wurde. Whisper erzeugt bei Stille typischerweise Sätze wie „Untertitel im Auftrag des ZDF“, weil es mit Fernseh-Untertiteln trainiert wurde. Diktat filtert solche bekannten Sätze heraus. |
| **WER** | *Word Error Rate*, die Wortfehlerrate: falsche, fehlende und überzählige Wörter je 100 gesprochenen Wörtern. Das übliche Maß für die Erkennungsqualität. |
| **16 kHz mono** | Das Aufnahmeformat: 16.000 Messwerte pro Sekunde, ein Kanal. Das reicht für Sprache vollständig und ist das Format, das die Modelle erwarten. |
| **WAV** | Unkomprimiertes Audioformat. Wird nur im Server-Modus zur Übertragung verwendet und nie gespeichert. |
| **Pegel** | Die momentane Lautstärke am Mikrofon. Der Balken am Mikrofon-Symbol zeigt ihn an. |

### Technik und Formate
| Begriff | Bedeutung |
|---|---|
| **CPU / GPU** | Hauptprozessor bzw. Grafikprozessor. Neuronale Netze laufen auf einer GPU viel schneller. Diktat ist so ausgelegt, dass die CPU genügt. |
| **ONNX** | *Open Neural Network Exchange*, ein offenes Dateiformat für Modelle. Es ist herstellerneutral, deshalb lassen sich die Modelle mit einer schlanken Laufzeit verwenden, ohne eine große KI-Umgebung wie Python oder PyTorch. |
| **int8, Quantisierung** | Die Zahlen im Modell werden mit 8 statt 32 Bit gespeichert. Das Modell wird dadurch etwa viermal kleiner und deutlich schneller, die Genauigkeit sinkt nur minimal. |
| **ggml** | Das Dateiformat der Whisper-Modelle für whisper.cpp (`ggml-small.bin` usw.). |
| **.NET** | Die Laufzeitumgebung von Microsoft, in der Diktat läuft (vergleichbar mit Java). Sie ist im Programmordner enthalten („self-contained“) und muss nicht installiert sein. |
| **DLL** | Programmbibliothek unter Windows. Der Programmordner enthält viele davon, das ist normal. |
| **NuGet** | Die Paketquelle für .NET-Bibliotheken, vergleichbar mit `apt` oder `winget` für Bibliotheken. |
| **JSON** | Ein einfaches Textformat für Einstellungen (`einstellungen.json`, `diktat-standard.json`), mit jedem Editor lesbar. |
| **SHA-256, Prüfsumme, Hash** | Ein „Fingerabdruck“ einer Datei, 64 Zeichen lang. Ändert sich auch nur ein Bit, ist der Fingerabdruck ein völlig anderer. So prüft man, dass eine Datei unbeschädigt und unverändert ist. Unter Windows: `Get-FileHash <Datei>`. |
| **Code-Signatur** | Die digitale Unterschrift einer Exe mit einem Zertifikat. Windows und Virenscanner sehen daran, wer die Datei herausgegeben hat und dass sie seitdem nicht verändert wurde. |
| **Heuristik (Virenscanner)** | Der Scanner erkennt keinen bekannten Schädling, sondern schließt aus dem *Verhalten* auf Gefahr, etwa aus „liest Mikrofon und sendet Tastatureingaben“. Das führt oft zu Fehlalarmen bei Eigenentwicklungen. |
| **RegisterHotKey** | Windows-Funktion, mit der ein Programm ein bestimmtes Tastenkürzel anmeldet. Windows meldet dann nur dieses Kürzel. Das Programm sieht keine anderen Tasten und kann deshalb nicht mitlesen. |
| **Tastatur-Hook** | Das Gegenstück: Ein Programm hängt sich in *alle* Tastatureingaben ein. Diktat verwendet das bewusst **nicht**, siehe [ENTSCHEIDUNGEN.md](ENTSCHEIDUNGEN.md). |
| **SendInput** | Windows-Funktion, mit der ein Programm Tastatureingaben erzeugt, als würde getippt. Damit schreibt Diktat den Text in das aktive Fenster. |
| **Prozessname** | Der Name des laufenden Programms ohne `.exe`, zum Beispiel `soffice` (LibreOffice), `wfica32` (Citrix Workspace) oder `msedge`. Diktat wählt daran die passende Einfügeart. |
| **UNC-Pfad** | Netzwerkpfad der Form `\\server\freigabe\ordner`. |
| **SMB** | Das Windows-Protokoll für Dateifreigaben (Netzlaufwerke). |
| **%APPDATA%, %LOCALAPPDATA%** | Benutzerordner unter Windows. `%APPDATA%` (Roaming) wandert mit dem Benutzerprofil auf andere Rechner, `%LOCALAPPDATA%` bleibt auf dem Gerät. Deshalb liegen die Einstellungen in Roaming, die großen Modelle und das Protokoll lokal. |

### Citrix und Thin Clients
| Begriff | Bedeutung |
|---|---|
| **Citrix Workspace App** | Das Programm auf dem PC, das die Citrix-Sitzung anzeigt. Prozessname meist `wfica32`. |
| **HTML5-Client** | Citrix im Browser, ohne installierte Workspace App. |
| **VDA** | *Virtual Delivery Agent*, der Server bzw. virtuelle Desktop, auf dem die Citrix-Sitzung tatsächlich läuft. |
| **HDX** | Das Übertragungsprotokoll von Citrix für Bild, Ton, Tastatur und Geräte. **HDX-Audioumleitung** bringt das Mikrofon vom Endgerät in die Sitzung. |
| **eLux** | Linux-basiertes Betriebssystem für Thin Clients (Unicon). Auf ihm laufen keine Windows-Programme. |
| **Thin Client** | Schlankes Endgerät, das im Wesentlichen eine Citrix-Sitzung anzeigt. Gerechnet wird auf dem Server. |

### Organisation und Recht
| Begriff | Bedeutung |
|---|---|
| **DSB** | Datenschutzbeauftragte/r. |
| **ISB** | Informationssicherheitsbeauftragte/r. |
| **SBV** | Schwerbehindertenvertretung. |
| **VVT** | Verzeichnis von Verarbeitungstätigkeiten nach Art. 30 DSGVO. [VERFAHREN.md](VERFAHREN.md) liefert die Vorlage dafür. |
| **1st / 2nd / 3rd Level** | Stufen im Support: 1st = Annahme und einfache Hilfe, 2nd = technische Analyse und Konfiguration, 3rd = Fehler im Code, Änderungen, Herstellerebene. |
| **Verfahrensverantwortung** | Die Stelle, die über Einsatz, Freigabe und Weiterentwicklung eines IT-Verfahrens entscheidet und dafür geradesteht. |
| **CC-BY-4.0** | Creative-Commons-Lizenz: Nutzung und Weitergabe erlaubt, auch intern und kommerziell, **mit Namensnennung**. |
| **MIT, Apache-2.0** | Freizügige Open-Source-Lizenzen: Nutzung, Änderung und Weitergabe erlaubt. Der Lizenztext muss beiliegen, Apache-2.0 regelt zusätzlich Patente. |

## Teil 2: Die eingesetzten Lösungen

Jede Lösung mit Zweck, Herkunft und dem Grund, warum sie gewählt wurde.

### Parakeet TDT 0.6B v3: Spracherkennung (Standard)
- **Was:** Ein Spracherkennungsmodell von **NVIDIA**, veröffentlicht 2025. „0.6B“ heißt 600 Millionen Parameter, „v3“ ist die mehrsprachige Version mit 25 europäischen Sprachen, darunter Deutsch. „TDT“ (*Token-and-Duration Transducer*) ist das Verfahren: Das Modell gibt Wörter direkt aus und überspringt Stille, statt wie Whisper Satz für Satz „nachzuerzählen“.
- **Form in Diktat:** Die int8-Umwandlung im ONNX-Format aus dem Projekt *sherpa-onnx*, etwa 640 MB.
- **Warum gewählt:** Auf einem normalen Prozessor erkennt es einen Satz in 0,1–0,5 Sekunden (gemessen mit 4 Kernen). Es setzt Satzzeichen und Großschreibung selbst und neigt kaum zu Halluzinationen. Für Live-Diktat ohne Grafikkarte ist das derzeit die beste frei verfügbare Wahl.
- **Grenze:** Ein Wörterbuch für Fachbegriffe lässt sich nicht übergeben. Fachbegriffe korrigiert man über *Ersetzungen*.
- **Lizenz:** CC-BY-4.0. Die Namensnennung steht in der App unter *Befehle & Hilfe → Über*.

### Whisper: Spracherkennung (Alternative)
- **Was:** Spracherkennungsmodell von **OpenAI**, seit 2022 frei verfügbar, in verschiedenen Größen von *tiny* bis *large-v3*. Es wurde mit sehr viel Audiomaterial aus dem Internet trainiert und ist entsprechend robust, auch bei Akzenten.
- **Form in Diktat:** Dateien im ggml-Format für whisper.cpp, eingebunden über Whisper.net.
- **Warum zusätzlich:** Whisper kann ein **Wörterbuch** berücksichtigen (als „Prompt“), also Fachbegriffe und Namen besser schreiben. Außerdem ist es die meistverbreitete freie Spracherkennung und damit ein guter Vergleichsmaßstab.
- **Grenze:** Ohne Grafikkarte ist es langsam. *small* braucht wenige Sekunden pro Satz, *large* auf der CPU 30 Sekunden und mehr. Bei Stille erfindet es gelegentlich Text (siehe Halluzination). Für das Live-Diktat ist es deshalb nur die zweite Wahl.
- **Lizenz:** MIT.

### Silero VAD: Sprach- und Pausenerkennung
- **Was:** Ein sehr kleines Modell (0,6 MB) des Silero-Teams. Es beurteilt alle 32 Millisekunden, ob gerade Sprache zu hören ist. Es unterscheidet Sprache von Tastaturklappern, Lüfter und Raumgeräuschen weit besser als eine reine Lautstärkemessung.
- **Warum gewählt:** Im Pilot kam bei flüssigem Sprechen lange kein Text. Die einfache Lautstärkeerkennung fand keine Pausen und hielt leise Sprache zum Teil für Rauschen. Silero findet auch kurze Atempausen zuverlässig. Daran kann Diktat früh schneiden, sodass der Text alle paar Sekunden erscheint.
- **Form in Diktat:** Mitgeliefert im Programmordner unter `modelle\silero_vad.onnx`. Fehlt die Datei, nutzt Diktat automatisch wieder die einfache Lautstärkeerkennung.
- **Lizenz:** MIT.

### sherpa-onnx: Laufzeit für Parakeet und Silero
- **Was:** Eine quelloffene Bibliothek des Projekts **k2-fsa** (Nachfolger von Kaldi, einem der bekanntesten Spracherkennungs-Werkzeuge). Sie bringt Spracherkennung offline auf PC, Server, Smartphone und Kleinstrechner, ohne Python.
- **Warum gewählt:** Sie bindet Parakeet und Silero mit einer fertigen C#-Schnittstelle ein und stellt die passend umgewandelten Modelle samt Prüfsummen bereit. Das Projekt ist aktiv und verbreitet.
- **Lizenz:** Apache-2.0.

### ONNX Runtime: Rechenkern unter sherpa-onnx
- **Was:** Der Rechenkern von **Microsoft**, der ONNX-Modelle ausführt. Er ist in sherpa-onnx enthalten.
- **Warum:** Er ist Industriestandard, für die CPU optimiert und wird von Microsoft gepflegt.
- **Lizenz:** MIT.

### whisper.cpp und Whisper.net: Laufzeit für Whisper
- **Was:** *whisper.cpp* ist eine schlanke Umsetzung von Whisper in C/C++ (Georgi Gerganov), *Whisper.net* die Brücke dazu für .NET.
- **Warum:** Whisper lässt sich so ohne Python und ohne große KI-Umgebung direkt im Programm nutzen.
- **Lizenz:** beide MIT.

### .NET 8: Laufzeitumgebung
- **Was:** Die Programmierplattform von **Microsoft**. Version 8 war eine Version mit Langzeitunterstützung (LTS).
- **Warum:** Sie ist die Standardplattform für Windows-Programme, liegt im Programmordner bei (keine Installation, keine Adminrechte) und lässt sich auch unter Linux bauen und testen.
- **Achtung:** Microsoft hat die Unterstützung von .NET 8 am **10. November 2026** beendet; es gibt keine Sicherheitsupdates mehr. Vor dem Regelbetrieb muss Diktat auf **.NET 10** (LTS, gepflegt bis November 2028) umgestellt werden.
- **Lizenz:** MIT.

### Avalonia: Oberfläche
- **Was:** Ein quelloffenes Oberflächen-Framework für .NET, also die Bausteine für Fenster, Knöpfe und Regler.
- **Warum:** Es ist modern, gut skalierbar (wichtig für große Schrift und Barrierefreiheit) und lässt sich auch unter Linux bauen und als Vorschau anzeigen. So kann es in der automatischen Prüfung (CI) mitgebaut werden.
- **Lizenz:** MIT.

### NAudio: Mikrofonaufnahme
- **Was:** Die verbreitetste Audio-Bibliothek für .NET unter Windows.
- **Warum:** Sie nimmt über die Windows-Standardschnittstelle auf, die auch in Citrix-Sitzungen mit Audioumleitung funktioniert.
- **Lizenz:** MIT.

### SharpCompress: Entpacken
- **Was:** Eine Bibliothek zum Entpacken von Archiven.
- **Warum:** Das Parakeet-Paket wird als `.tar.bz2` veröffentlicht, das Windows nicht von Haus aus entpacken kann. Mit SharpCompress erledigt Diktat das selbst.
- **Lizenz:** MIT.

### xUnit und GitHub Actions: Prüfung
- **xUnit:** Das Testwerkzeug für .NET. Die automatischen Tests (Textverarbeitung, Pausenerkennung mit echten Beispielaufnahmen) laufen damit.
- **GitHub Actions:** Baut bei jeder Änderung das Windows-Programm auf einer echten Windows-Maschine von GitHub, führt die Tests aus und erzeugt das ZIP samt Prüfsummen. So ist jede Auslieferung nachvollziehbar und reproduzierbar.
