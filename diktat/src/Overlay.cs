using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Diktat;

/// <summary>
/// Kleines, immer sichtbares Mikrofon-Symbol. Nimmt beim Anklicken nicht den Fokus,
/// damit der Text im zuvor aktiven Programm landet. Verschiebbar mit gedrückter Maustaste.
/// </summary>
public sealed class Overlay : Window
{
    readonly Controller _c;
    readonly Border _pill;
    readonly TextBlock _icon, _label;
    readonly Border _level;
    readonly ScaleTransform _scale = new(1, 1);
    Point? _dragStart;
    PixelPoint _winStart;
    bool _dragged;

    public Overlay(Controller c)
    {
        _c = c;
        SystemDecorations = SystemDecorations.None;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        CanResize = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        Background = Brushes.Transparent;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        Title = "Diktat";

        _icon = new TextBlock { Text = "🎤", FontSize = 20, VerticalAlignment = VerticalAlignment.Center };
        _label = new TextBlock { Text = "Bereit", FontSize = 15, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        _level = new Border { Height = 6, Width = 0, CornerRadius = new CornerRadius(3), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left };
        var levelTrack = new Border { Height = 6, Width = 90, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)), Child = _level, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        _pill = new Border
        {
            CornerRadius = new CornerRadius(22),
            Padding = new Thickness(14, 8),
            BorderThickness = new Thickness(2),
            BorderBrush = Brushes.White,
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { _icon, _label, levelTrack } },
            Cursor = new Cursor(StandardCursorType.Hand),
        };
        ToolTip.SetTip(_pill, "Klicken: Diktat starten/stoppen · Ziehen: verschieben · Balken hell = Sprache erkannt");
        Content = new LayoutTransformControl { LayoutTransform = _scale, Child = _pill };

        _pill.PointerPressed += (_, e) => { _dragStart = e.GetPosition(this); _winStart = Position; _dragged = false; e.Pointer.Capture(_pill); };
        _pill.PointerMoved += (_, e) =>
        {
            if (_dragStart is not { } st) return;
            var p = e.GetPosition(this);
            var d = p - st;
            if (Math.Abs(d.X) + Math.Abs(d.Y) > 4) _dragged = true;
            if (_dragged) Position = new PixelPoint(_winStart.X + (int)(d.X * RenderScaling), _winStart.Y + (int)(d.Y * RenderScaling));
            _winStart = _dragged ? Position : _winStart;
        };
        _pill.PointerReleased += (_, e) =>
        {
            e.Pointer.Capture(null);
            _dragStart = null;
            if (_dragged)
            {
                _c.S.OverlayX = Position.X; _c.S.OverlayY = Position.Y; _c.S.Save();
            }
            else Task.Run(_c.Toggle);
        };

        Opened += (_, _) =>
        {
            if (TryGetPlatformHandle()?.Handle is { } h && OperatingSystem.IsWindows()) Win32.MakeNoActivate(h);
            PlaceInitially();
        };
        c.Changed += () => Dispatcher.UIThread.Post(Refresh);
        c.LevelChanged += (l, speech) => Dispatcher.UIThread.Post(() =>
        {
            // hell = als Sprache erkannt, blass = Geräusch/Stille
            _level.Width = 90 * Math.Clamp(l, 0, 1);
            _level.Background = speech ? Brushes.White : new SolidColorBrush(Color.FromArgb(110, 255, 255, 255));
        });
        Refresh();
    }

    void PlaceInitially()
    {
        var scr = Screens.Primary?.WorkingArea ?? new PixelRect(0, 0, 1280, 800);
        if (_c.S.OverlayX >= 0 && _c.S.OverlayY >= 0 && Screens.All.Any(s => s.WorkingArea.Contains(new PixelPoint(_c.S.OverlayX + 10, _c.S.OverlayY + 10))))
            Position = new PixelPoint(_c.S.OverlayX, _c.S.OverlayY);
        else
            Position = new PixelPoint(scr.X + scr.Width / 2 - (int)(110 * RenderScaling), scr.Bottom - (int)(90 * RenderScaling));
    }

    public void Refresh()
    {
        _scale.ScaleX = _scale.ScaleY = Math.Clamp(_c.S.OverlayScale, 0.75, 3);
        var (color, icon, text) = _c.State switch
        {
            DictState.Hoert => (Color.Parse("#C62828"), "🔴", "Ich höre zu …"),
            DictState.Verarbeitet => (Color.Parse("#E65100"), "⏳", "Verarbeite …"),
            DictState.LaedtModell => (Color.Parse("#546E7A"), "⏳", "Lädt …"),
            DictState.KeinModell => (Color.Parse("#546E7A"), "⚠", "Kein Modell"),
            DictState.Fehler => (Color.Parse("#6A1B9A"), "⚠", "Fehler"),
            _ => (Color.Parse("#1565C0"), "🎤", "Bereit"),
        };
        _pill.Background = new SolidColorBrush(color);
        _icon.Text = icon;
        _label.Text = text;
        if (_c.State != DictState.Hoert) _level.Width = 0;
    }
}
