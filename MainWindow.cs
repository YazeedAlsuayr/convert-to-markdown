// The progress window: compact like the Run box (Win + R), see-through acrylic backdrop,
// a more frosted title area, a slim blue bar that moves smoothly,
// and a text-only finish screen with just "Close".

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace ConvertToMarkdown;

class MainWindow : Window
{
    // ---- colours (Windows 11 Fluent values) ----
    bool dark = IsDarkMode();
    Brush Fg, Sub, Err, Head, Line, Track, Bar, BtnBg, BtnHover, BtnPress, BtnEdge, Solid, Glass;

    // ---- parts that change ----
    readonly Image bigLogo = new();
    readonly TextBlock title = new(), count = new(), file = new(), detail = new(), eta = new();
    readonly Border track = new();
    readonly System.Windows.Shapes.Rectangle fill = new();
    readonly StackPanel buttons = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
    double barValue;                                  // what the bar shows now
    double barReal;                                   // the share really done (pages, pictures, files)
    int barTotal;                                     // the number of files the bar was drawn for

    // several files: each one's expected seconds (from a quick look at it), so "time left" and the bar know a
    // lecture from a tiny picture
    readonly Dictionary<string, double> expected = new(StringComparer.OrdinalIgnoreCase);
    string current;                                   // the file being converted
    double doneExpected, doneSeconds;                 // finished files: what was expected, what it really took
    bool looking;
    readonly DispatcherTimer glide = new() { Interval = TimeSpan.FromMilliseconds(30) };
    DateTime glidedAt;

    // ---- work ----
    CancellationTokenSource cts = new();
    bool running, finished;
    int index, total = 1;
    double frac;
    DateTime started;
    readonly DispatcherTimer ticker = new() { Interval = TimeSpan.FromMilliseconds(250) };
    DispatcherTimer countdown;

