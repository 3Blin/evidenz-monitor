using System.IO.Pipes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace Diktat;

public class App : Application
{
    public static string[] Args = Array.Empty<string>();
    public const string PipeName = "Diktat_Show";
    Controller _c = null!;
    MainWindow _window = null!;
    Overlay _overlay = null!;
    TrayIcon _tray = null!;
    NativeMenuItem _toggleItem = new("Diktat starten");
    Toast? _toast;
    DictState _iconState = (DictState)(-1);

    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var s = Settings.Load();
            _c = new Controller(s);
            _window = new MainWindow(_c, () => Exit(desktop));
            _overlay = new Overlay(_c);
            SetupTray(desktop);

            _c.Changed += () => Dispatcher.UIThread.Post(UpdateUi);
            _c.Message += m => Dispatcher.UIThread.Post(() =>
            {
                if (_window.IsVisible && _window.IsActive) return;
                _toast?.Close();
                _toast = new Toast(m, _overlay);
                _toast.Show();
            });

            UpdateUi();
            _ = ListenAsync();
            if (!Args.Contains("--minimized")) _window.Show();
        }
        base.OnFrameworkInitializationCompleted();
    }

    void UpdateUi()
    {
        if (_c.S.ShowOverlay && !_overlay.IsVisible) _overlay.Show();
        else if (!_c.S.ShowOverlay && _overlay.IsVisible) _overlay.Hide();
        _overlay.Refresh();
        _toggleItem.Header = _c.Listening ? "Diktat beenden" : "Diktat starten";
        _tray.ToolTipText = "Diktat – " + _c.State switch
        {
            DictState.Hoert => "hört zu",
            DictState.Verarbeitet => "verarbeitet",
            DictState.KeinModell => "kein Sprachmodell",
            DictState.LaedtModell => "lädt",
            DictState.Fehler => "Fehler",
            _ => "bereit (" + Keys.Name(_c.S.HotkeyModifiers, _c.S.HotkeyVk) + ")",
        };
        if (_iconState != _c.State)
        {
            _iconState = _c.State;
            _tray.Icon = MakeIcon(_c.State);
        }
    }

    void SetupTray(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var menu = new NativeMenu();
        _toggleItem.Click += (_, _) => Task.Run(_c.Toggle);
        var open = new NativeMenuItem("Fenster öffnen");
        open.Click += (_, _) => _window.ShowTab(0);
        var settings = new NativeMenuItem("Einstellungen");
        settings.Click += (_, _) => _window.ShowTab(1);
        var overlay = new NativeMenuItem("Mikrofon-Symbol ein/aus");
        overlay.Click += (_, _) => { _c.S.ShowOverlay = !_c.S.ShowOverlay; _c.S.Save(); UpdateUi(); };
        var quit = new NativeMenuItem("Beenden");
        quit.Click += (_, _) => Exit(desktop);
        menu.Items.Add(_toggleItem);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(open);
        menu.Items.Add(settings);
        menu.Items.Add(overlay);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(quit);
        _tray = new TrayIcon { Menu = menu, Icon = MakeIcon(DictState.Bereit), ToolTipText = "Diktat", IsVisible = true };
        _tray.Clicked += (_, _) => _window.ShowTab(0);
        TrayIcon.SetIcons(this, new TrayIcons { _tray });
        _window.Icon = MakeIcon(DictState.Bereit);
    }

    void Exit(IClassicDesktopStyleApplicationLifetime desktop)
    {
        _c.Stop();
        _c.Dispose();
        _tray.IsVisible = false;
        desktop.Shutdown();
    }

    public static WindowIcon MakeIcon(DictState state)
    {
        var color = state switch
        {
            DictState.Hoert => Color.Parse("#C62828"),
            DictState.Verarbeitet => Color.Parse("#E65100"),
            DictState.KeinModell or DictState.LaedtModell or DictState.Fehler => Color.Parse("#607D8B"),
            _ => Color.Parse("#1565C0"),
        };
        var rtb = new RenderTargetBitmap(new PixelSize(32, 32), new Vector(96, 96));
        using (var ctx = rtb.CreateDrawingContext())
        {
            var b = new SolidColorBrush(color);
            ctx.DrawEllipse(b, null, new Point(16, 16), 15, 15);
            var w = Brushes.White;
            ctx.DrawRectangle(w, null, new Rect(12.5, 6, 7, 13), 3.5);            // Mikrofon-Kapsel
            var pen = new Pen(w, 2);
            ctx.DrawLine(pen, new Point(9, 15), new Point(9, 17));
            ctx.DrawLine(pen, new Point(23, 15), new Point(23, 17));
            ctx.DrawLine(pen, new Point(9, 17), new Point(12, 21.5));
            ctx.DrawLine(pen, new Point(23, 17), new Point(20, 21.5));
            ctx.DrawLine(pen, new Point(12, 21.5), new Point(20, 21.5));
            ctx.DrawLine(pen, new Point(16, 22), new Point(16, 26));
        }
        var ms = new MemoryStream();
        rtb.Save(ms);
        ms.Position = 0;
        return new WindowIcon(ms);
    }

    // ---------------------------------------------------------------- Einzelinstanz

    async Task ListenAsync()
    {
        while (true)
        {
            try
            {
                using var server = new NamedPipeServerStream(PipeName + "_" + Environment.UserName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync();
                using var r = new StreamReader(server);
                await r.ReadToEndAsync();
                Dispatcher.UIThread.Post(() => _window.ShowTab(0));
            }
            catch { await Task.Delay(1000); }
        }
    }
}

/// <summary>Kurzer Hinweis neben dem Mikrofon-Symbol, der sich selbst schließt und keinen Fokus nimmt.</summary>
public sealed class Toast : Window
{
    public Toast(string text, Window anchor)
    {
        SystemDecorations = SystemDecorations.None;
        Topmost = true; ShowInTaskbar = false; ShowActivated = false; CanResize = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        Background = new SolidColorBrush(Color.Parse("#263238"));
        Content = new TextBlock { Text = text, Foreground = Brushes.White, FontSize = 15, TextWrapping = TextWrapping.Wrap, MaxWidth = 420, Margin = new Thickness(14, 10) };
        Opened += (_, _) =>
        {
            if (TryGetPlatformHandle()?.Handle is { } h && OperatingSystem.IsWindows()) Win32.MakeNoActivate(h);
            var scr = Screens.Primary?.WorkingArea ?? new PixelRect(0, 0, 1280, 800);
            var y = anchor.IsVisible ? anchor.Position.Y - (int)(70 * RenderScaling) : scr.Bottom - (int)(140 * RenderScaling);
            var x = anchor.IsVisible ? anchor.Position.X : scr.Right - (int)(460 * RenderScaling);
            Position = new PixelPoint(Math.Max(scr.X, x), Math.Max(scr.Y, y));
        };
        PointerPressed += (_, _) => Close();
        DispatcherTimer.RunOnce(Close, TimeSpan.FromSeconds(6));
    }
}

public static class Program
{
    static Mutex? _mutex;

    [STAThread]
    public static void Main(string[] args)
    {
        _mutex = new Mutex(true, "Local\\Diktat_" + Environment.UserName, out bool first);
        if (!first)
        {
            try
            {
                using var c = new NamedPipeClientStream(".", App.PipeName + "_" + Environment.UserName, PipeDirection.Out);
                c.Connect(3000);
                using var w = new StreamWriter(c);
                w.WriteLine("show");
            }
            catch { }
            return;
        }
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("Unbehandelter Fehler: " + e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => { Log.Write("Task-Fehler: " + e.Exception); e.SetObserved(); };
        App.Args = args;
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}
