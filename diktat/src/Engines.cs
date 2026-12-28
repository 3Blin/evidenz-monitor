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

/// <summary>
/// Beschafft Modelle aus einer internen Quelle (Ordner, Netzlaufwerk oder https) oder – wenn keine eingestellt ist –
/// von den öffentlichen Quellen. Jede Datei wird per SHA-256 gegen die bekannte Prüfsumme geprüft.
/// </summary>
public static class ModelDownloader
{
    static bool IsHttp(string s) => s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || s.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    static string Join(string source, string name) => IsHttp(source) ? source.TrimEnd('/') + "/" + name : Path.Combine(source, name);

    public static async Task<string> DownloadParakeetAsync(string source, Action<double> progress, CancellationToken ct)
    {
        var dir = Path.Combine(Settings.ModelDir, Settings.ParakeetFolder);
        var tmpDir = dir + ".part";
        if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        Directory.CreateDirectory(tmpDir);

        // 1) interne Quelle mit bereits entpacktem Ordner
        var srcDir = source.Length > 0 && !IsHttp(source) ? Path.Combine(source, Settings.ParakeetFolder) : "";
        if (srcDir.Length > 0 && Directory.Exists(srcDir))
        {
            var names = Settings.ParakeetFileSha256.Keys.ToArray();
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                await FetchAsync(Path.Combine(srcDir, names[i]), Path.Combine(tmpDir, names[i]), p => progress((k + p) / names.Length * 0.9), ct);
            }
        }
        else
        {
            // 2) Paket aus interner Quelle oder von GitHub
            var archive = Path.Combine(Settings.ModelDir, "parakeet.tar.bz2.part");
            var from = source.Length > 0 ? Join(source, Settings.ParakeetArchive) : Settings.ParakeetUrl;
            try
            {
                await FetchAsync(from, archive, p => progress(0.75 * p), ct);
                progress(0.76);
                await VerifyAsync(archive, Settings.ParakeetArchiveSha256, ct);
                await Task.Run(() =>
                {
                    using var fs = File.OpenRead(archive);
                    using var reader = SharpCompress.Readers.ReaderFactory.Open(fs);
                    while (reader.MoveToNextEntry())
                    {
                        ct.ThrowIfCancellationRequested();
                        progress(0.8 + 0.15 * Math.Min(1, fs.Position / (double)fs.Length));
                        if (reader.Entry.IsDirectory) continue;
                        var name = Path.GetFileName(reader.Entry.Key ?? "");
                        if (!Settings.ParakeetFileSha256.ContainsKey(name)) continue;
                        using var outFile = File.Create(Path.Combine(tmpDir, name));
                        reader.WriteEntryTo(outFile);
                    }
                }, ct);
            }
            finally { try { File.Delete(archive); } catch { } }
        }

