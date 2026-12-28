using System.Diagnostics;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using NAudio.CoreAudioApi;

namespace MeetingRekorder;

abstract record Job(string Display);
/// <summary>Eigene Aufnahme: zwei Spuren (ich / andere).</summary>
record RecordingJob(string Folder, string BaseName, string MicWav, string SysWav, string? MixFile)
    : Job("Aufnahme " + BaseName);
/// <summary>Beliebige vorhandene Audiodatei (z. B. alte Skype-MP3).</summary>
record FileJob(string Path) : Job(System.IO.Path.GetFileName(Path));

public class MainWindow : Window
{
    readonly Settings _s = Settings.Load();
    readonly Queue<Job> _queue = new();
    bool _processing;
    CancellationTokenSource? _cts;
    MeetingRecorder? _recorder;
    string? _recTempDir, _recFolder, _recBaseName;
    bool _allowClose, _closing;

    // Steuerelemente
    readonly TextBox _title = new() { Watermark = "optional, z. B. Projektbesprechung" };
    readonly ComboBox _mic = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly ComboBox _render = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly Button _recBtn = new() { FontSize = 18, Padding = new Thickness(24, 10), HorizontalAlignment = HorizontalAlignment.Left };
    readonly TextBlock _recTime = new() { FontSize = 22, VerticalAlignment = VerticalAlignment.Center, FontFamily = new FontFamily("Consolas, Courier New, monospace") };
    readonly ProgressBar _micLevel = new() { Minimum = 0, Maximum = 1, Height = 8, MinWidth = 120 };
    readonly ProgressBar _sysLevel = new() { Minimum = 0, Maximum = 1, Height = 8, MinWidth = 120 };
    readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold };
    readonly ProgressBar _progress = new() { Minimum = 0, Maximum = 1, Height = 10, IsVisible = false };
    readonly Button _cancelBtn = new() { Content = "Transkription abbrechen", IsVisible = false };
    readonly TextBox _log = new()
    {
        IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 170,
        FontFamily = new FontFamily("Consolas, Courier New, monospace"), FontSize = 11,
    };
    readonly TextBox _exe = new();
    readonly ComboBox _model = new() { ItemsSource = new[] { "small", "medium", "large-v3-turbo", "large-v2", "large-v3" }, MinWidth = 180 };
    readonly TextBox _lang = new() { Width = 80, HorizontalAlignment = HorizontalAlignment.Left };
    readonly CheckBox _diarize = new() { Content = "Sprecher unterscheiden (Sprecher 1, 2, …) – langsamer" };
    readonly TextBox _diarizeMethod = new() { Width = 180, HorizontalAlignment = HorizontalAlignment.Left };
    readonly TextBox _extra = new();
    readonly TextBox _outDir = new();
    readonly CheckBox _mp3 = new() { Content = "Gesamtaufnahme als MP3 speichern" };
    readonly CheckBox _deleteTracks = new() { Content = "Einzelspuren (WAV) nach erfolgreicher Transkription löschen" };
    readonly CheckBox _openWhenDone = new() { Content = "Transkript nach Fertigstellung öffnen" };
    readonly CheckBox _echo = new() { Content = "Echo entfernen (wenn ohne Headset gesprochen wird)" };

    List<(string Id, string Name)> _micDevices = new(), _renderDevices = new();
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(100) };

    public MainWindow(string[] startArgs)
    {
        Title = "Meeting-Rekorder";
        Width = 760;
        Height = 860;
        MinWidth = 560;
        MinHeight = 500;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Content = BuildUi();
        LoadSettingsIntoUi();
        LoadDevices();
        UpdateRecButton();
        SetStatus("Bereit.");

        _timer.Tick += (_, _) => OnTimer();
        _timer.Start();

        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, (_, e) => e.DragEffects = e.Data.Contains(DataFormats.Files) ? DragDropEffects.Copy : DragDropEffects.None);
        AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            var files = e.Data.GetFiles();
            if (files == null) return;
            foreach (var f in files)
                if (f.TryGetLocalPath() is { } p) EnqueuePath(p);
        });

        Closing += OnClosing;

        _ = SingleInstance.ListenAsync(line => Dispatcher.UIThread.Post(() =>
        {
            if (line == "--show") { }
            else EnqueuePath(line);
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }));

        foreach (var a in startArgs) EnqueuePath(a);

        if (string.IsNullOrEmpty(_s.WhisperExe) || !File.Exists(_s.WhisperExe))
            Log("Hinweis: Bitte unter 'Einstellungen' den Pfad zu faster-whisper-xxl.exe angeben.");
    }

    // ---------------------------------------------------------------- UI-Aufbau

    Control BuildUi()
    {
        _recBtn.Click += async (_, _) => await ToggleRecordingAsync();
        _cancelBtn.Click += (_, _) => _cts?.Cancel();

        var transcribeBtn = new Button { Content = "Audiodatei(en) transkribieren …" };
        transcribeBtn.Click += async (_, _) => await PickFilesAsync();
        var openFolderBtn = new Button { Content = "Ausgabeordner öffnen" };
        openFolderBtn.Click += (_, _) => { Directory.CreateDirectory(_s.OutputFolder); OpenPath(_s.OutputFolder); };
        var refreshBtn = new Button { Content = "↻" };
        ToolTip.SetTip(refreshBtn, "Geräteliste neu laden");
        refreshBtn.Click += (_, _) => LoadDevices();

        var devices = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto"),
        };
        AddRow(devices, 0, "Titel:", _title);
        AddRow(devices, 1, "Mikrofon (ich):", _mic, _micLevel);
        AddRow(devices, 2, "Lautsprecher (andere):", _render, _sysLevel);
        Grid.SetColumn(refreshBtn, 3); Grid.SetRow(refreshBtn, 1); Grid.SetRowSpan(refreshBtn, 2);
        refreshBtn.VerticalAlignment = VerticalAlignment.Center;
        refreshBtn.Margin = new Thickness(8, 0, 0, 0);
        devices.Children.Add(refreshBtn);

        var recordCard = Card("Aufnahme",
            devices,
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { _recBtn, _recTime } },
            Hint("Bitte alle Teilnehmenden vor Beginn über die Aufnahme informieren und ihr Einverständnis einholen. " +
                 "Tipp: Mit Headset wird die Zuordnung „Ich / Andere“ am saubersten."));

        var transcribeCard = Card("Transkription",
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { transcribeBtn, openFolderBtn } },
            Hint("Audiodateien (MP3, WAV, M4A …) können auch einfach auf dieses Fenster gezogen werden."),
            _status, _progress, _cancelBtn);

        var settings = BuildSettings();
        var logCard = Card("Protokoll", _log);

        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(16), Spacing = 12,
                Children = { recordCard, transcribeCard, settings, logCard },
            },
        };
    }

    Control BuildSettings()
    {
        var browseExe = new Button { Content = "…" };
        browseExe.Click += async (_, _) =>
        {
            var res = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "faster-whisper-xxl.exe auswählen",
                FileTypeFilter = new[] { new FilePickerFileType("Programm") { Patterns = new[] { "*.exe" } } },
            });
            if (res.Count > 0 && res[0].TryGetLocalPath() is { } p) { _exe.Text = p; SaveSettingsFromUi(); }
        };
        var browseOut = new Button { Content = "…" };
        browseOut.Click += async (_, _) =>
        {
            var res = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Ausgabeordner wählen" });
            if (res.Count > 0 && res[0].TryGetLocalPath() is { } p) { _outDir.Text = p; SaveSettingsFromUi(); }
        };
        var sendTo = new Button { Content = "„Senden an → Meeting-Rekorder“ im Explorer-Kontextmenü einrichten" };
        sendTo.Click += async (_, _) => await InstallSendToAsync();

        var g = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto"),
        };
        AddRow(g, 0, "faster-whisper-xxl.exe:", _exe, browseExe);
        AddRow(g, 1, "Modell:", _model);
        AddRow(g, 2, "Sprache:", _lang);
        AddRow(g, 3, "Zusatzparameter:", _extra);
        AddRow(g, 4, "Ausgabeordner:", _outDir, browseOut);

        var dg = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto") };
        var dl = new TextBlock { Text = "Methode:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        dg.Children.Add(dl);
        Grid.SetColumn(_diarizeMethod, 1);
        dg.Children.Add(_diarizeMethod);

        var panel = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                g,
                _diarize, dg,
                Hint("Die Sprechererkennung lädt beim ersten Mal ein Zusatzmodell herunter. Ist das im Dienstnetz gesperrt, " +
                     "fällt das Programm automatisch auf „Ich / Andere“ zurück."),
                _echo, _mp3, _deleteTracks, _openWhenDone,
                sendTo,
            },
        };
        foreach (var c in new Control[] { _exe, _lang, _extra, _outDir, _diarizeMethod })
            c.LostFocus += (_, _) => SaveSettingsFromUi();
        foreach (var cb in new[] { _diarize, _mp3, _deleteTracks, _openWhenDone, _echo })
            cb.IsCheckedChanged += (_, _) => SaveSettingsFromUi();
        _model.SelectionChanged += (_, _) => SaveSettingsFromUi();
        _mic.SelectionChanged += (_, _) => SaveSettingsFromUi();
        _render.SelectionChanged += (_, _) => SaveSettingsFromUi();

        return new Expander
        {
            Header = "Einstellungen",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsExpanded = string.IsNullOrEmpty(_s.WhisperExe) || !File.Exists(_s.WhisperExe),
            Content = panel,
        };
    }

    static void AddRow(Grid g, int row, string label, Control main, Control? extra = null)
    {
        var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 3, 10, 3) };
        main.Margin = new Thickness(0, 3, 0, 3);
        Grid.SetRow(l, row);
        g.Children.Add(l);
        Grid.SetRow(main, row); Grid.SetColumn(main, 1);
        g.Children.Add(main);
        if (extra != null)
        {
            extra.VerticalAlignment = VerticalAlignment.Center;
            extra.Margin = new Thickness(8, 3, 0, 3);
            Grid.SetRow(extra, row); Grid.SetColumn(extra, 2);
            g.Children.Add(extra);
        }
    }

    static Control Card(string header, params Control[] children)
    {
        var sp = new StackPanel { Spacing = 10 };
        sp.Children.Add(new TextBlock { Text = header, FontSize = 16, FontWeight = FontWeight.Bold });
        foreach (var c in children) sp.Children.Add(c);
        return new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromArgb(60, 128, 128, 128)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14), Child = sp,
        };
    }

    static TextBlock Hint(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Opacity = 0.7, FontSize = 12 };

    // ---------------------------------------------------------------- Einstellungen

    // Beim Laden lösen gesetzte Häkchen IsCheckedChanged aus. Ohne diese Sperre würde
    // SaveSettingsFromUi mitten im Laden die noch leeren Felder speichern und so
    // Einstellungen bei jedem Start zurücksetzen.
    void LoadSettingsIntoUi()
    {
        _loadingDevices = true;
        try { LoadSettingsIntoUiCore(); } finally { _loadingDevices = false; }
    }

    void LoadSettingsIntoUiCore()
    {
        _exe.Text = _s.WhisperExe;
        _model.SelectedItem = _s.Model;
        if (_model.SelectedItem == null) _model.SelectedItem = "medium";
        _lang.Text = _s.Language;
        _diarize.IsChecked = _s.Diarize;
        _diarizeMethod.Text = _s.DiarizeMethod;
        _extra.Text = _s.ExtraArgs;
        _outDir.Text = _s.OutputFolder;
        _mp3.IsChecked = _s.SaveMp3;
        _deleteTracks.IsChecked = _s.DeleteTracksAfterTranscription;
        _openWhenDone.IsChecked = _s.OpenTranscriptWhenDone;
        _echo.IsChecked = _s.RemoveEcho;
    }

    bool _loadingDevices;

    void SaveSettingsFromUi()
    {
        if (_loadingDevices) return;
        _s.WhisperExe = (_exe.Text ?? "").Trim().Trim('"');
        _s.Model = _model.SelectedItem as string ?? "medium";
        _s.Language = (_lang.Text ?? "de").Trim();
        _s.Diarize = _diarize.IsChecked == true;
        _s.DiarizeMethod = (_diarizeMethod.Text ?? "").Trim();
        _s.ExtraArgs = (_extra.Text ?? "").Trim();
        _s.OutputFolder = string.IsNullOrWhiteSpace(_outDir.Text) ? new Settings().OutputFolder : _outDir.Text.Trim();
        _s.SaveMp3 = _mp3.IsChecked == true;
        _s.DeleteTracksAfterTranscription = _deleteTracks.IsChecked == true;
        _s.OpenTranscriptWhenDone = _openWhenDone.IsChecked == true;
        _s.RemoveEcho = _echo.IsChecked == true;
        if (_mic.SelectedIndex > 0 && _mic.SelectedIndex - 1 < _micDevices.Count) _s.MicDeviceId = _micDevices[_mic.SelectedIndex - 1].Id;
        else if (_mic.SelectedIndex == 0) _s.MicDeviceId = null;
        if (_render.SelectedIndex > 0 && _render.SelectedIndex - 1 < _renderDevices.Count) _s.RenderDeviceId = _renderDevices[_render.SelectedIndex - 1].Id;
        else if (_render.SelectedIndex == 0) _s.RenderDeviceId = null;
        _s.Save();
    }

    void LoadDevices()
    {
        _loadingDevices = true;
        try
        {
            _micDevices = MeetingRecorder.ListDevices(DataFlow.Capture);
            _renderDevices = MeetingRecorder.ListDevices(DataFlow.Render);
            _mic.ItemsSource = new[] { "Windows-Standard (Kommunikation)" }.Concat(_micDevices.Select(d => d.Name)).ToList();
            _render.ItemsSource = new[] { "Windows-Standard" }.Concat(_renderDevices.Select(d => d.Name)).ToList();
            _mic.SelectedIndex = Math.Max(0, _micDevices.FindIndex(d => d.Id == _s.MicDeviceId) + 1);
            _render.SelectedIndex = Math.Max(0, _renderDevices.FindIndex(d => d.Id == _s.RenderDeviceId) + 1);
        }
        catch (Exception ex)
        {
            Log("Audiogeräte konnten nicht gelesen werden: " + ex.Message);
        }
        finally { _loadingDevices = false; }
    }

    // ---------------------------------------------------------------- Aufnahme

    void UpdateRecButton()
    {
        bool rec = _recorder != null;
        _recBtn.Content = rec ? "■  Aufnahme stoppen" : "●  Aufnahme starten";
        _recBtn.Background = rec ? new SolidColorBrush(Color.Parse("#555")) : new SolidColorBrush(Color.Parse("#C62828"));
        _recBtn.Foreground = Brushes.White;
        _mic.IsEnabled = _render.IsEnabled = _title.IsEnabled = !rec;
        if (!rec) _recTime.Text = "00:00:00";
    }

    async Task ToggleRecordingAsync()
    {
        _recBtn.IsEnabled = false;
        try
        {
            if (_recorder == null) StartRecording();
            else await StopRecordingAsync();
        }
        finally { _recBtn.IsEnabled = true; UpdateRecButton(); }
    }

    void StartRecording()
    {
        SaveSettingsFromUi();
        try
        {
            var mic = MeetingRecorder.GetDevice(DataFlow.Capture, _s.MicDeviceId);
            var render = MeetingRecorder.GetDevice(DataFlow.Render, _s.RenderDeviceId);
            var stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm");
            var title = SafeName(_title.Text);
            _recBaseName = string.IsNullOrEmpty(title) ? stamp : stamp + " " + title;
            _recFolder = UniqueDir(Path.Combine(_s.OutputFolder, _recBaseName));
            _recTempDir = Path.Combine(_recFolder, ".aufnahme");
            _recorder = new MeetingRecorder();
            _recorder.Start(mic, render, _recTempDir);
            Log($"Aufnahme gestartet: Mikrofon „{mic.FriendlyName}“, Lautsprecher „{render.FriendlyName}“");
            SetStatus("● Aufnahme läuft …");
        }
        catch (Exception ex)
        {
            _recorder?.Dispose();
            _recorder = null;
            Log("Aufnahme konnte nicht gestartet werden: " + ex.Message);
            _ = Dialogs.InfoAsync(this, "Fehler", "Aufnahme konnte nicht gestartet werden:\n" + ex.Message);
        }
    }

    async Task StopRecordingAsync()
    {
        var rec = _recorder!;
        var folder = _recFolder!;
        var baseName = _recBaseName!;
        var temp = _recTempDir!;
        await rec.StopAsync();
        var duration = rec.Elapsed;
        var micRaw = rec.Mic!.RawPath;
        var sysRaw = rec.Sys!.RawPath;
        var micErr = rec.Mic.Error;
        var sysErr = rec.Sys.Error;
        rec.Dispose();
        _recorder = null;
        UpdateRecButton();
        if (micErr != null) Log("Warnung Mikrofon: " + micErr.Message);
        if (sysErr != null) Log("Warnung PC-Ton: " + sysErr.Message);
        Log($"Aufnahme beendet ({Transcript.Stamp(duration.TotalSeconds)}). Speichere …");
        SetStatus("Aufnahme wird gespeichert …");

        bool saveMp3 = _s.SaveMp3;
        try
        {
            var job = await Task.Run(() =>
            {
                var micWav = Path.Combine(folder, baseName + "_ich.wav");
                var sysWav = Path.Combine(folder, baseName + "_andere.wav");
                AudioTools.ConvertToMono16k(micRaw, micWav);
                AudioTools.ConvertToMono16k(sysRaw, sysWav);
                string? mix = saveMp3 ? AudioTools.WriteMix(micWav, sysWav, Path.Combine(folder, baseName), Log) : null;
                try { Directory.Delete(temp, true); } catch { }
                return new RecordingJob(folder, baseName, micWav, sysWav, mix);
            });
            Log("Gespeichert in: " + folder);
            Enqueue(job);
        }
        catch (Exception ex)
        {
            Log("Fehler beim Speichern: " + ex.Message + " – Rohdaten liegen in " + temp);
            SetStatus("Fehler beim Speichern der Aufnahme.");
        }
    }

    void OnTimer()
    {
        if (_recorder is { } r)
        {
            _recTime.Text = Transcript.Stamp(r.Elapsed.TotalSeconds);
            if (r.Mic != null) { _micLevel.Value = Math.Sqrt(r.Mic.Peak); r.Mic.Peak *= 0.6f; }
            if (r.Sys != null) { _sysLevel.Value = Math.Sqrt(r.Sys.Peak); r.Sys.Peak *= 0.6f; }
        }
        else
        {
            _micLevel.Value = 0;
            _sysLevel.Value = 0;
        }
    }

    // ---------------------------------------------------------------- Warteschlange

    async Task PickFilesAsync()
    {
        var res = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Audiodatei(en) zum Transkribieren wählen",
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Audio/Video") { Patterns = new[] { "*.mp3", "*.wav", "*.m4a", "*.ogg", "*.opus", "*.flac", "*.wma", "*.aac", "*.mp4", "*.webm", "*.mkv" } },
                new FilePickerFileType("Alle Dateien") { Patterns = new[] { "*" } },
            },
        });
        foreach (var f in res)
            if (f.TryGetLocalPath() is { } p) EnqueuePath(p);
    }

    void EnqueuePath(string path)
    {
        path = path.Trim().Trim('"');
        if (Directory.Exists(path))
        {
            // Ordner einer eigenen Aufnahme?
            var mic = Directory.GetFiles(path, "*_ich.wav").FirstOrDefault();
            if (mic != null) { EnqueuePath(mic); return; }
            Log("Ordner enthält keine Aufnahme: " + path);
            return;
        }
        if (!File.Exists(path)) { Log("Datei nicht gefunden: " + path); return; }

        // Spur einer eigenen Aufnahme -> beide Spuren gemeinsam verarbeiten
        foreach (var (mine, other) in new[] { ("_ich.wav", "_andere.wav"), ("_andere.wav", "_ich.wav") })
        {
            if (!path.EndsWith(mine, StringComparison.OrdinalIgnoreCase)) continue;
            var baseFull = path[..^mine.Length];
            var micWav = baseFull + "_ich.wav";
            var sysWav = baseFull + "_andere.wav";
            if (File.Exists(micWav) && File.Exists(sysWav))
            {
                if (_queue.OfType<RecordingJob>().Any(j => j.MicWav == micWav)) return;
                var mix = new[] { ".mp3", ".wav" }.Select(e => baseFull + e).FirstOrDefault(File.Exists);
                Enqueue(new RecordingJob(Path.GetDirectoryName(micWav)!, Path.GetFileName(baseFull), micWav, sysWav, mix));
                return;
            }
        }
        Enqueue(new FileJob(path));
    }

    void Enqueue(Job job)
    {
        if (_closing) return;
        _queue.Enqueue(job);
        Log("In Warteschlange: " + job.Display);
        _ = ProcessQueueAsync();
    }

    async Task ProcessQueueAsync()
    {
        if (_processing) return;
        _processing = true;
        _cancelBtn.IsVisible = true;
        try
        {
            while (_queue.Count > 0)
            {
                var job = _queue.Dequeue();
                SaveSettingsFromUi();
                _cts = new CancellationTokenSource();
                var sw = Stopwatch.StartNew();
                try
                {
                    var outFile = await Task.Run(() => RunJobAsync(job, _cts.Token));
                    Log($"Fertig ({Transcript.Stamp(sw.Elapsed.TotalSeconds)}): {outFile}");
                    SetStatus("✓ Fertig: " + Path.GetFileName(outFile) + (_queue.Count > 0 ? $"  –  noch {_queue.Count} in Warteschlange" : ""));
                    if (_s.OpenTranscriptWhenDone) OpenPath(outFile);
                }
                catch (OperationCanceledException)
                {
                    Log("Abgebrochen: " + job.Display);
                    SetStatus("Abgebrochen.");
                    _queue.Clear();
                }
                catch (Exception ex)
                {
                    Log("FEHLER bei " + job.Display + ": " + ex.Message);
                    SetStatus("Fehler – Details im Protokoll.");
                }
            }
        }
        finally
        {
            _processing = false;
            _cancelBtn.IsVisible = false;
            _progress.IsVisible = false;
        }
    }

    async Task<string> RunJobAsync(Job job, CancellationToken ct)
    {
        var s = _s;
        switch (job)
        {
            case RecordingJob rj:
            {
                var notes = new List<string>();
                Ui(() => SetStatus($"Transkribiere „{rj.BaseName}“ – Spur 1/2: ich"));
                var mine = await Whisper.RunAsync(s, rj.MicWav, false, AudioTools.TryGetDuration(rj.MicWav),
                    Log, p => Progress(p * 0.35), ct);

                Ui(() => SetStatus($"Transkribiere „{rj.BaseName}“ – Spur 2/2: andere" + (s.Diarize ? " (mit Sprechererkennung)" : "")));
                var otherDur = AudioTools.TryGetDuration(rj.SysWav);
                List<Segment> others;
                bool diarized = false;
                if (s.Diarize)
                {
                    try
                    {
                        others = await Whisper.RunAsync(s, rj.SysWav, true, otherDur, Log, p => Progress(0.35 + p * 0.65), ct);
                        diarized = others.Any(o => o.Speaker != "");
                        if (!diarized) Log("Hinweis: Whisper hat keine Sprecher-Kennungen geliefert – verwende „Andere“.");
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        Log("Sprechererkennung fehlgeschlagen, wiederhole ohne: " + ex.Message);
                        others = await Whisper.RunAsync(s, rj.SysWav, false, otherDur, Log, p => Progress(0.35 + p * 0.65), ct);
                    }
                }
                else
                {
                    others = await Whisper.RunAsync(s, rj.SysWav, false, otherDur, Log, p => Progress(0.35 + p * 0.65), ct);
                }

                mine = Transcript.RemoveHallucinations(mine).Select(m => m with { Speaker = "Ich" }).ToList();
                others = Transcript.NameSpeakers(Transcript.RemoveHallucinations(others), "Andere");
                if (s.RemoveEcho)
                {
                    int before = mine.Count;
                    mine = Transcript.RemoveEcho(mine, others);
                    if (before - mine.Count > 0) Log($"{before - mine.Count} Echo-Abschnitt(e) aus der eigenen Spur entfernt.");
                }
                if (diarized)
                    notes.Add("Hinweis: „Sprecher N“ wurde automatisch erkannt und kann Fehler enthalten.");
                if (rj.MixFile != null) notes.Add("Aufnahme: " + Path.GetFileName(rj.MixFile));

                var text = Transcript.Format("Transkript: " + rj.BaseName, mine.Concat(others), notes);
                var outFile = Path.Combine(rj.Folder, rj.BaseName + "_Transkript.txt");
                await File.WriteAllTextAsync(outFile, text, new UTF8Encoding(true), ct);

                if (s.DeleteTracksAfterTranscription && rj.MixFile != null && File.Exists(rj.MixFile))
                {
                    TryDelete(rj.MicWav);
                    TryDelete(rj.SysWav);
                }
                return outFile;
            }
            case FileJob fj:
            {
                Ui(() => SetStatus("Transkribiere „" + Path.GetFileName(fj.Path) + "“" + (s.Diarize ? " (mit Sprechererkennung)" : "")));
                var dur = AudioTools.TryGetDuration(fj.Path);
                List<Segment> segs;
                bool diarized = false;
                try
                {
                    segs = await Whisper.RunAsync(s, fj.Path, s.Diarize, dur, Log, Progress, ct);
                    diarized = s.Diarize && segs.Any(x => x.Speaker != "");
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex) when (s.Diarize)
                {
                    Log("Sprechererkennung fehlgeschlagen, wiederhole ohne: " + ex.Message);
                    segs = await Whisper.RunAsync(s, fj.Path, false, dur, Log, Progress, ct);
                }
                segs = Transcript.NameSpeakers(Transcript.RemoveHallucinations(segs), "");
                var notes = new List<string> { "Quelle: " + Path.GetFileName(fj.Path) };
                if (diarized) notes.Add("Hinweis: „Sprecher N“ wurde automatisch erkannt und kann Fehler enthalten.");
                var text = Transcript.Format("Transkript: " + Path.GetFileNameWithoutExtension(fj.Path), segs, notes);
                var outFile = Path.Combine(Path.GetDirectoryName(fj.Path)!,
                    Path.GetFileNameWithoutExtension(fj.Path) + "_Transkript.txt");
                await File.WriteAllTextAsync(outFile, text, new UTF8Encoding(true), ct);
                return outFile;
            }
        }
        throw new InvalidOperationException("Unbekannter Auftrag");
    }

    // ---------------------------------------------------------------- Hilfsfunktionen

    void Progress(double p) => Ui(() =>
    {
        _progress.IsVisible = true;
        _progress.Value = p;
    });

    void SetStatus(string text) => _status.Text = text;

    static void Ui(Action a)
    {
        if (Dispatcher.UIThread.CheckAccess()) a();
        else Dispatcher.UIThread.Post(a);
    }

    readonly StringBuilder _logBuf = new();

    void Log(string line) => Ui(() =>
    {
        _logBuf.AppendLine(DateTime.Now.ToString("HH:mm:ss") + "  " + line);
        if (_logBuf.Length > 60000) _logBuf.Remove(0, _logBuf.Length - 50000);
        _log.Text = _logBuf.ToString();
        _log.CaretIndex = _log.Text.Length;
    });

    static string SafeName(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var invalid = Path.GetInvalidFileNameChars();
        return new string(s.Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray());
    }

    static string UniqueDir(string dir)
    {
        var d = dir;
        for (int i = 2; Directory.Exists(d); i++) d = dir + " (" + i + ")";
        Directory.CreateDirectory(d);
        return d;
    }

    static void TryDelete(string f) { try { File.Delete(f); } catch { } }

    void OpenPath(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) { Log("Konnte nicht öffnen: " + ex.Message); }
    }

    async Task InstallSendToAsync()
    {
        try
        {
            var sendTo = Environment.GetFolderPath(Environment.SpecialFolder.SendTo);
            var exe = Environment.ProcessPath!;
            var cmd = Path.Combine(sendTo, "Meeting-Rekorder (transkribieren).cmd");
            await File.WriteAllTextAsync(cmd, $"@start \"\" \"{exe}\" %*\r\n", new UTF8Encoding(false));
            Log("Eingerichtet: Rechtsklick auf Audiodatei → Senden an → Meeting-Rekorder (transkribieren)");
            await Dialogs.InfoAsync(this, "Eingerichtet",
                "Ab jetzt: Rechtsklick auf eine Audiodatei → „Senden an“ → „Meeting-Rekorder (transkribieren)“.\n\n" +
                "Hinweis: Wenn Sie die Programmdatei später verschieben, bitte erneut einrichten.");
        }
        catch (Exception ex)
        {
            Log("Konnte 'Senden an' nicht einrichten: " + ex.Message);
        }
    }

    async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_allowClose) return;
        if (_recorder == null && !_processing) { SaveSettingsFromUi(); return; }
        e.Cancel = true;
        var msg = _recorder != null
            ? "Eine Aufnahme läuft. Aufnahme jetzt beenden und speichern?\n(Die Transkription kann später per „Audiodatei transkribieren“ über die Datei *_ich.wav nachgeholt werden.)"
            : "Eine Transkription läuft noch. Wirklich beenden? Die Transkription wird abgebrochen.\n(Sie kann später über die Aufnahmedatei erneut gestartet werden.)";
        if (!await Dialogs.ConfirmAsync(this, "Beenden?", msg, "Beenden", "Abbrechen")) return;
        _closing = true;
        _queue.Clear();
        _cts?.Cancel();
        if (_recorder != null)
            await StopRecordingAsync(); // Aufnahme sauber speichern, ohne Transkription
        SaveSettingsFromUi();
        _allowClose = true;
        Close();
    }
}
