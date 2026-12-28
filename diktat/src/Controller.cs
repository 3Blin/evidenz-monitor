using System.Diagnostics;
using System.Threading.Channels;

namespace Diktat;

public enum DictState { Bereit, Hoert, Verarbeitet, KeinModell, LaedtModell, Fehler }

public record HistoryItem(DateTime Time, string Text, string Target);

/// <summary>
/// Steuert den Ablauf: Tastenkürzel → Aufnahme → Erkennung (im Hintergrund, der Reihe nach) → Nachbearbeitung → Einfügen.
/// </summary>
public sealed class Controller : IDisposable
{
    public Settings S { get; private set; }
    readonly Recorder _rec = new();
    readonly HotkeyService _hotkey = new();
    readonly Channel<float[]> _queue = Channel.CreateUnbounded<float[]>();
    readonly CancellationTokenSource _cts = new();
    ISpeechEngine? _engine;
    string _engineKey = "";
    int _pending;
    bool _holding;

    IntPtr _target;
    int _detectorSensitivity = -1;
    readonly Timer? _fgTimer;
    IntPtr _lastWindow;
    string? _lastInserted;
    DateTime _lastTime;
    string _contextTail = "";

    public DictState State { get; private set; } = DictState.Bereit;
    public string Status { get; private set; } = "";
    public string EngineName => _engine?.Name ?? "–";
    public bool Listening => _rec.IsRecording;
    public string? HotkeyError => _hotkey.LastError;

    public event Action? Changed;
    public event Action<float, bool>? LevelChanged;
    public event Action<HistoryItem>? Inserted;
    public event Action<string>? Message;

    public Controller(Settings s)
    {
        S = s;
        _rec.ChunkReady += samples =>
        {
            Interlocked.Increment(ref _pending);
            _queue.Writer.TryWrite(samples);
            Update();
        };
        _rec.Level += (l, sp) => LevelChanged?.Invoke(l, sp);
        _rec.Error += e => Fail("Mikrofon: " + e);
        _hotkey.Pressed += OnHotkey;
        _hotkey.Start(S.HotkeyModifiers, S.HotkeyVk);
        if (_hotkey.LastError != null) Message?.Invoke(_hotkey.LastError);
        _ = Task.Run(WorkerAsync);
        // Zuletzt aktives fremdes Fenster merken – Ziel, wenn im eigenen Fenster „Diktat starten“ geklickt wird
        if (OperatingSystem.IsWindows())
            _fgTimer = new Timer(_ =>
            {
                var fg = Win32.GetForegroundWindow();
                if (fg != IntPtr.Zero && !Win32.IsOwnWindow(fg)) _target = fg;
            }, null, 500, 500);
        _ = PrepareEngineAsync();
        Log.Write($"Start Diktat {typeof(Controller).Assembly.GetName().Version}, Engine {S.Engine}");
    }

    // ---------------------------------------------------------------- Einstellungen / Engine

    public void Apply(Settings s)
    {
        S = s;
        S.Save();
        _hotkey.Change(S.HotkeyModifiers, S.HotkeyVk);
        _ = PrepareEngineAsync();
        Changed?.Invoke();
    }

    public void SuspendHotkey() => _hotkey.Change(0, 0);
    public void ResumeHotkey() => _hotkey.Change(S.HotkeyModifiers, S.HotkeyVk);

    string EngineKey() => S.Engine switch
    {
        EngineKind.Parakeet => $"p|{Settings.FindParakeet()}|{S.Threads}",
        EngineKind.Whisper => $"w|{S.FindModel()}|{S.Threads}|{S.FastShortAudio}",
        _ => $"s|{S.ServerUrl}|{S.ServerApiKey}|{S.ServerModel}",
    };

