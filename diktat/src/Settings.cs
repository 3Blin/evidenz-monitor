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

public record ModelInfo(string Id, string Label, int SizeMb)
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
        new("base", "Base – schnell, einfache Qualität", 142),
        new("small", "Small – mittel, ordentliche Qualität", 466),
        new("large-v3-turbo-q5_0", "Large-v3-Turbo komprimiert – sehr gut, nur mit schnellem PC/Server", 547),
        new("medium", "Medium – langsam", 1500),
        new("large-v3-turbo", "Large-v3-Turbo voll – sehr gut, nur mit schnellem PC/Server", 1600),
    };

    [JsonIgnore] public SharedData Shared { get; set; } = new();
    [JsonIgnore] public IEnumerable<string> AllVocabulary => Vocabulary.Concat(Shared.Vocabulary).Where(v => v.Trim().Length > 0).Distinct();
    [JsonIgnore] public IEnumerable<Replacement> AllReplacements => Replacements.Concat(Shared.Replacements);
    [JsonIgnore] public IEnumerable<Snippet> AllSnippets => Snippets.Concat(Shared.Snippets);

    public static readonly string[] ParakeetFiles = { "encoder.int8.onnx", "decoder.int8.onnx", "joiner.int8.onnx", "tokens.txt" };
    /// <summary>Offizielles Paket der sherpa-onnx-Entwickler (GitHub-Release), ca. 460 MB komprimiert.</summary>
    public const string ParakeetUrl = "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2";
    public const string ParakeetFolder = "parakeet-tdt-0.6b-v3-int8";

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
