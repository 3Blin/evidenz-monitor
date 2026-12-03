using System.Globalization;
using System.Text;

namespace Zeitkonto;

public static class Calc
{
    public static readonly (string Code, string Name)[] Laender =
    {
        ("BW", "Baden-Württemberg"), ("BY", "Bayern"), ("BE", "Berlin"), ("BB", "Brandenburg"),
        ("HB", "Bremen"), ("HH", "Hamburg"), ("HE", "Hessen"), ("MV", "Mecklenburg-Vorpommern"),
        ("NI", "Niedersachsen"), ("NW", "Nordrhein-Westfalen"), ("RP", "Rheinland-Pfalz"),
        ("SL", "Saarland"), ("SN", "Sachsen"), ("ST", "Sachsen-Anhalt"), ("SH", "Schleswig-Holstein"),
        ("TH", "Thüringen"), ("", "keine (nur ICS-Import)"),
    };

    public static readonly string[] AbsenceTypes =
        { "", "Urlaub", "Urlaub ½", "Krank", "Gleittag", "Dienstreise", "Fortbildung", "Sonstiges (bezahlt)" };

    // ------------------------------------------------------------ Feiertage

    static readonly Dictionary<int, Dictionary<DateOnly, string>> _cache = new();
    static string _cacheKey = "";

    public static DateOnly Easter(int y)
    {
        int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        int month = (h + l - 7 * m + 114) / 31, day = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(y, month, day);
    }

    public static Dictionary<DateOnly, string> Holidays(int year, Settings s)
    {
        var key = s.Bundesland + "|" + s.ImportedDays.Count + "|" + s.ImportedDays.FirstOrDefault()?.Date;
        if (key != _cacheKey) { _cache.Clear(); _cacheKey = key; }
        if (_cache.TryGetValue(year, out var cached)) return cached;

        var h = new Dictionary<DateOnly, string>();
        var bl = s.Bundesland;
        if (!string.IsNullOrEmpty(bl))
        {
            var e = Easter(year);
            void Add(DateOnly d, string n) => h[d] = n;
            bool In(params string[] l) => l.Contains(bl);
            Add(new(year, 1, 1), "Neujahr");
            if (In("BW", "BY", "ST")) Add(new(year, 1, 6), "Heilige Drei Könige");
            if (In("BE", "MV") && year >= 2023 || In("BE") && year >= 2019) Add(new(year, 3, 8), "Internationaler Frauentag");
            Add(e.AddDays(-2), "Karfreitag");
            Add(e.AddDays(1), "Ostermontag");
            Add(new(year, 5, 1), "Tag der Arbeit");
            Add(e.AddDays(39), "Christi Himmelfahrt");
            Add(e.AddDays(50), "Pfingstmontag");
            if (In("BW", "BY", "HE", "NW", "RP", "SL")) Add(e.AddDays(60), "Fronleichnam");
            if (In("SL")) Add(new(year, 8, 15), "Mariä Himmelfahrt");
            if (In("TH") && year >= 2019) Add(new(year, 9, 20), "Weltkindertag");
            Add(new(year, 10, 3), "Tag der Deutschen Einheit");
            if (In("BB", "MV", "SN", "ST", "TH") || In("HB", "HH", "NI", "SH") && year >= 2018)
                Add(new(year, 10, 31), "Reformationstag");
            if (In("BW", "BY", "NW", "RP", "SL")) Add(new(year, 11, 1), "Allerheiligen");
            if (In("SN"))
            {
                var d = new DateOnly(year, 11, 22);
                while (d.DayOfWeek != DayOfWeek.Wednesday) d = d.AddDays(-1);
                Add(d, "Buß- und Bettag");
            }
            Add(new(year, 12, 25), "1. Weihnachtstag");
            Add(new(year, 12, 26), "2. Weihnachtstag");
        }
        foreach (var d in s.ImportedDays.Where(x => x.Date.Year == year))
            h[d.Date] = d.Name;
        _cache[year] = h;
        return h;
    }

    public static string? HolidayName(DateOnly d, Settings s) =>
        Holidays(d.Year, s).TryGetValue(d, out var n) ? n : null;

    // ------------------------------------------------------------ Zeiten

    public static int SollMinutes(DateOnly d, Settings s) =>
        HolidayName(d, s) != null ? 0 : s.SollMinutes[(int)d.DayOfWeek];

    /// <summary>Pausenabzug nach Regel. ArbZG: >6 h 30 min, >9 h 45 min (stufenlos, damit keine Sprünge).</summary>
    public static int PauseMinutes(int brutto, DayRecord? day, Settings s)
    {
        if (day?.PauseOverride is int o) return Math.Min(o, brutto);
        return s.PauseRule switch
        {
            PauseRule.Keine => 0,
            PauseRule.Pauschal30 => Math.Min(30, brutto),
            _ => brutto <= 360 ? 0
                : brutto <= 390 ? brutto - 360
                : brutto <= 570 ? 30
                : brutto <= 585 ? 30 + (brutto - 570)
                : 45,
        };
    }

    /// <summary>Brutto-Minuten eines Tages. Laufender Tag: bis "liveEnd".</summary>
    public static int BruttoMinutes(DayRecord d, DateTime? liveEnd = null)
    {
        if (d.Start is not TimeSpan st) return 0;
        TimeSpan en;
        if (d.End is TimeSpan e) en = e;
        else if (liveEnd is DateTime le && DateOnly.FromDateTime(le) == d.Date) en = le.TimeOfDay;
        else if (liveEnd is DateTime le2 && DateOnly.FromDateTime(le2) > d.Date) en = TimeSpan.FromHours(24);
        else return 0;
        return Math.Max(0, (int)Math.Floor((en - st).TotalMinutes));
    }

