using System.IO.Pipes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.Themes.Fluent;

namespace Zeitkonto;

public class App : Application
{
    public static string[] Args = Array.Empty<string>();
    Engine _engine = null!;
    MainWindow _window = null!;
    TrayIcon _tray = null!;
    Popup? _prompt;
    string _iconKey = "";
    NativeMenu _favMenu = new();
    NativeMenuItem _startItem = new(), _endItem = new();

    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            _engine = new Engine();
            _window = new MainWindow(_engine, () => Exit(desktop));
            SetupTray(desktop);

            _engine.PromptRequested += ShowPrompt;
            _engine.PromptClosed += () => { _prompt?.Close(); _prompt = null; };
            _engine.AutoStarted += day =>
            {
                var p = new Popup("Arbeitszeit läuft", $"Seit {Calc.Clock(day.Start)} – {day.StartReason}.",
                    new (string, Action)[] { ("OK", () => { }), ("Rückgängig", _engine.UndoAutoStart) }, null, 30);
                p.Show();
            };
            _engine.Info += msg => new Popup("Zeitkonto", msg, new (string, Action)[] { ("OK", () => { }) }, null, 60).Show();
            _engine.Changed += UpdateTray;

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (_, _) => _engine.Tick();
            timer.Start();

            _ = ListenAsync();
            if (!Args.Contains("--minimized")) _window.Show();
            _engine.Tick();
        }
        base.OnFrameworkInitializationCompleted();
    }

    void Exit(IClassicDesktopStyleApplicationLifetime desktop)
    {
        _engine.StopTopic();
        _engine.Save();
        _tray.IsVisible = false;
        desktop.Shutdown();
    }

    // ---------------------------------------------------------------- Erinnerung

    void ShowPrompt()
    {
        _prompt?.Close();
        var shownAt = DateTime.Now;
        var topic = _engine.Topic ?? "";
        string sub() => $"Ohne Antwort endet das Thema in {_engine.PhaseRemaining():m\\:ss} – die Zeit läuft dann als allgemeine Arbeitszeit weiter.";
        if (_engine.PromptKind == PromptKind.FocusDone)
        {
            var isLong = _engine.S.LongBreakEvery > 0 && _engine.PomodoroCount % _engine.S.LongBreakEvery == 0;
            var len = isLong ? _engine.S.LongBreakMinutes : _engine.S.ShortBreakMinutes;
            _prompt = new Popup($"🍅 {_engine.S.PomodoroMinutes} Minuten „{topic}“",
                $"Pomodoro Nr. {_engine.PomodoroCount} geschafft. Bist du noch bei diesem Thema?",
                new (string, Action)[]
                {
                    ("Weiter im Thema", () => _engine.ContinueTopic(shownAt)),
                    ($"{len} Min Pause", _engine.TakeBreak),
                    ("Thema beenden", _engine.StopTopic),
                }, sub);
        }
        else
        {
            _prompt = new Popup("☕ Pause vorbei", $"Weiter mit „{topic}“?",
                new (string, Action)[]
                {
                    ("Weiter im Thema", () => _engine.ContinueTopic(shownAt)),
                    ("Thema beenden", _engine.StopTopic),
                }, sub);
        }
        _prompt.Closed += (_, _) => _prompt = null;
        _prompt.Show();
    }

    // ---------------------------------------------------------------- Taskleiste

    void SetupTray(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var menu = new NativeMenu();
        var open = new NativeMenuItem("Öffnen");
        open.Click += (_, _) => ShowWindow();
        _startItem = new NativeMenuItem("▶ Arbeitstag starten");
        _startItem.Click += (_, _) => _engine.StartDay("manuell gestartet");
        _endItem = new NativeMenuItem("■ Feierabend");
        _endItem.Click += (_, _) => _engine.EndDay();
        var favs = new NativeMenuItem("Thema starten") { Menu = _favMenu };
        var stop = new NativeMenuItem("Thema beenden");
        stop.Click += (_, _) => _engine.StopTopic();
        var quit = new NativeMenuItem("Zeitkonto beenden");
        quit.Click += (_, _) => Exit(desktop);
        menu.Items.Add(open);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(_startItem);
        menu.Items.Add(_endItem);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(favs);
        menu.Items.Add(stop);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(quit);
        RebuildFavMenu();
        _engine.Changed += RebuildFavMenuIfNeeded;

        _tray = new TrayIcon { Menu = menu, ToolTipText = "Zeitkonto", Icon = MakeIcon(0, Colors.Gray) };
        _tray.Clicked += (_, _) => ShowWindow();
        TrayIcon.SetIcons(this, new TrayIcons { _tray });
    }

    string _favKey = "";
    void RebuildFavMenuIfNeeded()
    {
        var key = string.Join("|", _engine.S.Favorites);
        if (key != _favKey) RebuildFavMenu();
    }

    void RebuildFavMenu()
    {
        _favKey = string.Join("|", _engine.S.Favorites);
        _favMenu.Items.Clear();
        foreach (var f in _engine.S.Favorites)
        {
            var it = new NativeMenuItem(f);
            var name = f;
            it.Click += (_, _) => _engine.StartTopic(name);
            _favMenu.Items.Add(it);
        }
    }

    void ShowWindow()
    {
        _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    void UpdateTray()
    {
        var day = _engine.Find(Engine.Today);
        var net = _engine.Net(day);
        var soll = Calc.SollMinutes(Engine.Today, _engine.S);
        var running = _engine.IsRunning;
        _startItem.Header = day?.End != null ? "▶ Weiter arbeiten" : "▶ Arbeitstag starten";
        _startItem.IsEnabled = !running;
        _endItem.IsEnabled = running;

        var week = _engine.Week(Calc.Monday(Engine.Today));
        var tip = $"Heute {Calc.Hm(net)} / {Calc.Hm(soll)} h · Woche {Calc.Hm(week.Ist)} / {Calc.Hm(week.Soll)} h";
        if (_engine.Phase == Phase.Focus) tip += $"\n▶ {_engine.Topic} (noch {_engine.PhaseRemaining():m\\:ss})";
        else if (_engine.Phase == Phase.Break) tip += $"\n☕ Pause (noch {_engine.PhaseRemaining():m\\:ss})";
        if (!running) tip += day?.End != null ? "\nFeierabend" : "\nNicht gestartet";
        _tray.ToolTipText = tip;

        double progress = soll > 0 ? Math.Min(1, net / (double)soll) : (net > 0 ? 1 : 0);
        var color = !running ? Colors.Gray
            : _engine.Phase is Phase.Focus or Phase.Prompt ? Color.Parse("#E65100")
            : _engine.Phase == Phase.Break ? Color.Parse("#1565C0")
            : Color.Parse("#2E7D32");
        var key = $"{Math.Round(progress * 50)}|{color}";
        if (key == _iconKey) return;
        _iconKey = key;
        var icon = MakeIcon(progress, color);
        _tray.Icon = icon;
        _window.Icon = icon;
    }

    public static WindowIcon MakeIcon(double progress, Color color)
    {
        var rtb = new RenderTargetBitmap(new PixelSize(32, 32), new Vector(96, 96));
        using (var ctx = rtb.CreateDrawingContext())
        {
            ctx.DrawEllipse(new SolidColorBrush(Color.FromRgb(250, 250, 250)), new Pen(new SolidColorBrush(Color.FromRgb(120, 120, 120)), 2),
                new Point(16, 16), 14, 14);
            if (progress >= 0.999)
                ctx.DrawEllipse(null, new Pen(new SolidColorBrush(color), 6), new Point(16, 16), 10, 10);
            else if (progress > 0.01)
            {
                var geo = new StreamGeometry();
                using (var g = geo.Open())
                {
                    double a = progress * 2 * Math.PI, r = 10;
                    g.BeginFigure(new Point(16, 6), false);
                    g.ArcTo(new Point(16 + r * Math.Sin(a), 16 - r * Math.Cos(a)), new Size(r, r), 0, progress > 0.5, SweepDirection.Clockwise);
                    g.EndFigure(false);
                }
                ctx.DrawGeometry(null, new Pen(new SolidColorBrush(color), 6), geo);
            }
            ctx.DrawEllipse(new SolidColorBrush(color), null, new Point(16, 16), 3.5, 3.5);
        }
        using var ms = new MemoryStream();
        rtb.Save(ms);
        ms.Position = 0;
        return new WindowIcon(ms);
    }

    // ---------------------------------------------------------------- Einzelinstanz

    public static string PipeName => "Zeitkonto_" + Environment.UserName;

    async Task ListenAsync()
    {
        while (true)
        {
            try
            {
                using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync();
                using var r = new StreamReader(server);
                await r.ReadToEndAsync();
                Dispatcher.UIThread.Post(ShowWindow);
            }
            catch { await Task.Delay(500); }
        }
    }
}

static class Program
{
    static Mutex? _mutex;

    [STAThread]
    public static void Main(string[] args)
    {
        _mutex = new Mutex(true, "Local\\Zeitkonto_" + Environment.UserName, out bool first);
        if (!first)
        {
            try
            {
                using var c = new NamedPipeClientStream(".", App.PipeName, PipeDirection.Out);
                c.Connect(3000);
                using var w = new StreamWriter(c);
                w.WriteLine("show");
            }
            catch { }
            return;
        }
        if (OperatingSystem.IsWindows()) Win32.MigrateAutostart();
        App.Args = args;
        AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace().StartWithClassicDesktopLifetime(args);
    }
}
