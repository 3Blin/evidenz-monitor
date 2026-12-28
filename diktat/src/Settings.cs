using System.Text.Json;
using System.Text.Json.Serialization;

namespace Diktat;

public enum HotkeyMode { Automatisch, Halten, Umschalten }
public enum EngineKind { Parakeet, Whisper, Server }
public enum InsertMode { Tippen, Einfuegen }

public class AppProfile
{
    public string Process { get; set; } = "";
    public InsertMode Mode { get; set; } = InsertMode.Tippen;
    public int DelayMs { get; set; }
}

public class Replacement
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
}

public class Snippet
{
    public string Trigger { get; set; } = "";
    public string Text { get; set; } = "";
}

/// <summary>Von der IT bereitgestellte gemeinsame Listen (Wörterbuch, Ersetzungen, Bausteine).</summary>
public class SharedData
{
    public List<string> Vocabulary { get; set; } = new();
    public List<Replacement> Replacements { get; set; } = new();
    public List<Snippet> Snippets { get; set; } = new();
}

public record ModelInfo(string Id, string Label, int SizeMb, string Sha256)
{
    public string FileName => $"ggml-{Id}.bin";
    public string Url => $"https://huggingface.co/ggerganov/whisper.cpp/resolve/main/{FileName}";
}

public class Settings
{
    // Bedienung
    public int HotkeyModifiers { get; set; }          // Win32 MOD_*: Alt=1, Ctrl=2, Shift=4, Win=8
    public int HotkeyVk { get; set; } = 0x13;         // Pause-Taste
    public HotkeyMode HotkeyMode { get; set; } = HotkeyMode.Automatisch;
    public int MicDevice { get; set; } = -1;          // -1 = Windows-Standard
    public string MicName { get; set; } = "";

    // Erkennung
    public EngineKind Engine { get; set; } = EngineKind.Parakeet;
    public string Model { get; set; } = "small";
    public string ModelPath { get; set; } = "";       // optional: eigene Modelldatei
    /// <summary>Interne Bezugsquelle für Modelle (Ordner/Netzlaufwerk oder https-Adresse). Leer = öffentliche Quellen.</summary>
    public string ModelSource { get; set; } = "";
    public int Threads { get; set; }                  // 0 = automatisch
    public bool FastShortAudio { get; set; } = true;
    public string ServerUrl { get; set; } = "http://server:8000/v1/audio/transcriptions";
    public string ServerApiKey { get; set; } = "";
    public string ServerModel { get; set; } = "whisper-1";
    public string Language { get; set; } = "de";

    // Text
    public int PauseSplitMs { get; set; } = 1200;
    public bool RemoveFillers { get; set; } = true;
    public bool SpokenCommands { get; set; } = true;
    public bool SpokenPunctuation { get; set; }
    public bool AutoSpace { get; set; } = true;
    public List<string> Vocabulary { get; set; } = new();
    public List<Replacement> Replacements { get; set; } = new();
    public List<Snippet> Snippets { get; set; } = new()
    {
        new Snippet { Trigger = "Grußformel", Text = "Mit freundlichen Grüßen\n" },
        new Snippet { Trigger = "Datum", Text = "{datum}" },
    };
    /// <summary>Pfad zu einer gemeinsamen Datei (z. B. Netzlaufwerk). Leer = diktat-gemeinsam.json neben der Exe.</summary>
    public string SharedFile { get; set; } = "";

    // Mikrofon
    public int Sensitivity { get; set; } = 3;         // 1 (unempfindlich) … 5 (sehr empfindlich, leises Sprechen)
    public double Gain { get; set; } = 1.0;           // Verstärkung

    // Protokoll
    public bool LogTexts { get; set; }                // diktierte Texte ins Protokoll schreiben (aus Datenschutzgründen aus)

    // Einfügen
    public InsertMode DefaultInsert { get; set; } = InsertMode.Tippen;
    public int TypeDelayMs { get; set; }
    public List<AppProfile> Profiles { get; set; } = new()
    {
        new AppProfile { Process = "wfica32", Mode = InsertMode.Tippen, DelayMs = 2 },
        new AppProfile { Process = "CDViewer", Mode = InsertMode.Tippen, DelayMs = 2 },
    };

    // Anzeige
    public bool ShowOverlay { get; set; } = true;
    public double OverlayScale { get; set; } = 1.0;
    public double UiScale { get; set; } = 1.0;
    public int OverlayX { get; set; } = -1;
    public int OverlayY { get; set; } = -1;
    public bool Sounds { get; set; } = true;

    public static readonly ModelInfo[] Models =
    {
        // SHA-256 laut Hugging Face (ggerganov/whisper.cpp), Stand 28.12.2026
        new("base", "Base – schnell, einfache Qualität", 142, "60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe"),
        new("small", "Small – mittel, ordentliche Qualität", 466, "1be3a9b2063867b937e64e2ec7483364a79917e157fa98c5d94b5c1fffea987b"),
        new("large-v3-turbo-q5_0", "Large-v3-Turbo komprimiert – sehr gut, nur mit schnellem PC/Server", 547, "394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2"),
        new("medium", "Medium – langsam", 1500, "6c14d5adee5f86394037b4e4e8b59f1673b6cee10e3cf0b11bbdbee79c156208"),
        new("large-v3-turbo", "Large-v3-Turbo voll – sehr gut, nur mit schnellem PC/Server", 1600, "1fc70f774d38eb169993ac391eea357ef47c88757ef72ee5943879b7e8e2bc69"),
    };