    public async Task PrepareEngineAsync()
    {
        var key = EngineKey();
        if (key == _engineKey && _engine != null) { SetState(DictState.Bereit); return; }
        var old = _engine;
        _engine = null;
        _engineKey = key;
        old?.Dispose();

        ISpeechEngine? e = null;
        switch (S.Engine)
        {
            case EngineKind.Parakeet:
                if (Settings.FindParakeet() is { } dir) e = new ParakeetEngine(dir, S.Threads);
                break;
            case EngineKind.Whisper:
                if (S.FindModel() is { } path) e = new LocalWhisperEngine(path, S.Threads, S.FastShortAudio);
                break;
            case EngineKind.Server:
                if (!string.IsNullOrWhiteSpace(S.ServerUrl)) e = new ServerEngine(S.ServerUrl, S.ServerApiKey, S.ServerModel);
                break;
        }
        if (e == null)
        {
            SetState(DictState.KeinModell, S.Engine == EngineKind.Server
                ? "Keine Server-Adresse eingestellt."
                : "Kein Sprachmodell vorhanden – bitte unter „Einstellungen → Erkennung“ herunterladen.");
            return;
        }
        SetState(DictState.LaedtModell, "Sprachmodell wird geladen …");
        try
        {
            var sw = Stopwatch.StartNew();
            await Task.Run(() => e.WarmUpAsync(_cts.Token));
            Log.Write($"Engine bereit: {e.Name} ({sw.ElapsedMilliseconds} ms)");
            if (_engineKey != key) { e.Dispose(); return; }
            _engine = e;
            SetState(DictState.Bereit);
        }
        catch (Exception ex)
        {
            e.Dispose();
            Log.Write("Engine-Fehler: " + ex);
            Fail("Sprachmodell konnte nicht geladen werden: " + ex.Message);
        }
    }

    // ---------------------------------------------------------------- Bedienung

    void OnHotkey()
    {
        if (Listening)
        {
            if (!_holding) Stop();
            return;
        }
        if (!Start()) return;
        if (S.HotkeyMode == HotkeyMode.Umschalten) return;

        // Halten oder automatisch: auf Loslassen warten
        _holding = true;
        var sw = Stopwatch.StartNew();
        Task.Run(async () =>
        {
            while (_hotkey.IsKeyDown() && Listening) await Task.Delay(20);
            _holding = false;
            if (!Listening) return;
            if (S.HotkeyMode == HotkeyMode.Halten || sw.ElapsedMilliseconds > 400) Stop();
            // kurz gedrückt im Automatik-Modus: Aufnahme läuft weiter, bis erneut gedrückt wird
        });
    }

    public void Toggle()
    {
        if (Listening) Stop();
        else Start();
    }

    public bool Start()
    {
        if (_engine == null)
        {
            Message?.Invoke(Status.Length > 0 ? Status : "Sprachmodell ist noch nicht bereit.");
            return false;
        }
        var fg = Win32.GetForegroundWindow();
        if (!Win32.IsOwnWindow(fg)) _target = fg;
        try
        {
            if (_detectorSensitivity != S.Sensitivity) { _rec.UseDetector(S.Sensitivity); _detectorSensitivity = S.Sensitivity; }
            _rec.Start(Recorder.ResolveDevice(S.MicDevice, S.MicName), S.PauseSplitMs, S.Sensitivity, S.Gain);
        }
        catch (Exception ex)
        {
            Fail("Mikrofon konnte nicht gestartet werden: " + ex.Message);
            return false;
        }
        if (S.Sounds) Win32.Tone(true);
        SetState(DictState.Hoert);
        return true;
    }

    public void Stop()
    {
        if (!Listening) return;
        _rec.Stop();
        if (S.Sounds) Win32.Tone(false);
        Log.Write($"Aufnahme beendet: {_rec.StatTotalMs / 1000.0:0.0} s, davon Sprache {_rec.StatSpeechMs / 1000.0:0.0} s, " +
                  $"{_rec.StatChunks} Abschnitte (Spracherkennung: {_rec.DetectorName})");
        Update();
    }

    // ---------------------------------------------------------------- Verarbeitung

    async Task WorkerAsync()
    {
        await foreach (var samples in _queue.Reader.ReadAllAsync(_cts.Token))
        {
            try
            {
                var engine = _engine;
                if (engine == null) continue;
                var sw = Stopwatch.StartNew();
                var prompt = BuildPrompt();
                var raw = await engine.TranscribeAsync(samples, S.Language, prompt, _cts.Token);
                Log.Write($"Erkannt: {samples.Length / (double)Recorder.Rate:0.0} s Audio in {sw.ElapsedMilliseconds} ms" +
                          (S.LogTexts ? $" – „{raw}“" : ""));
                foreach (var action in TextProcessor.Process(raw, S)) Execute(action);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                Log.Write("Fehler bei der Erkennung: " + ex);
                Message?.Invoke("Fehler bei der Erkennung: " + ex.Message);
            }
            finally
            {
                Interlocked.Decrement(ref _pending);
                Update();
            }
        }
    }

