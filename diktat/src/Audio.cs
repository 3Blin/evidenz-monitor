using NAudio.Wave;

namespace Diktat;

/// <summary>Entscheidet für einen 32-ms-Block (512 Werte), ob gesprochen wird.</summary>
public interface ISpeechDetector : IDisposable
{
    bool IsSpeech(float[] frame, float rms);
    void Reset();
}

/// <summary>Silero VAD (über sherpa-onnx): erkennt Sprache zuverlässig, auch bei Raumgeräuschen.</summary>
public sealed class SileroDetector : ISpeechDetector
{
    readonly SherpaOnnx.VoiceActivityDetector _vad;
    int _frames;

    public SileroDetector(string modelPath, float threshold)
    {
        var c = new SherpaOnnx.VadModelConfig();
        c.SileroVad.Model = modelPath;
        c.SileroVad.Threshold = threshold;
        c.SileroVad.MinSilenceDuration = 0.1f;   // Pausen wertet der Recorder selbst aus
        c.SileroVad.MinSpeechDuration = 0.1f;
        c.SileroVad.WindowSize = Recorder.FrameSamples;
        c.SileroVad.MaxSpeechDuration = 600;
        c.SampleRate = Recorder.Rate;
        c.NumThreads = 1;
        c.Provider = "cpu";
        _vad = new SherpaOnnx.VoiceActivityDetector(c, 60);
    }

    public bool IsSpeech(float[] frame, float rms)
    {
        _vad.AcceptWaveform(frame);
        bool s = _vad.IsSpeechDetected();
        // fertige Segmente werden nicht gebraucht – Speicher freigeben
        if (++_frames % 64 == 0) while (!_vad.IsEmpty()) _vad.Pop();
        return s;
    }

    public void Reset() { _vad.Reset(); _frames = 0; }
    public void Dispose() => _vad.Dispose();

    /// <summary>Silero-Modell neben der Exe (wird mitgeliefert).</summary>
    public static string? FindModel()
    {
        foreach (var p in new[] { Path.Combine(AppContext.BaseDirectory, "modelle", "silero_vad.onnx"), Path.Combine(Settings.ModelDir, "silero_vad.onnx") })
            if (File.Exists(p)) return p;
        return null;
    }
}

/// <summary>Rückfallebene ohne Modell: Lautstärke gegen nachgeführtes Grundrauschen.</summary>
public sealed class EnergyDetector : ISpeechDetector
{
    readonly float _minLevel, _factor;
    float _noise = 0.003f;

    public EnergyDetector(int sensitivity)
    {
        int i = Math.Clamp(sensitivity, 1, 5) - 1;
        _minLevel = new[] { 0.02f, 0.012f, 0.008f, 0.005f, 0.003f }[i];
        _factor = new[] { 4.0f, 3.5f, 3.0f, 2.5f, 2.0f }[i];
    }

    public bool IsSpeech(float[] frame, float rms)
    {
        bool speech = rms > Math.Max(_minLevel, _noise * _factor);
        // Grundrauschen: schnell nach unten, nur sehr langsam nach oben – sonst „lernt“ es leise Sprache als Rauschen
        if (rms < _noise) _noise = _noise * 0.8f + rms * 0.2f;
        else if (!speech) _noise = _noise * 0.995f + rms * 0.005f;
        _noise = Math.Clamp(_noise, 0.0005f, 0.015f);
        return speech;
    }

    public void Reset() => _noise = 0.003f;
    public void Dispose() { }
}

/// <summary>
/// Mikrofonaufnahme mit 16 kHz Mono. Teilt die Aufnahme in Abschnitte, die zur Erkennung gehen,
/// während die Aufnahme weiterläuft – so erscheint der Text schon beim Diktieren.
/// Regeln: deutliche Pause (Einstellung, Standard 1,2 s) → Abschnitt fertig; ab 4 s genügt eine kurze Pause (0,3 s);
/// spätestens bei 20 s wird an der leisesten Stelle der letzten Sekunden geteilt (nicht mitten im Wort).
/// </summary>
public sealed class Recorder : IDisposable
{
    public const int Rate = 16000;
    public const int FrameSamples = 512;          // 32 ms (Fenstergröße von Silero)
    const int FrameMs = 32;
    const double SoftSplitSec = 4, HardSplitSec = 20;
    const int SoftPauseMs = 300;

