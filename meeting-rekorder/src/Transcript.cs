using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MeetingRekorder;

public record Segment(double Start, double End, string Speaker, string Text);

/// <summary>SRT lesen, Sprecher zuordnen, Spuren zusammenführen, Text formatieren.</summary>
public static class Transcript
{
    static readonly Regex TimeLine = new(
        @"(\d+):(\d{2}):(\d{2})[,.](\d{1,3})\s*-->\s*(\d+):(\d{2}):(\d{2})[,.](\d{1,3})", RegexOptions.Compiled);
    static readonly Regex SpeakerPrefix = new(
        @"^\s*\[(?<spk>(?:SPEAKER|Speaker|Sprecher)[ _]?\d+)\]\s*:?\s*", RegexOptions.Compiled);

    public static List<Segment> ParseSrt(string content)
    {
        var result = new List<Segment>();
        var blocks = Regex.Split(content.Replace("\r\n", "\n").Trim(), @"\n\s*\n");
        foreach (var block in blocks)
        {
            var lines = block.Split('\n');
            int ti = Array.FindIndex(lines, l => l.Contains("-->"));
            if (ti < 0) continue;
            var m = TimeLine.Match(lines[ti]);
            if (!m.Success) continue;
            double start = ToSeconds(m, 1), end = ToSeconds(m, 5);
            var text = string.Join(" ", lines.Skip(ti + 1).Select(l => l.Trim()).Where(l => l.Length > 0));
            string speaker = "";
            var sm = SpeakerPrefix.Match(text);
            if (sm.Success)
            {
                speaker = sm.Groups["spk"].Value;
                text = text.Substring(sm.Length);
            }
            text = text.Trim();
            if (text.Length == 0) continue;
            result.Add(new Segment(start, end, speaker, text));
        }
        return result;
    }

    static double ToSeconds(Match m, int g) =>
        int.Parse(m.Groups[g].Value) * 3600 + int.Parse(m.Groups[g + 1].Value) * 60 +
        int.Parse(m.Groups[g + 2].Value) + int.Parse(m.Groups[g + 3].Value.PadRight(3, '0')) / 1000.0;

    /// <summary>SPEAKER_00 -> "Sprecher 1" usw. (in Reihenfolge des ersten Auftretens). Ohne Sprecherkennung: fallback.</summary>
    public static List<Segment> NameSpeakers(List<Segment> segs, string fallback)
    {
        var map = new Dictionary<string, string>();
        var outList = new List<Segment>();
        foreach (var s in segs.OrderBy(s => s.Start))
        {
            string name = fallback;
            if (!string.IsNullOrEmpty(s.Speaker))
            {
                if (!map.TryGetValue(s.Speaker, out var n))
                {
                    n = "Sprecher " + (map.Count + 1);
                    map[s.Speaker] = n;
                }
                name = n;
            }
            outList.Add(s with { Speaker = name });
        }
        return outList;
    }

    // Typische Whisper-"Halluzinationen" bei Stille
    static readonly string[] Hallucinations =
    {
        "untertitel im auftrag des zdf", "untertitelung des zdf", "untertitel der amara.org-community",
        "untertitel von stephanie geiges", "vielen dank fürs zuschauen", "danke fürs zuschauen",
        "bis zum nächsten mal", "copyright wdr", "swr 2020", "swr 2021", "ard text im auftrag",
        "thanks for watching", "subtitles by the amara.org community",
    };

    public static List<Segment> RemoveHallucinations(List<Segment> segs) =>
        segs.Where(s =>
        {
            var t = s.Text.ToLowerInvariant();
            int words = t.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            return !(words <= 12 && Hallucinations.Any(h => t.Contains(h)));
        }).ToList();

    /// <summary>
    /// Ohne Headset hört das Mikrofon die anderen mit. Solche "Echo"-Segmente der eigenen Spur werden entfernt,
    /// wenn sie zeitlich und inhaltlich mit der PC-Spur übereinstimmen.
    /// </summary>
    public static List<Segment> RemoveEcho(List<Segment> mine, List<Segment> others)
    {
        var result = new List<Segment>();
        foreach (var m in mine)
        {
            var overlapping = others.Where(o => o.End > m.Start - 1 && o.Start < m.End + 1).ToList();
            if (overlapping.Count == 0) { result.Add(m); continue; }
            var myWords = Words(m.Text);
            if (myWords.Count == 0) continue;
            var theirWords = new HashSet<string>(overlapping.SelectMany(o => Words(o.Text)));
            double share = myWords.Count(w => theirWords.Contains(w)) / (double)myWords.Count;
            if (share < 0.6) result.Add(m);
        }
        return result;
    }

    static List<string> Words(string t) =>
        Regex.Matches(t.ToLowerInvariant(), @"[\p{L}\p{N}]+").Select(x => x.Value).ToList();

    /// <summary>Erzeugt den lesbaren Text: Absätze pro Sprecher mit Zeitstempel.</summary>
    public static string Format(string title, IEnumerable<Segment> segments, IEnumerable<string> notes)
    {
        var segs = segments.OrderBy(s => s.Start).ToList();
        var sb = new StringBuilder();
        sb.AppendLine(title);
        sb.AppendLine("Erstellt: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm", CultureInfo.GetCultureInfo("de-DE")));
        foreach (var n in notes) sb.AppendLine(n);
        sb.AppendLine(new string('-', 60));
        sb.AppendLine();

        int i = 0;
        while (i < segs.Count)
        {
            var first = segs[i];
            var text = new StringBuilder(first.Text);
            double lastEnd = first.End;
            int j = i + 1;
            // gleiche Person, kurze Pause, Absatz nicht zu lang -> zusammenfassen
            while (j < segs.Count && segs[j].Speaker == first.Speaker &&
                   segs[j].Start - lastEnd <= 3.0 && segs[j].End - first.Start <= 90)
            {
                text.Append(' ').Append(segs[j].Text);
                lastEnd = Math.Max(lastEnd, segs[j].End);
                j++;
            }
            sb.Append('[').Append(Stamp(first.Start)).Append("] ");
            if (!string.IsNullOrEmpty(first.Speaker)) sb.Append(first.Speaker).Append(": ");
            sb.AppendLine(text.ToString());
            sb.AppendLine();
            i = j;
        }
        return sb.ToString();
    }

    public static string Stamp(double seconds)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
    }
}
