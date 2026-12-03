using NAudio.MediaFoundation;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MeetingRekorder;

public static class AudioTools
{
    /// <summary>Wandelt eine Roh-Aufnahme in 16 kHz Mono 16 Bit um (ideal für Whisper, klein).</summary>
    public static void ConvertToMono16k(string inPath, string outPath)
    {
        using var reader = new WaveFileReader(inPath);
        ISampleProvider sp = reader.ToSampleProvider();
        if (sp.WaveFormat.Channels > 1) sp = new DownmixToMono(sp);
        if (sp.WaveFormat.SampleRate != 16000) sp = new WdlResamplingSampleProvider(sp, 16000);
        WaveFileWriter.CreateWaveFile16(outPath, sp);
    }

    /// <summary>Mischt beide Spuren zu einer MP3 (Archiv). Fällt auf WAV zurück, wenn kein MP3-Encoder da ist.</summary>
    public static string? WriteMix(string trackA, string trackB, string outPathWithoutExt, Action<string> log)
    {
        try
        {
            MediaFoundationApi.Startup();
            foreach (var bitrate in new[] { 64000, 96000, 128000 })
            {
                try
                {
                    using var ra = new WaveFileReader(trackA);
                    using var rb = new WaveFileReader(trackB);
                    var mix = new MixingSampleProvider(new[] { ra.ToSampleProvider(), rb.ToSampleProvider() });
                    var up = new WdlResamplingSampleProvider(new VolumeSampleProvider(mix) { Volume = 0.85f }, 44100);
                    var mp3 = outPathWithoutExt + ".mp3";
                    MediaFoundationEncoder.EncodeToMp3(up.ToWaveProvider16(), mp3, bitrate);
                    return mp3;
                }
                catch (InvalidOperationException) { /* Bitrate nicht unterstützt -> nächste */ }
            }
        }
        catch (Exception ex)
        {
            log("MP3-Erstellung nicht möglich (" + ex.Message + "), speichere WAV.");
        }
        try
        {
            using var ra = new WaveFileReader(trackA);
            using var rb = new WaveFileReader(trackB);
            var mix = new MixingSampleProvider(new[] { ra.ToSampleProvider(), rb.ToSampleProvider() });
            var wav = outPathWithoutExt + ".wav";
            WaveFileWriter.CreateWaveFile16(wav, new VolumeSampleProvider(mix) { Volume = 0.85f });
            return wav;
        }
        catch (Exception ex)
        {
            log("Gesamtaufnahme konnte nicht gespeichert werden: " + ex.Message);
            return null;
        }
    }

    /// <summary>Dauer einer Audiodatei, falls ermittelbar (für die Fortschrittsanzeige).</summary>
    public static TimeSpan? TryGetDuration(string path)
    {
        try
        {
            if (path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            {
                using var r = new WaveFileReader(path);
                return r.TotalTime;
            }
            using var mf = new MediaFoundationReader(path);
            return mf.TotalTime;
        }
        catch { return null; }
    }

    sealed class DownmixToMono : ISampleProvider
    {
        readonly ISampleProvider _src;
        readonly int _ch;
        float[] _buf = Array.Empty<float>();
        public WaveFormat WaveFormat { get; }
        public DownmixToMono(ISampleProvider src)
        {
            _src = src;
            _ch = src.WaveFormat.Channels;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(src.WaveFormat.SampleRate, 1);
        }
        public int Read(float[] buffer, int offset, int count)
        {
            int need = count * _ch;
            if (_buf.Length < need) _buf = new float[need];
            int read = _src.Read(_buf, 0, need);
            int frames = read / _ch;
            for (int i = 0; i < frames; i++)
            {
                float sum = 0;
                for (int c = 0; c < _ch; c++) sum += _buf[i * _ch + c];
                buffer[offset + i] = sum / _ch;
            }
            return frames;
        }
    }
}
