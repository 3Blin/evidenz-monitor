using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace MeetingRekorder;

/// <summary>Startet faster-whisper-xxl.exe und liest das Ergebnis (SRT) ein.</summary>
public static class Whisper
{
    static readonly Regex Progress = new(@"-->\s*(?:(\d+):)?(\d+):(\d+(?:\.\d+)?)\]", RegexOptions.Compiled);

    public static async Task<List<Segment>> RunAsync(Settings s, string audio, bool diarize,
        TimeSpan? duration, Action<string> log, Action<double> progress, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(s.WhisperExe) || !File.Exists(s.WhisperExe))
            throw new InvalidOperationException(
                "faster-whisper-xxl.exe wurde nicht gefunden. Bitte unter 'Einstellungen' den Pfad angeben.");

        var outDir = Path.Combine(Path.GetTempPath(), "MeetingRekorder", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outDir);
        try
        {
            var args = new StringBuilder();
            args.Append('"').Append(audio).Append('"');
            if (!string.IsNullOrWhiteSpace(s.Language) && s.Language.Trim() != "auto")
                args.Append(" --language ").Append(s.Language.Trim());
            if (!string.IsNullOrWhiteSpace(s.Model))
                args.Append(" --model ").Append(s.Model.Trim());
            args.Append(" --output_format srt");
            args.Append(" --output_dir \"").Append(outDir).Append('"');
            if (diarize && !string.IsNullOrWhiteSpace(s.DiarizeMethod))
                args.Append(" --diarize ").Append(s.DiarizeMethod.Trim());
            if (!string.IsNullOrWhiteSpace(s.ExtraArgs))
                args.Append(' ').Append(s.ExtraArgs.Trim());

            log("> " + Path.GetFileName(s.WhisperExe) + " " + args);

            var psi = new ProcessStartInfo(s.WhisperExe, args.ToString())
            {
                WorkingDirectory = Path.GetDirectoryName(s.WhisperExe)!,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            psi.Environment["PYTHONIOENCODING"] = "utf-8";

            using var p = new Process { StartInfo = psi };
            var tail = new Queue<string>();
            void OnLine(string? line)
            {
                if (string.IsNullOrWhiteSpace(line)) return;
                lock (tail)
                {
                    tail.Enqueue(line);
                    while (tail.Count > 15) tail.Dequeue();
                }
                var m = Progress.Match(line);
                if (m.Success && duration is { TotalSeconds: > 0 } d)
                {
                    double sec = (m.Groups[1].Success ? double.Parse(m.Groups[1].Value) * 3600 : 0)
                                 + double.Parse(m.Groups[2].Value) * 60
                                 + double.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);
                    progress(Math.Min(1, sec / d.TotalSeconds));
                }
                else if (!m.Success)
                {
                    log("  " + line); // Statusmeldungen, aber keine Transkript-Zeilen ins Protokoll
                }
            }
            p.OutputDataReceived += (_, e) => OnLine(e.Data);
            p.ErrorDataReceived += (_, e) => OnLine(e.Data);
            p.Start();
            try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
            p.StandardInput.Close();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();

            try
            {
                await p.WaitForExitAsync(ct);
            }
            catch (OperationCanceledException)
            {
                try { p.Kill(true); } catch { }
                throw;
            }

            var srt = Directory.GetFiles(outDir, "*.srt").FirstOrDefault();
            if (srt == null)
            {
                string last;
                lock (tail) last = string.Join(Environment.NewLine, tail);
                throw new InvalidOperationException(
                    $"Whisper hat keine Ausgabe erzeugt (Exit-Code {p.ExitCode}). Letzte Meldungen:{Environment.NewLine}{last}");
            }
            progress(1);
            return Transcript.ParseSrt(File.ReadAllText(srt, Encoding.UTF8));
        }
        finally
        {
            try { Directory.Delete(outDir, true); } catch { }
        }
    }
}
