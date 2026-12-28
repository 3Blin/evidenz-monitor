using System.Text.Json;
using System.Text.Json.Serialization;

namespace Diktat;

public enum HotkeyMode { Automatisch, Halten, Umschalten }
public enum EngineKind { Lokal, Server }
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
    public EngineKind Engine { get; set; } = EngineKind.Lokal;
    public string Model { get; set; } = "large-v3-turbo-q5_0";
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
        new("base", "Base – sehr schnell, einfache Qualität", 142),
        new("small", "Small – schnell, gute Qualität", 466),
        new("large-v3-turbo-q5_0", "Large-v3-Turbo (komprimiert) – empfohlen", 547),
        new("medium", "Medium – langsamer, gute Qualität", 1500),
        new("large-v3-turbo", "Large-v3-Turbo (voll) – beste Qualität, groß", 1600),
    };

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
                if (File.Exists(p) && JsonSerializer.Deserialize<Settings>(File.ReadAllText(p), Json) is { } s) return s;
            }
            catch { }
        }
        return new Settings();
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
