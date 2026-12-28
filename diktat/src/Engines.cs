using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Whisper.net;

namespace Diktat;

public interface ISpeechEngine : IDisposable
{
    string Name { get; }
    Task WarmUpAsync(CancellationToken ct);
    Task<string> TranscribeAsync(float[] samples, string language, string prompt, CancellationToken ct);
}

/// <summary>Erkennung direkt auf diesem Rechner (whisper.cpp), komplett offline.</summary>
public sealed class LocalWhisperEngine : ISpeechEngine
{
    readonly string _modelPath;
    readonly int _threads;
    readonly bool _fast;
    WhisperFactory? _factory;
    readonly SemaphoreSlim _lock = new(1, 1);

    public LocalWhisperEngine(string modelPath, int threads, bool fastShortAudio)
    {
        _modelPath = modelPath;
        _threads = threads > 0 ? threads : Math.Max(1, Math.Min(8, Environment.ProcessorCount - 1));
        _fast = fastShortAudio;
    }

    public string Name => "Lokal: " + Path.GetFileNameWithoutExtension(_modelPath).Replace("ggml-", "");

    public async Task WarmUpAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            _factory ??= WhisperFactory.FromPath(_modelPath);
        }
        finally { _lock.Release(); }
        // einmal kurz rechnen, damit der erste echte Satz schnell ist
        await TranscribeAsync(new float[Recorder.Rate / 2], "de", "", ct);
    }

    public async Task<string> TranscribeAsync(float[] samples, string language, string prompt, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            _factory ??= WhisperFactory.FromPath(_modelPath);
            var b = _factory.CreateBuilder().WithThreads(_threads).WithNoContext();
            b = string.IsNullOrWhiteSpace(language) || language == "auto" ? b.WithLanguageDetection() : b.WithLanguage(language);
            if (!string.IsNullOrWhiteSpace(prompt)) b = b.WithPrompt(prompt);
            if (_fast)
            {
                // Kurze Sätze: Encoder nur auf die tatsächliche Länge rechnen lassen (deutlich schneller auf CPU)
                double sec = samples.Length / (double)Recorder.Rate;
                int ctx = (int)Math.Ceiling((sec + 1.0) * 50);
                ctx = (ctx + 63) / 64 * 64;
                if (ctx < 1500) b = b.WithAudioContextSize(Math.Max(256, ctx));
            }
            using var proc = b.Build();
            var sb = new StringBuilder();
            await foreach (var seg in proc.ProcessAsync(samples, ct))
            {
                if (seg.NoSpeechProbability > 0.8f) continue;
                sb.Append(seg.Text);
            }
            return sb.ToString().Trim();
        }
        finally { _lock.Release(); }
    }

    public void Dispose() { _factory?.Dispose(); _factory = null; }
}

/// <summary>
/// Erkennung über einen Server im eigenen Netz (OpenAI-kompatible Schnittstelle /v1/audio/transcriptions,
/// z. B. faster-whisper-server/speaches oder whisper.cpp-server). Für Thin Clients und Citrix-Sitzungen.
/// </summary>
public sealed class ServerEngine : ISpeechEngine
{
    readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(60) };
    readonly string _url, _model;

    public ServerEngine(string url, string apiKey, string model)
    {
        _url = url.Trim();
        _model = string.IsNullOrWhiteSpace(model) ? "whisper-1" : model.Trim();
        if (!string.IsNullOrWhiteSpace(apiKey))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());
    }

    public string Name => "Server: " + (Uri.TryCreate(_url, UriKind.Absolute, out var u) ? u.Host : _url);

    public Task WarmUpAsync(CancellationToken ct) => Task.CompletedTask;

    public async Task<string> TranscribeAsync(float[] samples, string language, string prompt, CancellationToken ct)
    {
        using var form = new MultipartFormDataContent();
        var wav = new ByteArrayContent(ToWav(samples));
        wav.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        form.Add(wav, "file", "diktat.wav");
        form.Add(new StringContent(_model), "model");
        if (!string.IsNullOrWhiteSpace(language) && language != "auto") form.Add(new StringContent(language), "language");
        if (!string.IsNullOrWhiteSpace(prompt)) form.Add(new StringContent(prompt), "prompt");
        form.Add(new StringContent("json"), "response_format");
        using var resp = await _http.PostAsync(_url, form, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"Server antwortet mit {(int)resp.StatusCode}: {Shorten(body)}");
        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.TryGetProperty("text", out var t) ? (t.GetString() ?? "").Trim() : "";
    }

    static string Shorten(string s) => s.Length > 200 ? s[..200] + "…" : s;

    public static byte[] ToWav(float[] samples)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        int dataLen = samples.Length * 2;
        w.Write("RIFF"u8); w.Write(36 + dataLen); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(Recorder.Rate); w.Write(Recorder.Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(dataLen);
        foreach (var f in samples) w.Write((short)Math.Clamp((int)(f * 32767), short.MinValue, short.MaxValue));
        w.Flush();
        return ms.ToArray();
    }

    public void Dispose() => _http.Dispose();
}

public static class ModelDownloader
{
    public static async Task<string> DownloadAsync(ModelInfo model, Action<double> progress, CancellationToken ct)
    {
        Directory.CreateDirectory(Settings.ModelDir);
        var target = Path.Combine(Settings.ModelDir, model.FileName);
        var tmp = target + ".part";
        using var http = new HttpClient { Timeout = TimeSpan.FromHours(2) };
        using var resp = await http.GetAsync(model.Url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        long total = resp.Content.Headers.ContentLength ?? model.SizeMb * 1024L * 1024L;
        await using (var src = await resp.Content.ReadAsStreamAsync(ct))
        await using (var dst = File.Create(tmp))
        {
            var buf = new byte[1 << 20];
            long done = 0;
            int n;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                done += n;
                progress(Math.Min(1, done / (double)total));
            }
        }
        File.Move(tmp, target, true);
        return target;
    }
}