    static readonly FontFamily Ui = new("Segoe UI Variable Text, Segoe UI");
    static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    public MainWindow()
    {
        MakeBrushes();
        Title = Program.AppName;
        Width = 400;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Solid;
        FontFamily = Ui;
        Foreground = Fg;
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        Icon = LoadLogo(32);

        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 32,
            GlassFrameThickness = new Thickness(-1),     // the whole window shows the backdrop
            ResizeBorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false
        });

        Content = Build();
        ticker.Tick += (_, _) => Tick();
        Action arrived = () => Dispatcher.BeginInvoke(new Action(OnFilesArrived));
        Program.FilesArrived += arrived;
        Closed += (_, _) => Program.FilesArrived -= arrived;
        Loaded += (_, _) => StartWork();
        // When opened from Settings, Windows can lose the first drawing of the see-through window:
        // redraw everything once it is on screen.
        ContentRendered += (_, _) =>
        {
            Activate();                     // come to the front when started from the right-click menu
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => Repaint(this)));
        };
        Closing += (_, _) => { if (handingOver) return; cts.Cancel(); Ai.Stop(); };
    }

    // ================= layout =================
    UIElement Build()
    {
        var root = new StackPanel();

        // --- title area (more frosted) ---
        var head = new Grid { Height = 32, Background = Head };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var smallLogo = new Image { Source = LoadLogo(16), Width = 16, Height = 16, Margin = new Thickness(12, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(smallLogo, BitmapScalingMode.HighQuality);
        var headText = new TextBlock { Text = Program.AppName, FontSize = 12, Foreground = Fg, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(headText, 1);
        var close = CloseButton();
        Grid.SetColumn(close, 2);
        head.Children.Add(smallLogo);
        head.Children.Add(headText);
        head.Children.Add(close);
        root.Children.Add(head);

        // --- body ---
        var body = new StackPanel { Margin = new Thickness(16, 16, 16, 16) };
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bigLogo.Source = LoadLogo(32);
        bigLogo.Width = bigLogo.Height = 32;
        bigLogo.Margin = new Thickness(0, 0, 12, 0);
        bigLogo.VerticalAlignment = VerticalAlignment.Top;
        RenderOptions.SetBitmapScalingMode(bigLogo, BitmapScalingMode.HighQuality);
        row.Children.Add(bigLogo);

        var texts = new StackPanel();
        Grid.SetColumn(texts, 1);
        var top = new Grid();
        title.Text = "Converting to Markdown";
        title.FontSize = 13.5;
        title.FontWeight = FontWeights.SemiBold;
        count.FontSize = 12;
        count.Foreground = Sub;
        count.HorizontalAlignment = HorizontalAlignment.Right;
        count.VerticalAlignment = VerticalAlignment.Center;
        top.Children.Add(title);
        top.Children.Add(count);
        texts.Children.Add(top);
        file.Text = "Starting…";
        file.FontSize = 12;
        file.Margin = new Thickness(0, 2, 0, 0);
        file.TextTrimming = TextTrimming.CharacterEllipsis;
        detail.FontSize = 12;
        detail.Foreground = Sub;
        detail.TextWrapping = TextWrapping.Wrap;
        texts.Children.Add(file);
        texts.Children.Add(detail);
        row.Children.Add(texts);
        body.Children.Add(row);

        // a slim blue bar with round ends
        fill.Fill = Bar;
        fill.HorizontalAlignment = HorizontalAlignment.Left;
        fill.Width = 0;
        track.Height = 6;
        track.CornerRadius = new CornerRadius(3);
        fill.RadiusX = fill.RadiusY = 3;
        track.Margin = new Thickness(0, 12, 0, 0);
        track.Background = Track;
        track.Child = fill;
        track.SizeChanged += (_, _) => fill.Width = Math.Max(0, track.ActualWidth * barValue);
        glide.Tick += (_, _) => Glide();
        Closed += (_, _) => glide.Stop();
        body.Children.Add(track);
        root.Children.Add(body);

        // separator and footer, like the Run box
        root.Children.Add(new Border { Height = 1, Background = Line });
        var foot = new Grid { Margin = new Thickness(16, 12, 16, 12), ColumnDefinitions = { new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }, new ColumnDefinition { Width = GridLength.Auto } } };
        eta.TextWrapping = TextWrapping.Wrap;
        eta.Margin = new Thickness(0, 0, 12, 0);
        Grid.SetColumn(buttons, 1);
        eta.FontSize = 12;
        eta.Foreground = Sub;
        eta.VerticalAlignment = VerticalAlignment.Center;
        foot.Children.Add(eta);
        foot.Children.Add(buttons);
        root.Children.Add(foot);
        buttons.Children.Add(MakeButton("Cancel", Cancel));
        return root;
    }

    UIElement CloseButton()
    {
        var glyph = new TextBlock
        {
            Text = "", FontFamily = Icons, FontSize = 10, Foreground = Fg,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        var b = new Border { Width = 46, Height = 32, Background = Brushes.Transparent, Child = glyph };
        WindowChrome.SetIsHitTestVisibleInChrome(b, true);
        b.MouseEnter += (_, _) => { b.Background = new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C)); glyph.Foreground = Brushes.White; };
        b.MouseLeave += (_, _) => { b.Background = Brushes.Transparent; glyph.Foreground = Fg; };
        b.MouseLeftButtonUp += (_, _) => { cts.Cancel(); Close(); };
        return b;
    }

    Border MakeButton(string text, Action click)
    {
        var t = new TextBlock { Text = text, FontSize = 12, Foreground = Fg, HorizontalAlignment = HorizontalAlignment.Center };
        var b = new Border
        {
            CornerRadius = new CornerRadius(4), Background = BtnBg, BorderBrush = BtnEdge, BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 5, 12, 6), MinWidth = 80, Margin = new Thickness(8, 0, 0, 0), Child = t
        };
        b.MouseEnter += (_, _) => b.Background = BtnHover;
        b.MouseLeave += (_, _) => b.Background = BtnBg;
        b.MouseLeftButtonDown += (_, e) => { b.Background = BtnPress; b.CaptureMouse(); e.Handled = true; };
        b.MouseLeftButtonUp += (_, e) =>
        {
            var p = e.GetPosition(b);
            bool inside = p.X >= 0 && p.Y >= 0 && p.X <= b.ActualWidth && p.Y <= b.ActualHeight;
            b.ReleaseMouseCapture();
            b.Background = inside ? BtnHover : BtnBg;
            if (inside) click();
        };
        return b;
    }

    static void Repaint(DependencyObject d)
    {
        if (d is UIElement u) u.InvalidateVisual();
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) Repaint(VisualTreeHelper.GetChild(d, i));
    }

    /// <summary>How much is really done; the bar glides towards it (see Glide).</summary>
    void SetBar(double v) => barReal = Math.Clamp(v, 0, 1);

    /// <summary>
    /// Moves the bar a little, about 30 times a second. At the start (the AI is loading, nothing done yet) a short piece
    /// slides across. Then the bar glides forward at the speed of "time left", catches up quickly when a page or picture
    /// is done, never goes backwards, never runs far past what is really done, and is full only when the file is saved.
    /// </summary>
    void Glide()
    {
        var now = DateTime.Now;
        double dt = glidedAt == default ? 0 : Math.Min(0.25, (now - glidedAt).TotalSeconds);
        glidedAt = now;
        double width = track.ActualWidth, sinceStart = (now - started).TotalSeconds;
        if (!finished && barReal <= 0.005 && barValue <= 0 && (fileEstimate <= 0 || sinceStart < 4))
        {
            double piece = width * 0.25, x = -piece + (width + piece) * (sinceStart % 1.4 / 1.4);
            fill.Margin = new Thickness(Math.Max(0, x), 0, 0, 0);
            fill.Width = Math.Max(0, Math.Min(width, x + piece) - Math.Max(0, x));
            return;
        }
        fill.Margin = new Thickness(0);
        if (barReal > barValue) barValue += (barReal - barValue) * Math.Min(1, dt * 6);     // catches up in half a second
        if (!finished)
        {
            double limit = Math.Min(0.99, barReal + 0.25);          // a slow picture: the bar slows down and waits here
            double left = shownLeft > 1 ? shownLeft : 60;
            if (barValue < limit) barValue += dt * (1 - barValue) / left * Math.Clamp((limit - barValue) / 0.1, 0, 1);
        }
        else if (barReal - barValue < 0.001)
        {
            barValue = barReal;
            glide.Stop();
        }
        fill.Width = Math.Max(0, width * barValue);
    }

    // ================= work =================
    void OnFilesArrived()
    {
        if (finished && !running)
            StartWork();                    // new files after the last batch finished
        else
        {
            UpdateCount();
            LookAhead();
        }
    }

    /// <summary>Estimates the waiting files in the background (a quick look, nothing is converted yet).</summary>
    async void LookAhead()
    {
        if (looking) return;
        looking = true;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        // the waiting files, and the current one if files were added after it started
        while (!Program.Pending.IsEmpty && Program.Pending.ToArray().Prepend(current)
                   .FirstOrDefault(p => p != null && !p.StartsWith(Program.SetupAiJob) && !expected.ContainsKey(p)) is { } next)
            expected[next] = await Task.Run(() => Converter.EstimateAsync(next));
        if (expected.Count > 1)
            Log.Write($"looked at the files in {clock.Elapsed.TotalSeconds:0.0} s: {expected.Count} files, {expected.Values.Sum():0} s expected");
        looking = false;
    }

    /// <summary>
    /// Several files: what is left of the current one (its estimate, then more and more its own speed) plus the
    /// estimates of the waiting ones, adjusted by how this PC did on the finished ones. "done" is the share of the
    /// whole batch, counted in the same seconds.
    /// </summary>
    bool BatchLeft(out double left, out double done)
    {
        left = done = 0;
        if (current == null || !expected.TryGetValue(current, out double size)) return false;
        // not before every waiting file was looked at: guessing the others from the first one gives a wild number
        if (Program.Pending.ToArray().Any(p => !p.StartsWith(Program.SetupAiJob) && !expected.ContainsKey(p))) return false;
        double rest = Program.Pending.ToArray().Sum(p => expected.TryGetValue(p, out var e) ? e : 0);
        double since = (DateTime.Now - fileStarted).TotalSeconds;
        double model = Math.Max(1, frac > 0.02 ? size * (1 - frac) : size - since);
        double own = frac > 0.1 ? since * (1 - frac) / frac : -1;
        double trust = own < 0 ? 0 : Math.Clamp((frac - 0.1) / 0.45, 0, 1);
        double pace = doneExpected <= 0 ? 1
                    : 1 + Math.Clamp(doneExpected / 30, 0, 1) * (Math.Clamp(doneSeconds / doneExpected, 0.5, 2) - 1);
        left = (1 - trust) * model + trust * own + rest * pace;
        done = (doneExpected + size * frac) / Math.Max(1, doneExpected + size + rest);
        return true;
    }

    void UpdateCount()
    {
        total = index + (running ? 1 : 0) + Program.Pending.Count;
        count.Text = total > 1 ? $"File {Math.Min(index + 1, total)} of {total}" : "";
    }

    async void StartWork()
    {
        if (running) return;
        running = true;
        finished = false;
        countdown?.Stop();
        cts = new CancellationTokenSource();
        index = 0;
        frac = 0;
        started = DateTime.Now;
        bigLogo.Visibility = Visibility.Visible;
        title.Text = "Converting to Markdown";
        detail.Foreground = Sub;
        detail.Text = "";
        eta.Text = "";
        buttons.Children.Clear();
        buttons.Children.Add(MakeButton("Cancel", Cancel));
        barValue = barReal = 0;
        barTotal = 0;
        doneExpected = doneSeconds = 0;
        current = null;
        glidedAt = default;
        glide.Start();
        ticker.Start();

        var done = new List<string>();
        var failed = new List<(string name, string why)>();
        bool cancelled = false;
        var progress = new Progress<Step>(s =>
        {
            if (!string.IsNullOrEmpty(s.Detail)) detail.Text = s.Detail;
            frac = Math.Clamp(s.Frac, 0, 1);
            if (s.Estimate > 0) fileEstimate = s.Estimate;   // from this PC's speed test: a time left straight away
            if (s.Left != -1) { directLeft = s.Left; directAt = DateTime.Now; }   // AI download: measured time left
        });

        while (true)
        {
            if (!Program.Pending.TryDequeue(out var path))
            {
                await Task.Delay(300);       // files selected together can arrive a moment apart
                if (!Program.Pending.TryDequeue(out path)) break;
            }
            frac = 0;
            fileEstimate = -1;
            directLeft = -1;
            fileStarted = DateTime.Now;
            UpdateCount();
            bool setup = path.StartsWith(Program.SetupAiJob);
            current = setup ? null : path;
            // one file alone needs no extra look: the converter sends its own estimate
            if (!setup && !Program.Pending.IsEmpty && !expected.ContainsKey(path)) expected[path] = await Task.Run(() => Converter.EstimateAsync(path));
            fileStarted = DateTime.Now;
            LookAhead();
            var setupModel = setup ? Ai.Find(path.Substring(Program.SetupAiJob.Length).Trim(':')) ?? Ai.Current : null;
            if (setup) title.Text = "Setting up the AI";
            file.Text = setup ? $"{setupModel.Name} for Convert to Markdown  ·  {setupModel.Size}, one time" : Path.GetFileName(path);
            detail.Text = "";
            var token = cts.Token;
            try
            {
                Log.Write("start " + path);
                string output = setup
                    ? await Task.Run(() => Ai.SetupAsync(setupModel, progress, token))
                    : await Task.Run(() => Converter.ConvertAsync(path, progress, token));
                done.Add(output);
                Log.Write("saved " + output);
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
                break;
            }
            catch (Exception e)
            {
                // a plain reason for the user; the full technical error goes to the log below
                failed.Add((setup ? "AI setup" : Path.GetFileName(path), setup ? e.Message : Converter.Explain(e)));
                Log.Write("failed " + path + ": " + e);
            }
            if (current != null && expected.TryGetValue(current, out double took))
            {
                doneExpected += took;
                doneSeconds += (DateTime.Now - fileStarted).TotalSeconds;
            }
            current = null;
            index++;
        }
        running = false;
        Finish(done, failed, cancelled);
    }

    void Tick()
    {
        if (finished) return;
        double overall = (index + frac) / Math.Max(total, 1);
        bool batch = BatchLeft(out double batchLeft, out double batchDone) && total > 1;
        if (batch) overall = batchDone;
        else if (total > 1 && looking)              // still looking at the waiting files (a few seconds)
        {
            eta.Text = "Calculating time left…";
            return;
        }
        SetBar(overall);
        if (total != barTotal)                      // files were added: the bar may step back to the new share
        {
            if (barTotal > 0) barValue = Math.Min(barValue, overall);
            barTotal = total;
        }
        double spent = (DateTime.Now - started).TotalSeconds;
        // the speed is measured from when real work starts (starting the AI and opening the file come first and
        // would make the first guesses far too long)
        if (workStart < 0 && overall > 0.005) { workStart = spent; workStartDone = overall; }
        double doneSince = overall - workStartDone, timeSince = spent - workStart;
        bool liveReady = workStart >= 0 && (doneSince > 0.1 || (doneSince > 0.03 && timeSince > 15));
        double live = liveReady ? timeSince * (1 - overall) / doneSince : -1;   // speed so far × part still to do

        double left;
        if (batch) left = batchLeft;
        else if (total == 1 && double.IsPositiveInfinity(directLeft))
        {
            eta.Text = "Waiting for the internet connection…";
            shownLeft = -1;                         // when data comes again, show the new time at once
            return;
        }
        // AI download: the time left measured from the download speed (it includes checking the files and the
        // first start of the AI); between two reports it is counted down with the clock
        else if (total == 1 && directLeft >= 0) left = Math.Max(1, directLeft - (DateTime.Now - directAt).TotalSeconds);
        else if (total == 1 && fileEstimate > 0)
        {
            // one file with an estimate from this PC's speed test: shown at once (no "Calculating…"); as the file
            // goes on, the live speed counts more and more, so a busy PC or an unusual file corrects it
            double sinceFile = (DateTime.Now - fileStarted).TotalSeconds;
            double model = Math.Max(3, frac > 0 ? fileEstimate * (1 - frac) : fileEstimate - sinceFile);
            double trustLive = live < 0 ? 0 : Math.Clamp((doneSince - 0.05) / 0.45, 0, 1);
            left = (1 - trustLive) * model + trustLive * live;
        }
        else if (!liveReady)
        {
            if (workStart >= 0) eta.Text = "Calculating time left…";   // too early: one slow picture would give a wild guess
            return;
        }
        else left = live;

        // A guess only changes when the file reports progress (a page or a picture done), so between two reports it
        // is counted down with the clock: "time left at the last report" minus the time since.
        if (overall != lastOverall || targetAt == default)
        {
            lastOverall = overall;
            targetLeft = left;
            targetAt = DateTime.Now;
        }
        double target = Math.Max(1, targetLeft - (DateTime.Now - targetAt).TotalSeconds);

        // The shown number ticks down every second like a timer, and moves gently towards the newest guess
        // (about 2-3 seconds to catch up) instead of jumping.
        double dt = shownAt == default ? 0 : (DateTime.Now - shownAt).TotalSeconds;
        shownAt = DateTime.Now;
        shownLeft = shownLeft < 0 ? target : Math.Max(0, shownLeft - dt);
        // a longer guess (things got slower) is followed quickly; a shorter one only gently, so quick text pages
        // near the end can't make the timer race ahead
        shownLeft += (target - shownLeft) * (target > shownLeft ? 0.12 : 0.03);
        int s = (int)Math.Round(shownLeft);
        eta.Text = s >= 60 * 60 ? $"About {s / 3600} h {s % 3600 / 60} min left"
                 : s >= 60 ? (s % 60 == 0 ? $"About {s / 60} min left" : $"About {s / 60} min {s % 60} s left")
                 : s >= 3 ? $"About {s} seconds left"
                 : "Almost done";
        if (spent - lastEtaLog >= 10) { lastEtaLog = spent; Log.Write($"time left shown: {eta.Text} (guess {shownLeft:0} s)"); }
    }

    double shownLeft = -1, targetLeft, lastOverall = -1;
    DateTime shownAt, targetAt;

    double lastEtaLog = -100, workStart = -1, workStartDone;   // -100: the first guess shown is logged at once
    double fileEstimate = -1;                         // seconds for the current file, from the speed test (-1 = none)
    double directLeft = -1;                           // AI download: seconds left as measured (-1 = none, +∞ = stalled)
    DateTime directAt;
    DateTime fileStarted = DateTime.Now;


    void Finish(List<string> done, List<(string name, string why)> failed, bool cancelled)
    {
        finished = true;
        ticker.Stop();
        Ai.Stop();                                           // the AI only runs while converting
        if (cancelled)
        {
            Close();
            return;
        }
        SetBar(1);
        count.Text = "";
        eta.Text = "";
        bigLogo.Visibility = Visibility.Collapsed;          // text only, like Windows
        title.Text = failed.Count > 0 && done.Count == 0 ? "Couldn't convert"
                   : failed.Count > 0 ? "Completed with errors"
                   : "Conversion complete";
        if (done.Count == 1 && done[0] == "AI")
        {
            title.Text = failed.Count > 0 ? title.Text : "The AI is ready";
            file.Text = $"Pictures, handwriting and page layouts will now be read by {Ai.ModelName}.";
        }
        else if (done.Count == 1)
        {
            string dir = Path.GetDirectoryName(done[0]);
            string folder = Path.GetFileName(dir);
            file.Text = $"{Path.GetFileName(done[0])} was saved to {(string.IsNullOrEmpty(folder) ? dir : folder)}";
        }
        else
            file.Text = done.Count > 1 ? $"{done.Count} Markdown files were saved" : "No file was saved";

        detail.Text = string.Join("\n", failed.Take(4).Select(f => $"{f.name}: {Short(f.why, 240)}"))
                    + (failed.Count > 4 ? $"\n…and {failed.Count - 4} more" : "");
        detail.Foreground = failed.Count > 0 ? Err : Sub;
        buttons.Children.Clear();
        buttons.Children.Add(MakeButton("Close", Close));

        if (done.Count > 0 && failed.Count == 0)
        {
            // like Windows file copy: show "complete" for a moment, then close by itself
            countdown = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            bool backToSettings = Program.BackToSettings && done.Count == 1 && done[0] == "AI";
            countdown.Tick += (_, _) => { countdown.Stop(); if (backToSettings) ReturnToSettings(); else Close(); };
            countdown.Start();
        }
    }

    bool handingOver;                                 // Settings takes over: closing this window must not stop its AI

    /// <summary>After an AI download started from Settings: open Settings again (it then tests the new AI's speed).</summary>
    void ReturnToSettings()
    {
        Program.BackToSettings = false;
        handingOver = true;
        var w = new SettingsWindow();
        Application.Current.MainWindow = w;
        w.ContentRendered += (_, _) => Close();      // close this one only once Settings is drawn
        w.Show();
    }

    void Cancel()
    {
        cts.Cancel();
        buttons.Children.Clear();
        detail.Text = "Stopping after the current step…";
    }

    static string Short(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1) + "…";

    // ================= Windows 11 look =================
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        try
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            // only our own close button: no system menu, minimize or maximize buttons
            long style = GetWindowLongPtr(hwnd, -16).ToInt64();
            style &= ~(0x00080000L | 0x00020000L | 0x00010000L);
            SetWindowLongPtr(hwnd, -16, new IntPtr(style));
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0027);   // NOMOVE|NOSIZE|NOZORDER|FRAMECHANGED

            int v = dark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, 20, ref v, 4);              // dark frame
            v = 2;
            DwmSetWindowAttribute(hwnd, 33, ref v, 4);              // rounded corners
            bool glass = false;
            if (Environment.OSVersion.Version.Build >= 22621)
            {
                v = 3;                                              // 3 = acrylic backdrop
                glass = DwmSetWindowAttribute(hwnd, 38, ref v, 4) == 0;
            }
            if (glass)
            {
                HwndSource.FromHwnd(hwnd).CompositionTarget.BackgroundColor = Colors.Transparent;
                Background = Glass;            // mostly the window color, a little of what is behind
            }
        }
        catch (Exception ex)
        {
            Log.Write("window effects not applied: " + ex.Message);
        }
        FollowTheme(this, () => dark, UseTheme);
    }

    void UseTheme(bool isDark) => Recolor(this, () => { dark = isDark; MakeBrushes(); });

    // ---------------- light / dark while a window is open ----------------
    /// <summary>Calls <paramref name="use"/> when Windows switches between light and dark while the window is open.</summary>
    internal static void FollowTheme(Window window, Func<bool> isDark, Action<bool> use)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        HwndSource.FromHwnd(hwnd)?.AddHook((IntPtr h, int message, IntPtr w, IntPtr l, ref bool handled) =>
        {
            // WM_SETTINGCHANGE "ImmersiveColorSet": the colors in Windows Settings changed
            if (message == 0x001A && System.Runtime.InteropServices.Marshal.PtrToStringUni(l) == "ImmersiveColorSet")
                window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    bool now = IsDarkMode();
                    if (now == isDark()) return;
                    use(now);
                    int v = now ? 1 : 0;
                    DwmSetWindowAttribute(hwnd, 20, ref v, 4);      // the frame and the see-through layer
                }));
            return IntPtr.Zero;
        });
    }

    /// <summary>
    /// Makes the window's brushes again and pours the new colors into the old brush objects. Everything already on
    /// screen uses those objects, so it changes at once and nothing is rebuilt (a download or conversion goes on).
    /// </summary>
    internal static void Recolor(Window window, Action makeBrushes)
    {
        var fields = window.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                           .Where(f => f.FieldType == typeof(Brush)).ToList();
        var old = fields.Select(f => f.GetValue(window) as SolidColorBrush).ToList();
        makeBrushes();
        for (int i = 0; i < fields.Count; i++)
            if (old[i] != null && fields[i].GetValue(window) is SolidColorBrush fresh)
            {
                old[i].Color = fresh.Color;
                fields[i].SetValue(window, old[i]);
            }
    }

    internal static bool IsDarkMode()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int i && i == 0;
        }
        catch { return false; }
    }

    static SolidColorBrush C(byte a, byte r, byte g, byte b) => new(Color.FromArgb(a, r, g, b));

    void MakeBrushes()
    {
        if (dark)
        {
            Fg = C(255, 255, 255, 255); Sub = C(255, 0xC5, 0xC5, 0xC5); Err = C(255, 0xFF, 0x99, 0xA4);
            Head = C(0x1F, 255, 255, 255);               // more frosted title area
            Line = C(0x26, 255, 255, 255);
            Track = C(0x66, 0, 0, 0);
            BtnBg = C(0x0F, 255, 255, 255); BtnHover = C(0x15, 255, 255, 255); BtnPress = C(0x08, 255, 255, 255);
            BtnEdge = C(0x18, 255, 255, 255);
            Solid = C(255, 0x20, 0x20, 0x20); Glass = C(0xCC, 0x20, 0x20, 0x20);
        }
        else
        {
            Fg = C(255, 0x1B, 0x1B, 0x1B); Sub = C(255, 0x5C, 0x5C, 0x5C); Err = C(255, 0xC4, 0x2B, 0x1C);
            Head = C(0x99, 255, 255, 255);
            Line = C(0x1A, 0, 0, 0);
            Track = C(0x1A, 0, 0, 0);
            BtnBg = C(0xB3, 255, 255, 255); BtnHover = C(0x80, 0xF9, 0xF9, 0xF9); BtnPress = C(0x4D, 0xF9, 0xF9, 0xF9);
            BtnEdge = C(0x29, 0, 0, 0);
            Solid = C(255, 0xF3, 0xF3, 0xF3); Glass = C(0xCC, 0xF3, 0xF3, 0xF3);
        }
        Bar = C(255, 0x2A, 0x78, 0xD6);                  // the same blue as the buttons
    }

    internal static ImageSource LoadLogo(int size)
    {
        try
        {
            using var s = typeof(MainWindow).Assembly.GetManifestResourceStream("markdown.ico");
            var dec = new IconBitmapDecoder(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var frames = dec.Frames.OrderBy(f => f.PixelWidth).ToList();
            return frames.FirstOrDefault(f => f.PixelWidth >= size * 2) ?? frames.Last();   // sharp on scaled screens
        }
        catch { return null; }
    }
}