    WaveInEvent? _wave;
    readonly object _lock = new();
    readonly List<float> _chunk = new();
    readonly List<float> _frameRms = new();       // je Block im aktuellen Abschnitt
    readonly float[] _frame = new float[FrameSamples];
    int _frameFill;
    int _speechMs, _silenceMs;
    bool _hadSpeech;
    int _pauseSplitMs = 1200;
    float _gain = 1f;
    ISpeechDetector _detector = new EnergyDetector(3);

    public event Action<float[]>? ChunkReady;
    /// <summary>Pegel 0…1 und ob gerade Sprache erkannt wird.</summary>
    public event Action<float, bool>? Level;
    public event Action<string>? Error;
    public bool IsRecording => _wave != null;
    public string DetectorName => _detector is SileroDetector ? "Silero" : "Lautstärke";

    /// <summary>Statistik der letzten Aufnahme (fürs Protokoll).</summary>
    public int StatSpeechMs, StatTotalMs, StatChunks;

    public static List<string> Devices()
    {
        var list = new List<string>();
        for (int i = 0; i < WaveInEvent.DeviceCount; i++)
        {
            try { list.Add(WaveInEvent.GetCapabilities(i).ProductName); } catch { list.Add("Gerät " + (i + 1)); }
        }
        return list;
    }

    /// <summary>Gerät anhand des Namens wiederfinden (Nummern ändern sich beim Ein-/Ausstecken).</summary>
    public static int ResolveDevice(int index, string name)
    {
        var devs = Devices();
        if (!string.IsNullOrEmpty(name))
        {
            int byName = devs.FindIndex(d => d == name);
            if (byName >= 0) return byName;
        }
        return index >= 0 && index < devs.Count ? index : -1;
    }

    /// <summary>Spracherkennung wählen: Silero, wenn das Modell da ist, sonst Lautstärke.</summary>
    public void UseDetector(int sensitivity)
    {
        lock (_lock)
        {
            _detector.Dispose();
            _detector = new EnergyDetector(sensitivity);
            if (SileroDetector.FindModel() is { } p)
            {
                try
                {
                    // Empfindlichkeit 1…5 → Silero-Schwelle 0,65 … 0,25
                    _detector = new SileroDetector(p, new[] { 0.65f, 0.55f, 0.45f, 0.35f, 0.25f }[Math.Clamp(sensitivity, 1, 5) - 1]);
                }
                catch (Exception ex) { Log.Write("Silero VAD nicht verfügbar, nutze Lautstärke: " + ex.Message); }
            }
        }
    }

    public void Start(int device, int pauseSplitMs, int sensitivity = 3, double gain = 1.0)
    {
        Stop(false);
        Reset(pauseSplitMs, gain);
        _wave = new WaveInEvent
        {
            DeviceNumber = device,
            WaveFormat = new WaveFormat(Rate, 16, 1),
            BufferMilliseconds = 50,
            NumberOfBuffers = 4,
        };
        _wave.DataAvailable += OnData;
        _wave.RecordingStopped += (_, e) => { if (e.Exception != null) Error?.Invoke(e.Exception.Message); };
        _wave.StartRecording();
    }

    /// <summary>Zustand zurücksetzen (auch für Tests ohne Mikrofon).</summary>
    public void Reset(int pauseSplitMs, double gain = 1.0)
    {
        lock (_lock)
        {
            _gain = (float)Math.Clamp(gain, 0.5, 6.0);
            _chunk.Clear(); _frameRms.Clear(); _frameFill = 0;
            _speechMs = _silenceMs = 0; _hadSpeech = false;
            _pauseSplitMs = Math.Max(300, pauseSplitMs);
            StatSpeechMs = StatTotalMs = StatChunks = 0;
            _detector.Reset();
        }
    }

    /// <summary>Rest ausgeben (am Ende der Aufnahme).</summary>
    public void Flush()
    {
        lock (_lock)
        {
            if (_hadSpeech && _speechMs >= 200) Emit(_chunk.Count);
            _chunk.Clear(); _frameRms.Clear();
        }
    }

