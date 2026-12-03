using System.Text.Json;

namespace MeetingRekorder;

/// <summary>Einstellungen, gespeichert unter %APPDATA%\MeetingRekorder\settings.json</summary>
public class Settings
{
    public string WhisperExe { get; set; } = "";
    public string Model { get; set; } = "medium";
    public string Language { get; set; } = "de";
    public bool Diarize { get; set; } = true;
    public string DiarizeMethod { get; set; } = "pyannote_v3.1";
    public string ExtraArgs { get; set; } = "--beep_off";
    public string OutputFolder { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Meetings");
    public string? MicDeviceId { get; set; }
    public string? RenderDeviceId { get; set; }
    public bool SaveMp3 { get; set; } = true;
    public bool DeleteTracksAfterTranscription { get; set; } = true;
    public bool OpenTranscriptWhenDone { get; set; } = true;
    public bool RemoveEcho { get; set; } = true;

    static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MeetingRekorder");
    static string FilePath => Path.Combine(Dir, "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath));
                if (s != null) return s;
            }
        }
        catch { /* defekte Datei -> Standardwerte */ }
        return new Settings { WhisperExe = GuessWhisperExe() };
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* nicht kritisch */ }
    }

    /// <summary>Sucht faster-whisper-xxl.exe an üblichen Orten.</summary>
    public static string GuessWhisperExe()
    {
        var names = new[] { "faster-whisper-xxl.exe", "faster-whisper-xl.exe", "faster-whisper.exe" };
        var dirs = new List<string>();
        var appDir = AppContext.BaseDirectory;
        dirs.Add(appDir);
        dirs.Add(Path.Combine(appDir, "Faster-Whisper-XXL"));
        foreach (var drive in new[] { "C:\\", "D:\\" })
        {
            dirs.Add(Path.Combine(drive, "Faster-Whisper-XXL"));
            dirs.Add(Path.Combine(drive, "Tools", "Faster-Whisper-XXL"));
        }
        dirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Faster-Whisper-XXL"));
        dirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Faster-Whisper-XXL"));
        dirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Faster-Whisper-XXL"));
        foreach (var d in dirs)
            foreach (var n in names)
            {
                var p = Path.Combine(d, n);
                if (File.Exists(p)) return p;
            }
        return "";
    }
}
