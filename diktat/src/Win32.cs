using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Diktat;

/// <summary>Windows-Funktionen: Tastatureingaben senden, Zwischenablage, aktives Fenster, Tastenkürzel.</summary>
public static class Win32
{
    // ------------------------------------------------------------ SendInput
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public InputUnion u; }
    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion { [FieldOffset(0)] public KEYBDINPUT ki; [FieldOffset(0)] public MOUSEINPUT mi; }
    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    const uint INPUT_KEYBOARD = 1, KEYEVENTF_KEYUP = 2, KEYEVENTF_UNICODE = 4;
    public const ushort VK_BACK = 0x08, VK_TAB = 0x09, VK_RETURN = 0x0D, VK_SHIFT = 0x10, VK_CONTROL = 0x11,
        VK_MENU = 0x12, VK_LWIN = 0x5B, VK_RWIN = 0x5C;

    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] inputs, int size);

    static INPUT Key(ushort vk, bool up) => new()
    { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = up ? KEYEVENTF_KEYUP : 0 } } };
    static INPUT Uni(char c, bool up) => new()
    { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wScan = c, dwFlags = KEYEVENTF_UNICODE | (up ? KEYEVENTF_KEYUP : 0) } } };

    static void Send(params INPUT[] inputs) => SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());

    public static void PressKey(ushort vk) => Send(Key(vk, false), Key(vk, true));

    public static void PressCombo(ushort modifier, ushort vk) =>
        Send(Key(modifier, false), Key(vk, false), Key(vk, true), Key(modifier, true));

    /// <summary>Text Zeichen für Zeichen „tippen“ (Unicode, unabhängig vom Tastaturlayout).</summary>
    public static void TypeText(string text, int delayMs)
    {
        var batch = new List<INPUT>();
        void Flush() { if (batch.Count > 0) { Send(batch.ToArray()); batch.Clear(); } }
        foreach (var c in text.Replace("\r\n", "\n"))
        {
            if (c == '\n') { batch.Add(Key(VK_RETURN, false)); batch.Add(Key(VK_RETURN, true)); }
            else if (c == '\t') { batch.Add(Key(VK_TAB, false)); batch.Add(Key(VK_TAB, true)); }
            else { batch.Add(Uni(c, false)); batch.Add(Uni(c, true)); }
            if (delayMs > 0) { Flush(); Thread.Sleep(delayMs); }
            else if (batch.Count >= 64) Flush();
        }
        Flush();
    }

    public static void Backspace(int count, int delayMs)
    {
        for (int i = 0; i < count; i++)
        {
            PressKey(VK_BACK);
            if (delayMs > 0) Thread.Sleep(delayMs);
        }
    }

    /// <summary>Wartet, bis Strg/Alt/Umschalt/Win losgelassen sind (sonst würde z. B. aus „a“ ein Strg+A).</summary>
    public static void WaitForModifiersReleased(int timeoutMs = 3000)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs &&
               new[] { VK_SHIFT, VK_CONTROL, VK_MENU, VK_LWIN, VK_RWIN }.Any(IsDown))
            Thread.Sleep(15);
    }

    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    public static bool IsDown(ushort vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    // ------------------------------------------------------------ Zwischenablage
    [DllImport("user32.dll", SetLastError = true)] static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern bool EmptyClipboard();
    [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint fmt);
    [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint fmt, IntPtr h);
    [DllImport("user32.dll")] static extern bool IsClipboardFormatAvailable(uint fmt);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr h);
    const uint CF_UNICODETEXT = 13, GMEM_MOVEABLE = 2;

    /// <summary>Unsichtbares Fenster als Besitzer der Zwischenablage (ohne Besitzer schlägt SetClipboardData fehl).
    /// Wird im Thread des Tastenkürzels angelegt, der eine Nachrichtenschleife hat.</summary>
    public static IntPtr ClipboardOwner;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr CreateWindowEx(uint exStyle, string cls, string name, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);

    public static void CreateClipboardOwner()
    {
        if (ClipboardOwner == IntPtr.Zero)
            ClipboardOwner = CreateWindowEx(0, "STATIC", "DiktatClipboard", 0, 0, 0, 0, 0, new IntPtr(-3) /* HWND_MESSAGE */, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
    }

    static bool Open()
    {
        for (int i = 0; i < 20; i++) { if (OpenClipboard(ClipboardOwner)) return true; Thread.Sleep(25); }
        return false;
    }

    public static string? GetClipboardText()
    {
        if (!IsClipboardFormatAvailable(CF_UNICODETEXT) || !Open()) return null;
        try
        {
            var h = GetClipboardData(CF_UNICODETEXT);
            if (h == IntPtr.Zero) return null;
            var p = GlobalLock(h);
            try { return Marshal.PtrToStringUni(p); } finally { GlobalUnlock(h); }
        }
        finally { CloseClipboard(); }
    }

    public static bool SetClipboardText(string text)
    {
        if (!Open()) return false;
        try
        {
            EmptyClipboard();
            var bytes = (text.Length + 1) * 2;
            var h = GlobalAlloc(GMEM_MOVEABLE, (UIntPtr)bytes);
            var p = GlobalLock(h);
            Marshal.Copy(text.ToCharArray(), 0, p, text.Length);
            Marshal.WriteInt16(p, text.Length * 2, 0);
            GlobalUnlock(h);
            return SetClipboardData(CF_UNICODETEXT, h) != IntPtr.Zero;
        }
        finally { CloseClipboard(); }
    }

    /// <summary>Über die Zwischenablage einfügen (Strg+V) und den vorherigen Inhalt wiederherstellen.</summary>
    public static void PasteText(string text, int waitMs)
    {
        var old = GetClipboardText();
        if (!SetClipboardText(text.Replace("\r\n", "\n").Replace("\n", "\r\n"))) throw new InvalidOperationException("Zwischenablage ist belegt.");
        Thread.Sleep(30);
        PressCombo(VK_CONTROL, 0x56); // V
        Thread.Sleep(Math.Max(250, waitMs));
        if (old != null) SetClipboardText(old);
    }

    // ------------------------------------------------------------ Fenster
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

    public static string ProcessName(IntPtr hwnd)
    {
        try
        {
            GetWindowThreadProcessId(hwnd, out var pid);
            using var p = Process.GetProcessById((int)pid);
            return p.ProcessName;
        }
        catch { return ""; }
    }

    public static bool IsOwnWindow(IntPtr hwnd)
    {
        GetWindowThreadProcessId(hwnd, out var pid);
        return pid == Environment.ProcessId;
    }

    public static void Focus(IntPtr hwnd) { if (hwnd != IntPtr.Zero) SetForegroundWindow(hwnd); }

    // Fenster, das beim Anklicken nicht den Fokus nimmt (für das Mikrofon-Symbol)
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    const int GWL_EXSTYLE = -20;
    const long WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80, WS_EX_TOPMOST = 0x8;

    public static void MakeNoActivate(IntPtr hwnd)
    {
        try
        {
            var ex = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(ex | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST));
        }
        catch { }
    }

    // ------------------------------------------------------------ Töne
    [DllImport("kernel32.dll")] static extern bool Beep(uint freq, uint ms);
    public static void Tone(bool start) => Task.Run(() =>
    {
        try
        {
            if (start) { Beep(660, 70); Beep(990, 90); }
            else { Beep(990, 70); Beep(660, 90); }
        }
        catch { }
    });

    // ------------------------------------------------------------ Autostart (Verknüpfung im Autostart-Ordner)
    static string StartupLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Diktat.lnk");
    public static bool GetAutostart() => File.Exists(StartupLink);

    public static void SetAutostart(bool on)
    {
        try
        {
            if (!on) { if (File.Exists(StartupLink)) File.Delete(StartupLink); return; }
            var t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) return;
            dynamic shell = Activator.CreateInstance(t)!;
            dynamic lnk = shell.CreateShortcut(StartupLink);
            lnk.TargetPath = Environment.ProcessPath;
            lnk.Arguments = "--minimized";
            lnk.WorkingDirectory = AppContext.BaseDirectory;
            lnk.Description = "Diktat";
            lnk.Save();
        }
        catch { }
    }
}

