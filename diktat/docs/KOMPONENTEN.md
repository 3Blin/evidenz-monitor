# Fremdkomponenten und Lizenzen

Stand: Version 0.9.0. Die Angaben bitte bei der Freigabe gegen die jeweiligen Projektseiten prüfen.

| Komponente | Version | Zweck | Lizenz |
|---|---|---|---|
| .NET Runtime (Microsoft) | 8.0 | Laufzeitumgebung (im Programmordner enthalten) | MIT |
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent | 11.2.3 | Oberfläche | MIT |
| SkiaSharp, HarfBuzzSharp (über Avalonia) | – | Grafik, Schrift | MIT |
| NAudio.Core, NAudio.WinMM | 2.2.1 | Mikrofonaufnahme | MIT |
| org.k2fsa.sherpa.onnx (sherpa-onnx) | 2.0.4 | Laufzeit für Parakeet | Apache-2.0 |
| ONNX Runtime (über sherpa-onnx) | – | Rechenbibliothek | MIT |
| Whisper.net, Whisper.net.Runtime | 1.9.1 | Laufzeit für Whisper | MIT |
| whisper.cpp / ggml (über Whisper.net) | – | Rechenbibliothek | MIT |
| SharpCompress | 1.0.0 | Entpacken des Modell-Downloads | MIT |

## Sprachmodelle (nicht im Programmordner, werden separat bereitgestellt)

| Modell | Herkunft | Lizenz |
|---|---|---|
| Parakeet TDT 0.6B v3, int8 (ONNX-Umwandlung von sherpa-onnx) | NVIDIA, Paket der k2-fsa/sherpa-onnx-Entwickler | CC-BY-4.0, Namensnennung erforderlich (in der App unter *Befehle & Hilfe → Über*) |
| Whisper (`ggml-*.bin`, optional) | OpenAI, Umwandlung von whisper.cpp | MIT |

## Bezugsquellen
- Parakeet-Paket: `https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2`
- Whisper-Modelle: `https://huggingface.co/ggerganov/whisper.cpp`
- NuGet-Pakete: `https://www.nuget.org/`

Für eine vollständige SBOM: `dotnet list diktat/src/Diktat.csproj package --include-transitive`, oder ein CycloneDX-Werkzeug im Build ergänzen.