    public static int NetMinutes(DayRecord d, Settings s, DateTime? liveEnd = null)
    {
        var b = BruttoMinutes(d, liveEnd);
        return b - PauseMinutes(b, d, s);
    }

    /// <summary>Gutschrift durch Abwesenheit (Urlaub, Krank …).</summary>
    public static int CreditMinutes(DayRecord? d, int soll)
    {
        if (d == null || string.IsNullOrEmpty(d.Absence)) return 0;
        bool hasTimes = d.Start != null;
        return d.Absence switch
        {
            "Urlaub" or "Krank" => soll,
            "Urlaub ½" => soll / 2,
            "Gleittag" => 0,
            _ => hasTimes ? 0 : soll, // Dienstreise, Fortbildung, Sonstiges: Soll, sofern keine Zeiten erfasst
        };
    }

    // ------------------------------------------------------------ ICS-Import

    public static List<ImportedDay> ParseIcs(string text)
    {
        var lines = new List<string>();
        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            if ((raw.StartsWith(' ') || raw.StartsWith('\t')) && lines.Count > 0) lines[^1] += raw[1..];
            else lines.Add(raw);
        }
        var result = new List<ImportedDay>();
        DateOnly? start = null, end = null;
        string summary = "";
        bool inEvent = false;
        foreach (var l in lines)
        {
            if (l.StartsWith("BEGIN:VEVENT")) { inEvent = true; start = end = null; summary = ""; continue; }
            if (l.StartsWith("END:VEVENT"))
            {
                if (start is DateOnly s0)
                {
                    var last = end is DateOnly e0 && e0 > s0 ? e0.AddDays(-1) : s0; // DTEND ist exklusiv
                    for (var d = s0; d <= last && d <= s0.AddDays(366); d = d.AddDays(1))
                        result.Add(new ImportedDay { Date = d, Name = string.IsNullOrWhiteSpace(summary) ? "Frei (ICS)" : summary });
                }
                inEvent = false;
                continue;
            }
            if (!inEvent) continue;
            int colon = l.IndexOf(':');
            if (colon < 0) continue;
            var name = l[..colon].Split(';')[0].ToUpperInvariant();
            var val = l[(colon + 1)..].Trim();
            if (name == "DTSTART") start = ParseIcsDate(val);
            else if (name == "DTEND") end = ParseIcsDate(val);
            else if (name == "SUMMARY") summary = val.Replace(@"\,", ",").Replace(@"\;", ";").Replace(@"\n", " ");
        }
        return result;
    }

    static DateOnly? ParseIcsDate(string v) =>
        v.Length >= 8 && DateOnly.TryParseExact(v[..8], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d : null;

    // ------------------------------------------------------------ Formatierung

    public static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public static string Hm(int minutes, bool sign = false)
    {
        var neg = minutes < 0;
        var a = Math.Abs(minutes);
        var s = $"{a / 60}:{a % 60:00}";
        return neg ? "−" + s : sign ? "+" + s : s;
    }

    public static string Clock(TimeSpan? t) => t is TimeSpan v ? $"{(int)v.TotalHours:00}:{v.Minutes:00}" : "";

    /// <summary>"7:52", "0752", "7.52", "7" → Uhrzeit.</summary>
    public static bool TryParseClock(string? text, out TimeSpan? value)
    {
        value = null;
        var t = (text ?? "").Trim().Replace('.', ':').Replace(',', ':');
        if (t.Length == 0) return true;
        int h, m = 0;
        if (t.Contains(':'))
        {
            var p = t.Split(':');
            if (!int.TryParse(p[0], out h) || !int.TryParse(p[1], out m)) return false;
        }
        else if (t.Length <= 2) { if (!int.TryParse(t, out h)) return false; }
        else if (t.Length is 3 or 4 && int.TryParse(t, out var n)) { h = n / 100; m = n % 100; }
        else return false;
        if (h < 0 || h > 24 || m < 0 || m > 59 || (h == 24 && m > 0)) return false;
        value = new TimeSpan(h, m, 0);
        return true;
    }

    public static bool TryParseHm(string? text, out int minutes)
    {
        minutes = 0;
        var t = (text ?? "").Trim().Replace(',', '.');
        if (t.Length == 0) return true;
        if (t.Contains(':'))
        {
            var p = t.Split(':');
            if (int.TryParse(p[0], out var h) && int.TryParse(p[1], out var m) && m < 60) { minutes = h * 60 + m; return true; }
            return false;
        }
        if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var hours))
        {
            minutes = (int)Math.Round(hours * 60);
            return true;
        }
        return false;
    }

    public static DateOnly Monday(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
    public static int IsoWeek(DateOnly d) => ISOWeek.GetWeekOfYear(d.ToDateTime(TimeOnly.MinValue));

    public static string Csv(IEnumerable<IEnumerable<string>> rows)
    {
        var sb = new StringBuilder();
        foreach (var r in rows)
            sb.AppendLine(string.Join(";", r.Select(c => c.Contains(';') || c.Contains('"') ? "\"" + c.Replace("\"", "\"\"") + "\"" : c)));
        return sb.ToString();
    }
}