/// <summary>Globales Tastenkürzel über RegisterHotKey (kein Tastatur-Hook).</summary>
public sealed class HotkeyService : IDisposable
{
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG msg, IntPtr h, uint min, uint max);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint tid, uint msg, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [StructLayout(LayoutKind.Sequential)]
    struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }

    const uint WM_HOTKEY = 0x312, WM_QUIT = 0x12, WM_APP = 0x8000, MOD_NOREPEAT = 0x4000;
    Thread? _thread;
    uint _tid;
    int _mods, _vk;
    readonly ManualResetEventSlim _ready = new();

    public event Action? Pressed;
    public string? LastError { get; private set; }

    public void Start(int mods, int vk)
    {
        _mods = mods; _vk = vk;
        if (!OperatingSystem.IsWindows()) return;   // nur für Vorschau/Tests unter Linux
        _thread = new Thread(Loop) { IsBackground = true, Name = "Hotkey" };
        _thread.Start();
        _ready.Wait(2000);
    }

    public bool Change(int mods, int vk)
    {
        _mods = mods; _vk = vk;
        if (_thread == null) return true;
        _ready.Reset();
        PostThreadMessage(_tid, WM_APP, IntPtr.Zero, IntPtr.Zero);
        _ready.Wait(2000);
        return LastError == null;
    }

    void Register()
    {
        UnregisterHotKey(IntPtr.Zero, 1);
        if (_vk == 0) { LastError = null; _ready.Set(); return; }   // vorübergehend abgeschaltet
        LastError = RegisterHotKey(IntPtr.Zero, 1, (uint)_mods | MOD_NOREPEAT, (uint)_vk)
            ? null : "Tastenkürzel ist bereits von einem anderen Programm belegt.";
        _ready.Set();
    }

    void Loop()
    {
        _tid = GetCurrentThreadId();
        Win32.CreateClipboardOwner();
        Register();
        while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
        {
            if (msg.message == WM_HOTKEY) Pressed?.Invoke();
            else if (msg.message == WM_APP) Register();
        }
        UnregisterHotKey(IntPtr.Zero, 1);
    }

    public bool IsKeyDown() => _thread != null && Win32.IsDown((ushort)_vk);

    public void Dispose()
    {
        if (_tid != 0) PostThreadMessage(_tid, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
    }
}
