using System.Text;
using System.Text.RegularExpressions;

namespace Diktat;

public enum ActionKind { Text, Key, DeleteLast, Stop, Info }

/// <summary>Ein Schritt, der nach der Erkennung ausgeführt wird: Text einfügen, Taste drücken, …</summary>
public record DictAction(ActionKind Kind, string Value = "")
{
    public static DictAction Text(string t) => new(ActionKind.Text, t);
    public static DictAction Key(string k) => new(ActionKind.Key, k);
}

/// <summary>Nachbearbeitung des erkannten Textes: Befehle, Füllwörter, Ersetzungen.</summary>
public static class TextProcessor
{
    // Befehle, wenn sie allein gesprochen werden (wie bei Dragon)
    public static readonly (string[] Phrases, DictAction Action, string Help)[] Commands =
    {
        (new[] { "neuer absatz", "absatz" }, DictAction.Text("\n\n"), "Leerzeile / neuer Absatz"),
        (new[] { "neue zeile", "zeilenumbruch", "nächste zeile" }, DictAction.Text("\n"), "Zeilenumbruch"),
        (new[] { "lösch das", "lösche das", "das löschen", "letztes löschen", "streich das" }, new DictAction(ActionKind.DeleteLast), "Zuletzt eingefügten Text löschen"),
        (new[] { "rückgängig", "rückgängig machen" }, DictAction.Key("Strg+Z"), "Rückgängig (Strg+Z)"),
        (new[] { "wiederherstellen" }, DictAction.Key("Strg+Y"), "Wiederherstellen (Strg+Y)"),
        (new[] { "alles markieren", "alles auswählen" }, DictAction.Key("Strg+A"), "Alles markieren (Strg+A)"),
        (new[] { "kopieren" }, DictAction.Key("Strg+C"), "Kopieren (Strg+C)"),
        (new[] { "ausschneiden" }, DictAction.Key("Strg+X"), "Ausschneiden (Strg+X)"),
        (new[] { "einfügen" }, DictAction.Key("Strg+V"), "Einfügen (Strg+V)"),
        (new[] { "speichern", "dokument speichern" }, DictAction.Key("Strg+S"), "Speichern (Strg+S)"),
        (new[] { "tabulator", "tab", "tabtaste" }, DictAction.Key("Tab"), "Tabulator"),
        (new[] { "eingabe", "enter", "eingabetaste", "absenden" }, DictAction.Key("Enter"), "Eingabetaste"),
        (new[] { "rücktaste", "zeichen löschen" }, DictAction.Key("Rücktaste"), "Ein Zeichen löschen"),
        (new[] { "wort löschen", "letztes wort löschen" }, DictAction.Key("Strg+Rücktaste"), "Letztes Wort löschen"),
        (new[] { "diktat beenden", "diktat stopp", "diktat stop", "aufnahme beenden", "mikrofon aus" }, new DictAction(ActionKind.Stop), "Diktat beenden"),
    };

    // Typische Whisper-„Halluzinationen“ bei Stille/Rauschen
    static readonly string[] Hallucinations =
    {
        "untertitel im auftrag des zdf", "untertitelung des zdf", "untertitel der amara.org-community",
        "untertitel von stephanie geiges", "vielen dank fürs zuschauen", "danke fürs zuschauen",
        "copyright wdr", "swr 2020", "swr 2021", "ard text im auftrag", "thanks for watching",
        "subtitles by the amara.org community", "das war's für heute", "bis zum nächsten mal",
    };

