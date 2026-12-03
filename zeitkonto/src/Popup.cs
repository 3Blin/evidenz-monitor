using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Zeitkonto;

/// <summary>Kleines Hinweisfenster unten rechts (Erinnerung, Auto-Start, Info).</summary>
public class Popup : Window
{
    readonly TextBlock _sub = new() { TextWrapping = TextWrapping.Wrap, Opacity = 0.75, FontSize = 12 };
    DispatcherTimer? _timer;

    public Popup(string title, string text, IEnumerable<(string Label, Action Act)> buttons, Func<string>? subText = null, int autoCloseSeconds = 0)
    {
        Title = "Zeitkonto";
        Topmost = true;
        ShowActivated = false;
        ShowInTaskbar = false;
        CanResize = false;
        SystemDecorations = SystemDecorations.BorderOnly;
        SizeToContent = SizeToContent.WidthAndHeight;
        MaxWidth = 420;

        var btnPanel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        bool first = true;
        foreach (var (label, act) in buttons)
        {
            var b = new Button { Content = label, Margin = new Thickness(6, 0, 0, 0) };
            if (first) { b.Classes.Add("accent"); first = false; }
            b.Click += (_, _) => { act(); Close(); };
            btnPanel.Children.Add(b);
        }
        var close = new Button { Content = "✕", Padding = new Thickness(6, 0), Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, _) => Close();
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        head.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.Bold, FontSize = 15, TextWrapping = TextWrapping.Wrap });
        Grid.SetColumn(close, 1);
        head.Children.Add(close);

        Content = new Border
        {
            BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32")), BorderThickness = new Thickness(0, 4, 0, 0),
            Child = new StackPanel
            {
                Margin = new Thickness(16, 12), Spacing = 10, MinWidth = 300,
                Children = { head, new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }, _sub, btnPanel },
            },
        };

        if (subText != null || autoCloseSeconds > 0)
        {
            var until = DateTime.Now.AddSeconds(autoCloseSeconds);
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (_, _) =>
            {
                if (subText != null) _sub.Text = subText();
                if (autoCloseSeconds > 0 && DateTime.Now >= until) Close();
            };
            _timer.Start();
            if (subText != null) _sub.Text = subText();
        }
        _sub.IsVisible = subText != null;

        Opened += (_, _) => PlaceBottomRight();
        Closed += (_, _) => _timer?.Stop();
    }

    void PlaceBottomRight()
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen == null) return;
        var wa = screen.WorkingArea;
        var scale = screen.Scaling;
        Position = new PixelPoint(
            wa.Right - (int)(Bounds.Width * scale) - 16,
            wa.Bottom - (int)(Bounds.Height * scale) - 16);
    }
}
