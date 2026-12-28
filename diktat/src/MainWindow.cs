using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace Diktat;

public sealed class MainWindow : Window
{
    readonly Controller _c;
    readonly Action _exit;
    readonly ScaleTransform _uiScale = new(1, 1);
    readonly TabControl _tabs = new();
    readonly ObservableCollection<HistoryItem> _history = new();

    // Diktat-Reiter
    readonly TextBlock _stateText = new() { FontSize = 26, FontWeight = FontWeight.Bold };
    readonly TextBlock _stateSub = new() { FontSize = 15, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DimGray };
    readonly Button _bigButton = new() { FontSize = 22, Padding = new Thickness(30, 16), Margin = new Thickness(0, 12, 0, 0) };
    readonly StackPanel _historyPanel = new() { Spacing = 8 };
    readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DarkRed, FontSize = 14 };

    // Einstellungs-Entwurf
    Settings _d = null!;
    readonly ContentControl _settingsHost = new();
    readonly ContentControl _listsHost = new();

    public MainWindow(Controller c, Action exit)
    {
        _c = c;
        _exit = exit;
        Title = "Diktat";
        Width = 960; Height = 760;
        MinWidth = 640; MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _tabs.Items.Add(new TabItem { Header = "Diktat", Content = Scroll(BuildDictTab()) });
        _tabs.Items.Add(new TabItem { Header = "Einstellungen", Content = Scroll(_settingsHost) });
        _tabs.Items.Add(new TabItem { Header = "Wörterbuch & Bausteine", Content = Scroll(_listsHost) });
        _tabs.Items.Add(new TabItem { Header = "Befehle & Hilfe", Content = Scroll(BuildHelpTab()) });
        Content = new LayoutTransformControl { LayoutTransform = _uiScale, Child = _tabs };

        LoadDraft();
        var tab = Environment.GetEnvironmentVariable("DIKTAT_TAB");
        if (int.TryParse(tab, out var ti)) _tabs.SelectedIndex = ti;

        c.Changed += () => Dispatcher.UIThread.Post(RefreshState);
        c.Inserted += h => Dispatcher.UIThread.Post(() => AddHistory(h));
        c.Message += m => Dispatcher.UIThread.Post(() => _message.Text = $"{DateTime.Now:HH:mm}  {m}");
        Closing += (_, e) => { e.Cancel = true; Hide(); };
        RefreshState();
        ApplyUiScale();
    }

    static ScrollViewer Scroll(Control c) => new()
    {
        Content = new Border { Padding = new Thickness(24, 16), Child = c },
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
    };

    void ApplyUiScale() => _uiScale.ScaleX = _uiScale.ScaleY = Math.Clamp(_c.S.UiScale, 0.8, 2.5);

    public void ShowTab(int i) { _tabs.SelectedIndex = i; Show(); Activate(); }

    // ================================================================= Diktat

    Control BuildDictTab()
    {
        _bigButton.Click += (_, _) => Task.Run(_c.Toggle);
        var test = new Button { Content = "Testtext in 3 Sekunden einfügen", Margin = new Thickness(0, 12, 12, 0) };
        test.Click += async (_, _) => await CountdownThen(test, "Testtext in 3 Sekunden einfügen", () => _c.InsertTest());
        var clear = new Button { Content = "Verlauf leeren", Margin = new Thickness(0, 12, 0, 0) };
        clear.Click += (_, _) => { _history.Clear(); _historyPanel.Children.Clear(); };

        return new StackPanel
        {
            Spacing = 6,
            Children =
            {
                _stateText, _stateSub, _bigButton, _message,
                new TextBlock
                {
                    Text = "So geht’s: Cursor in LibreOffice, Citrix, Browser o. Ä. setzen, Tastenkürzel drücken und sprechen. " +
                           "Nach jeder kurzen Sprechpause erscheint der Text. Der Knopf oben und das Mikrofon-Symbol funktionieren genauso – " +
                           "der Text geht an das Programm, das zuletzt aktiv war.",
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 0), FontSize = 14,
                },
                new StackPanel { Orientation = Orientation.Horizontal, Children = { test, clear } },
                Header("Verlauf (nur in dieser Sitzung, wird nicht gespeichert)"),
                _historyPanel,
            },
        };
    }

    void RefreshState()
    {
        var hk = Keys.Name(_c.S.HotkeyModifiers, _c.S.HotkeyVk);
        (_stateText.Text, _stateText.Foreground) = _c.State switch
        {
            DictState.Hoert => ("🔴 Ich höre zu …", Brushes.DarkRed),
            DictState.Verarbeitet => ("⏳ Verarbeite …", Brushes.DarkOrange),
            DictState.LaedtModell => ("⏳ Sprachmodell wird geladen …", Brushes.SlateGray),
            DictState.KeinModell => ("⚠ Kein Sprachmodell", Brushes.SlateGray),
            DictState.Fehler => ("⚠ Fehler", Brushes.Purple),
            _ => ("🎤 Bereit", Brushes.SteelBlue),
        };
        _stateSub.Text = (_c.Status.Length > 0 ? _c.Status + "\n" : "") +
                         $"Erkennung: {_c.EngineName} · Tastenkürzel: {hk} ({ModeText(_c.S.HotkeyMode)})" +
                         (_c.HotkeyError != null ? "\n⚠ " + _c.HotkeyError + " Bitte ein anderes Kürzel wählen." : "");
        _bigButton.Content = _c.Listening ? "■  Diktat beenden" : "🎤  Diktat starten";
    }

    static string ModeText(HotkeyMode m) => m switch
    {
        HotkeyMode.Halten => "halten zum Sprechen",
        HotkeyMode.Umschalten => "drücken = an/aus",
        _ => "kurz drücken = an/aus, halten = sprechen solange gedrückt",
    };

    void AddHistory(HistoryItem h)
    {
        _history.Insert(0, h);
        var box = new TextBox { Text = h.Text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, FontSize = 14 };
        var again = new Button { Content = "Erneut einfügen" };
        again.Click += async (_, _) => await CountdownThen(again, "Erneut einfügen", () => _c.InsertHistory(h.Text));
        var copy = new Button { Content = "Kopieren" };
        copy.Click += async (_, _) => { if (Clipboard != null) await Clipboard.SetTextAsync(h.Text); };
        var toVocab = new Button { Content = "Markiertes ins Wörterbuch" };
        ToolTip.SetTip(toVocab, "Ein falsch erkanntes Wort im Text oben markieren und korrekt eintippen – dann hier klicken.");
        toVocab.Click += (_, _) =>
        {
            var w = (box.SelectedText ?? "").Trim();
            if (w.Length == 0) { _message.Text = "Bitte zuerst ein Wort im Verlaufstext markieren."; return; }
            if (!_c.S.Vocabulary.Contains(w)) { _c.S.Vocabulary.Add(w); _c.S.Save(); LoadDraft(); }
            _message.Text = $"„{w}“ ist jetzt im Wörterbuch.";
        };
        box.IsReadOnly = false; // erlaubt Korrigieren vor „Markiertes ins Wörterbuch“
        var item = new Border
        {
            BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(10),
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock { Text = $"{h.Time:HH:mm:ss} → {(h.Target.Length > 0 ? h.Target : "?")}", Foreground = Brushes.Gray, FontSize = 12 },
                    box,
                    new WrapPanel { Children = { Spaced(again), Spaced(copy), Spaced(toVocab) } },
                },
            },
        };
        _historyPanel.Children.Insert(0, item);
        while (_historyPanel.Children.Count > 50) _historyPanel.Children.RemoveAt(_historyPanel.Children.Count - 1);
    }

    static Control Spaced(Control c) { c.Margin = new Thickness(0, 0, 8, 0); return c; }

    /// <summary>Kurz warten, damit man in das Zielprogramm klicken kann.</summary>
    static async Task CountdownThen(Button b, string label, Action action)
    {
        for (int i = 3; i > 0; i--)
        {
            b.Content = $"Bitte ins Zielprogramm klicken … {i}";
            await Task.Delay(1000);
        }
        b.Content = label;
        await Task.Run(action);
    }

    // ================================================================= Einstellungen

    void LoadDraft()
    {
        _d = Settings.Import(_c.S.Export()) ?? new Settings();
        _d.Shared = _c.S.Shared;
        _settingsHost.Content = BuildSettings();
        _listsHost.Content = BuildLists();
    }

    void Save()
    {
        _c.Apply(_d);
        if (OperatingSystem.IsWindows()) Win32.SetAutostart(_autostart?.IsChecked == true);
        _d.LoadShared();
        ApplyUiScale();
        LoadDraft();
        _message.Text = "Einstellungen gespeichert.";
        RefreshState();
    }

    CheckBox? _autostart;

    Control BuildSettings()
    {
        var p = new StackPanel { Spacing = 6 };

        // ---- Bedienung
        p.Children.Add(Header("Bedienung"));
        var hkText = new TextBlock { Text = Keys.Name(_d.HotkeyModifiers, _d.HotkeyVk), FontSize = 16, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        var capture = new Button { Content = "Neue Taste drücken …" };
        capture.Click += (_, _) =>
        {
            capture.Content = "Jetzt die gewünschte Taste/Kombination drücken (Esc = abbrechen)";
            _c.SuspendHotkey();
            EventHandler<KeyEventArgs>? h = null;
            h = (_, e) =>
            {
                if (e.Key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
                e.Handled = true;
                KeyDown -= h;
                capture.Content = "Neue Taste drücken …";
                if (e.Key != Key.Escape && Keys.ToVk(e.Key) is { } vk)
                {
                    _d.HotkeyVk = vk; _d.HotkeyModifiers = Keys.ToMods(e.KeyModifiers);
                    hkText.Text = Keys.Name(_d.HotkeyModifiers, _d.HotkeyVk);
                }
                _c.ResumeHotkey();
            };
            KeyDown += h;
        };
        var presets = new ComboBox { ItemsSource = Keys.Presets.Select(x => x.Name).ToList(), PlaceholderText = "oder Vorschlag wählen", MinWidth = 260, Margin = new Thickness(12, 0, 0, 0) };
        presets.SelectionChanged += (_, _) =>
        {
            if (presets.SelectedIndex < 0) return;
            var pr = Keys.Presets[presets.SelectedIndex];
            _d.HotkeyModifiers = pr.Mods; _d.HotkeyVk = pr.Vk;
            hkText.Text = Keys.Name(pr.Mods, pr.Vk);
        };
        p.Children.Add(Row("Tastenkürzel", new WrapPanel { Children = { hkText, capture, presets } }));
        p.Children.Add(Row("Verhalten", Combo(new[] { "Automatisch: kurz drücken = an/aus, halten = sprechen solange gedrückt", "Halten: nur sprechen, solange die Taste gedrückt ist", "Umschalten: einmal drücken = an, nochmal = aus" },
            (int)_d.HotkeyMode, i => _d.HotkeyMode = (HotkeyMode)i)));
        p.Children.Add(Hint("Fußschalter oder Sondertasten, die eine Taste wie F13 oder Pause senden, funktionieren ebenso. " +
                            "In Citrix-Vollbild kann die Workspace App Tastenkombinationen abfangen – dann eine einfache Taste wie Pause oder F13 nehmen oder das Mikrofon-Symbol anklicken."));

        // ---- Mikrofon
        p.Children.Add(Header("Mikrofon"));
        var devs = new List<string> { "Windows-Standard" };
        try { devs.AddRange(Recorder.Devices()); } catch { }
        var devIdx = _d.MicName.Length > 0 ? devs.IndexOf(_d.MicName) : 0;
        p.Children.Add(Row("Gerät", Combo(devs.ToArray(), Math.Max(0, devIdx), i =>
        {
            _d.MicDevice = i - 1;
            _d.MicName = i == 0 ? "" : devs[i];
        })));
        p.Children.Add(Row("Empfindlichkeit", SliderRow(1, 5, _d.Sensitivity, 1, v => _d.Sensitivity = (int)v,
            v => new[] { "", "1 – laute Umgebung", "2", "3 – normal", "4", "5 – sehr leises Sprechen" }[(int)v])));
        p.Children.Add(Row("Verstärkung", SliderRow(0.5, 4, _d.Gain, 0.25, v => _d.Gain = v, v => $"{v:0.00}×")));
        p.Children.Add(Hint("Bei leisem Sprechen Empfindlichkeit und Verstärkung erhöhen. Wird Rauschen als Text erkannt, Empfindlichkeit senken."));

        // ---- Erkennung
        p.Children.Add(Header("Spracherkennung"));
        var engineInfo = new StackPanel { Spacing = 6 };
        void BuildEngineInfo()
        {
            engineInfo.Children.Clear();
            switch (_d.Engine)
            {
                case EngineKind.Parakeet:
                    var dir = Settings.FindParakeet();
                    engineInfo.Children.Add(Hint(dir != null ? "✔ Parakeet-Modell vorhanden: " + dir
                        : "Parakeet-Modell fehlt (ca. 640 MB). Herunterladen oder von der IT in den Ordner „modelle\\" + Settings.ParakeetFolder + "“ neben der Exe legen lassen."));
                    if (dir == null) engineInfo.Children.Add(DownloadButton("Parakeet-Modell herunterladen", (prog, ct) => ModelDownloader.DownloadParakeetAsync(_d.ModelSource.Trim(), prog, ct), BuildEngineInfo));
                    engineInfo.Children.Add(Hint("Parakeet erkennt die Sprache selbst und setzt Satzzeichen und Großschreibung. Sehr schnell auf normalen Prozessoren. Das Wörterbuch wird hier nur über die Ersetzungen berücksichtigt."));
                    break;
                case EngineKind.Whisper:
                    var models = Settings.Models;
                    var mi = Array.FindIndex(models, m => m.Id == _d.Model);
                    engineInfo.Children.Add(Row("Modell", Combo(models.Select(m => $"{m.Label} ({m.SizeMb} MB)").ToArray(), Math.Max(0, mi), i => { _d.Model = models[i].Id; BuildEngineInfo(); })));
                    var path = _d.FindModel();
                    engineInfo.Children.Add(Hint(path != null ? "✔ Modelldatei: " + path : "Modelldatei fehlt."));
                    var sel = models.FirstOrDefault(m => m.Id == _d.Model) ?? models[2];
                    var choose = new Button { Content = "Eigene Modelldatei wählen …" };
                    choose.Click += async (_, _) =>
                    {
                        var f = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "ggml-Modell wählen", FileTypeFilter = new[] { new FilePickerFileType("Whisper-Modell") { Patterns = new[] { "*.bin" } } } });
                        if (f.Count > 0 && f[0].TryGetLocalPath() is { } lp) { _d.ModelPath = lp; BuildEngineInfo(); }
                    };
                    var row = new WrapPanel();
                    if (path == null) row.Children.Add(Spaced(DownloadButton($"„{sel.Id}“ herunterladen", (prog, ct) => ModelDownloader.DownloadAsync(sel, _d.ModelSource.Trim(), prog, ct), BuildEngineInfo)));
                    row.Children.Add(choose);
                    engineInfo.Children.Add(row);
                    engineInfo.Children.Add(Row("Sprache", Combo(new[] { "Deutsch", "Englisch", "Automatisch erkennen" },
                        _d.Language switch { "en" => 1, "auto" => 2, _ => 0 }, i => _d.Language = new[] { "de", "en", "auto" }[i])));
                    engineInfo.Children.Add(Check("Kurze Sätze beschleunigen (empfohlen)", _d.FastShortAudio, v => _d.FastShortAudio = v));
                    break;
                case EngineKind.Server:
                    engineInfo.Children.Add(Row("Server-Adresse", Text(_d.ServerUrl, v => _d.ServerUrl = v)));
                    engineInfo.Children.Add(Row("Modellname", Text(_d.ServerModel, v => _d.ServerModel = v)));
                    engineInfo.Children.Add(Row("Zugangsschlüssel", Text(_d.ServerApiKey, v => _d.ServerApiKey = v, password: true)));
                    var result = Hint("");
                    var testBtn = new Button { Content = "Verbindung testen" };
                    testBtn.Click += async (_, _) =>
                    {
                        result.Text = "Teste …";
                        try
                        {
                            using var e = new ServerEngine(_d.ServerUrl, _d.ServerApiKey, _d.ServerModel);
                            var sw = Stopwatch.StartNew();
                            await e.TranscribeAsync(new float[Recorder.Rate], "de", "", CancellationToken.None);
                            result.Text = $"✔ Server antwortet ({sw.ElapsedMilliseconds} ms).";
                        }
                        catch (Exception ex) { result.Text = "✖ " + ex.Message; }
                    };
                    engineInfo.Children.Add(testBtn);
                    engineInfo.Children.Add(result);
                    engineInfo.Children.Add(Hint("Für Thin Clients und Citrix-Sitzungen: Die Erkennung läuft auf einem Server im eigenen Netz (OpenAI-kompatible Schnittstelle, z. B. „speaches“ oder whisper.cpp-Server). " +
                                                 "Die Aufnahme wird dazu an diesen Server geschickt – nur mit Freigabe von IT und Datenschutz verwenden."));
                    break;
            }
        }
        p.Children.Add(Row("Modellquelle", Text(_d.ModelSource, v => _d.ModelSource = v)));
        p.Children.Add(Hint("Leer = öffentliche Quellen (Parakeet: GitHub, Whisper: Hugging Face). Für den Dienstbetrieb besser eine interne Ablage, z. B. \\\\server\\software\\Diktat\\modelle oder https://intranet/diktat/modelle. Jede Datei wird per Prüfsumme kontrolliert."));
        p.Children.Add(Row("Erkennung", Combo(new[] { "Parakeet V3 – lokal, schnell (empfohlen)", "Whisper – lokal, mit Wörterbuch-Unterstützung", "Server im eigenen Netz (für Thin Clients)" },
            (int)_d.Engine, i => { _d.Engine = (EngineKind)i; BuildEngineInfo(); })));
        BuildEngineInfo();
        p.Children.Add(engineInfo);
        p.Children.Add(Row("Prozessorkerne", SliderRow(0, Math.Max(2, Environment.ProcessorCount), _d.Threads, 1, v => _d.Threads = (int)v, v => v == 0 ? "automatisch" : $"{v:0}")));

        // ---- Text
        p.Children.Add(Header("Text"));
        p.Children.Add(Row("Pause bis Text erscheint", SliderRow(600, 3000, _d.PauseSplitMs, 100, v => _d.PauseSplitMs = (int)v, v => $"{v / 1000:0.0} s")));
        p.Children.Add(Check("Füllwörter entfernen (äh, ähm, hm)", _d.RemoveFillers, v => _d.RemoveFillers = v));
        p.Children.Add(Check("Sprachbefehle und Textbausteine („neuer Absatz“, „lösch das“, „Baustein …“)", _d.SpokenCommands, v => _d.SpokenCommands = v));
        p.Children.Add(Check("Satzzeichen ansagen („Komma“, „Punkt“, „Fragezeichen“) – sonst setzt die Erkennung sie selbst", _d.SpokenPunctuation, v => _d.SpokenPunctuation = v));
        p.Children.Add(Check("Leerzeichen zwischen aufeinanderfolgenden Diktaten automatisch einfügen", _d.AutoSpace, v => _d.AutoSpace = v));

        // ---- Einfügen
        p.Children.Add(Header("Einfügen in Programme"));
        p.Children.Add(Row("Standard", Combo(new[] { "Tippen (Zeichen für Zeichen, funktioniert fast überall)", "Einfügen über Zwischenablage (schneller bei langen Texten)" },
            (int)_d.DefaultInsert, i => _d.DefaultInsert = (InsertMode)i)));
        p.Children.Add(Row("Verzögerung je Zeichen", SliderRow(0, 20, _d.TypeDelayMs, 1, v => _d.TypeDelayMs = (int)v, v => $"{v:0} ms")));
        p.Children.Add(Hint("Abweichungen je Programm, eine Zeile pro Programm: Prozessname | Tippen oder Einfügen | Verzögerung in ms. " +
                            "Citrix Workspace heißt meist „wfica32“, Citrix im Browser ist z. B. „msedge“ oder „chrome“."));
        var profiles = new TextBox
        {
            AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, MinHeight = 90, FontFamily = new FontFamily("Consolas, monospace"),
            Text = string.Join("\n", _d.Profiles.Select(x => $"{x.Process} | {(x.Mode == InsertMode.Tippen ? "Tippen" : "Einfügen")} | {x.DelayMs}")),
        };
        profiles.TextChanged += (_, _) =>
        {
            _d.Profiles = (profiles.Text ?? "").Split('\n').Select(l => l.Split('|')).Where(a => a[0].Trim().Length > 0).Select(a => new AppProfile
            {
                Process = a[0].Trim(),
                Mode = a.Length > 1 && a[1].Trim().StartsWith("E", StringComparison.OrdinalIgnoreCase) ? InsertMode.Einfuegen : InsertMode.Tippen,
                DelayMs = a.Length > 2 && int.TryParse(a[2].Trim(), out var ms) ? ms : 0,
            }).ToList();
        };
        p.Children.Add(profiles);
        var which = new Button { Content = "Aktives Programm in 3 Sekunden ermitteln" };
        var whichResult = Hint("");
        which.Click += async (_, _) =>
        {
            for (int i = 3; i > 0; i--) { which.Content = $"Bitte ins Zielprogramm klicken … {i}"; await Task.Delay(1000); }
            which.Content = "Aktives Programm in 3 Sekunden ermitteln";
            if (!OperatingSystem.IsWindows()) return;
            var name = Win32.ProcessName(Win32.GetForegroundWindow());
            whichResult.Text = $"Aktives Programm: „{name}“";
            if (Clipboard != null) await Clipboard.SetTextAsync(name);
        };
        p.Children.Add(new WrapPanel { Children = { Spaced(which), whichResult } });

        // ---- Anzeige
        p.Children.Add(Header("Anzeige & Start"));
        p.Children.Add(Check("Mikrofon-Symbol immer im Vordergrund anzeigen", _d.ShowOverlay, v => _d.ShowOverlay = v));
        p.Children.Add(Row("Größe Mikrofon-Symbol", SliderRow(0.75, 3, _d.OverlayScale, 0.25, v => _d.OverlayScale = v, v => $"{v * 100:0} %")));
        p.Children.Add(Row("Größe dieses Fensters", SliderRow(0.8, 2.5, _d.UiScale, 0.1, v => _d.UiScale = v, v => $"{v * 100:0} %")));
        p.Children.Add(Check("Töne bei Start und Ende", _d.Sounds, v => _d.Sounds = v));
        _autostart = new CheckBox { Content = "Mit Windows starten (im Infobereich der Taskleiste)", IsChecked = OperatingSystem.IsWindows() && Win32.GetAutostart() };
        p.Children.Add(_autostart);
        p.Children.Add(Check("Diktierte Texte ins Protokoll schreiben (nur zur Fehlersuche, sonst aus lassen)", _d.LogTexts, v => _d.LogTexts = v));

        p.Children.Add(SaveBar());
        return p;
    }

    Control SaveBar()
    {
        var save = new Button { Content = "Speichern & übernehmen", FontWeight = FontWeight.Bold, Padding = new Thickness(18, 8) };
        save.Classes.Add("accent");
        save.Click += (_, _) => Save();
        var reset = new Button { Content = "Verwerfen" };
        reset.Click += (_, _) => LoadDraft();
        var export = new Button { Content = "Einstellungen exportieren …" };
        export.Click += async (_, _) =>
        {
            var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { SuggestedFileName = "diktat-standard.json", DefaultExtension = "json" });
            if (f?.TryGetLocalPath() is { } lp) { var copy = Settings.Import(_d.Export())!; copy.ServerApiKey = ""; await File.WriteAllTextAsync(lp, copy.Export()); _message.Text = "Exportiert (ohne Zugangsschlüssel)."; }
        };
        var import = new Button { Content = "Importieren …" };
        import.Click += async (_, _) =>
        {
            var f = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { FileTypeFilter = new[] { new FilePickerFileType("JSON") { Patterns = new[] { "*.json" } } } });
            if (f.Count > 0 && f[0].TryGetLocalPath() is { } lp)
            {
                try { var s = Settings.Import(await File.ReadAllTextAsync(lp)); if (s != null) { _d = s; _d.Shared = _c.S.Shared; Save(); } }
                catch (Exception ex) { _message.Text = "Import fehlgeschlagen: " + ex.Message; }
            }
        };
        var log = new Button { Content = "Protokoll öffnen" };
        log.Click += (_, _) => { if (File.Exists(Log.Path)) Process.Start(new ProcessStartInfo(Log.Path) { UseShellExecute = true }); };
        var quit = new Button { Content = "Diktat beenden" };
        quit.Click += (_, _) => _exit();
        return new WrapPanel { Margin = new Thickness(0, 20, 0, 10), Children = { Spaced(save), Spaced(reset), Spaced(export), Spaced(import), Spaced(log), quit } };
    }

    // ================================================================= Wörterbuch & Bausteine

    Control BuildLists()
    {
        var p = new StackPanel { Spacing = 6 };
        p.Children.Add(Header("Wörterbuch"));
        p.Children.Add(Hint("Namen, Fachbegriffe und Abkürzungen, eine pro Zeile. Whisper schreibt sie dann richtig. Bei Parakeet bitte zusätzlich Ersetzungen verwenden."));
        p.Children.Add(ListBox(string.Join("\n", _d.Vocabulary), t => _d.Vocabulary = Lines(t).ToList(), 110));

        p.Children.Add(Header("Ersetzungen"));
        p.Children.Add(Hint("Eine pro Zeile: erkannt => richtig. Beispiel: „Hartz Vier => Hartz IV“ oder „S G B => SGB“. Ganze Wörter, Groß-/Kleinschreibung egal."));
        p.Children.Add(ListBox(string.Join("\n", _d.Replacements.Select(r => $"{r.From} => {r.To}")), t =>
            _d.Replacements = Lines(t).Select(l => l.Split("=>", 2)).Where(a => a.Length == 2).Select(a => new Replacement { From = a[0].Trim(), To = a[1].Trim() }).ToList(), 110));

        p.Children.Add(Header("Textbausteine"));
        p.Children.Add(Hint("Eine pro Zeile: Name => Text. Aufruf durch Sprechen von „Baustein Name“. Im Text: \\n = neue Zeile, {datum}, {uhrzeit}, {wochentag}."));
        p.Children.Add(ListBox(string.Join("\n", _d.Snippets.Select(s => $"{s.Trigger} => {s.Text.Replace("\n", "\\n")}")), t =>
            _d.Snippets = Lines(t).Select(l => l.Split("=>", 2)).Where(a => a.Length == 2).Select(a => new Snippet { Trigger = a[0].Trim(), Text = a[1].Trim().Replace("\\n", "\n") }).ToList(), 130));

        p.Children.Add(Header("Gemeinsame Listen (von der IT)"));
        p.Children.Add(Hint("Optional eine Datei für alle, z. B. auf einem Netzlaufwerk. Leer = „diktat-gemeinsam.json“ neben der Exe. " +
                            $"Aktuell geladen: {_d.Shared.Vocabulary.Count} Wörter, {_d.Shared.Replacements.Count} Ersetzungen, {_d.Shared.Snippets.Count} Bausteine."));
        p.Children.Add(Row("Datei", Text(_d.SharedFile, v => _d.SharedFile = v)));
        var exportShared = new Button { Content = "Eigene Listen als gemeinsame Datei exportieren …" };
        exportShared.Click += async (_, _) =>
        {
            var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { SuggestedFileName = "diktat-gemeinsam.json", DefaultExtension = "json" });
            if (f?.TryGetLocalPath() is { } lp)
            {
                var data = new SharedData { Vocabulary = _d.Vocabulary, Replacements = _d.Replacements, Snippets = _d.Snippets };
                await File.WriteAllTextAsync(lp, System.Text.Json.JsonSerializer.Serialize(data, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
                _message.Text = "Gemeinsame Datei exportiert.";
            }
        };
        p.Children.Add(exportShared);
        p.Children.Add(SaveBar());
        return p;
    }

    static IEnumerable<string> Lines(string? t) => (t ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);

    static TextBox ListBox(string text, Action<string> changed, double height)
    {
        var tb = new TextBox { Text = text, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, MinHeight = height, MaxHeight = height * 2.5 };
        tb.TextChanged += (_, _) => changed(tb.Text ?? "");
        return tb;
    }

    // ================================================================= Hilfe

    Control BuildHelpTab()
    {
        var p = new StackPanel { Spacing = 6 };
        p.Children.Add(Header("Sprachbefehle (allein gesprochen, mit kurzer Pause davor und danach)"));
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        int r = 0;
        foreach (var (phrases, _, help) in TextProcessor.Commands)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var a = new TextBlock { Text = "„" + string.Join("“ / „", phrases.Take(3)) + "“", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 3, 24, 3), TextWrapping = TextWrapping.Wrap, MaxWidth = 420 };
            var b = new TextBlock { Text = help, Margin = new Thickness(0, 3), TextWrapping = TextWrapping.Wrap };
            Grid.SetRow(a, r); Grid.SetRow(b, r); Grid.SetColumn(b, 1);
            grid.Children.Add(a); grid.Children.Add(b);
            r++;
        }
        p.Children.Add(grid);
        p.Children.Add(Hint("„neuer Absatz“ und „neue Zeile“ funktionieren auch mitten im Satz. Ein Textbaustein wird mit „Baustein <Name>“ eingefügt."));
        p.Children.Add(Header("Satzzeichen ansagen (wenn eingeschaltet)"));
        p.Children.Add(Hint("Komma, Punkt, Fragezeichen, Ausrufezeichen, Doppelpunkt, Semikolon/Strichpunkt, Bindestrich, Gedankenstrich."));
        p.Children.Add(Header("Tipps"));
        p.Children.Add(Hint("• Ein gutes Headset-Mikrofon nah am Mund verbessert die Erkennung am meisten.\n" +
                            "• In ganzen Sätzen sprechen, dann kurze Pause – der Satz erscheint.\n" +
                            "• Falsch erkannte Wörter: im Verlauf korrigieren, markieren und „Markiertes ins Wörterbuch“, oder eine Ersetzung anlegen.\n" +
                            "• Kommen in Citrix Umlaute falsch an: unter Einstellungen „Einfügen über Zwischenablage“ für dieses Programm wählen und mit „Testtext“ prüfen.\n" +
                            "• Alles bleibt auf diesem Rechner – außer bei der Einstellung „Server im eigenen Netz“."));
        p.Children.Add(Header("Datenschutz"));
        p.Children.Add(Hint("Aufnahmen werden nur im Arbeitsspeicher verarbeitet und nicht gespeichert. Der Verlauf verschwindet beim Beenden. " +
                            "Das Protokoll enthält nur technische Angaben (z. B. Dauer der Erkennung), keine Texte – außer es wird ausdrücklich eingeschaltet. " +
                            $"Einstellungen: {Settings.Dir} · Modelle: {Settings.ModelDir}"));
        p.Children.Add(Header("Über"));
        p.Children.Add(Hint($"Diktat {typeof(MainWindow).Assembly.GetName().Version?.ToString(3)} · Pilotversion (Eigenentwicklung)\n" +
                            "Verwendet: Parakeet TDT 0.6B v3 von NVIDIA (Lizenz CC-BY-4.0) über sherpa-onnx (Apache-2.0) und ONNX Runtime (MIT); " +
                            "Whisper von OpenAI (MIT) über whisper.cpp/Whisper.net (MIT); Avalonia, NAudio, SharpCompress (MIT). " +
                            "Einzelheiten: docs/KOMPONENTEN.md im Quellcode."));
        return p;
    }

    // ================================================================= Bausteine der Oberfläche

    static TextBlock Header(string t) => new() { Text = t, FontSize = 19, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 18, 0, 4) };
    static TextBlock Hint(string t) => new() { Text = t, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DimGray, FontSize = 13 };

    static Control Row(string label, Control c)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("220,*"), Margin = new Thickness(0, 2) };
        var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 12, 0) };
        Grid.SetColumn(c, 1);
        g.Children.Add(l); g.Children.Add(c);
        return g;
    }

    static ComboBox Combo(string[] items, int selected, Action<int> changed)
    {
        var cb = new ComboBox { ItemsSource = items, SelectedIndex = Math.Clamp(selected, 0, items.Length - 1), HorizontalAlignment = HorizontalAlignment.Stretch };
        cb.SelectionChanged += (_, _) => { if (cb.SelectedIndex >= 0) changed(cb.SelectedIndex); };
        return cb;
    }

    static CheckBox Check(string text, bool value, Action<bool> changed)
    {
        var c = new CheckBox { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }, IsChecked = value };
        c.IsCheckedChanged += (_, _) => changed(c.IsChecked == true);
        return c;
    }

    static TextBox Text(string value, Action<string> changed, bool password = false)
    {
        var t = new TextBox { Text = value };
        if (password) t.PasswordChar = '•';
        t.TextChanged += (_, _) => changed(t.Text ?? "");
        return t;
    }

    static Control SliderRow(double min, double max, double value, double step, Action<double> changed, Func<double, string> label)
    {
        var s = new Slider { Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max), TickFrequency = step, IsSnapToTickEnabled = true, MinWidth = 240 };
        var t = new TextBlock { Text = label(s.Value), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), MinWidth = 150 };
        s.PropertyChanged += (_, e) =>
        {
            if (e.Property != Avalonia.Controls.Primitives.RangeBase.ValueProperty) return;
            changed(s.Value);
            t.Text = label(s.Value);
        };
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(t, 1);
        g.Children.Add(s); g.Children.Add(t);
        return g;
    }

    Control DownloadButton(string label, Func<Action<double>, CancellationToken, Task<string>> download, Action done)
    {
        var b = new Button { Content = label };
        var bar = new ProgressBar { Minimum = 0, Maximum = 1, IsVisible = false, MinWidth = 260, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var info = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), TextWrapping = TextWrapping.Wrap };
        CancellationTokenSource? cts = null;
        b.Click += async (_, _) =>
        {
            if (cts != null) { cts.Cancel(); return; }
            cts = new CancellationTokenSource();
            b.Content = "Abbrechen";
            bar.IsVisible = true;
            try
            {
                await download(p => Dispatcher.UIThread.Post(() => { bar.Value = p; info.Text = p >= 0.8 && p < 1 && label.StartsWith("Parakeet") ? "Entpacke … (1–2 Minuten)" : $"{p * 100:0} %"; }), cts.Token);
                info.Text = "✔ Fertig.";
                done();
                _ = _c.PrepareEngineAsync();
            }
            catch (OperationCanceledException) { info.Text = "Abgebrochen."; }
            catch (Exception ex)
            {
                info.Text = "✖ Download nicht möglich (" + ex.Message + "). Im Dienstnetz ggf. gesperrt – Modell von der IT bereitstellen lassen.";
            }
            finally { cts = null; b.Content = label; bar.IsVisible = false; }
        };
        return new WrapPanel { Children = { b, bar, info } };
    }
}
