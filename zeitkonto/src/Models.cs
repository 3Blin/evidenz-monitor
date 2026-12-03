using System.Text.Json;
using System.Text.Json.Serialization;

namespace Zeitkonto;

public enum TriggerType { Programm, Fenstertitel, Aktivitaet }
public enum PauseRule { ArbZG, Pauschal30, Keine }

public class Trigger
{
    public bool Enabled { get; set; } = true;
    public TriggerType Type { get; set; }
    public string Pattern { get; set; } = "";
    public string Describe() => Type switch
    {
        TriggerType.Programm => $"Programm „{Pattern}“ läuft",
        TriggerType.Fenstertitel => $"Fenster „{Pattern}“ geöffnet",
        _ => "Aktivität am PC",
    };
}

public class ImportedDay
{
    public DateOnly Date { get; set; }
    public string Name { get; set; } = "";
}

/// <summary>Einstellungen – können exportiert und an Kollegen weitergegeben werden.</summary>
public class Settings
{
    // Soll-Minuten pro Wochentag, Index = DayOfWeek (0 = Sonntag)
    public int[] SollMinutes { get; set; } = { 0, 480, 480, 480, 480, 420, 0 };
    public PauseRule PauseRule { get; set; } = PauseRule.ArbZG;
    public string Bundesland { get; set; } = "BW";
    public List<ImportedDay> ImportedDays { get; set; } = new();
    public bool AutoStart { get; set; } = true;
    public bool AutoOnlyWorkdays { get; set; } = true;
    public List<Trigger> Triggers { get; set; } = new()
    {
        new Trigger { Type = TriggerType.Programm, Pattern = "outlook" },
        new Trigger { Type = TriggerType.Programm, Pattern = "wfica32" },
        new Trigger { Enabled = false, Type = TriggerType.Fenstertitel, Pattern = "Intranet" },
        new Trigger { Enabled = false, Type = TriggerType.Aktivitaet },
    };
    public int IdleMinutes { get; set; } = 15;
    public int PomodoroMinutes { get; set; } = 25;
    public int ShortBreakMinutes { get; set; } = 5;
    public int LongBreakMinutes { get; set; } = 15;
    public int LongBreakEvery { get; set; } = 4;
    public int PromptTimeoutMinutes { get; set; } = 2;
    public bool Sound { get; set; } = true;
    public List<string> Favorites { get; set; } = new() { "E-Mails", "Besprechung", "Projekt A" };
}

public class DayRecord
{
    public DateOnly Date { get; set; }
    public TimeSpan? Start { get; set; }
    public TimeSpan? End { get; set; }
    public string? StartReason { get; set; }
    public bool EndAuto { get; set; }
    public DateTime? LastActivity { get; set; }
    public int? PauseOverride { get; set; }
    public string Absence { get; set; } = "";
    public string Note { get; set; } = "";
    public bool Transferred { get; set; }
    public bool AutoSuppressed { get; set; }
}

public class TopicSession
{
    public string Topic { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
}

public class Data
{
    public DateOnly SaldoStart { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public int SaldoStartMinutes { get; set; }
    public List<DayRecord> Days { get; set; } = new();
    public List<TopicSession> Sessions { get; set; } = new();
    public string? ActiveTopic { get; set; }
    public DateTime? ActiveTopicStart { get; set; }
    public DateTime LastSaved { get; set; }
}

public static class Store
{
    public static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zeitkonto");
    static string SettingsPath => Path.Combine(Dir, "einstellungen.json");
    static string DataPath => Path.Combine(Dir, "daten.json");

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static Settings LoadSettings() => Load<Settings>(SettingsPath) ?? new Settings();
    public static Data LoadData() => Load<Data>(DataPath) ?? new Data();
    public static void SaveSettings(Settings s) => Save(SettingsPath, s);

    public static void SaveData(Data d)
    {
        d.LastSaved = DateTime.Now;
        // tägliche Sicherung, 14 Tage aufbewahren
        try
        {
            var bdir = Path.Combine(Dir, "sicherung");
            var bfile = Path.Combine(bdir, $"daten_{DateTime.Today:yyyy-MM-dd}.json");
            if (File.Exists(DataPath) && !File.Exists(bfile))
            {
                Directory.CreateDirectory(bdir);
                File.Copy(DataPath, bfile);
                foreach (var old in Directory.GetFiles(bdir, "daten_*.json").OrderByDescending(f => f).Skip(14))
                    File.Delete(old);
            }
        }
        catch { }
        Save(DataPath, d);
    }

    public static string ExportSettings(Settings s) => JsonSerializer.Serialize(s, Json);
    public static Settings? ImportSettings(string json) => JsonSerializer.Deserialize<Settings>(json, Json);

    static T? Load<T>(string path) where T : class
    {
        try
        {
            if (File.Exists(path)) return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json);
        }
        catch
        {
            try { File.Copy(path, path + ".defekt", true); } catch { }
        }
        return null;
    }

    static void Save<T>(string path, T obj)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(obj, Json));
            File.Move(tmp, path, true);
        }
        catch { }
    }
}