    string BuildPrompt()
    {
        var vocab = string.Join(", ", S.AllVocabulary);
        var tail = DateTime.Now - _lastTime < TimeSpan.FromMinutes(2) ? _contextTail : "";
        var p = (vocab.Length > 0 ? vocab + ". " : "") + tail;
        return p.Length > 600 ? p[^600..] : p;
    }

    void Execute(DictAction a)
    {
        switch (a.Kind)
        {
            case ActionKind.Stop:
                Stop();
                return;
            case ActionKind.Info:
                Message?.Invoke(a.Value);
                return;
        }

        var target = PrepareTarget();
        var process = Win32.ProcessName(target);
        var profile = S.ProfileFor(process);
        int delay = profile?.DelayMs ?? S.TypeDelayMs;
        Win32.WaitForModifiersReleased();

        switch (a.Kind)
        {
            case ActionKind.Text:
            {
                var text = a.Value;
                if (S.AutoSpace && target == _lastWindow && DateTime.Now - _lastTime < TimeSpan.FromMinutes(5))
                    text = TextProcessor.JoinWithPrevious(_lastInserted, text);
                var mode = profile?.Mode ?? S.DefaultInsert;
                if (mode == InsertMode.Einfuegen) Win32.PasteText(text, delay * 50);
                else Win32.TypeText(text, delay);
                _lastInserted = text;
                _lastWindow = target;
                _lastTime = DateTime.Now;
                _contextTail = (_contextTail + text).Length > 200 ? (_contextTail + text)[^200..] : _contextTail + text;
                Inserted?.Invoke(new HistoryItem(DateTime.Now, a.Value, process));
                break;
            }
            case ActionKind.DeleteLast:
                if (_lastInserted != null && target == _lastWindow)
                {
                    Win32.Backspace(TextProcessor.VisibleLength(_lastInserted), delay);
                    _lastInserted = null;
                }
                else Message?.Invoke("Nichts zum Löschen.");
                break;
            case ActionKind.Key:
                PressKey(a.Value);
                _lastInserted = null;
                break;
        }
    }

    /// <summary>Ist gerade das eigene Fenster vorn (z. B. nach Klick auf den Knopf), zurück zum Zielfenster.</summary>
    IntPtr PrepareTarget()
    {
        var fg = Win32.GetForegroundWindow();
        if (Win32.IsOwnWindow(fg) && _target != IntPtr.Zero)
        {
            Win32.Focus(_target);
            Thread.Sleep(120);
            fg = Win32.GetForegroundWindow();
        }
        return fg;
    }

    public static void PressKey(string combo)
    {
        bool ctrl = combo.StartsWith("Strg+");
        var key = ctrl ? combo[5..] : combo;
        ushort vk = key switch
        {
            "Tab" => Win32.VK_TAB,
            "Enter" => Win32.VK_RETURN,
            "Rücktaste" => Win32.VK_BACK,
            _ when key.Length == 1 => (ushort)char.ToUpperInvariant(key[0]),
            _ => 0,
        };
        if (vk == 0) return;
        if (ctrl) Win32.PressCombo(Win32.VK_CONTROL, vk);
        else Win32.PressKey(vk);
    }

    /// <summary>Testtext einfügen, um Tippen/Einfügen in Citrix usw. zu prüfen.</summary>
    public void InsertTest()
    {
        Execute(DictAction.Text("Test: äöü ÄÖÜ ß € – „Anführung“ 123"));
    }

    public void InsertHistory(string text) => Execute(DictAction.Text(text));

    // ---------------------------------------------------------------- Status

    void Update()
    {
        if (State is DictState.KeinModell or DictState.LaedtModell or DictState.Fehler && _engine == null) { Changed?.Invoke(); return; }
        if (Listening) SetState(DictState.Hoert);
        else if (Volatile.Read(ref _pending) > 0) SetState(DictState.Verarbeitet);
        else SetState(DictState.Bereit);
    }

    void SetState(DictState s, string status = "")
    {
        State = s;
        Status = status;
        Changed?.Invoke();
    }

    void Fail(string msg)
    {
        Log.Write(msg);
        SetState(DictState.Fehler, msg);
        Message?.Invoke(msg);
    }

    public void Dispose()
    {
        _cts.Cancel();
        _fgTimer?.Dispose();
        _rec.Dispose();
        _hotkey.Dispose();
        _engine?.Dispose();
    }
}
