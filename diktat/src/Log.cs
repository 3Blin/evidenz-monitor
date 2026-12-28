namespace Diktat;

/// <summary>Einfaches Betriebsprotokoll (für den Support). Diktierte Inhalte nur, wenn ausdrücklich eingeschaltet.</summary>
public static class Log
{
    static readonly object Lock = new();
    public static string Path => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Diktat", "protokoll.log");

    public static void Write(string message)
    {
        try
        {
            lock (Lock)
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
                var fi = new FileInfo(Path);
                if (fi.Exists && fi.Length > 1_000_000) File.Move(Path, Path + ".alt", true);
                File.AppendAllText(Path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
