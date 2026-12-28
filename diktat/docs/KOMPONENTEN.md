# Fremdkomponenten und Lizenzen

Stand: Version 0.9.1. Die Angaben bitte bei der Freigabe gegen die jeweiligen Projektseiten prüfen.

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
| Silero VAD (`silero_vad.onnx`, mitgeliefert) | Silero Team, Paket der sherpa-onnx-Entwickler | MIT |

## Prüfsummen (SHA-256)

| Datei | SHA-256 |
|---|---|
| sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2 | `45894326b0394a80b928be7f80dad937e94275acd0ebbd8de356c95f4d539f9d` |
| encoder.int8.onnx | `d3b34b1c10a55f1346d8d7d9ab20e162ecda65dc128c3eb46cc80580d5e126ec` |
| encoder.int8.weights | `20ae5418d9d0a91e0ebe711d1c308dc01b63995aa7e46da42ab2b4e53106e98f` |
| decoder.int8.onnx | `0222a86147299d4dee90edf95b6d13827edb42ad8b7c9cf0b2582f030937c0b5` |
| joiner.int8.onnx | `cbd02f3696e9944970111fb439d9c3fd365a80374565f13f2b9c7007d253fc98` |
| tokens.txt | `d58544679ea4bc6ac563d1f545eb7d474bd6cfa467f0a6e2c1dc1c7d37e3c35d` |
| silero_vad.onnx | `9e2449e1087496d8d4caba907f23e0bd3f78d91fa552479bb9c23ac09cbb1fd6` |
| ggml-base.bin | `60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe` |
| ggml-small.bin | `1be3a9b2063867b937e64e2ec7483364a79917e157fa98c5d94b5c1fffea987b` |
| ggml-medium.bin | `6c14d5adee5f86394037b4e4e8b59f1673b6cee10e3cf0b11bbdbee79c156208` |
| ggml-large-v3-turbo.bin | `1fc70f774d38eb169993ac391eea357ef47c88757ef72ee5943879b7e8e2bc69` |
| ggml-large-v3-turbo-q5_0.bin | `394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2` |

Die Whisper-Werte stammen von Hugging Face. Die Parakeet-Werte wurden am 28.12.2026 beim Download des GitHub-Pakets ermittelt.

## Bezugsquellen
- Parakeet-Paket: `https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2`
- Whisper-Modelle: `https://huggingface.co/ggerganov/whisper.cpp`
- NuGet-Pakete: `https://www.nuget.org/`

Für eine vollständige SBOM: `dotnet list diktat/src/Diktat.csproj package --include-transitive`, oder ein CycloneDX-Werkzeug im Build ergänzen.