    /// <summary>Aufnahme beenden; der Rest wird (falls Sprache enthalten) noch erkannt.</summary>
    public void Stop(bool flush = true)
    {
        var w = _wave;
        _wave = null;
        if (w != null)
        {
            try { w.StopRecording(); } catch { }
            w.Dispose();
        }
        if (flush) Flush();
        Level?.Invoke(0, false);
    }

    void OnData(object? sender, WaveInEventArgs e) => Feed(e.Buffer, e.BytesRecorded);

    /// <summary>16-bit-PCM-Daten verarbeiten (öffentlich für Tests).</summary>
    public void Feed(byte[] buffer, int bytes)
    {
        lock (_lock)
        {
            for (int i = 0; i + 1 < bytes; i += 2)
            {
                _frame[_frameFill++] = Math.Clamp(BitConverter.ToInt16(buffer, i) / 32768f * _gain, -1f, 1f);
                if (_frameFill == FrameSamples) { ProcessFrame(); _frameFill = 0; }
            }
        }
    }

    void ProcessFrame()
    {
        double sum = 0;
        float peak = 0;
        foreach (var v in _frame) { sum += v * v; peak = Math.Max(peak, Math.Abs(v)); }
        float rms = (float)Math.Sqrt(sum / FrameSamples);
        bool speech;
        try { speech = _detector.IsSpeech((float[])_frame.Clone(), rms); }
        catch { speech = rms > 0.01f; }

        _chunk.AddRange(_frame);
        _frameRms.Add(rms);
        StatTotalMs += FrameMs;
        Level?.Invoke(Math.Min(1, peak * 1.5f), speech);

        if (speech) { _speechMs += FrameMs; _silenceMs = 0; _hadSpeech = true; StatSpeechMs += FrameMs; }
        else _silenceMs += FrameMs;

        // Vor dem ersten Wort nur ~0,6 s Vorlauf aufheben
        int preroll = Rate * 6 / 10;
        if (!_hadSpeech && _chunk.Count > preroll)
        {
            int drop = _chunk.Count - preroll;
            drop -= drop % FrameSamples;
            _chunk.RemoveRange(0, drop);
            _frameRms.RemoveRange(0, drop / FrameSamples);
        }
        if (!_hadSpeech) return;

        double seconds = _chunk.Count / (double)Rate;
        if (_speechMs >= 300 && _silenceMs >= _pauseSplitMs) { EmitTrimmed(); return; }          // deutliche Pause
        if (seconds >= SoftSplitSec && _silenceMs >= SoftPauseMs) { EmitTrimmed(); return; }     // kurze Pause bei langem Abschnitt
        if (seconds >= HardSplitSec) SplitAtQuietest();                                         // durchgehend gesprochen
    }

    /// <summary>Abschnitt ausgeben, Stille am Ende bis auf 0,25 s abschneiden.</summary>
    void EmitTrimmed()
    {
        int trailingFrames = Math.Max(0, _silenceMs / FrameMs - 8);
        Emit(_chunk.Count - trailingFrames * FrameSamples);
        _chunk.Clear(); _frameRms.Clear();
        _hadSpeech = false; _speechMs = _silenceMs = 0;
    }

    /// <summary>An der leisesten Stelle der letzten 4 Sekunden teilen; der Rest bleibt für den nächsten Abschnitt.</summary>
    void SplitAtQuietest()
    {
        int n = _frameRms.Count;
        int from = Math.Max(1, n - 4000 / FrameMs);
        int best = n - 1;
        float bestVal = float.MaxValue;
        for (int i = from; i < n - 1; i++)
        {
            // Mittel über 3 Blöcke, damit nicht ein einzelner Knackser zählt
            float v = (_frameRms[i - 1] + _frameRms[i] + _frameRms[i + 1]) / 3;
            if (v < bestVal) { bestVal = v; best = i; }
        }
        int cut = (best + 1) * FrameSamples;
        Emit(cut);
        _chunk.RemoveRange(0, cut);
        _frameRms.RemoveRange(0, best + 1);
        _speechMs = Math.Min(_speechMs, _frameRms.Count * FrameMs);
    }

    void Emit(int samples)
    {
        samples = Math.Clamp(samples, 0, _chunk.Count);
        if (samples <= Rate / 4) return;
        var data = _chunk.GetRange(0, samples).ToArray();
        StatChunks++;
        ChunkReady?.Invoke(data);
    }

    public void Dispose() { Stop(false); _detector.Dispose(); }
}
