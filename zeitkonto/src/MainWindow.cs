using System.Diagnostics;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace Zeitkonto;

public class MainWindow : Window
{
    readonly Engine _e;
    readonly Action _exit;

    // Heute
    readonly TextBlock _todayBig = new() { FontSize = 30, FontWeight = FontWeight.Bold };
    readonly TextBlock _todayDetail = new() { TextWrapping = TextWrapping.Wrap, Opacity = 0.8 };
    readonly ProgressBar _todayBar = new() { Minimum = 0, Maximum = 1, Height = 10 };
    readonly TextBlock _weekText = new() { TextWrapping = TextWrapping.Wrap };
    readonly ProgressBar _weekBar = new() { Minimum = 0, Maximum = 1, Height = 10 };
    readonly TextBlock _saldoText = new() { TextWrapping = TextWrapping.Wrap };
    readonly TextBlock _idleText = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DarkOrange };
    readonly Button _startBtn = new() { Padding = new Thickness(16, 8) };
    readonly Button _endBtn = new() { Content = "■  Feierabend", Padding = new Thickness(16, 8) };
    readonly TextBlock _topicText = new() { FontSize = 18, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
    readonly Button _stopTopicBtn = new() { Content = "Thema beenden" };
    readonly WrapPanel _favPanel = new();
    readonly TextBox _newTopic = new() { Watermark = "Neues Thema …", MinWidth = 220 };
    readonly TextBlock _todayTopics = new() { TextWrapping = TextWrapping.Wrap, Opacity = 0.85 };

    // Woche
    DateOnly _weekMonday = Calc.Monday(Engine.Today);
    readonly TextBlock _weekTitle = new() { FontSize = 16, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
    readonly Grid _weekGrid = new();
    readonly TextBlock _weekSum = new() { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
    readonly StackPanel _weekTopics = new() { Spacing = 4 };
    readonly List<WeekRow> _rows = new();

    string _favKey = "";

    public MainWindow(Engine engine, Action exit)
    {
        _e = engine;
        _exit = exit;
        Title = "Zeitkonto";
        Width = 1100;
        Height = 820;
        MinWidth = 640;
        MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var tabs = new TabControl
        {
            Margin = new Thickness(8),
            Items =
            {
                new TabItem { Header = "Heute", Content = Scroll(BuildToday()) },
                new TabItem { Header = "Woche / Übertragen", Content = Scroll(BuildWeek(), true) },
                new TabItem { Header = "Einstellungen", Content = Scroll(BuildSettings()) },
            },
        };
        Content = tabs;
        if (Environment.GetEnvironmentVariable("ZEITKONTO_TAB") is { } tab && int.TryParse(tab, out var ti)) tabs.SelectedIndex = ti;

        _e.Changed += Refresh;
        Closing += (_, ev) => { ev.Cancel = true; Hide(); }; // in die Taskleiste minimieren
        BuildWeekGrid();
        Refresh();
    }

    static ScrollViewer Scroll(Control c, bool horizontal = false) => new()
    {
        Content = c,
        HorizontalScrollBarVisibility = horizontal
            ? Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
            : Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
    };

    static Border Card(string? header, params Control[] children)
    {
        var sp = new StackPanel { Spacing = 8 };
        if (header != null) sp.Children.Add(new TextBlock { Text = header, FontSize = 16, FontWeight = FontWeight.Bold });
        foreach (var c in children) sp.Children.Add(c);
        return new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromArgb(60, 128, 128, 128)), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8), Padding = new Thickness(14), Child = sp,
        };
    }

    static TextBlock HintW(double w, string t) { var h = Hint(t); h.MaxWidth = w; h.HorizontalAlignment = HorizontalAlignment.Left; return h; }

    static TextBlock Hint(string t) => new() { Text = t, TextWrapping = TextWrapping.Wrap, Opacity = 0.65, FontSize = 12 };

    static StackPanel Row(params Control[] c)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var x in c) { x.VerticalAlignment = VerticalAlignment.Center; sp.Children.Add(x); }
        return sp;
    }

    // =================================================================== HEUTE

    Control BuildToday()
    {
        _startBtn.Click += (_, _) => _e.StartDay("manuell gestartet");
        _endBtn.Click += (_, _) => _e.EndDay();
        _stopTopicBtn.Click += (_, _) => _e.StopTopic();

        var startTopic = new Button { Content = "▶ Starten" };
        startTopic.Click += (_, _) => StartNewTopic(false);
        var addFav = new Button { Content = "☆ Als Favorit" };
        addFav.Click += (_, _) => StartNewTopic(true);
        _newTopic.KeyDown += (_, ev) => { if (ev.Key == Key.Enter) StartNewTopic(false); };

        return new StackPanel
        {
            Margin = new Thickness(8), Spacing = 12,
            Children =
            {
                Card(null, _todayBig, _todayBar, _todayDetail, _idleText, Row(_startBtn, _endBtn)),
                Card("Woche & Saldo", _weekText, _weekBar, _saldoText),
                Card("Thema (Pomodoro)",
                    _topicText,
                    _stopTopicBtn,
                    Hint("Klick auf ein Thema startet die Zeit dafür. Nach jedem Pomodoro erinnert ein Ton. " +
                         "Ohne „Weiter“ endet das Thema – die Zeit läuft als allgemeine Arbeitszeit weiter. Rechtsklick auf ein Thema: entfernen."),
                    _favPanel,
                    Row(_newTopic, startTopic, addFav),
                    _todayTopics),
            },
        };
    }

    void StartNewTopic(bool asFavorite)
    {
        var t = (_newTopic.Text ?? "").Trim();
        if (t.Length == 0) return;
        if (asFavorite && !_e.S.Favorites.Contains(t)) { _e.S.Favorites.Add(t); _e.SaveSettings(); }
        _e.StartTopic(t);
        _newTopic.Text = "";
    }

    void RebuildFavorites()
    {
        var key = string.Join("|", _e.S.Favorites) + "#" + _e.Topic + _e.Phase;
        if (key == _favKey) return;
        _favKey = key;
        _favPanel.Children.Clear();
        foreach (var f in _e.S.Favorites)
        {
            var name = f;
            bool active = _e.Topic == f && _e.Phase != Phase.Idle;
            var b = new Button
            {
                Content = (active ? "▶ " : "") + f,
                Margin = new Thickness(0, 0, 8, 8),
                Padding = new Thickness(14, 8),
                FontSize = 14,
            };
            if (active) b.Classes.Add("accent");
            b.Click += (_, _) => _e.StartTopic(name);
            var remove = new MenuItem { Header = "Aus Favoriten entfernen" };
            remove.Click += (_, _) => { _e.S.Favorites.Remove(name); _e.SaveSettings(); _favoritesBox.Text = string.Join(Environment.NewLine, _e.S.Favorites); };
            b.ContextMenu = new ContextMenu { Items = { remove } };
            _favPanel.Children.Add(b);
        }
    }

    // =================================================================== WOCHE

    Control BuildWeek()
    {
        var prev = new Button { Content = "◀" };
        prev.Click += (_, _) => { _weekMonday = _weekMonday.AddDays(-7); BuildWeekGrid(); Refresh(); };
        var next = new Button { Content = "▶" };
        next.Click += (_, _) => { _weekMonday = _weekMonday.AddDays(7); BuildWeekGrid(); Refresh(); };
        var cur = new Button { Content = "Aktuelle Woche" };
        cur.Click += (_, _) => { _weekMonday = Calc.Monday(Engine.Today); BuildWeekGrid(); Refresh(); };
        var csvWeek = new Button { Content = "Woche als CSV/Excel …" };
        csvWeek.Click += async (_, _) => await ExportCsvAsync(_weekMonday, _weekMonday.AddDays(6));
        var csvAll = new Button { Content = "Alles als CSV/Excel …" };
        csvAll.Click += async (_, _) =>
        {
            var first = _e.D.Days.Select(d => d.Date).DefaultIfEmpty(Engine.Today).Min();
            await ExportCsvAsync(first, Engine.Today);
        };

        return new StackPanel
        {
            Margin = new Thickness(8), Spacing = 12,
            Children =
            {
                Row(prev, next, cur, _weekTitle),
                Card(null,
                    HintW(900, "Zeiten direkt bearbeiten (z. B. 7:45 oder 0745). 📋 kopiert den Wert in die Zwischenablage – " +
                         "so lässt er sich ins Zeiterfassungssystem einfügen. Danach „übertragen“ abhaken. " +
                         "⚠ = Ende automatisch aus letzter PC-Aktivität ermittelt, bitte prüfen. Pause leer = automatisch."),
                    _weekGrid, _weekSum),
                Card("Themen dieser Woche", _weekTopics),
                Row(csvWeek, csvAll),
            },
        };
    }

    sealed class WeekRow
    {
        public DateOnly Date;
        public TextBox Start = null!, End = null!, Pause = null!, Note = null!;
        public TextBlock Day = null!, Net = null!, Soll = null!, Diff = null!, Warn = null!;
        public ComboBox Absence = null!;
        public CheckBox Transferred = null!;
    }

    static readonly string[] WeekHeaders = { "Tag", "Kommen", "", "Gehen", "", "", "Pause (min)", "Netto", "Soll", "+/−", "Abwesenheit", "Notiz", "Übertragen" };

    void BuildWeekGrid()
    {
        _rows.Clear();
        _weekGrid.Children.Clear();
        _weekGrid.RowDefinitions.Clear();
        _weekGrid.ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto,*,Auto");
        _weekGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (int c = 0; c < WeekHeaders.Length; c++)
            Place(new TextBlock { Text = WeekHeaders[c], FontWeight = FontWeight.SemiBold, Opacity = 0.7, Margin = new Thickness(4, 0, 8, 4) }, 0, c);

        for (int i = 0; i < 7; i++)
        {
            var date = _weekMonday.AddDays(i);
            var r = new WeekRow { Date = date };
            int row = i + 1;
            _weekGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            r.Day = new TextBlock { Margin = new Thickness(4, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, MinWidth = 120 };
            r.Start = TimeBox();
            r.End = TimeBox();
            r.Warn = new TextBlock { Text = "", Foreground = Brushes.DarkOrange, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
            ToolTip.SetTip(r.Warn, "Ende automatisch aus der letzten PC-Aktivität ermittelt – bitte prüfen");
            r.Pause = new TextBox { Width = 70, Margin = new Thickness(2) };
            r.Net = Cell(); r.Soll = Cell(); r.Diff = Cell();
            r.Absence = new ComboBox { ItemsSource = Calc.AbsenceTypes.Select(a => a == "" ? "–" : a).ToList(), MinWidth = 140, Margin = new Thickness(2) };
            r.Note = new TextBox { Width = 160, Margin = new Thickness(2) };
            r.Transferred = new CheckBox { Margin = new Thickness(8, 0), HorizontalAlignment = HorizontalAlignment.Center };

            Place(r.Day, row, 0);
            Place(r.Start, row, 1);
            Place(CopyBtn(() => r.Start.Text), row, 2);
            Place(r.End, row, 3);
            Place(CopyBtn(() => r.End.Text), row, 4);
            Place(r.Warn, row, 5);
            Place(r.Pause, row, 6);
            Place(r.Net, row, 7);
            Place(r.Soll, row, 8);
            Place(r.Diff, row, 9);
            Place(r.Absence, row, 10);
            Place(r.Note, row, 11);
            Place(r.Transferred, row, 12);

            LoadRow(r, force: true);

            r.Start.LostFocus += (_, _) => CommitTime(r, true);
            r.End.LostFocus += (_, _) => CommitTime(r, false);
            r.Pause.LostFocus += (_, _) =>
            {
                var t = (r.Pause.Text ?? "").Trim();
                var d = _e.GetOrCreate(r.Date);
                if (t.Length == 0) d.PauseOverride = null;
                else if (int.TryParse(t, out var m) && m >= 0) d.PauseOverride = m;
                else { r.Pause.Text = d.PauseOverride?.ToString() ?? ""; return; }
                _e.Save(); Refresh();
            };
            r.Absence.SelectionChanged += (_, _) =>
            {
                if (_loadingRow) return;
                var d = _e.GetOrCreate(r.Date);
                d.Absence = r.Absence.SelectedIndex > 0 ? Calc.AbsenceTypes[r.Absence.SelectedIndex] : "";
                _e.Save(); Refresh();
            };
            r.Note.LostFocus += (_, _) => { var d = _e.GetOrCreate(r.Date); d.Note = r.Note.Text ?? ""; _e.Save(); };
            r.Transferred.IsCheckedChanged += (_, _) =>
            {
                if (_loadingRow) return;
                var d = _e.GetOrCreate(r.Date); d.Transferred = r.Transferred.IsChecked == true; _e.Save();
            };
            _rows.Add(r);
        }
    }

    bool _loadingRow;

    void LoadRow(WeekRow r, bool force)
    {
        var d = _e.Find(r.Date);
        _loadingRow = true;
        try
        {
            if (force || !r.Start.IsFocused) SetIfChanged(r.Start, Calc.Clock(d?.Start));
            if (force || !r.End.IsFocused) SetIfChanged(r.End, Calc.Clock(d?.End));
            if (force || !r.Pause.IsFocused)
            {
                SetIfChanged(r.Pause, d?.PauseOverride?.ToString() ?? "");
                var b = d == null ? 0 : Calc.BruttoMinutes(d, r.Date == Engine.Today ? _e.LiveEnd() : null);
                r.Pause.Watermark = d?.Start != null ? Calc.PauseMinutes(b, null, _e.S).ToString() : "";
            }
            if (force || !r.Note.IsFocused) SetIfChanged(r.Note, d?.Note ?? "");
            if (force) r.Absence.SelectedIndex = Math.Max(0, Array.IndexOf(Calc.AbsenceTypes, d?.Absence ?? ""));
            if (force) r.Transferred.IsChecked = d?.Transferred == true;
        }
        finally { _loadingRow = false; }
    }

    static void SetIfChanged(TextBox t, string v) { if ((t.Text ?? "") != v) t.Text = v; }

    void CommitTime(WeekRow r, bool isStart)
    {
        var box = isStart ? r.Start : r.End;
        var d = _e.GetOrCreate(r.Date);
        if (!Calc.TryParseClock(box.Text, out var v))
        {
            box.Text = Calc.Clock(isStart ? d.Start : d.End);
            return;
        }
        if (isStart) d.Start = v;
        else { d.End = v; d.EndAuto = false; }
        if (isStart && v == null) d.End = null;
        box.Text = Calc.Clock(v);
        _e.Save();
        Refresh();
    }

    void Place(Control c, int row, int col)
    {
        Grid.SetRow(c, row);
        Grid.SetColumn(c, col);
        _weekGrid.Children.Add(c);
    }

    static TextBox TimeBox() => new() { Width = 70, Margin = new Thickness(2), HorizontalContentAlignment = HorizontalAlignment.Center };
    static TextBlock Cell() => new() { Margin = new Thickness(6, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, MinWidth = 44 };

    Button CopyBtn(Func<string?> value)
    {
        var b = new Button { Content = "📋", Padding = new Thickness(6, 2), Margin = new Thickness(0, 0, 6, 0), Background = Brushes.Transparent };
        ToolTip.SetTip(b, "In Zwischenablage kopieren");
        b.Click += async (_, _) =>
        {
            var v = value() ?? "";
            if (v.Length > 0 && Clipboard != null) await Clipboard.SetTextAsync(v);
        };
        return b;
    }

    async Task ExportCsvAsync(DateOnly from, DateOnly to)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export speichern",
            SuggestedFileName = $"Zeitkonto_{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.csv",
            FileTypeChoices = new[] { new FilePickerFileType("CSV (Excel)") { Patterns = new[] { "*.csv" } } },
        });
        if (file?.TryGetLocalPath() is not { } path) return;
        var rows = new List<string[]> { new[] { "Datum", "Wochentag", "Kommen", "Gehen", "Pause (min)", "Netto (h:mm)", "Netto (Std.)", "Soll (h:mm)", "+/−", "Abwesenheit", "Feiertag", "Notiz", "Übertragen" } };
        for (var d = from; d <= to; d = d.AddDays(1))
        {
            var rec = _e.Find(d);
            var soll = Calc.SollMinutes(d, _e.S);
            var ist = _e.Ist(d);
            var b = rec == null ? 0 : Calc.BruttoMinutes(rec, d == Engine.Today ? _e.LiveEnd() : null);
            if (rec == null && soll == 0) continue;
            rows.Add(new[]
            {
                d.ToString("dd.MM.yyyy"), d.ToString("dddd", Calc.De), Calc.Clock(rec?.Start), Calc.Clock(rec?.End),
                rec?.Start != null ? Calc.PauseMinutes(b, rec, _e.S).ToString() : "",
                Calc.Hm(_e.Net(rec)), (_e.Net(rec) / 60.0).ToString("0.00", Calc.De), Calc.Hm(soll), Calc.Hm(ist - soll, true),
                rec?.Absence ?? "", Calc.HolidayName(d, _e.S) ?? "", rec?.Note ?? "", rec?.Transferred == true ? "ja" : "",
            });
        }
        rows.Add(Array.Empty<string>());
        rows.Add(new[] { "Thema", "Stunden (h:mm)", "Stunden (Std.)" });
        foreach (var (topic, min) in _e.TopicMinutes(from, to).OrderByDescending(x => x.Value))
            rows.Add(new[] { topic, Calc.Hm(min), (min / 60.0).ToString("0.00", Calc.De) });
        await File.WriteAllTextAsync(path, Calc.Csv(rows), new UTF8Encoding(true));
        OpenPath(path);
    }

    // =================================================================== EINSTELLUNGEN

    readonly TextBox _favoritesBox = new() { AcceptsReturn = true, Height = 110, TextWrapping = TextWrapping.NoWrap };
    readonly StackPanel _triggerPanel = new() { Spacing = 4 };
    readonly TextBlock _holidayInfo = new() { TextWrapping = TextWrapping.Wrap, FontSize = 12, Opacity = 0.8 };
    readonly TextBox _diag = new() { IsReadOnly = true, AcceptsReturn = true, Height = 140, IsVisible = false, FontSize = 11, TextWrapping = TextWrapping.NoWrap };

    Control BuildSettings()
    {
        var s = _e.S;

        // Soll-Zeiten
        var sollGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,Auto,Auto,Auto,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto") };
        var names = new[] { "Mo", "Di", "Mi", "Do", "Fr", "Sa", "So" };
        var weekSum = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0) };
        void UpdateWeekSum() => weekSum.Text = "Wochensoll: " + Calc.Hm(s.SollMinutes.Sum()) + " h";
        for (int i = 0; i < 7; i++)
        {
            int dow = (i + 1) % 7;
            var l = new TextBlock { Text = names[i], HorizontalAlignment = HorizontalAlignment.Center };
            Grid.SetColumn(l, i);
            sollGrid.Children.Add(l);
            var tb = new TextBox { Text = Calc.Hm(s.SollMinutes[dow]), Width = 64, Margin = new Thickness(2), HorizontalContentAlignment = HorizontalAlignment.Center };
            tb.LostFocus += (_, _) =>
            {
                if (Calc.TryParseHm(tb.Text, out var m) && m >= 0 && m <= 24 * 60) { s.SollMinutes[dow] = m; _e.SaveSettings(); }
                tb.Text = Calc.Hm(s.SollMinutes[dow]);
                UpdateWeekSum();
            };
            Grid.SetColumn(tb, i); Grid.SetRow(tb, 1);
            sollGrid.Children.Add(tb);
        }
        UpdateWeekSum();

        // Saldo
        var saldoDate = new TextBox { Text = _e.D.SaldoStart.ToString("dd.MM.yyyy"), Width = 110 };
        saldoDate.LostFocus += (_, _) =>
        {
            if (DateOnly.TryParseExact(saldoDate.Text?.Trim(), "d.M.yyyy", Calc.De, System.Globalization.DateTimeStyles.None, out var d))
            { _e.D.SaldoStart = d; _e.Save(); Refresh(); }
            saldoDate.Text = _e.D.SaldoStart.ToString("dd.MM.yyyy");
        };
        var saldoStart = new TextBox { Text = Calc.Hm(_e.D.SaldoStartMinutes).Replace("−", "-"), Width = 80 };
        saldoStart.LostFocus += (_, _) =>
        {
            var t = (saldoStart.Text ?? "").Trim().Replace("−", "-");
            bool neg = t.StartsWith('-');
            if (Calc.TryParseHm(t.TrimStart('-', '+'), out var m)) { _e.D.SaldoStartMinutes = neg ? -m : m; _e.Save(); Refresh(); }
            saldoStart.Text = Calc.Hm(_e.D.SaldoStartMinutes).Replace("−", "-");
        };

        // Pause
        var pause = new ComboBox
        {
            ItemsSource = new[] { "nach Arbeitszeitgesetz (ab 6 h: 30 min, ab 9 h: 45 min)", "immer pauschal 30 min", "keine automatische Pause" },
            SelectedIndex = (int)s.PauseRule,
        };
        pause.SelectionChanged += (_, _) => { s.PauseRule = (PauseRule)pause.SelectedIndex; _e.SaveSettings(); };

        // Feiertage
        var land = new ComboBox { ItemsSource = Calc.Laender.Select(l => l.Name).ToList(), SelectedIndex = Math.Max(0, Array.FindIndex(Calc.Laender, l => l.Code == s.Bundesland)) };
        land.SelectionChanged += (_, _) => { s.Bundesland = Calc.Laender[land.SelectedIndex].Code; _e.SaveSettings(); UpdateHolidayInfo(); };
        var icsBtn = new Button { Content = "ICS-Datei importieren …" };
        icsBtn.Click += async (_, _) => await ImportIcsAsync();
        var icsClear = new Button { Content = "Importierte Tage löschen" };
        icsClear.Click += (_, _) => { s.ImportedDays.Clear(); _e.SaveSettings(); UpdateHolidayInfo(); };
        UpdateHolidayInfo();

        // Auto-Start
        var auto = new CheckBox { Content = "Arbeitstag automatisch starten, sobald einer der Auslöser zutrifft", IsChecked = s.AutoStart };
        auto.IsCheckedChanged += (_, _) => { s.AutoStart = auto.IsChecked == true; _e.SaveSettings(); };
        var autoWork = new CheckBox { Content = "nur an Tagen mit Soll-Zeit (nicht am Wochenende / Feiertag)", IsChecked = s.AutoOnlyWorkdays };
        autoWork.IsCheckedChanged += (_, _) => { s.AutoOnlyWorkdays = autoWork.IsChecked == true; _e.SaveSettings(); };
        var idle = IntBox(() => s.IdleMinutes, v => s.IdleMinutes = Math.Max(1, v));
        var addTrig = new Button { Content = "+ Auslöser hinzufügen" };
        addTrig.Click += (_, _) => { s.Triggers.Add(new Trigger { Type = TriggerType.Programm }); _e.SaveSettings(); RebuildTriggers(); };
        var diagBtn = new Button { Content = "Laufende Programme & Fenster anzeigen" };
        diagBtn.Click += (_, _) => ShowDiagnostics();
        RebuildTriggers();

        // Pomodoro
        var sound = new CheckBox { Content = "Erinnerungston", IsChecked = s.Sound };
        sound.IsCheckedChanged += (_, _) => { s.Sound = sound.IsChecked == true; _e.SaveSettings(); };
        var testSound = new Button { Content = "Ton testen" };
        testSound.Click += (_, _) => Win32.Signal();
        var pomoGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto") };
        void P(string label, Control c, int r, int col)
        {
            var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 8, 2) };
            Grid.SetRow(l, r); Grid.SetColumn(l, col);
            Grid.SetRow(c, r); Grid.SetColumn(c, col + 1);
            c.Margin = new Thickness(0, 2, 24, 2);
            pomoGrid.Children.Add(l); pomoGrid.Children.Add(c);
        }
        P("Pomodoro (min):", IntBox(() => s.PomodoroMinutes, v => s.PomodoroMinutes = Math.Max(1, v)), 0, 0);
        P("Kurze Pause (min):", IntBox(() => s.ShortBreakMinutes, v => s.ShortBreakMinutes = Math.Max(1, v)), 0, 2);
        P("Lange Pause (min):", IntBox(() => s.LongBreakMinutes, v => s.LongBreakMinutes = Math.Max(1, v)), 1, 0);
        P("Lange Pause nach … Pomodoros:", IntBox(() => s.LongBreakEvery, v => s.LongBreakEvery = Math.Max(0, v)), 1, 2);
        P("Antwortzeit Erinnerung (min):", IntBox(() => s.PromptTimeoutMinutes, v => s.PromptTimeoutMinutes = Math.Max(1, v)), 2, 0);

        // Favoriten
        _favoritesBox.Text = string.Join(Environment.NewLine, s.Favorites);
        _favoritesBox.LostFocus += (_, _) =>
        {
            s.Favorites = (_favoritesBox.Text ?? "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().ToList();
            _e.SaveSettings();
        };

        // Windows / Export
        var winAuto = new CheckBox { Content = "Mit Windows starten (in der Taskleiste)", IsChecked = Win32.GetAutostart() };
        winAuto.IsCheckedChanged += (_, _) => Win32.SetAutostart(winAuto.IsChecked == true);
        var exp = new Button { Content = "Einstellungen exportieren …" };
        exp.Click += async (_, _) => await ExportSettingsAsync();
        var imp = new Button { Content = "Einstellungen importieren …" };
        imp.Click += async (_, _) => await ImportSettingsAsync();
        var openData = new Button { Content = "Datenordner öffnen" };
        openData.Click += (_, _) => { Directory.CreateDirectory(Store.Dir); OpenPath(Store.Dir); };
        var quit = new Button { Content = "Zeitkonto beenden" };
        quit.Click += (_, _) => _exit();

        return new StackPanel
        {
            Margin = new Thickness(8), Spacing = 12,
            Children =
            {
                Card("Soll-Arbeitszeit (h:mm)", Row(sollGrid, weekSum)),
                Card("Gleitzeitsaldo",
                    Row(new TextBlock { Text = "Saldo zählen ab:" }, saldoDate, new TextBlock { Text = "Startsaldo (h:mm, z. B. 12:30 oder -2:00):" }, saldoStart),
                    Hint("Den aktuellen Stand aus dem Zeiterfassungssystem als Startsaldo eintragen.")),
                Card("Pausenabzug", pause),
                Card("Feiertage", Row(new TextBlock { Text = "Bundesland:" }, land), Row(icsBtn, icsClear),
                    Hint("Per ICS-Datei lassen sich zusätzliche freie Tage einlesen (z. B. Brückentage, Betriebsruhe, Heiligabend). " +
                         "Diese Tage haben Soll 0. Die Datei kann einfach an Kollegen weitergegeben werden."),
                    _holidayInfo),
                Card("Automatischer Start",
                    auto, autoWork, _triggerPanel, Row(addTrig, diagBtn), _diag,
                    Hint("Programm: Prozessname ohne .exe, z. B. outlook, wfica32 / CDViewer (Citrix), teams, ms-teams. " +
                         "Fenster: Text im Fenstertitel – für Websites den Seitentitel, den der Browser anzeigt. " +
                         "Aktivität: jede Maus-/Tastatureingabe."),
                    Row(new TextBlock { Text = "Als inaktiv gelten nach (min):" }, idle),
                    Hint("Feierabend vergessen? Das Ende wird aus der letzten PC-Aktivität ermittelt und in der Wochenansicht mit ⚠ markiert.")),
                Card("Pomodoro", pomoGrid, Row(sound, testSound)),
                Card("Favoriten (ein Thema pro Zeile)", _favoritesBox),
                Card("Allgemein", winAuto, Row(exp, imp, openData, quit),
                    Hint("Der Export enthält nur Einstellungen (Soll-Zeiten, Feiertage, Auslöser, Favoriten …), keine erfassten Zeiten.")),
            },
        };
    }

    TextBox IntBox(Func<int> get, Action<int> set)
    {
        var tb = new TextBox { Text = get().ToString(), Width = 64, HorizontalContentAlignment = HorizontalAlignment.Center };
        tb.LostFocus += (_, _) =>
        {
            if (int.TryParse(tb.Text, out var v)) { set(v); _e.SaveSettings(); }
            tb.Text = get().ToString();
        };
        return tb;
    }

    void RebuildTriggers()
    {
        _triggerPanel.Children.Clear();
        foreach (var t in _e.S.Triggers.ToList())
        {
            var trig = t;
            var en = new CheckBox { IsChecked = t.Enabled };
            en.IsCheckedChanged += (_, _) => { trig.Enabled = en.IsChecked == true; _e.SaveSettings(); };
            var type = new ComboBox { ItemsSource = new[] { "Programm läuft", "Fenstertitel enthält", "Aktivität am PC" }, SelectedIndex = (int)t.Type, Width = 180 };
            var pat = new TextBox { Text = t.Pattern, Width = 260, IsEnabled = t.Type != TriggerType.Aktivitaet };
            type.SelectionChanged += (_, _) => { trig.Type = (TriggerType)type.SelectedIndex; pat.IsEnabled = trig.Type != TriggerType.Aktivitaet; _e.SaveSettings(); };
            pat.LostFocus += (_, _) => { trig.Pattern = (pat.Text ?? "").Trim(); _e.SaveSettings(); };
            var del = new Button { Content = "✕" };
            del.Click += (_, _) => { _e.S.Triggers.Remove(trig); _e.SaveSettings(); RebuildTriggers(); };
            _triggerPanel.Children.Add(Row(en, type, pat, del));
        }
    }

    void ShowDiagnostics()
    {
        var procs = Win32.ProcessNames().OrderBy(x => x).ToList();
        var titles = Win32.WindowTitles().Distinct().OrderBy(x => x).ToList();
        var hit = Engine.FirstMatch(_e.S.Triggers.Where(t => t.Enabled).ToList(), Win32.IdleSeconds());
        var sb = new StringBuilder();
        sb.AppendLine("Trifft gerade zu: " + (hit?.Describe() ?? "– keiner –"));
        sb.AppendLine();
        sb.AppendLine("Sichtbare Fenstertitel:");
        foreach (var t in titles) sb.AppendLine("  " + t);
        sb.AppendLine();
        sb.AppendLine("Laufende Programme:");
        sb.AppendLine("  " + string.Join(", ", procs));
        _diag.Text = sb.ToString();
        _diag.IsVisible = true;
    }

    void UpdateHolidayInfo()
    {
        var today = Engine.Today;
        var next = Calc.Holidays(today.Year, _e.S).Concat(Calc.Holidays(today.Year + 1, _e.S))
            .Where(h => h.Key >= today).OrderBy(h => h.Key).Take(6)
            .Select(h => $"{h.Key:dd.MM.yyyy} {h.Value}");
        _holidayInfo.Text = $"Importierte Tage: {_e.S.ImportedDays.Count}. Nächste freie Tage: " + string.Join(" · ", next);
    }

    async Task ImportIcsAsync()
    {
        var res = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "ICS-Datei wählen", AllowMultiple = true,
            FileTypeFilter = new[] { new FilePickerFileType("Kalender (ICS)") { Patterns = new[] { "*.ics" } } },
        });
        int added = 0;
        foreach (var f in res)
        {
            if (f.TryGetLocalPath() is not { } p) continue;
            foreach (var d in Calc.ParseIcs(await File.ReadAllTextAsync(p)))
            {
                if (_e.S.ImportedDays.Any(x => x.Date == d.Date)) continue;
                _e.S.ImportedDays.Add(d);
                added++;
            }
        }
        _e.S.ImportedDays.Sort((a, b) => a.Date.CompareTo(b.Date));
        _e.SaveSettings();
        UpdateHolidayInfo();
        Refresh();
        if (res.Count > 0)
            new Popup("ICS-Import", $"{added} freie Tage übernommen.", new (string, Action)[] { ("OK", () => { }) }, null, 15).Show();
    }

    async Task ExportSettingsAsync()
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Einstellungen exportieren", SuggestedFileName = "Zeitkonto-Einstellungen.json",
            FileTypeChoices = new[] { new FilePickerFileType("Einstellungen") { Patterns = new[] { "*.json" } } },
        });
        if (file?.TryGetLocalPath() is { } p) await File.WriteAllTextAsync(p, Store.ExportSettings(_e.S));
    }

    async Task ImportSettingsAsync()
    {
        var res = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Einstellungen importieren",
            FileTypeFilter = new[] { new FilePickerFileType("Einstellungen") { Patterns = new[] { "*.json" } } },
        });
        if (res.Count == 0 || res[0].TryGetLocalPath() is not { } p) return;
        try
        {
            var s = Store.ImportSettings(await File.ReadAllTextAsync(p));
            if (s == null) return;
            _e.ReplaceSettings(s);
            // Oberfläche mit neuen Werten neu aufbauen
            var tabs = (TabControl)Content!;
            ((TabItem)tabs.Items[2]!).Content = Scroll(BuildSettings());
            _favKey = "";
            Refresh();
        }
        catch (Exception ex)
        {
            new Popup("Import fehlgeschlagen", ex.Message, new (string, Action)[] { ("OK", () => { }) }).Show();
        }
    }

    static void OpenPath(string p)
    {
        try { Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); } catch { }
    }

    // =================================================================== Aktualisieren

    void Refresh()
    {
        if (!IsVisible) { RebuildFavorites(); return; }
        var s = _e.S;
        var today = Engine.Today;
        var day = _e.Find(today);
        var soll = Calc.SollMinutes(today, s);
        var net = _e.Net(day);
        var credit = Calc.CreditMinutes(day, soll);
        var running = _e.IsRunning;

        _todayBig.Text = $"Heute: {Calc.Hm(net)} h" + (credit > 0 ? $"  (+{Calc.Hm(credit)} {day!.Absence})" : "");
        _todayBar.Value = soll > 0 ? Math.Min(1, (net + credit) / (double)soll) : 0;
        var parts = new List<string>();
        var hol = Calc.HolidayName(today, s);
        if (hol != null) parts.Add("🎉 " + hol);
        if (day?.Start != null)
        {
            parts.Add($"Kommen {Calc.Clock(day.Start)}" + (day.StartReason != null ? $" ({day.StartReason})" : ""));
            if (day.End != null) parts.Add($"Gehen {Calc.Clock(day.End)}");
            var b = Calc.BruttoMinutes(day, _e.LiveEnd());
            var p = Calc.PauseMinutes(b, day, s);
            parts.Add($"Pause {p} min" + (day.PauseOverride != null ? " (manuell)" : ""));
        }
        parts.Add("Soll " + Calc.Hm(soll));
        var rest = soll - net - credit;
        if (rest > 0)
        {
            parts.Add("noch " + Calc.Hm(rest));
            if (running && !_e.IsIdle)
            {
                // Ende schätzen, inkl. evtl. noch fälliger Pause
                var brutto = day!.Start != null ? Calc.BruttoMinutes(day, DateTime.Now) : 0;
                int extra = rest;
                while (Calc.NetMinutes(new DayRecord { Date = today, Start = day.Start, End = day.Start + TimeSpan.FromMinutes(brutto + extra), PauseOverride = day.PauseOverride }, s) + credit < soll && extra < 600) extra++;
                parts.Add("Soll erreicht ca. " + DateTime.Now.AddMinutes(extra).ToString("HH:mm"));
            }
        }
        else if (soll > 0) parts.Add("Soll erreicht ✓ (" + Calc.Hm(-rest, true) + ")");
        if (net > 600) parts.Add("⚠ über 10 h (Arbeitszeitgesetz)");
        _todayDetail.Text = string.Join("  ·  ", parts);

        _idleText.IsVisible = running && _e.IsIdle;
        if (_idleText.IsVisible)
            _idleText.Text = $"Inaktiv seit {day?.LastActivity:HH:mm} – gezählt wird bis zur letzten Aktivität. Bei Rückkehr läuft die Zeit normal weiter.";

        _startBtn.Content = day?.End != null ? "▶  Weiter arbeiten" : "▶  Arbeitstag starten";
        _startBtn.IsEnabled = !running;
        _endBtn.IsEnabled = running;

        var monday = Calc.Monday(today);
        var week = _e.Week(monday);
        _weekText.Text = $"KW {Calc.IsoWeek(today)}: {Calc.Hm(week.Ist)} von {Calc.Hm(week.Soll)} h  ·  noch {Calc.Hm(Math.Max(0, week.Soll - week.Ist))} h";
        _weekBar.Value = week.Soll > 0 ? Math.Min(1, week.Ist / (double)week.Soll) : 0;
        var saldo = _e.SaldoUntilYesterday();
        var todayDiff = (day?.Start != null || credit > 0) ? net + credit - soll : 0;
        _saldoText.Text = $"Gleitzeitsaldo bis gestern: {Calc.Hm(saldo, true)} h  ·  inkl. heute: {Calc.Hm(saldo + todayDiff, true)} h";

        _topicText.Text = _e.Phase switch
        {
            Phase.Focus => $"▶ {_e.Topic}  ·  Pomodoro noch {_e.PhaseRemaining():m\\:ss}",
            Phase.Break => $"☕ Pause  ·  noch {_e.PhaseRemaining():m\\:ss}  (danach: {_e.Topic})",
            Phase.Prompt => $"🔔 {_e.Topic} – bitte bestätigen (noch {_e.PhaseRemaining():m\\:ss})",
            _ => running ? "Kein Thema – allgemeine Arbeitszeit" : "Kein Thema",
        };
        _stopTopicBtn.IsVisible = _e.Phase != Phase.Idle;
        RebuildFavorites();

        var tm = _e.TopicMinutes(today, today);
        var general = Math.Max(0, net - tm.Values.Sum());
        _todayTopics.Text = "Heute: " + string.Join("  ·  ",
            tm.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {Calc.Hm(x.Value)}")
              .Append($"Allgemein {Calc.Hm(general)}"));

        RefreshWeek();
    }

    void RefreshWeek()
    {
        var s = _e.S;
        _weekTitle.Text = $"KW {Calc.IsoWeek(_weekMonday)}  ·  {_weekMonday:dd.MM.} – {_weekMonday.AddDays(6):dd.MM.yyyy}";
        foreach (var r in _rows)
        {
            var d = _e.Find(r.Date);
            var soll = Calc.SollMinutes(r.Date, s);
            var ist = _e.Ist(r.Date);
            var hol = Calc.HolidayName(r.Date, s);
            r.Day.Text = r.Date.ToString("ddd dd.MM.", Calc.De) + (hol != null ? "  " + hol : "");
            r.Day.FontWeight = r.Date == Engine.Today ? FontWeight.Bold : FontWeight.Normal;
            r.Day.Opacity = soll == 0 && d?.Start == null ? 0.5 : 1;
            LoadRow(r, false);
            r.Warn.Text = d?.EndAuto == true ? "⚠" : "";
            r.Net.Text = d?.Start != null ? Calc.Hm(_e.Net(d)) : "";
            r.Soll.Text = soll > 0 ? Calc.Hm(soll) : "";
            bool relevant = r.Date <= Engine.Today && (soll > 0 || d?.Start != null);
            r.Diff.Text = relevant ? Calc.Hm(ist - soll, true) : "";
            r.Diff.Foreground = ist - soll < 0 ? Brushes.IndianRed : Brushes.SeaGreen;
        }
        var w = _e.Week(_weekMonday);
        _weekSum.Text = $"Woche: {Calc.Hm(w.Ist)} von {Calc.Hm(w.Soll)} h  ·  Differenz {Calc.Hm(w.Ist - w.Soll, true)} h";

        var tm = _e.TopicMinutes(_weekMonday, _weekMonday.AddDays(6));
        int net = 0;
        for (int i = 0; i < 7; i++) net += _e.Net(_e.Find(_weekMonday.AddDays(i)));
        var list = tm.OrderByDescending(x => x.Value).Select(x => (x.Key, x.Value)).ToList();
        list.Add(("Allgemein (ohne Thema)", Math.Max(0, net - tm.Values.Sum())));
        var key = string.Join("|", list.Select(x => x.Key + x.Item2));
        if ((string?)_weekTopics.Tag == key) return;
        _weekTopics.Tag = key;
        _weekTopics.Children.Clear();
        var max = Math.Max(1, list.Max(x => x.Item2));
        foreach (var (topic, min) in list)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("220,70,*") };
            g.Children.Add(new TextBlock { Text = topic, TextTrimming = TextTrimming.CharacterEllipsis });
            var v = new TextBlock { Text = Calc.Hm(min) + " h", HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 10, 0) };
            Grid.SetColumn(v, 1);
            g.Children.Add(v);
            var bar = new Border
            {
                Height = 12, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left,
                Background = new SolidColorBrush(topic.StartsWith("Allgemein") ? Color.Parse("#9E9E9E") : Color.Parse("#E65100")),
                Width = Math.Max(2, 400.0 * min / max), VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(bar, 2);
            g.Children.Add(bar);
            _weekTopics.Children.Add(g);
        }
    }
}
