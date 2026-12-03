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

    public static void SetAutostart(bool on)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (on) key.SetValue("Zeitkonto", $"\"{Environment.ProcessPath}\" --minimized");
            else key.DeleteValue("Zeitkonto", false);
        }
        catch { }
    }

    public static bool GetAutostart()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            return key?.GetValue("Zeitkonto") != null;
        }
        catch { return false; }
    }
}
