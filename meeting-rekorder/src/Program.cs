using System.IO.Pipes;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace MeetingRekorder;

public class App : Application
{
    public static string[] StartArgs = Array.Empty<string>();

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Default;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow(StartArgs);
        base.OnFrameworkInitializationCompleted();
    }
}

public static class SingleInstance
{
    public static string PipeName => "MeetingRekorder_" + Environment.UserName;

    /// <summary>Übergibt Dateien an die bereits laufende Instanz.</summary>
    public static bool TrySend(string[] lines)
    {
        try
        {
            using var c = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            c.Connect(3000);
            using var w = new StreamWriter(c);
            foreach (var l in lines) w.WriteLine(l);
            w.Flush();
            return true;
        }
        catch { return false; }
    }

    public static async Task ListenAsync(Action<string> onLine)
    {
        while (true)
        {
            try
            {
                using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync();
                using var r = new StreamReader(server);
                string? line;
                while ((line = await r.ReadLineAsync()) != null) onLine(line);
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
        _mutex = new Mutex(true, "Local\\MeetingRekorder_" + Environment.UserName, out bool first);
        if (!first)
        {
            SingleInstance.TrySend(args.Length > 0 ? args : new[] { "--show" });
            return;
        }
        App.StartArgs = args;
        AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace()
            .StartWithClassicDesktopLifetime(args);
    }
}
