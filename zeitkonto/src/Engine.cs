using Avalonia.Threading;

namespace Zeitkonto;

public enum Phase { Idle, Focus, Prompt, Break }
public enum PromptKind { FocusDone, BreakDone }

/// <summary>Die gesamte Logik: Arbeitstag, Auslöser, Themen/Pomodoro, Berechnungen.</summary>
public class Engine
{
    public Settings S { get; private set; }
    public Data D { get; }

    public Phase Phase { get; private set; } = Phase.Idle;
    public PromptKind PromptKind { get; private set; }
    public string? Topic { get; private set; }
    public DateTime PhaseStart { get; private set; }
    public int BreakLength { get; private set; }
    public int PomodoroCount { get; private set; }
    public double IdleSeconds { get; private set; }

    public event Action? Changed;
    public event Action<DayRecord>? AutoStarted;
    public event Action? PromptRequested;
    public event Action? PromptClosed;
    public event Action<string>? Info;

    DateOnly _lastDate;
    DateTime _lastTriggerCheck = DateTime.MinValue, _lastSave = DateTime.Now;
    bool _checking;

    public Engine()
    {
        S = Store.LoadSettings();
        D = Store.LoadData();
        _lastDate = DateOnly.FromDateTime(DateTime.Now);
        // Thema aus der letzten Sitzung abschließen
        if (D.ActiveTopic != null && D.ActiveTopicStart is DateTime st && D.LastSaved > st)
            D.Sessions.Add(new TopicSession { Topic = D.ActiveTopic, Start = st, End = D.LastSaved });
        D.ActiveTopic = null;
        D.ActiveTopicStart = null;
        CloseStaleDays();
        Save();
    }

    public void ReplaceSettings(Settings s) { S = s; SaveSettings(); }
    public void SaveSettings() { Store.SaveSettings(S); Changed?.Invoke(); }
    public void Save() { Store.SaveData(D); _lastSave = DateTime.Now; }

    // ---------------------------------------------------------------- Tage

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
    public DayRecord? Find(DateOnly d) => D.Days.FirstOrDefault(x => x.Date == d);

    public DayRecord GetOrCreate(DateOnly d)
    {
        var r = Find(d);
        if (r == null)
        {
            r = new DayRecord { Date = d };
            D.Days.Add(r);
            D.Days.Sort((a, b) => a.Date.CompareTo(b.Date));
        }
        return r;
    }

    public bool IsRunning => Find(Today) is { Start: not null, End: null };

    /// <summary>Ende für die Live-Berechnung: jetzt, oder bei längerer Inaktivität die letzte Aktivität.</summary>
    public DateTime LiveEnd()
    {
        var now = DateTime.Now;
        var day = Find(Today);
        if (IdleSeconds > S.IdleMinutes * 60 && day?.LastActivity is DateTime la && DateOnly.FromDateTime(la) == Today)
            return la;
        return now;
    }

    public bool IsIdle => IdleSeconds > S.IdleMinutes * 60;

    void CloseStaleDays()
    {
        foreach (var d in D.Days.Where(x => x.Start != null && x.End == null && x.Date < Today))
        {
            if (d.LastActivity is DateTime la)
                d.End = DateOnly.FromDateTime(la) > d.Date ? TimeSpan.FromHours(24) : la.TimeOfDay;
            else d.End = d.Start;
            d.End = new TimeSpan(d.End!.Value.Hours + d.End.Value.Days * 24, d.End.Value.Minutes, 0);
            d.EndAuto = true;
        }
    }

    static TimeSpan NowMinute() { var n = DateTime.Now; return new TimeSpan(n.Hour, n.Minute, 0); }

    public void StartDay(string reason)
    {
        var day = GetOrCreate(Today);
        if (day.Start == null) { day.Start = NowMinute(); day.StartReason = reason; }
        else if (day.End != null) { day.End = null; day.EndAuto = false; } // weiter arbeiten
        day.LastActivity = DateTime.Now;
        Save();
        Changed?.Invoke();
    }

    public void EndDay()
    {
        StopTopic();
        var day = GetOrCreate(Today);
        if (day.Start == null) return;
        day.End = NowMinute();
        day.EndAuto = false;
        Save();
        Changed?.Invoke();
    }

