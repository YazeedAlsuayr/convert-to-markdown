// Setup with welcome screens: Welcome -> choose the AI -> where to add it -> installing -> done.
// The Store version (firstRun) shows only Welcome -> choose the AI -> downloading -> done:
// Windows has already installed the app and added the menu entries.
// Same frosted Windows 11 look as the rest of the app.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace ConvertToMarkdown;

class SetupWindow : Window
{
    bool dark = MainWindow.IsDarkMode();
    Brush Fg, Sub, Head, Line, Card, BtnBg, BtnHover, BtnPress, BtnEdge, Accent, AccentText, AccentFg, AccentSoft, Hover, Solid, Track, Bar, Green, Orange, Danger, Glass;
    static readonly FontFamily Ui = new("Segoe UI Variable Text, Segoe UI");
    static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    readonly StackPanel page = new() { Margin = new Thickness(24, 20, 24, 20) };
    readonly StackPanel buttons = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
    readonly TextBlock footNote = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };

    // choices
    string model = "qwen";                  // qwen, gemma or none
    bool describe = false, openWith = true, startMenu = true, topMenu = MenuPackage.Available;
    CancellationTokenSource cts;
    bool installing;
    readonly bool firstRun;
    readonly bool preview;                  // --preview-setup: shows the screens, downloads and changes nothing
    string aiFolder = Ai.ModelDir;          // where the AI model files will be used from (chosen with Change…)
    PcCheck.Info pc;

    bool HasModelHere(Ai.Model m) => m != null && Ai.HasModelIn(aiFolder, m);

    public SetupWindow(bool firstRun = false, bool preview = false)
    {
        this.firstRun = firstRun;
        this.preview = preview;
        MakeBrushes();
        Title = firstRun ? "Welcome to Convert to Markdown" : "Convert to Markdown Setup";
        Width = 500;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Solid;
        FontFamily = Ui;
        Foreground = Fg;
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        Icon = MainWindow.LoadLogo(32);
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 32, GlassFrameThickness = new Thickness(-1), ResizeBorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false
        });
        footNote.Foreground = Sub;

        var root = new StackPanel();
        root.Children.Add(HeaderBar());
        root.Children.Add(page);
        root.Children.Add(new Border { Height = 1, Background = Line });
        // text on the left, buttons on the right: the text wraps instead of running under the buttons
        var foot = new Grid { Margin = new Thickness(24, 12, 24, 12), ColumnDefinitions = { new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }, new ColumnDefinition { Width = GridLength.Auto } } };
        footNote.TextWrapping = TextWrapping.Wrap;
        footNote.Margin = new Thickness(0, 0, 12, 0);
        Grid.SetColumn(buttons, 1);
        foot.Children.Add(footNote);
        foot.Children.Add(buttons);
        root.Children.Add(foot);
        Content = root;
        Closing += (_, e) =>
        {
            if (installing) { cts?.Cancel(); }
            Ai.Stop();
        };
        if (firstRun) ShowModel();               // Store version: one screen, welcome and choice together
        else ShowWelcome();
    }

    // ======================= pages =======================
    void ShowWelcome()
    {
        Clear();
        var logo = new Image { Source = MainWindow.LoadLogo(64), Width = 56, Height = 56, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 14) };
        RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
        page.Children.Add(logo);
        page.Children.Add(Heading("Convert to Markdown"));
        page.Children.Add(Paragraph("Turns PDFs, Word, PowerPoint, Excel files and pictures into Markdown: typed text, tables, highlights, " +
                                    "your handwritten notes, and the text inside pictures and screenshots."));
        page.Children.Add(Paragraph("Everything runs on this PC. Your files are never uploaded."));
        if (!Installer.CanInstallFromHere)
            page.Children.Add(Paragraph("This is the quick test build. To install, run \"Convert to Markdown Setup.exe\" from the App folder made by Build.cmd.", true));
        else if (Installer.IsInstalled)
            page.Children.Add(Paragraph("Convert to Markdown is already installed. Setup will update it and keep your settings.", true));
        footNote.Text = "Step 1 of 3";
        Buttons(("Cancel", Close, false), ("Next", ShowModel, true));
        if (!Installer.CanInstallFromHere) buttons.Children.RemoveAt(1);
    }

    /// <summary>The AI choice. Short lines only (longer explanations behind ⓘ), like Settings.</summary>
    void ShowModel()
    {
        Clear();
        if (firstRun)
        {
            var logo = new Image { Source = MainWindow.LoadLogo(64), Width = 44, Height = 44, Margin = new Thickness(0, 0, 12, 0) };
            RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
            var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            names.Children.Add(new TextBlock { Text = "Convert to Markdown", FontSize = 20, FontWeight = FontWeights.SemiBold });
            names.Children.Add(new TextBlock { Text = "Runs on this PC. Your files are never uploaded.", FontSize = 12, Foreground = Sub });
            var top = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
            top.Children.Add(logo);
            top.Children.Add(names);
            page.Children.Add(top);
        }
        else page.Children.Add(Heading("Choose the AI"));
        page.Children.Add(Paragraph("AI for pictures and handwriting"));

        // the AI suggested for this PC (Gemma 4 on a graphics card with 6 GB or more, Qwen otherwise) is chosen at first;
        // an AI that is already downloaded stays chosen, so nobody is pushed into a new download
        if (pc == null)
        {
            pc = PcCheck.Look();
            var already = Ai.Models.FirstOrDefault(HasModelHere);
            model = already?.Id ?? PcCheck.SuggestedModel(pc);
        }
        string suggested = PcCheck.SuggestedModel(pc);
        string Size(string id) => Ai.Find(id) is var a && HasModelHere(a) ? "Downloaded" : a.Size.Replace("about ", "");
        string slow = pc.GpuGb >= 6 ? null
                    : pc.GpuGb > 0.5 ? $"Slow on this PC: needs a 6 GB graphics card (yours has {pc.GpuGb:0} GB)."
                    : "Slow without a graphics card.";
        page.Children.Add(ModelCard("gemma", "Gemma 4", Size("gemma"), suggested == "gemma",
            "On graphics cards with 6 GB or more it is about 15% faster than Qwen and reads handwriting and small text better.", slow));
        page.Children.Add(ModelCard("qwen", "Qwen3-VL 4B", Size("qwen"), suggested == "qwen",
            "Smaller download, runs on smaller graphics cards (4 GB), adds the fewest extra words."));
        page.Children.Add(ModelCard("none", "No AI", "0 GB", false,
            "A quick built-in reader reads pictures and handwriting (less accurate). Typed text works the same."));
        if (model != "none")
        {
            page.Children.Add(Tick("Describe layout and pictures", "", () => describe, v => describe = v, "About twice as slow.",
                info: "Adds a Description section to each page: how it is laid out and what each picture shows."));
            page.Children.Add(FolderRow());
        }
        if (firstRun)
        {
            var m = Ai.Find(model);
            footNote.Text = "Change any time in Settings";
            Buttons(("Skip", SkipWelcome, false), (m != null && !HasModelHere(m) ? "Download" : "Start", () => _ = InstallAsync(), true));
        }
        else
        {
            footNote.Text = "Step 2 of 3";
            Buttons(("Back", ShowWelcome, false), ("Next", ShowPlaces, true));
        }
    }

    /// <summary>The AI files folder: path, free space, Change…</summary>
    UIElement FolderRow()
    {
        var m = Ai.Find(model);
        var panel = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        long free = 0;
        string drive = "";
        try { drive = Path.GetPathRoot(Path.GetFullPath(aiFolder)); free = new DriveInfo(drive).AvailableFreeSpace; } catch { }
        bool here = HasModelHere(m);
        double needGb = m?.Id == "gemma" ? 5.2 : 3.0;

        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var texts = new StackPanel { Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock { Text = aiFolder, FontSize = 12, Foreground = Sub, TextWrapping = TextWrapping.Wrap });
        var freeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
        freeRow.Children.Add(new TextBlock { Text = $"{Ai.Gb(free)} free on {drive.TrimEnd('\\')}", FontSize = 12, Foreground = Sub });
        freeRow.Children.Add(SettingsWindow.InfoGlyph("The AI files are saved in this folder. In a folder you choose they stay on your PC " +
                                                      "if you uninstall the app; in the app's own folder they are removed with it.", Sub));
        texts.Children.Add(freeRow);
        row.Children.Add(texts);
        var change = MakeButton("Change…", () =>
        {
            if (SettingsWindow.PickAiFolder(this, aiFolder) is { } folder) { aiFolder = folder; ShowModel(); }
        }, false);
        change.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(change, 1);
        row.Children.Add(change);
        panel.Children.Add(row);
        if (!here && free > 0 && free < (long)((needGb + 0.5) * 1e9))
            panel.Children.Add(Paragraph($"Not enough free space on {drive.TrimEnd('\\')}. Free some space, or choose another folder.", true));
        return panel;
    }

    void ShowPlaces()
    {
        Clear();
        page.Children.Add(Heading("Where to find it"));
        if (MenuPackage.Available)
            page.Children.Add(Tick("Top of the right-click menu (Windows 11)",
                "Shows Convert to Markdown right in the right-click menu, next to Open with. Windows asks for administrator permission once.",
                () => topMenu, v => topMenu = v));
        else
            page.Children.Add(Paragraph("The top-of-menu entry is not included in this Setup file (Build.cmd could not make it).", true));
        page.Children.Add(Tick("Right-click → Open with",
            "Right-click a PDF, Word, PowerPoint, Excel file or picture → Open with → Convert to Markdown.", () => openWith, v => openWith = v));
        page.Children.Add(Tick("Start menu",
            "Opens Settings, where you can also convert files and change the AI.", () => startMenu, v => startMenu = v));
        var m = Ai.Find(model);
        footNote.Text = m == null ? "Nothing to download"
                      : HasModelHere(m) ? $"{m.Name} is already downloaded"
                      : $"Will download {m.Name} ({m.Size})";
        Buttons(("Back", ShowModel, false), (Installer.IsInstalled ? "Update" : "Install", () => _ = InstallAsync(), true));
    }

    async Task InstallAsync()
    {
        if (preview)
        {
            // preview: show what would happen, change and download nothing
            Clear();
            page.Children.Add(Heading("Preview only"));
            var pm = Ai.Find(model);
            page.Children.Add(Paragraph(pm == null ? "Here the app would save your choice: no AI."
                : HasModelHere(pm) ? $"Here the app would use {pm.Name} from {aiFolder} (already there, nothing to download)."
                : $"Here the app would download {pm.Name} ({pm.Size}) into {aiFolder}, check it, then test this PC's speed."));
            page.Children.Add(Paragraph("Nothing was downloaded and no setting was changed.", true));
            footNote.Text = "";
            Buttons(("Back", ShowModel, false), ("Close", Close, true));
            return;
        }
        Clear();
        installing = true;
        cts = new CancellationTokenSource();
        page.Children.Add(Heading(firstRun ? "Getting ready" : "Installing"));
        var step = Paragraph(firstRun ? "Saving your choices" : "Copying the app");
        var detail = new TextBlock { FontSize = 12, Foreground = Sub, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
        var fill = new System.Windows.Shapes.Rectangle { Fill = Bar, HorizontalAlignment = HorizontalAlignment.Left, Width = 0, RadiusX = 3, RadiusY = 3 };
        var track = new Border { Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 14, 0, 0), Background = Track, Child = fill };
        double value = 0, shown = 0;
        void SetBar(double v) => value = Math.Clamp(v, 0, 1);
        void Draw() => fill.Width = Math.Max(0, track.ActualWidth * shown);
        var glide = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };     // the bar moves smoothly
        glide.Tick += (_, _) => { shown += (value - shown) * 0.15; Draw(); };
        glide.Start();
        track.SizeChanged += (_, _) => Draw();
        track.Unloaded += (_, _) => glide.Stop();
        page.Children.Add(step);
        page.Children.Add(detail);
        page.Children.Add(track);
        footNote.Text = "";
        Buttons(("Cancel", () => { cts.Cancel(); detail.Text = "Stopping…"; }, false));

        string problem = null;
        try
        {
            if (!firstRun) await Task.Run(() =>
            {
                Installer.CopyApp();
                if (Installer.OldVersionFound) Installer.RemoveOldMenus();      // an older version's duplicate entries
                if (openWith) Installer.AddOpenWith();
                Installer.RemoveSendTo();
                if (startMenu) Installer.AddStartMenu();
                Installer.AddUninstallEntry();
            });
            if (topMenu && !firstRun)
            {
                step.Text = "Adding Convert to Markdown to the right-click menu";
                string menuProblem = await Task.Run(() => MenuPackage.Install());
                if (menuProblem != null) problem = menuProblem;
            }
            // the AI files folder chosen on the previous page (files already there are used where they are)
            if (model != "none" && !string.Equals(Path.GetFullPath(aiFolder).TrimEnd('\\'), Path.GetFullPath(Ai.ModelDir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                step.Text = "Preparing the AI files folder";
                await Task.Run(() => Ai.UseFolderAsync(aiFolder, new Progress<double>(f => Dispatcher.BeginInvoke(() => detail.Text = $"Moving the AI files  ·  {f:P0}")), cts.Token));
            }
            Settings.UseAi = model != "none";
            Settings.Describe = model != "none" && describe;
            SetBar(0.05);

            var m = Ai.Find(model);
            if (m != null)
            {
                Settings.Model = m.Id;
                if (!Ai.HasModel(m) || Ai.ServerExe == null)
                {
                    step.Text = $"Downloading {m.Name}";
                    var progress = new Progress<Step>(s =>
                    {
                        if (!string.IsNullOrEmpty(s.Detail)) detail.Text = s.Detail;
                        SetBar(0.05 + 0.95 * s.Frac);
                    });
                    var token = cts.Token;
                    try { await Task.Run(() => Ai.SetupAsync(m, progress, token)); }
                    catch (OperationCanceledException) { problem = (problem == null ? "" : problem + "\n\n") + "The AI download was stopped. Download it any time from Settings (it continues where it stopped)."; }
                    catch (Exception e) { problem = (problem == null ? "" : problem + "\n\n") + "The app is installed, but the AI could not be set up: " + e.Message + " You can try again from Settings."; Log.Write("setup AI: " + e); }
                }
            }
            SetBar(1);
        }
        catch (Exception e)
        {
            Log.Write("install: " + e);
            installing = false;
            ShowDone(false, "Setup could not finish: " + e.Message);
            return;
        }
        installing = false;
        ShowDone(true, problem);
    }

    void ShowDone(bool installed, string problem)
    {
        Clear();
        page.Children.Add(Heading(!installed ? "Setup did not finish" : firstRun ? "Ready" : "Convert to Markdown is ready"));
        if (installed && firstRun)
            page.Children.Add(Paragraph("Right-click a file, then Convert to Markdown."));
        else if (installed)
        {
            if (topMenu && problem == null)
                page.Children.Add(Paragraph("Right-click a PDF, Word or PowerPoint file → Convert to Markdown. The .md file appears next to it. " +
                                            "(If it doesn't show yet, sign out and back in once.)"));
            else if (openWith)
                page.Children.Add(Paragraph("Right-click a PDF, Word or PowerPoint file → Open with → Convert to Markdown. The .md file appears next to it."));
            page.Children.Add(Paragraph("Several files at once: select them all, then right-click."));
            if (startMenu) page.Children.Add(Paragraph("Settings are in the Start menu under Convert to Markdown."));
        }
        if (problem != null) page.Children.Add(Paragraph(problem, true));
        footNote.Text = "";
        if (installed && firstRun)
            // Settings tests this PC's speed by itself when it opens (and picks Faster or More accurate)
            Buttons(("Open Settings", () => OpenSettingsHere(Ai.Enabled), false), ("Finish", Close, true));
        else if (installed)
            Buttons(("Open Settings", () => { try { Process.Start(new ProcessStartInfo(Installer.Exe) { UseShellExecute = true }); } catch { } Close(); }, false),
                    ("Finish", Close, true));
        else
            Buttons(("Close", Close, true));
    }

    /// <summary>Store version: "Skip" keeps the defaults (no AI download yet; Windows OCR for pictures).</summary>
    void SkipWelcome()
    {
        if (preview) { Close(); return; }                // preview: change nothing
        Settings.UseAi = false;
        Settings.Describe = false;
        Close();
    }

    /// <summary>Store version: opens Settings in this same copy of the app.</summary>
    void OpenSettingsHere(bool pcSetup)
    {
        var s = new SettingsWindow(pcSetup);
        Application.Current.MainWindow = s;
        s.Show();
        Close();
    }

    // ======================= pieces =======================
    void Clear() => page.Children.Clear();

    TextBlock Heading(string text) =>
        new() { Text = text, FontSize = 20, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) };

    TextBlock Paragraph(string text, bool note = false) =>
        new() { Text = text, FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = note ? Sub : Fg, Margin = new Thickness(0, 0, 0, 8) };

    void Buttons(params (string text, Action click, bool primary)[] list)
    {
        buttons.Children.Clear();
        foreach (var (text, click, primary) in list) buttons.Children.Add(MakeButton(text, click, primary));
    }

    /// <summary>One AI choice in a box, like the speed choices in Settings: name ⓘ, "Recommended for this PC", size.</summary>
    UIElement ModelCard(string id, string name, string size, bool recommended, string info, string warning = null)
    {
        bool selected = model == id;

        var dot = new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = AccentFg, Visibility = selected ? Visibility.Visible : Visibility.Hidden };
        var ring = new Grid { Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        ring.Children.Add(new System.Windows.Shapes.Ellipse { Fill = selected ? Accent : Brushes.Transparent, Stroke = selected ? Accent : Sub, StrokeThickness = 1 });
        ring.Children.Add(dot);

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(new TextBlock { Text = name, FontSize = 14 });
        titleRow.Children.Add(SettingsWindow.InfoGlyph(info, Sub));
        texts.Children.Add(titleRow);
        if (recommended) texts.Children.Add(new TextBlock { Text = "Recommended for this PC", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = AccentText });
        if (warning != null) texts.Children.Add(new TextBlock { Text = warning, FontSize = 12, Foreground = Orange, TextWrapping = TextWrapping.Wrap });
        var right = new TextBlock { Text = size, FontSize = 12, Foreground = Sub, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };

        var grid = new Grid { MinHeight = 32 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(texts, 1);
        Grid.SetColumn(right, 2);
        grid.Children.Add(ring);
        grid.Children.Add(texts);
        grid.Children.Add(right);

        var card = new Border
        {
            CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 0, 6),
            Padding = selected ? new Thickness(11, 7, 11, 7) : new Thickness(12, 8, 12, 8),
            BorderThickness = new Thickness(selected ? 2 : 1), BorderBrush = selected ? Accent : Line,
            Background = selected ? AccentSoft : Card, Cursor = Cursors.Hand, Child = grid
        };
        card.MouseEnter += (_, _) => { if (!selected) card.Background = Hover; };
        card.MouseLeave += (_, _) => card.Background = selected ? AccentSoft : Card;
        card.MouseLeftButtonUp += (_, _) => { model = id; ShowModel(); };
        return card;
    }

    UIElement Tick(string text, string explanation, Func<bool> get, Action<bool> set, string costWarning = null, string info = null)
    {
        var glyph = new TextBlock { Text = "", FontFamily = Icons, FontSize = 12, Foreground = AccentFg, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var box = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Child = glyph, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 12, 0) };
        void Show()
        {
            bool on = get();
            box.Background = on ? Accent : Brushes.Transparent;
            box.BorderBrush = on ? Accent : Sub;
            glyph.Visibility = on ? Visibility.Visible : Visibility.Hidden;
        }
        Show();
        var texts = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(new TextBlock { Text = text, FontSize = 13 });
        if (info != null) head.Children.Add(SettingsWindow.InfoGlyph(info, Sub));
        texts.Children.Add(head);
        var expl = new TextBlock { FontSize = 12, Foreground = Sub, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
        if (explanation.Length > 0) expl.Inlines.Add(new System.Windows.Documents.Run(explanation + " "));
        if (costWarning != null)                       // the time cost, in red so it's easy to spot
            expl.Inlines.Add(new System.Windows.Documents.Run(costWarning)
            {
                Foreground = Danger
            });
        texts.Children.Add(expl);
        var row = new Grid { Background = Brushes.Transparent, Margin = new Thickness(0, 8, 0, 4), Cursor = Cursors.Hand };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(texts, 1);
        row.Children.Add(box);
        row.Children.Add(texts);
        row.MouseEnter += (_, _) => { if (!get()) box.Background = Hover; };
        row.MouseLeave += (_, _) => Show();
        row.MouseLeftButtonUp += (_, _) => { set(!get()); Show(); };
        return row;
    }

    UIElement HeaderBar()
    {
        var head = new Grid { Height = 32, Background = Head };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var logo = new Image { Source = MainWindow.LoadLogo(16), Width = 16, Height = 16, Margin = new Thickness(12, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
        var title = new TextBlock { Text = "Convert to Markdown Setup", FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(title, 1);
        var glyph = new TextBlock { Text = "", FontFamily = Icons, FontSize = 10, Foreground = Fg, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var close = new Border { Width = 46, Height = 32, Background = Brushes.Transparent, Child = glyph };
        WindowChrome.SetIsHitTestVisibleInChrome(close, true);
        close.MouseEnter += (_, _) => { close.Background = new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C)); glyph.Foreground = Brushes.White; };
        close.MouseLeave += (_, _) => { close.Background = Brushes.Transparent; glyph.Foreground = Fg; };
        close.MouseLeftButtonUp += (_, _) => Close();
        Grid.SetColumn(close, 2);
        head.Children.Add(logo);
        head.Children.Add(title);
        head.Children.Add(close);
        return head;
    }

    Border MakeButton(string text, Action click, bool primary)
    {
        Brush bg = primary ? Accent : BtnBg;
        var t = new TextBlock { Text = text, FontSize = 12, Foreground = primary ? AccentFg : Fg, HorizontalAlignment = HorizontalAlignment.Center };
        var b = new Border
        {
            CornerRadius = new CornerRadius(4), Background = bg, BorderBrush = primary ? Accent : BtnEdge, BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 5, 12, 6), MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), Child = t
        };
        b.MouseEnter += (_, _) => { if (primary) b.Opacity = 0.9; else b.Background = BtnHover; };
        b.MouseLeave += (_, _) => { b.Background = bg; b.Opacity = 1; };
        b.MouseLeftButtonDown += (_, e) => { if (primary) b.Opacity = 0.8; else b.Background = BtnPress; b.CaptureMouse(); e.Handled = true; };
        b.MouseLeftButtonUp += (_, e) =>
        {
            var p = e.GetPosition(b);
            bool inside = p.X >= 0 && p.Y >= 0 && p.X <= b.ActualWidth && p.Y <= b.ActualHeight;
            b.ReleaseMouseCapture();
            b.Background = bg;
            b.Opacity = 1;
            if (inside) Dispatcher.BeginInvoke(click);            // after this click finishes (pages replace the buttons)
        };
        return b;
    }

    static SolidColorBrush C(byte a, byte r, byte g, byte b) => new(Color.FromArgb(a, r, g, b));

    void UseTheme(bool isDark) => MainWindow.Recolor(this, () => { dark = isDark; MakeBrushes(); });

    void MakeBrushes()
    {
        Danger = dark ? C(255, 0xFF, 0x99, 0xA4) : C(255, 0xC4, 0x2B, 0x1C);
        if (dark)
        {
            Fg = C(255, 255, 255, 255); Sub = C(255, 0xC5, 0xC5, 0xC5);
            Head = C(0x1F, 255, 255, 255); Line = C(0x26, 255, 255, 255); Card = C(0x0D, 255, 255, 255);
            BtnBg = C(0x0F, 255, 255, 255); BtnHover = C(0x15, 255, 255, 255); BtnPress = C(0x08, 255, 255, 255); BtnEdge = C(0x18, 255, 255, 255);
            Accent = C(255, 0x2A, 0x78, 0xD6); AccentText = C(255, 0x6C, 0xA8, 0xF0); AccentFg = C(255, 255, 255, 255); AccentSoft = C(0x1A, 0x2A, 0x78, 0xD6);
            Hover = C(0x15, 255, 255, 255); Solid = C(255, 0x20, 0x20, 0x20); Glass = C(0xCC, 0x20, 0x20, 0x20); Track = C(0x66, 0, 0, 0);
            Green = C(255, 0x6C, 0xCB, 0x5F); Orange = C(255, 0xFC, 0xA5, 0x4B);
        }
        else
        {
            Fg = C(255, 0x1B, 0x1B, 0x1B); Sub = C(255, 0x5C, 0x5C, 0x5C);
            Head = C(0x99, 255, 255, 255); Line = C(0x1A, 0, 0, 0); Card = C(0xB3, 255, 255, 255);
            BtnBg = C(0xB3, 255, 255, 255); BtnHover = C(0x80, 0xF9, 0xF9, 0xF9); BtnPress = C(0x4D, 0xF9, 0xF9, 0xF9); BtnEdge = C(0x29, 0, 0, 0);
            Accent = C(255, 0x2A, 0x78, 0xD6); AccentText = C(255, 0x1F, 0x66, 0xBD); AccentFg = C(255, 255, 255, 255); AccentSoft = C(0x14, 0x2A, 0x78, 0xD6);
            Hover = C(0x0F, 0, 0, 0); Solid = C(255, 0xF3, 0xF3, 0xF3); Glass = C(0xCC, 0xF3, 0xF3, 0xF3); Track = C(0x1A, 0, 0, 0);
            Green = C(255, 0x0F, 0x7B, 0x0F); Orange = C(255, 0xC2, 0x5B, 0x00);
        }
        Bar = C(255, 0x2A, 0x78, 0xD6);
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        MainWindow.FollowTheme(this, () => dark, UseTheme);
        try
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            long style = GetWindowLongPtr(hwnd, -16).ToInt64();
            style &= ~(0x00080000L | 0x00020000L | 0x00010000L);
            SetWindowLongPtr(hwnd, -16, new IntPtr(style));
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0027);
            int v = dark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, 20, ref v, 4);
            v = 2;
            DwmSetWindowAttribute(hwnd, 33, ref v, 4);
            if (Environment.OSVersion.Version.Build >= 22621)
            {
                v = 3;
                if (DwmSetWindowAttribute(hwnd, 38, ref v, 4) == 0)
                {
                    HwndSource.FromHwnd(hwnd).CompositionTarget.BackgroundColor = Colors.Transparent;
                    Background = Glass;            // mostly the window color, a little of what is behind
                }
            }
        }
        catch (Exception ex) { Log.Write("setup window effects: " + ex.Message); }
    }
}
