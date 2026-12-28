using NAudio.Wave;

namespace Diktat;

/// <summary>
/// Mikrofonaufnahme mit 16 kHz Mono und einfacher Sprach-/Pausenerkennung.
/// Bei einer Sprechpause wird der bisherige Abschnitt zur Erkennung weitergereicht,
/// während die Aufnahme weiterläuft – so erscheint der Text schon beim Diktieren.
/// </summary>
public sealed class Recorder : IDisposable
{
    public const int Rate = 16000;
    const int FrameSamples = 480; // 30 ms

    WaveInEvent? _wave;
    readonly List<float> _chunk = new();
    readonly List<float> _frame = new(FrameSamples);
    float _noise = 0.004f;
    int _speechMs, _silenceMs;
    bool _hadSpeech;
    int _pauseSplitMs;

    public event Action<float[]>? ChunkReady;
    public event Action<float>? Level;
    public event Action<string>? Error;
    public bool IsRecording => _wave != null;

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

    public void Start(int device, int pauseSplitMs)
    {
        Stop(false);
        _chunk.Clear(); _frame.Clear();
        _speechMs = _silenceMs = 0; _hadSpeech = false;
        _pauseSplitMs = pauseSplitMs;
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
        lock (_chunk)
        {
            if (flush && _hadSpeech && _speechMs >= 250) Emit();
            _chunk.Clear();
        }
        Level?.Invoke(0);
    }

    void OnData(object? sender, WaveInEventArgs e)
    {
        lock (_chunk)
        {
            for (int i = 0; i + 1 < e.BytesRecorded; i += 2)
            {
                _frame.Add(BitConverter.ToInt16(e.Buffer, i) / 32768f);
                if (_frame.Count == FrameSamples) ProcessFrame();
            }
        }
    }

    void ProcessFrame()
    {
        double sum = 0;
        float peak = 0;
        foreach (var v in _frame) { sum += v * v; peak = Math.Max(peak, Math.Abs(v)); }
        float rms = (float)Math.Sqrt(sum / _frame.Count);
        bool speech = rms > Math.Max(0.008f, _noise * 3.0f);
        if (!speech) _noise = _noise * 0.97f + rms * 0.03f;     // Grundrauschen nachführen
        _noise = Math.Clamp(_noise, 0.001f, 0.05f);

        _chunk.AddRange(_frame);
        _frame.Clear();
        Level?.Invoke(Math.Min(1, peak * 1.5f));

        if (speech) { _speechMs += 30; _silenceMs = 0; _hadSpeech = true; }
        else _silenceMs += 30;

        // Vor dem ersten Wort nur ~0,5 s Vorlauf aufheben
        if (!_hadSpeech && _chunk.Count > Rate / 2) _chunk.RemoveRange(0, _chunk.Count - Rate / 2);

        double seconds = _chunk.Count / (double)Rate;
        bool pauseSplit = _pauseSplitMs > 0 && _hadSpeech && _speechMs >= 400 && _silenceMs >= _pauseSplitMs;
        bool tooLong = seconds >= 25 && _silenceMs >= 240 || seconds >= 29;
        if (pauseSplit || tooLong) Emit();
    }

    void Emit()
    {
        // Stille am Ende abschneiden (Rest ~0,3 s behalten)
        int keep = Math.Max(0, _chunk.Count - Math.Max(0, (_silenceMs - 300) * Rate / 1000));
        var samples = _chunk.GetRange(0, keep).ToArray();
        _chunk.Clear();
        _speechMs = _silenceMs = 0;
        _hadSpeech = false;
        if (samples.Length > Rate / 4) ChunkReady?.Invoke(samples);
    }

    public void Dispose() => Stop(false);
}