    static readonly Regex Fillers = new(@"(?<![\p{L}])(äh+m*|ähm+|öh+m*|hm+|mhm)(?![\p{L}])[,.]?\s*", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    static readonly (string Word, string Sign, bool Capitalize)[] Punctuation =
    {
        ("komma", ",", false), ("punkt", ".", true), ("fragezeichen", "?", true), ("ausrufezeichen", "!", true),
        ("doppelpunkt", ":", false), ("semikolon", ";", false), ("strichpunkt", ";", false),
        ("bindestrich", "-", false), ("gedankenstrich", " –", false),
    };

    public static string Normalize(string s) =>
        Regex.Replace(s.ToLowerInvariant(), @"[^\p{L}\p{N} ]", " ").Trim() is var t ? Regex.Replace(t, @"\s+", " ") : "";

    public static List<DictAction> Process(string raw, Settings s)
    {
        var result = new List<DictAction>();
        var text = Regex.Replace(raw ?? "", @"\s+", " ").Trim();
        if (text.Length == 0) return result;

        // Halluzinationen und reine Klammer-Geräusche ([Musik], (lacht)) verwerfen
        var norm = Normalize(text);
        int words = norm.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        if (words <= 12 && Hallucinations.Any(h => text.ToLowerInvariant().Contains(h))) return result;
        text = Regex.Replace(text, @"[\[(\*][^\])\*]{1,30}[\])\*]", "").Trim();
        if (text.Length == 0) return result;

        // Wiederholungsschleifen (typisch für Whisper bei kurzen Abschnitten) entfernen
        text = Regex.Replace(text, @"(\b[^.!?]{8,}?[.!?,]?)(?:\s+\1){1,}", "$1", RegexOptions.IgnoreCase);
        norm = Normalize(text);

        if (s.RemoveFillers)
        {
            text = Fillers.Replace(text, "").Trim();
            if (text.Length > 0) text = char.ToUpper(text[0]) + text[1..];
            norm = Normalize(text);
            if (text.Length == 0) return result;
        }

        // Textbaustein: „Baustein Grußformel“
        if (s.SpokenCommands)
        {
            var m = Regex.Match(norm, @"^(text)?baustein (.+)$");
            if (m.Success)
            {
                var wanted = m.Groups[2].Value;
                var sn = s.AllSnippets.FirstOrDefault(x => Normalize(x.Trigger) == wanted)
                         ?? s.AllSnippets.FirstOrDefault(x => Normalize(x.Trigger).Length > 0 &&
                                (wanted.Contains(Normalize(x.Trigger)) || Normalize(x.Trigger).Contains(wanted)));
                result.Add(sn != null ? DictAction.Text(ExpandPlaceholders(sn.Text)) : new DictAction(ActionKind.Info, $"Kein Baustein „{wanted}“ gefunden."));
                return result;
            }
        }

        // ganze Äußerung = Befehl?
        if (s.SpokenCommands)
        {
            foreach (var (phrases, action, _) in Commands)
                if (phrases.Contains(norm)) { result.Add(action); return result; }
        }

        if (s.SpokenCommands)
        {
            text = Regex.Replace(text, @"[,;]?\s*\b(neuer absatz)\b[.,!?]?\s*", "\n\n", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"[,;]?\s*\b(neue zeile|zeilenumbruch)\b[.,!?]?\s*", "\n", RegexOptions.IgnoreCase);
        }

        if (s.SpokenPunctuation)
        {
            foreach (var (word, sign, _) in Punctuation)
                text = Regex.Replace(text, @"[,.]?\s*\b" + word + @"\b[,.]?", sign, RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"\s+([,.:;?!])", "$1");
            text = Regex.Replace(text, @"([,.:;?!])(?=[\p{L}\p{N}])", "$1 ");
            text = Regex.Replace(text, @"([.?!]\s+)(\p{Ll})", m => m.Groups[1].Value + m.Groups[2].Value.ToUpper());
            text = Regex.Replace(text, @"([.,:;?!])\1+", "$1");
        }

        // eigene Ersetzungen (ganze Wörter, Groß-/Kleinschreibung egal)
        foreach (var r in s.AllReplacements)
        {
            var from = r.From.Trim();
            if (from.Length == 0) continue;
            var pattern = (char.IsLetterOrDigit(from[0]) ? @"(?<![\p{L}\p{N}])" : "") + Regex.Escape(from) +
                          (char.IsLetterOrDigit(from[^1]) ? @"(?![\p{L}\p{N}])" : "");
            text = Regex.Replace(text, pattern, r.To.Replace("$", "$$"), RegexOptions.IgnoreCase);
        }

        // Aufräumen um Zeilenumbrüche
        text = Regex.Replace(text, @"[ \t]*\n[ \t]*", "\n");
        text = Regex.Replace(text, @"\n(\p{Ll})", m => "\n" + m.Groups[1].Value.ToUpper());
        if (text.Trim('\n', ' ').Length == 0 && text.Contains('\n')) text = text.Trim(' ');
        else text = text.Trim(' ');
        if (text.Length > 0) result.Add(DictAction.Text(text));
        return result;
    }

    /// <summary>Platzhalter in Bausteinen: {datum}, {uhrzeit}, {wochentag}; \n = Zeilenumbruch.</summary>
    public static string ExpandPlaceholders(string t)
    {
        var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        var now = DateTime.Now;
        return t.Replace("\\n", "\n")
            .Replace("{datum}", now.ToString("dd.MM.yyyy"), StringComparison.OrdinalIgnoreCase)
            .Replace("{uhrzeit}", now.ToString("HH:mm"), StringComparison.OrdinalIgnoreCase)
            .Replace("{wochentag}", now.ToString("dddd", de), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Leerzeichen zwischen zwei Diktaten, wenn nötig.</summary>
    public static string JoinWithPrevious(string? previous, string next)
    {
        if (string.IsNullOrEmpty(previous) || next.Length == 0) return next;
        char last = previous[^1], first = next[0];
        if (char.IsWhiteSpace(last) || char.IsWhiteSpace(first)) return next;
        if (",.:;?!)]}…".Contains(first)) return next;
        if ("([{„\"'-/".Contains(last)) return next;
        return " " + next;
    }

    /// <summary>Wie viele Tastenanschläge "Rücktaste" den Text wieder entfernen.</summary>
    public static int VisibleLength(string t) =>
        new System.Globalization.StringInfo(t.Replace("\r\n", "\n")).LengthInTextElements;
}