    public void UndoAutoStart()
    {
        var day = GetOrCreate(Today);
        day.Start = null;
        day.StartReason = null;
        day.AutoSuppressed = true;
        Save();
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- Themen / Pomodoro

    public void StartTopic(string topic)
    {
        topic = topic.Trim();
        if (topic.Length == 0) return;
        if (!IsRunning) StartDay($"Thema „{topic}“ gestartet");
        if (Phase == Phase.Focus && Topic == topic) return;
        bool closePrompt = Phase == Phase.Prompt;
        EndSession(DateTime.Now);
        if (Topic != topic) PomodoroCount = 0;
        Topic = topic;
        Phase = Phase.Focus;
        PhaseStart = DateTime.Now;
        D.ActiveTopic = topic;
        D.ActiveTopicStart = PhaseStart;
        Save();
        if (closePrompt) PromptClosed?.Invoke();
        Changed?.Invoke();
    }

    /// <summary>"Weiter" im Erinnerungsfenster.</summary>
    public void ContinueTopic(DateTime promptShownAt)
    {
        if (Topic == null) return;
        var start = PromptKind == PromptKind.FocusDone ? promptShownAt : DateTime.Now;
        Phase = Phase.Focus;
        PhaseStart = start;
        D.ActiveTopic = Topic;
        D.ActiveTopicStart = start;
        Save();
        PromptClosed?.Invoke();
        Changed?.Invoke();
    }

    public void TakeBreak()
    {
        EndSession(DateTime.Now);
        Phase = Phase.Break;
        PhaseStart = DateTime.Now;
        BreakLength = S.LongBreakEvery > 0 && PomodoroCount > 0 && PomodoroCount % S.LongBreakEvery == 0
            ? S.LongBreakMinutes : S.ShortBreakMinutes;
        PromptClosed?.Invoke();
        Changed?.Invoke();
    }

    public void StopTopic()
    {
        bool closePrompt = Phase == Phase.Prompt;
        EndSession(DateTime.Now);
        Phase = Phase.Idle;
        Topic = null;
        PomodoroCount = 0;
        Save();
        if (closePrompt) PromptClosed?.Invoke();
        Changed?.Invoke();
    }

    void EndSession(DateTime end)
    {
        if (D.ActiveTopic != null && D.ActiveTopicStart is DateTime st && (end - st).TotalSeconds >= 30)
            D.Sessions.Add(new TopicSession { Topic = D.ActiveTopic, Start = st, End = end });
        D.ActiveTopic = null;
        D.ActiveTopicStart = null;
    }

    public TimeSpan PhaseRemaining()
    {
        var len = Phase switch
        {
            Phase.Focus => S.PomodoroMinutes,
            Phase.Break => BreakLength,
            Phase.Prompt => S.PromptTimeoutMinutes,
            _ => 0,
        };
        var r = PhaseStart.AddMinutes(len) - DateTime.Now;
        return r < TimeSpan.Zero ? TimeSpan.Zero : r;
    }

    // ---------------------------------------------------------------- Takt (1 s)

    public void Tick()
    {
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        IdleSeconds = Win32.IdleSeconds();

        if (today != _lastDate)
        {
            if (Phase != Phase.Idle)
            {
                var prev = Find(_lastDate);
                EndSession(prev?.LastActivity ?? now);
                Phase = Phase.Idle; Topic = null;
                PromptClosed?.Invoke();
            }
            _lastDate = today;
            CloseStaleDays();
            Save();
        }

        // letzte Aktivität merken
        var day = Find(today);
        if (day is { Start: not null, End: null })
        {
            var lastInput = now.AddSeconds(-IdleSeconds);
            if (DateOnly.FromDateTime(lastInput) == today && (day.LastActivity == null || lastInput > day.LastActivity))
                day.LastActivity = lastInput;
        }

        // Pomodoro
        switch (Phase)
        {
            case Phase.Focus when now - PhaseStart >= TimeSpan.FromMinutes(S.PomodoroMinutes):
                EndSession(now);
                PomodoroCount++;
                ShowPrompt(PromptKind.FocusDone, now);
                break;
            case Phase.Break when now - PhaseStart >= TimeSpan.FromMinutes(BreakLength):
                ShowPrompt(PromptKind.BreakDone, now);
                break;
            case Phase.Prompt when now - PhaseStart >= TimeSpan.FromMinutes(S.PromptTimeoutMinutes):
                Info?.Invoke($"Keine Bestätigung – „{Topic}“ beendet. Die Zeit läuft als allgemeine Arbeitszeit weiter.");
                Phase = Phase.Idle;
                Topic = null;
                PomodoroCount = 0;
                Save();
                PromptClosed?.Invoke();
                break;
        }

        // Auslöser alle 15 s prüfen
        if ((now - _lastTriggerCheck).TotalSeconds >= 15 && !_checking)
        {
            _lastTriggerCheck = now;
            CheckTriggers(day);
        }

        if ((now - _lastSave).TotalSeconds >= 60) Save();
        Changed?.Invoke();
    }

    void ShowPrompt(PromptKind kind, DateTime now)
    {
        Phase = Phase.Prompt;
        PromptKind = kind;
        PhaseStart = now;
        Save();
        if (S.Sound) Win32.Signal();
        PromptRequested?.Invoke();
    }

    void CheckTriggers(DayRecord? day)
    {
        if (!S.AutoStart) return;
        if (day != null && (day.Start != null || day.AutoSuppressed)) return;
        if (day != null && day.Absence is "Urlaub" or "Krank" or "Gleittag") return;
        if (S.AutoOnlyWorkdays && Calc.SollMinutes(Today, S) == 0) return;
        var triggers = S.Triggers.Where(t => t.Enabled).ToList();
        if (triggers.Count == 0) return;
        var idle = IdleSeconds;
        _checking = true;
        Task.Run(() => FirstMatch(triggers, idle)).ContinueWith(t =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                _checking = false;
                if (t.Result is not Trigger hit) return;
                var d = Find(Today);
                if (d != null && (d.Start != null || d.AutoSuppressed)) return;
                StartDay(hit.Describe());
                AutoStarted?.Invoke(GetOrCreate(Today));
            });
        });
    }

    public static Trigger? FirstMatch(List<Trigger> triggers, double idleSeconds)
    {
        HashSet<string>? procs = null;
        List<string>? titles = null;
        foreach (var t in triggers)
        {
            var pat = t.Pattern.Trim();
            switch (t.Type)
            {
                case TriggerType.Aktivitaet:
                    if (idleSeconds < 60) return t;
                    break;
                case TriggerType.Programm when pat.Length > 0:
                    procs ??= Win32.ProcessNames();
                    var name = pat.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? pat[..^4] : pat;
                    if (procs.Contains(name)) return t;
                    break;
                case TriggerType.Fenstertitel when pat.Length > 0:
                    titles ??= Win32.WindowTitles();
                    if (titles.Any(x => x.Contains(pat, StringComparison.OrdinalIgnoreCase))) return t;
                    break;
            }
        }
        return null;
    }

    // ---------------------------------------------------------------- Auswertungen

    public int Net(DayRecord? d) => d == null ? 0 : Calc.NetMinutes(d, S, d.Date == Today ? LiveEnd() : null);

    /// <summary>Ist inkl. Gutschriften (Urlaub, Krank …).</summary>
    public int Ist(DateOnly date)
    {
        var d = Find(date);
        return Net(d) + Calc.CreditMinutes(d, Calc.SollMinutes(date, S));
    }

    public (int Ist, int Soll) Week(DateOnly monday)
    {
        int ist = 0, soll = 0;
        for (int i = 0; i < 7; i++)
        {
            var d = monday.AddDays(i);
            soll += Calc.SollMinutes(d, S);
            ist += Ist(d);
        }
        return (ist, soll);
    }

    /// <summary>Gleitzeitsaldo bis einschließlich gestern.</summary>
    public int SaldoUntilYesterday()
    {
        int saldo = D.SaldoStartMinutes;
        for (var d = D.SaldoStart; d < Today; d = d.AddDays(1))
            saldo += Ist(d) - Calc.SollMinutes(d, S);
        return saldo;
    }

    /// <summary>Minuten je Thema im Zeitraum (inkl. laufendem Thema).</summary>
    public Dictionary<string, int> TopicMinutes(DateOnly from, DateOnly toInclusive)
    {
        var res = new Dictionary<string, double>();
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = toInclusive.AddDays(1).ToDateTime(TimeOnly.MinValue);
        IEnumerable<TopicSession> sessions = D.Sessions;
        if (D.ActiveTopic != null && D.ActiveTopicStart is DateTime st)
            sessions = sessions.Append(new TopicSession { Topic = D.ActiveTopic, Start = st, End = DateTime.Now });
        foreach (var s in sessions)
        {
            var a = s.Start < start ? start : s.Start;
            var b = s.End > end ? end : s.End;
            if (b <= a) continue;
            res[s.Topic] = res.GetValueOrDefault(s.Topic) + (b - a).TotalMinutes;
        }
        return res.ToDictionary(k => k.Key, v => (int)Math.Round(v.Value));
    }
}