    [JsonIgnore] public SharedData Shared { get; set; } = new();
    [JsonIgnore] public IEnumerable<string> AllVocabulary => Vocabulary.Concat(Shared.Vocabulary).Where(v => v.Trim().Length > 0).Distinct();
    [JsonIgnore] public IEnumerable<Replacement> AllReplacements => Replacements.Concat(Shared.Replacements);
    [JsonIgnore] public IEnumerable<Snippet> AllSnippets => Snippets.Concat(Shared.Snippets);

    public static readonly string[] ParakeetFiles = { "encoder.int8.onnx", "decoder.int8.onnx", "joiner.int8.onnx", "tokens.txt" };
    /// <summary>Offizielles Paket der sherpa-onnx-Entwickler (GitHub-Release), ca. 460 MB komprimiert.</summary>
    public const string ParakeetUrl = "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2";
    public const string ParakeetFolder = "parakeet-tdt-0.6b-v3-int8";
    public const string ParakeetArchive = "sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2";
    /// <summary>SHA-256 des Pakets und der entpackten Dateien (ermittelt am 28.12.2026).</summary>
    public const string ParakeetArchiveSha256 = "45894326b0394a80b928be7f80dad937e94275acd0ebbd8de356c95f4d539f9d";
    public static readonly Dictionary<string, string> ParakeetFileSha256 = new()
    {
        ["encoder.int8.onnx"] = "d3b34b1c10a55f1346d8d7d9ab20e162ecda65dc128c3eb46cc80580d5e126ec",
        ["encoder.int8.weights"] = "20ae5418d9d0a91e0ebe711d1c308dc01b63995aa7e46da42ab2b4e53106e98f",
        ["decoder.int8.onnx"] = "0222a86147299d4dee90edf95b6d13827edb42ad8b7c9cf0b2582f030937c0b5",
        ["joiner.int8.onnx"] = "cbd02f3696e9944970111fb439d9c3fd365a80374565f13f2b9c7007d253fc98",
        ["tokens.txt"] = "d58544679ea4bc6ac563d1f545eb7d474bd6cfa467f0a6e2c1dc1c7d37e3c35d",
    };

    /// <summary>Ordner mit den Parakeet-Dateien (neben der Exe oder im Benutzerordner).</summary>
    public static string? FindParakeet()
    {
        foreach (var dir in new[] { Path.Combine(AppContext.BaseDirectory, "modelle", ParakeetFolder), Path.Combine(ModelDir, ParakeetFolder) })
            if (ParakeetFiles.All(f => File.Exists(Path.Combine(dir, f)))) return dir;
        return null;
    }

    public void LoadShared()
    {
        var path = string.IsNullOrWhiteSpace(SharedFile) ? Path.Combine(AppContext.BaseDirectory, "diktat-gemeinsam.json") : SharedFile;
        try
        {
            Shared = File.Exists(path) ? JsonSerializer.Deserialize<SharedData>(File.ReadAllText(path), Json) ?? new() : new();
        }
        catch (Exception ex)
        {
            Shared = new();
            Log.Write("Gemeinsame Datei konnte nicht gelesen werden: " + ex.Message);
        }
    }

    [JsonIgnore] public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Diktat");
    [JsonIgnore] public static string ModelDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Diktat", "modelle");
    static string FilePath => Path.Combine(Dir, "einstellungen.json");
    /// <summary>Von der IT vorgegebene Standardwerte (neben der Exe), gelten für neue Benutzer.</summary>
    static string DefaultsPath => Path.Combine(AppContext.BaseDirectory, "diktat-standard.json");

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public static Settings Load()
    {
        foreach (var p in new[] { FilePath, DefaultsPath })
        {
            try
            {
                if (File.Exists(p) && JsonSerializer.Deserialize<Settings>(File.ReadAllText(p), Json) is { } s) { s.LoadShared(); return s; }
            }
            catch { }
        }
        var d = new Settings();
        d.LoadShared();
        return d;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
            File.Move(tmp, FilePath, true);
        }
        catch { }
    }

    public string Export() => JsonSerializer.Serialize(this, Json);
    public static Settings? Import(string json) => JsonSerializer.Deserialize<Settings>(json, Json);

    /// <summary>Findet die Modelldatei: eigener Pfad, Ordner "modelle" neben der Exe, Benutzerordner.</summary>
    public string? FindModel()
    {
        if (!string.IsNullOrWhiteSpace(ModelPath) && File.Exists(ModelPath)) return ModelPath;
        var name = $"ggml-{Model}.bin";
        foreach (var dir in new[] { Path.Combine(AppContext.BaseDirectory, "modelle"), ModelDir })
        {
            var p = Path.Combine(dir, name);
            if (File.Exists(p)) return p;
        }
        return null;
    }

    public AppProfile? ProfileFor(string process) =>
        Profiles.FirstOrDefault(p => p.Process.Trim().Length > 0 &&
            string.Equals(p.Process.Trim().Replace(".exe", "", StringComparison.OrdinalIgnoreCase), process, StringComparison.OrdinalIgnoreCase));
}