        foreach (var (name, sha) in Settings.ParakeetFileSha256)
        {
            var f = Path.Combine(tmpDir, name);
            if (!File.Exists(f)) throw new InvalidDataException($"Modelldatei „{name}“ fehlt.");
            await VerifyAsync(f, sha, ct);
        }
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.Move(tmpDir, dir);
        progress(1);
        Log.Write($"Parakeet-Modell bereitgestellt aus {(source.Length > 0 ? source : "GitHub")}, Prüfsummen in Ordnung.");
        return dir;
    }

    public static async Task<string> DownloadAsync(ModelInfo model, string source, Action<double> progress, CancellationToken ct)
    {
        Directory.CreateDirectory(Settings.ModelDir);
        var target = Path.Combine(Settings.ModelDir, model.FileName);
        var tmp = target + ".part";
        try
        {
            await FetchAsync(source.Length > 0 ? Join(source, model.FileName) : model.Url, tmp, p => progress(0.95 * p), ct);
            await VerifyAsync(tmp, model.Sha256, ct);
            File.Move(tmp, target, true);
        }
        finally { try { File.Delete(tmp); } catch { } }
        progress(1);
        Log.Write($"Whisper-Modell {model.Id} bereitgestellt aus {(source.Length > 0 ? source : "Hugging Face")}, Prüfsumme in Ordnung.");
        return target;
    }

    /// <summary>Datei von https oder aus einem Ordner/Netzlaufwerk holen.</summary>
    static async Task FetchAsync(string from, string target, Action<double> progress, CancellationToken ct)
    {
        Stream src;
        long total;
        HttpClient? http = null;
        HttpResponseMessage? resp = null;
        if (IsHttp(from))
        {
            http = new HttpClient { Timeout = TimeSpan.FromHours(2) };
            resp = await http.GetAsync(from, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();
            total = resp.Content.Headers.ContentLength ?? 0;
            src = await resp.Content.ReadAsStreamAsync(ct);
        }
        else
        {
            if (!File.Exists(from)) throw new FileNotFoundException("Nicht gefunden: " + from);
            total = new FileInfo(from).Length;
            src = File.OpenRead(from);
        }
        try
        {
            await using var dst = File.Create(target);
            var buf = new byte[1 << 20];
            long done = 0;
            int n;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                done += n;
                if (total > 0) progress(Math.Min(1, done / (double)total));
            }
        }
        finally
        {
            await src.DisposeAsync();
            resp?.Dispose();
            http?.Dispose();
        }
    }

    public static async Task<string> Sha256Async(string path, CancellationToken ct)
    {
        await using var fs = File.OpenRead(path);
        var hash = await System.Security.Cryptography.SHA256.HashDataAsync(fs, ct);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    static async Task VerifyAsync(string path, string expected, CancellationToken ct)
    {
        var actual = await Sha256Async(path, ct);
        if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Prüfsumme von „{Path.GetFileName(path).Replace(".part", "")}“ stimmt nicht – Datei beschädigt oder verändert. Erwartet {expected[..12]}…, erhalten {actual[..12]}….");
    }
}

/// <summary>Parakeet V3 (NVIDIA, über sherpa-onnx): sehr schnell auf normalen CPUs, mit Satzzeichen und Großschreibung.</summary>
public sealed class ParakeetEngine : ISpeechEngine
{
    readonly string _dir;
    readonly int _threads;
    SherpaOnnx.OfflineRecognizer? _rec;
    readonly SemaphoreSlim _lock = new(1, 1);

    public ParakeetEngine(string dir, int threads)
    {
        _dir = dir;
        _threads = threads > 0 ? threads : Math.Max(1, Math.Min(8, Environment.ProcessorCount - 1));
    }

    public string Name => "Lokal: Parakeet V3";

    SherpaOnnx.OfflineRecognizer Create()
    {
        var c = new SherpaOnnx.OfflineRecognizerConfig();
        c.ModelConfig.Transducer.Encoder = Path.Combine(_dir, "encoder.int8.onnx");
        c.ModelConfig.Transducer.Decoder = Path.Combine(_dir, "decoder.int8.onnx");
        c.ModelConfig.Transducer.Joiner = Path.Combine(_dir, "joiner.int8.onnx");
        c.ModelConfig.Tokens = Path.Combine(_dir, "tokens.txt");
        c.ModelConfig.ModelType = "nemo_transducer";
        c.ModelConfig.NumThreads = _threads;
        c.ModelConfig.Provider = "cpu";
        c.DecodingMethod = "greedy_search";
        return new SherpaOnnx.OfflineRecognizer(c);
    }

    public async Task WarmUpAsync(CancellationToken ct)
    {
        await TranscribeAsync(new float[Recorder.Rate / 2], "de", "", ct);
    }

    public async Task<string> TranscribeAsync(float[] samples, string language, string prompt, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            return await Task.Run(() =>
            {
                _rec ??= Create();
                using var s = _rec.CreateStream();
                s.AcceptWaveform(Recorder.Rate, samples);
                _rec.Decode(s);
                return s.Result.Text.Trim();
            }, ct);
        }
        finally { _lock.Release(); }
    }

    public void Dispose() { _rec?.Dispose(); _rec = null; }
}
