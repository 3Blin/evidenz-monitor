using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace MeetingRekorder;

/// <summary>Schreibt eine Aufnahmespur (Mikrofon oder PC-Ton) roh in eine WAV-Datei.</summary>
public sealed class TrackCapture : IDisposable
{
    readonly IWaveIn _capture;
    readonly WaveFileWriter _writer;
    readonly Stopwatch _clock;
    readonly int _blockAlign, _bytesPerSec, _bits;
    readonly bool _isFloat;
    readonly object _lock = new();
    readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    long _written;

    public string RawPath { get; }
    public float Peak;            // für Pegelanzeige, wird von der UI zurückgesetzt
    public Exception? Error { get; private set; }

    public TrackCapture(IWaveIn capture, string rawPath, Stopwatch clock)
    {
        _capture = capture;
        _clock = clock;
        RawPath = rawPath;
        var f = capture.WaveFormat;
        _bits = f.BitsPerSample;
        _isFloat = f is WaveFormatExtensible ext
            ? ext.SubFormat == NAudio.Dmo.AudioMediaSubtypes.MEDIASUBTYPE_IEEE_FLOAT
            : f.Encoding == WaveFormatEncoding.IeeeFloat;
        // Format normalisieren, damit die Datei später sicher gelesen werden kann
        var outFmt = _isFloat
            ? WaveFormat.CreateIeeeFloatWaveFormat(f.SampleRate, f.Channels)
            : new WaveFormat(f.SampleRate, f.BitsPerSample, f.Channels);
        _writer = new WaveFileWriter(rawPath, outFmt);
        _blockAlign = outFmt.BlockAlign;
        _bytesPerSec = outFmt.AverageBytesPerSecond;
        capture.DataAvailable += OnData;
        capture.RecordingStopped += (_, e) =>
        {
            if (e.Exception != null) Error = e.Exception;
            _stopped.TrySetResult();
        };
    }

    public void Start() => _capture.StartRecording();

    void OnData(object? sender, WaveInEventArgs e)
    {
        lock (_lock)
        {
            // Lücken (z. B. wenn Windows bei Stille keine Daten liefert) mit Stille füllen,
            // damit Mikrofon- und PC-Spur zeitlich synchron bleiben.
            long expected = (long)(_clock.Elapsed.TotalSeconds * _bytesPerSec);
            long deficit = expected - _written - e.BytesRecorded;
            if (deficit > _bytesPerSec / 2)
            {
                deficit -= deficit % _blockAlign;
                var zeros = new byte[Math.Min(deficit, 1 << 20)];
                long left = deficit;
                while (left > 0)
                {
                    int n = (int)Math.Min(left, zeros.Length);
                    _writer.Write(zeros, 0, n);
                    left -= n;
                }
                _written += deficit;
            }
            _writer.Write(e.Buffer, 0, e.BytesRecorded);
            _written += e.BytesRecorded;
        }
        Peak = Math.Max(Peak, ComputePeak(e.Buffer, e.BytesRecorded));
    }

    float ComputePeak(byte[] buf, int len)
    {
        float max = 0;
        if (_isFloat && _bits == 32)
        {
            for (int i = 0; i + 4 <= len; i += 16) // jede 4. Probe reicht für die Anzeige
            {
                float v = Math.Abs(BitConverter.ToSingle(buf, i));
                if (v > max) max = v;
            }
        }
        else if (_bits == 16)
        {
            for (int i = 0; i + 2 <= len; i += 8)
            {
                float v = Math.Abs(BitConverter.ToInt16(buf, i) / 32768f);
                if (v > max) max = v;
            }
        }
        return Math.Min(max, 1f);
    }

    public async Task StopAsync()
    {
        try { _capture.StopRecording(); } catch { }
        await Task.WhenAny(_stopped.Task, Task.Delay(5000));
        lock (_lock) { _writer.Dispose(); }
    }

    public void Dispose()
    {
        try { _capture.Dispose(); } catch { }
        try { lock (_lock) { _writer.Dispose(); } } catch { }
    }
}

/// <summary>Nimmt Mikrofon und PC-Ton (Loopback) gleichzeitig auf getrennten Spuren auf.</summary>
public sealed class MeetingRecorder : IDisposable
{
    readonly Stopwatch _clock = new();
    WasapiOut? _keepAlive;

    public TrackCapture? Mic { get; private set; }
    public TrackCapture? Sys { get; private set; }
    public TimeSpan Elapsed => _clock.Elapsed;

    public void Start(MMDevice micDevice, MMDevice renderDevice, string tempDir)
    {
        Directory.CreateDirectory(tempDir);

        // Stille abspielen: Sonst liefert die Loopback-Aufnahme bei Stille gar keine Daten.
        try
        {
            _keepAlive = new WasapiOut(renderDevice, AudioClientShareMode.Shared, true, 200);
            _keepAlive.Init(new SilenceProvider(renderDevice.AudioClient.MixFormat));
            _keepAlive.Play();
        }
        catch { _keepAlive = null; /* nicht kritisch, Lücken werden zusätzlich aufgefüllt */ }

        var micCap = new WasapiCapture(micDevice, true, 100);
        var sysCap = new WasapiLoopbackCapture(renderDevice);
        Mic = new TrackCapture(micCap, Path.Combine(tempDir, "ich.raw.wav"), _clock);
        Sys = new TrackCapture(sysCap, Path.Combine(tempDir, "andere.raw.wav"), _clock);
        _clock.Start();
        Mic.Start();
        Sys.Start();
    }

    public async Task StopAsync()
    {
        var tasks = new List<Task>();
        if (Mic != null) tasks.Add(Mic.StopAsync());
        if (Sys != null) tasks.Add(Sys.StopAsync());
        await Task.WhenAll(tasks);
        _clock.Stop();
        try { _keepAlive?.Stop(); } catch { }
    }

    public void Dispose()
    {
        Mic?.Dispose();
        Sys?.Dispose();
        try { _keepAlive?.Dispose(); } catch { }
    }

    public static List<(string Id, string Name)> ListDevices(DataFlow flow)
    {
        var list = new List<(string, string)>();
        using var en = new MMDeviceEnumerator();
        foreach (var d in en.EnumerateAudioEndPoints(flow, DeviceState.Active))
            list.Add((d.ID, d.FriendlyName));
        return list;
    }

    public static MMDevice GetDevice(DataFlow flow, string? id)
    {
        var en = new MMDeviceEnumerator();
        if (!string.IsNullOrEmpty(id))
        {
            try { return en.GetDevice(id); } catch { }
        }
        return en.GetDefaultAudioEndpoint(flow, flow == DataFlow.Capture ? Role.Communications : Role.Multimedia);
    }
}
