using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Zeitkonto;

public static class Win32
{
    [StructLayout(LayoutKind.Sequential)]
    struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }

    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);
    delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hWnd, StringBuilder s, int max);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("kernel32.dll")] static extern bool Beep(uint freq, uint duration);

    /// <summary>Sekunden seit der letzten Maus-/Tastatureingabe.</summary>
    public static double IdleSeconds()
    {
        try
        {
            var lii = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
            if (!GetLastInputInfo(ref lii)) return 0;
            return unchecked((uint)Environment.TickCount - lii.dwTime) / 1000.0;
        }
        catch { return 0; }
    }

    public static List<string> WindowTitles()
    {
        var list = new List<string>();
        try
        {
            EnumWindows((h, _) =>
            {
                if (!IsWindowVisible(h)) return true;
                int len = GetWindowTextLength(h);
                if (len <= 0) return true;
                var sb = new StringBuilder(len + 1);
                GetWindowText(h, sb, sb.Capacity);
                var t = sb.ToString();
                if (!string.IsNullOrWhiteSpace(t)) list.Add(t);
                return true;
            }, IntPtr.Zero);
        }
        catch { }
        return list;
    }

    public static HashSet<string> ProcessNames()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses())
        {
            try { set.Add(p.ProcessName); } catch { }
            p.Dispose();
        }
        return set;
    }

    public static void Signal(int count = 2)
    {
        Task.Run(() =>
        {
            try
            {
                for (int i = 0; i < count; i++) { Beep(880, 180); Thread.Sleep(120); }
                Beep(1175, 300);
            }
            catch { }
        });
    }

    // Autostart über eine Verknüpfung im Autostart-Ordner des Benutzers (shell:startup).
    // Warum nicht der Registry-Schlüssel HKCU\...\Run: Diesen Schlüssel nutzt auch Schadsoftware gern,
    // Virenscanner bewerten Programme, die dort schreiben, deshalb kritischer. Eine Verknüpfung ist
    // zudem für Nutzende sichtbar und lässt sich ohne Werkzeug wieder entfernen.
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static string ShortcutPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Zeitkonto.lnk");

    public static void SetAutostart(bool on)
    {
        try
        {
            RemoveLegacyRunEntry();
            if (on) CreateShortcut(ShortcutPath, Environment.ProcessPath!, "--minimized");
            else if (File.Exists(ShortcutPath)) File.Delete(ShortcutPath);
        }
        catch { }
    }

    public static bool GetAutostart() => File.Exists(ShortcutPath);

    /// <summary>Ältere Versionen (bis 1.0.1) trugen sich in HKCU\...\Run ein. Beim Start einmal auf
    /// die Verknüpfung umstellen, damit der Haken erhalten bleibt und kein Doppelstart entsteht.</summary>
    public static void MigrateAutostart()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey);
            if (key?.GetValue("Zeitkonto") == null) return;
            RemoveLegacyRunEntry();
            CreateShortcut(ShortcutPath, Environment.ProcessPath!, "--minimized");
        }
        catch { }
    }

    static void RemoveLegacyRunEntry()
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (key?.GetValue("Zeitkonto") != null) key.DeleteValue("Zeitkonto", false);
    }

    static void CreateShortcut(string lnk, string target, string args)
    {
        var link = (IShellLinkW)new ShellLink();
        link.SetPath(target);
        link.SetArguments(args);
        link.SetWorkingDirectory(Path.GetDirectoryName(target)!);
        link.SetDescription("Zeitkonto – Arbeitszeiterfassung");
        ((IPersistFile)link).Save(lnk, true);
        Marshal.FinalReleaseComObject(link);
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLink { }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int cch, IntPtr pfd, uint flags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int cch);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int cch);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int cch);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
        void GetHotkey(out short hotkey);
        void SetHotkey(short hotkey);
        void GetShowCmd(out int cmd);
        void SetShowCmd(int cmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int cch, out int icon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int icon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
        void Resolve(IntPtr hwnd, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("0000010b-0000-0000-C000-000000000046")]
    interface IPersistFile
    {
        void GetClassID(out Guid clsid);
        [PreserveSig] int IsDirty();
        void Load([MarshalAs(UnmanagedType.LPWStr)] string file, uint mode);
        void Save([MarshalAs(UnmanagedType.LPWStr)] string file, [MarshalAs(UnmanagedType.Bool)] bool remember);
        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string file);
        void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string file);
    }
}
