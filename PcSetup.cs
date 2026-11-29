// "Set up for this PC": a quick look at the PC, a short AI speed test with built-in samples, and the choice
// More accurate / Faster with time estimates (the recommended one is marked). It is a page of the Settings
// window (same look), shown once after the AI is set up and reopenable from Settings any time.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ConvertToMarkdown;

/// <summary>What this PC has, and how fast the AI is on it.</summary>
static class PcCheck
{
    public record Info(string Gpu, double GpuGb, double RamGb, string Cpu, int Cores, double FreeGb);

    /// <summary>
    /// The AI to suggest for this PC (stage 8 tests): Gemma 4 on a graphics card with 6 GB or more (faster there, better
    /// handwriting and small text); Qwen3-VL on smaller cards or without one (smaller download, needs about 4 GB).
    /// </summary>
    public static string SuggestedModel(Info i) => i.GpuGb >= 6 ? "gemma" : "qwen";

    /// <summary>The AI's speed in seconds: one picture, one group of handwriting notes, and for "Describe layout and
    /// pictures": one page layout and one picture described.</summary>
    public record Speed(string Device, double PictureSec, double NoteSec, double LayoutSec, double PictureDescribeSec, bool Readable, DateTime When, string Model, string Pc = "");

    // ---------------- the PC ----------------
    public static Info Look()
    {
        var (gpu, gb) = Graphics();
        double free = 0;
        try { free = new DriveInfo(Path.GetPathRoot(Program.DataDir)).AvailableFreeSpace / 1073741824.0; } catch { }
        string cpu = "";
        try { cpu = (Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "") as string ?? "").Trim(); } catch { }
        return new Info(gpu, gb, Ram(), cpu, Environment.ProcessorCount, free);
    }

    /// <summary>The graphics card with the most memory (Windows keeps the list in the registry).</summary>
    static (string name, double gb) Graphics()
    {
        string best = null;
        double bestGb = 0;
        try
        {
            using var cls = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
            foreach (var sub in cls?.GetSubKeyNames() ?? Array.Empty<string>())
            {
                if (!sub.All(char.IsDigit)) continue;
                try
                {
                    using var k = cls.OpenSubKey(sub);
                    if (k?.GetValue("DriverDesc") is not string name) continue;
                    if (name.Contains("Basic Display") || name.Contains("Remote") || name.Contains("Virtual")) continue;
                    double gb = k.GetValue("HardwareInformation.qwMemorySize") switch
                    {
                        long l => l / 1073741824.0,
                        byte[] b when b.Length >= 8 => BitConverter.ToInt64(b, 0) / 1073741824.0,
                        _ => k.GetValue("HardwareInformation.MemorySize") switch
                        {
                            int i => (uint)i / 1073741824.0,
                            byte[] b when b.Length >= 4 => BitConverter.ToUInt32(b, 0) / 1073741824.0,
                            _ => 0
                        }
                    };
                    if (best == null || gb > bestGb) { best = name; bestGb = gb; }
                }
                catch { }
            }
        }
        catch { }
        return (best ?? "", bestGb);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus
    {
        public uint Length, Load;
        public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirtual, AvailVirtual, AvailExtended;
    }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus m);

    static double Ram()
    {
        var m = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref m) ? m.TotalPhys / 1073741824.0 : 0;
    }

    // ---------------- built-in samples (drawn by the app, nothing is downloaded) ----------------
    /// <summary>A slide-like picture with a title and a few lines with numbers. Each variant is a little different,
    /// so the AI can't reuse its earlier work and the time is real.</summary>
    public static byte[] SamplePicture(int variant) => Render(900, 540, dc =>
    {
        string[] titles = { "Quarterly sales review", "Monthly team update", "Project plan", "Store opening checklist" };
        string[][] all =
        {
            new[] { "• Revenue grew 12% to $4.8 million", "• Two new stores opened in March", "• Online orders: 18,450 (up from 15,200)",
                    "• Returns fell to 2.1% of sales", "• Next step: hire 3 more staff by June" },
            new[] { "• Customer calls answered: 18,450", "• Average waiting time: 2 min 40 s", "• New office opens on 14 May",
                    "• Training budget: $12,300 (up 8%)", "• Next meeting: Tuesday at 10:30" },
            new[] { "• Phase 1: design (6 weeks)", "• Phase 2: build and test (10 weeks)", "• Budget: $48,000",
                    "• Team: 5 people, 2 part-time", "• Launch: 1 September" },
            new[] { "• Signs and lights installed", "• Stock delivered: 1,240 items", "• Staff trained: 9 of 12",
                    "• Opening hours: 9:00 to 21:00", "• Grand opening: Friday 18:00" }
        };
        Write(dc, titles[variant % 4], 50, 40, 40, "Segoe UI", true);
        var lines = all[variant % 4];
        for (int i = 0; i < lines.Length; i++) Write(dc, lines[i], 70, 140 + 70 * i, 30, "Segoe UI");
    });

    /// <summary>A whole page (title, paragraphs, a picture box), as the layout description sees one.</summary>
    public static byte[] SamplePage() => Render(594, 768, dc =>
    {
        Write(dc, "Annual report 2026", 40, 36, 26, "Segoe UI", true);
        string[] para =
        {
            "This report sums up the year: sales, staff and the plans",
            "for next year. Sales grew in every region, and two new",
            "stores opened. Costs stayed close to the budget."
        };
        for (int i = 0; i < para.Length; i++) Write(dc, para[i], 40, 92 + 22 * i, 15, "Segoe UI");
        dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xDD, 0xE8, 0xF5)), new Pen(Brushes.Gray, 1), new Rect(40, 180, 250, 170));
        Write(dc, "Sales by region (chart)", 60, 255, 14, "Segoe UI");
        string[] side = { "North: $1.9 million", "South: $1.4 million", "East: $0.9 million", "West: $0.6 million" };
        for (int i = 0; i < side.Length; i++) Write(dc, side[i], 310, 190 + 26 * i, 15, "Segoe UI");
        Write(dc, "Next year", 40, 380, 20, "Segoe UI", true);
        string[] more = { "• Open three more stores", "• Train all new staff in the first month", "• Keep costs within 2% of the budget" };
        for (int i = 0; i < more.Length; i++) Write(dc, more[i], 50, 420 + 24 * i, 15, "Segoe UI");
        Write(dc, "Page 4", 270, 730, 12, "Segoe UI");
    });

    /// <summary>Two short handwritten-style notes, one under the other, like the app sends for pen notes.</summary>
    public static byte[] SampleNotes(int variant)
    {
        string[][] notes =
        {
            new[] { "Call the supplier → Monday", "Check total = 1,250" },
            new[] { "Send the report to Sara", "Room 12 at 3 pm" },
            new[] { "Buy paper + ink", "Ask about the price" }
        };
        var n = notes[variant % notes.Length];
        return Render(760, 200, dc =>
        {
            Write(dc, n[0], 30, 24, 44, "Ink Free, Segoe Print");
            Write(dc, n[1], 30, 112, 44, "Ink Free, Segoe Print");
        });
    }

    static byte[] Render(int w, int h, Action<DrawingContext> draw)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, w, h));
            draw(dc);
        }
        var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(v);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }

    static void Write(DrawingContext dc, string s, double x, double y, double size, string font, bool bold = false)
    {
        var ft = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily(font), FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal),
            size, Brushes.Black, 1.0);
        dc.DrawText(ft, new Point(x, y));
    }

    // ---------------- the speed test ----------------
    /// <summary>
    /// Starts the AI, asks one warm-up question, then times 2 sample pictures and 2 sample handwriting groups
    /// (about 20-60 s). The pictures are made before (they need the window's thread).
    /// </summary>
    public static async Task<Speed> TestAsync(byte[][] pictures, byte[][] notes, byte[] page, IProgress<string> say, CancellationToken ct)
    {
        say.Report("Starting the AI…");
        if (!await Ai.EnsureRunningAsync(null, ct)) throw new InvalidOperationException(Ai.Status);
        say.Report("Warming up…");
        await Ai.AskAsync(Converter.NotesPrompt(2), notes[2], 120, false, ct);
        double pic = 0, note = 0;
        string answer = "";
        for (int i = 0; i < 2; i++)
        {
            say.Report($"Reading a sample picture ({i + 1} of 2)…");
            var sw = Stopwatch.StartNew();
            string a = await Ai.AskAsync(Ai.PictureTextPrompt, pictures[i], 900, false, ct);
            pic += sw.Elapsed.TotalSeconds;
            if (i == 0) answer = a;
        }
        for (int i = 0; i < 2; i++)
        {
            say.Report($"Reading sample handwriting ({i + 1} of 2)…");
            var sw = Stopwatch.StartNew();
            await Ai.AskAsync(Converter.NotesPrompt(2), notes[i], 120, false, ct);
            note += sw.Elapsed.TotalSeconds;
        }
        // "Describe layout and pictures": the page layout (same size and limit as in a PDF) and one picture described
        say.Report("Describing a sample page…");
        var clock = Stopwatch.StartNew();
        await Ai.AskAsync(Ai.DescribePrompt, page, 200, false, ct);
        double layout = clock.Elapsed.TotalSeconds;
        say.Report("Describing a sample picture…");
        clock.Restart();
        await Ai.AskAsync(Ai.PicturePrompt, pictures[2], 900, false, ct);
        double picDescribe = clock.Elapsed.TotalSeconds;

        bool readable = answer.Replace(",", "").Contains("18450") && answer.Contains("Revenue", StringComparison.OrdinalIgnoreCase);
        var s = new Speed(Ai.Device, pic / 2, note / 2, layout, picDescribe, readable, DateTime.Now, Ai.Current.Id);
        Log.Write($"PC test: AI on the {s.Device}, picture {s.PictureSec:0.0} s, handwriting {s.NoteSec:0.0} s, " +
                  $"page layout {s.LayoutSec:0.0} s, picture described {s.PictureDescribeSec:0.0} s, answer {(readable ? "right" : "WRONG")}");
        return s;
    }

    // ---------------- estimates for a typical file ----------------
    // A general example, the same for everyone: a 20-page PDF with 10 pictures and handwriting on a few pages
    // (about 8 handwriting questions). Time = starting the AI and reading the typed text (Fixed) + one question
    // per picture + one per handwriting group; with "Describe layout and pictures" also one layout question per
    // page, and each picture is described as well as read. (Checked against real files: see CLAUDE.md, stage 7.)
    public const int Pages = 20, Pictures = 10;
    const double NoteGroups = 8, Fixed = 11;

    public static (double fast, double accurate) Estimate(Speed s, bool describe)
    {
        double fast = Fixed + Pictures * (describe ? s.PictureDescribeSec : s.PictureSec) + (describe ? Pages * s.LayoutSec : 0);
        return (fast, fast + NoteGroups * s.NoteSec);
    }

    /// <summary>
    /// Seconds for the AI to read one real picture of this size (in pixels, before the app shrinks it to
    /// <paramref name="maxSide"/>): the test picture's time × how much bigger it is. The AI's work grows with the
    /// picture's area (it reads it in small squares); the test picture is 900 × 540.
    /// </summary>
    public static double PictureSeconds(Speed s, double widthPx, double heightPx, bool describe, int maxSide = 1600)
    {
        double scale = Math.Min(1.0, maxSide / Math.Max(1, Math.Max(widthPx, heightPx)));
        double area = widthPx * scale * heightPx * scale;
        double factor = Math.Clamp(area / (900.0 * 540.0), 0.35, 5);
        return (describe ? s.PictureDescribeSec : s.PictureSec) * factor;
    }

    /// <summary>More accurate is recommended when it isn't much slower: on a graphics card, and at most
    /// 60% longer or under 2 minutes for the typical file.</summary>
    public static bool RecommendAccurate(Speed s, bool describe)
    {
        var (fast, acc) = Estimate(s, describe);
        return s.Device == "graphics card" && (acc <= 1.6 * fast || acc <= 120);
    }

    public static string Time(double sec)
    {
        if (sec < 55) return $"{Math.Max(10, Math.Round(sec / 5) * 5):0} seconds";
        if (sec >= 600) return $"{Math.Round(sec / 60):0} minutes";
        int s = (int)(Math.Round(sec / 10) * 10);
        return s % 60 == 0 ? $"{s / 60} min" : $"{s / 60} min {s % 60} s";
    }

    static string N(double v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    static double D(string v) => double.Parse(v, CultureInfo.InvariantCulture);

    // Saved results: one per AI (so switching AI doesn't test again), separated by new lines. Each remembers the PC's
    // hardware: after a change of graphics card, processor or memory the results don't count and the AI is tested again.

    /// <summary>Graphics card and its memory, processor and RAM.</summary>
    static string Hardware => hardware ??= Look() is var i
        ? $"{i.Gpu}, {i.GpuGb:0} GB, {i.Cpu}, {i.RamGb:0} GB".Replace('|', '/').Replace('\n', ' ') : "";
    static string hardware;

    static string Line(Speed s) => string.Join("|", "v4", s.Device, N(s.PictureSec), N(s.NoteSec), N(s.LayoutSec), N(s.PictureDescribeSec),
        s.Readable ? "1" : "0", s.When.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), s.Model, s.Pc);

    /// <summary>One saved line, or null. "v3" did not record the hardware (it is taken to be this PC); the older "v2"
    /// did not record the AI either (Model is empty, so it is tested again).</summary>
    static Speed Parse(string line)
    {
        try
        {
            var p = line.Split('|');
            if (p.Length < 8 || (p[0] != "v2" && p[0] != "v3" && p[0] != "v4")) return null;
            return new Speed(p[1], D(p[2]), D(p[3]), D(p[4]), D(p[5]), p[6] == "1",
                             DateTime.ParseExact(p[7], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                             p.Length > 8 ? p[8] : "", p.Length > 9 ? p[9] : Hardware);
        }
        catch { return null; }
    }

    static List<Speed> All(string saved) => (saved ?? "").Split('\n').Select(Parse).Where(s => s != null).ToList();

    /// <summary>The saved results with this one added (it replaces the same AI's old one and any from other hardware).</summary>
    public static string Save(string saved, Speed s) => string.Join("\n",
        All(saved).Where(o => o.Model.Length > 0 && o.Model != s.Model && o.Pc == Hardware)
                  .Append(s with { Pc = Hardware }).Select(Line));

    /// <summary>The result for the AI in use, or else the latest one (good enough for "time left"), or null.</summary>
    public static Speed Load(string saved) => ForCurrentAi(saved) ?? All(saved).LastOrDefault();

    /// <summary>The result for the AI in use, measured on this PC's hardware, or null (then Settings tests it).</summary>
    public static Speed ForCurrentAi(string saved) => All(saved).LastOrDefault(s => s.Model == Ai.Current.Id && s.Pc == Hardware);
}

/// <summary>The Speed section at the top of Settings: Faster / More accurate with times from this PC's test.</summary>
partial class SettingsWindow
{
    readonly StackPanel speedPanel = new();
    PcCheck.Info pcInfo;
    CancellationTokenSource testCts;
    bool testing, testHooked, testDeclined;
    TextBlock testStatus;
    string testProblem;

    /// <summary>Opened from the first-run setup or --setup-pc: Settings, with the speed test if there is none yet.</summary>
    void ShowPcPage() => ShowSettingsPage();

    /// <summary>No result for the AI in use on this hardware (each AI is tested once): test straight away, once the
    /// window is open. Not again by itself after the user pressed Cancel.</summary>
    void StartTestIfNeeded()
    {
        if (!Ai.Enabled || testing || testDeclined || testProblem != null || PcCheck.ForCurrentAi(Settings.PcTest) != null) return;
        if (IsLoaded) { _ = RunTestAsync(); return; }
        RoutedEventHandler start = null;
        start = (_, _) => { Loaded -= start; _ = RunTestAsync(); };     // before that, updates can't reach the window
        Loaded += start;
    }

    TextBlock Para(string text, bool warn = false) => new()
    {
        Text = text, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0),
        Foreground = warn ? Warn : Sub
    };

    /// <summary>A small clickable word in the accent color ("Advanced settings").</summary>
    TextBlock Link(string text, Action click)
    {
        var t = new TextBlock { Text = text, FontSize = 12, Foreground = AccentText, Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Left };
        t.MouseEnter += (_, _) => t.TextDecorations = TextDecorations.Underline;
        t.MouseLeave += (_, _) => t.TextDecorations = null;
        t.MouseLeftButtonUp += (_, _) => click();
        return t;
    }

    /// <summary>Grey text on the left, a normal button on the right ("Test this PC", "Cancel").</summary>
    UIElement LineWithButton(TextBlock text, string label, Action click)
    {
        var row = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        text.Margin = new Thickness(0, 0, 8, 0);
        text.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(text);
        var b = MakeButton(label, click, false);
        b.Margin = new Thickness(0);
        b.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(b, 1);
        row.Children.Add(b);
        return row;
    }

    /// <summary>"This PC: graphics card · free space · Test again" on the Advanced page.</summary>
    UIElement PcInfoLine()
    {
        pcInfo ??= PcCheck.Look();
        var i = pcInfo;
        string name = i.Gpu.Replace("NVIDIA GeForce ", "").Replace("(TM)", "").Replace("(R)", "");
        string gpu = i.Gpu.Length == 0 ? "No graphics card found" : i.GpuGb >= 0.5 ? $"{name} ({i.GpuGb:0} GB)" : name;
        // free space on the drive of the AI files (the drive that matters for them), with its letter
        string free = "";
        try
        {
            string drive = Path.GetPathRoot(Path.GetFullPath(Ai.ModelDir));
            free = $"  ·  {new DriveInfo(drive).AvailableFreeSpace / 1073741824.0:0} GB free on {drive.TrimEnd('\\')}";
        }
        catch { }
        string info = (i.Gpu.Length > 0 ? i.Gpu + "\n" : "") + $"{i.RamGb:0} GB memory";
        if (PcCheck.Load(Settings.PcTest) is { } s)
            info += $"\nSpeed tested {s.When.ToString("d MMM yyyy", CultureInfo.InvariantCulture)} on the {s.Device}" +
                    (Ai.Find(s.Model) is { } m ? $" with {m.Name}" : "") + ".";
        // the test's progress and result are shown on the Settings page, so go there
        return InfoRow("This PC", info, gpu + free, Ai.Enabled ? "Test again" : null,
                       () => { testDeclined = false; ShowSettingsPage(); _ = RunTestAsync(); });
    }

    /// <summary>Fills the speed part of Settings: More accurate / Faster with this PC's times (or why there are none).</summary>
    void RefreshSpeed()
    {
        speedPanel.Children.Clear();
        if (!Ai.Enabled)
        {
            bool installed = Ai.ServerExe != null && Ai.Models.Any(Ai.HasModel);
            speedPanel.Children.Add(Para((installed ? "The AI is off" : "The AI is not set up") +
                ": pictures and handwriting are read by the quick built-in reader (fast, less accurate)."));
            return;
        }

        var s = testing ? null : PcCheck.ForCurrentAi(Settings.PcTest);
        bool describe = Settings.Describe;                     // the times follow the user's own settings
        double fast = 0, acc = 0;
        if (s != null) (fast, acc) = PcCheck.Estimate(s, describe);
        string Shown(double seconds) => testing ? "…" : s == null ? "" : "about " + PcCheck.Time(seconds);
        bool? recommendAccurate = s == null ? null : PcCheck.RecommendAccurate(s, describe);
        void Pick(bool accurate) { Settings.HandwritingAi = accurate; Settings.PcSetupDone = true; RefreshSpeed(); }

        speedPanel.Children.Add(Choice("More accurate", "AI reads handwriting", Shown(acc),
            recommendAccurate == true, Settings.HandwritingAi, () => Pick(true)));
        speedPanel.Children.Add(Choice("Faster", "Quick reading of handwriting", Shown(fast),
            recommendAccurate == false, !Settings.HandwritingAi, () => Pick(false)));

        if (testing)
        {
            testStatus = Para("Testing the AI's speed…");
            speedPanel.Children.Add(LineWithButton(testStatus, "Cancel", () => { testDeclined = true; testCts?.Cancel(); }));
            return;
        }
        if (testProblem != null) speedPanel.Children.Add(Para(testProblem, true));
        if (s == null)
        {
            speedPanel.Children.Add(LineWithButton(Para("Test this PC to see the times."), "Test this PC",
                () => { testDeclined = false; _ = RunTestAsync(); }));
            return;
        }
        var example = new StackPanel { Orientation = Orientation.Horizontal };
        example.Children.Add(new TextBlock { Text = $"Example: {PcCheck.Pages}-page PDF with {PcCheck.Pictures} pictures", FontSize = 12, Foreground = Sub });
        example.Children.Add(Info("With a little handwriting. Your own files can take more or less time: while converting, " +
                                  "the time left counts your file's real pictures."));
        speedPanel.Children.Add(example);
        if (s.Device != "graphics card")
            speedPanel.Children.Add(Para("The AI runs on the processor on this PC, so pictures are slow.", true));
        if (!s.Readable)
            speedPanel.Children.Add(Para("The AI's test answer looked wrong. If results look odd, turn off the AI in Advanced settings.", true));
        if (fast > 300)
            speedPanel.Children.Add(Para("Tip: turning off the AI in Advanced settings is much faster (less accurate)."));
    }

    /// <summary>One choice in a box (only one is on): title, one short line, "Recommended for this PC", and the time.</summary>
    UIElement Choice(string title, string line, string time, bool recommended, bool on, Action pick)
    {
        var dot = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = AccentFg, Visibility = on ? Visibility.Visible : Visibility.Hidden,
                               HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var ring = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Child = dot,
                                Background = on ? Accent : Brushes.Transparent, BorderBrush = on ? Accent : Sub,
                                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        var texts = new StackPanel();
        texts.Children.Add(new TextBlock { Text = title, FontSize = 13, Foreground = Fg });
        texts.Children.Add(new TextBlock { Text = line, FontSize = 12, Foreground = Sub });
        if (recommended) texts.Children.Add(new TextBlock { Text = "Recommended for this PC", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = AccentText });
        var right = new TextBlock { Text = time, FontSize = 13, Foreground = AccentText, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(texts, 1);
        Grid.SetColumn(right, 2);
        row.Children.Add(ring);
        row.Children.Add(texts);
        row.Children.Add(right);
        var box = new Border
        {
            CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(on ? 2 : 1), BorderBrush = on ? Accent : Line,
            Padding = on ? new Thickness(10, 7, 10, 7) : new Thickness(11, 8, 11, 8), Margin = new Thickness(0, 0, 0, 6),
            Background = Card, Child = row, Cursor = Cursors.Hand
        };
        box.MouseEnter += (_, _) => { if (!on) box.Background = Hover; };
        box.MouseLeave += (_, _) => box.Background = Card;
        box.MouseLeftButtonUp += (_, _) => { if (!on) pick(); };
        return box;
    }

    async Task RunTestAsync()
    {
        if (testing) return;
        if (!testHooked)
        {
            testHooked = true;
            // only while the test runs: afterwards the AI may already be working for a conversion
            Closed += (_, _) => { if (testing) { testCts?.Cancel(); Ai.Stop(); } };
        }
        testing = true;
        testProblem = null;
        testCts = new CancellationTokenSource();
        RefreshSpeed();
        try
        {
            // the sample pictures are drawn here, on the window's thread
            var pictures = new[] { PcCheck.SamplePicture(0), PcCheck.SamplePicture(1), PcCheck.SamplePicture(2) };
            var notes = new[] { PcCheck.SampleNotes(0), PcCheck.SampleNotes(1), PcCheck.SampleNotes(2) };
            var page = PcCheck.SamplePage();
            var say = new Progress<string>(t => Dispatcher.BeginInvoke(() => { if (testStatus != null) testStatus.Text = t; }));
            var result = await PcCheck.TestAsync(pictures, notes, page, say, testCts.Token);
            Settings.PcTest = PcCheck.Save(Settings.PcTest, result);
            if (!Settings.PcSetupDone)                         // first time: pick the recommended one for the user
            {
                Settings.HandwritingAi = PcCheck.RecommendAccurate(result, Settings.Describe);
                Settings.PcSetupDone = true;
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception e)
        {
            Log.Write("PC test: " + e);
            testProblem = "The speed test didn't work: " + (Ai.Status.Length > 0 ? Ai.Status : "the AI didn't answer") + ".";
        }
        finally
        {
            testing = false;
            Ai.Stop();                                         // the AI only runs while it is needed
        }
        if (!IsVisible) return;
        if (onAdvancedPage) ShowAdvancedPage(); else ShowSettingsPage();
    }
}
