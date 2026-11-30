// Settings: the speed choice and "Describe layout and pictures"; Advanced: AI on/off, AI model, AI files, this PC.
// Same Windows 11 look as the progress window. Every change is saved at once.

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace ConvertToMarkdown;

partial class SettingsWindow : Window
{
    bool dark = MainWindow.IsDarkMode();
    Brush Fg, Sub, Head, Line, BtnBg, BtnHover, BtnPress, BtnEdge, Accent, AccentText, AccentFg, Solid, Hover, Danger, Warn, Glass, Card, Dialog, Dim;
    bool switching;                                   // true when handing over to the conversion window

    static readonly FontFamily Ui = new("Segoe UI Variable Text, Segoe UI");
    static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    readonly StackPanel modelList = new();
    readonly TextBlock aiStatus = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
    readonly StackPanel buttons = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

    bool onAdvancedPage;                              // the window shows the "Advanced settings" page now

    /// <param name="pcSetup">first run or --setup-pc: run the speed test if there is none yet</param>
    public SettingsWindow(bool pcSetup = false)
    {
        MakeBrushes();
        Title = Program.AppName + " - Settings";
        Width = 420;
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
            CaptionHeight = 32,
            GlassFrameThickness = new Thickness(-1),
            ResizeBorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false
        });
        if (pcSetup) ShowPcPage();
        else ShowSettingsPage();

        // when the window grows (Advanced page, speed test finished, a model added), keep its bottom on the screen
        SizeChanged += (_, _) =>
        {
            var area = SystemParameters.WorkArea;
            if (IsLoaded && Top + ActualHeight > area.Bottom - 8)
                Top = Math.Max(area.Top + 8, area.Bottom - 8 - ActualHeight);
        };

        // files opened from Explorer while Settings is open go straight to conversion
        Action arrived = () => Dispatcher.BeginInvoke(new Action(OpenConversion));
        Program.FilesArrived += arrived;
        Closed += (_, _) => Program.FilesArrived -= arrived;
    }

    // ================= layout =================
    void ShowSettingsPage()
    {
        onAdvancedPage = false;
        Title = Program.AppName + " - Settings";
        Content = Build();
        Refresh();
        RefreshSpeed();
        StartTestIfNeeded();
    }

    /// <summary>
    /// Simple first: the speed choice and "Describe". One short line per thing (longer explanations behind ⓘ);
    /// everything technical is on the "Advanced settings" page (same window, Back returns).
    /// </summary>
    UIElement Build()
    {
        var body = new StackPanel { Margin = new Thickness(16, 14, 16, 16) };
        body.Children.Add(Heading("Settings"));
        Detach(speedPanel);                            // kept between rebuilds of this page: take it off the old one
        body.Children.Add(speedPanel);
        // ticking it changes the times above straight away
        if (Ai.Enabled)
        {
            body.Children.Add(Divider());
            body.Children.Add(Tick("Describe layout and pictures", "",
                () => Settings.Describe, v => { Settings.Describe = v; RefreshSpeed(); }, "About twice as slow.",
                info: "Adds a Description section to each page: how it is laid out and what each picture shows."));
        }
        var advanced = Link("Advanced settings", OpenAdvanced);
        advanced.VerticalAlignment = VerticalAlignment.Center;
        return Frame(body, advanced);
    }

    TextBlock Heading(string text) => new() { Text = text, FontSize = 13.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) };

    UIElement Divider() => new Border { Height = 1, Background = Line, Margin = new Thickness(0, 10, 0, 6) };

    FrameworkElement Info(string text) => InfoGlyph(text, Sub);

    /// <summary>A small ⓘ that shows the longer explanation while the mouse is over it (also on the setup screen).</summary>
    internal static FrameworkElement InfoGlyph(string text, Brush color)
    {
        var glyph = new TextBlock
        {
            Text = "", FontFamily = Icons, FontSize = 12, Foreground = color, Background = Brushes.Transparent,
            Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            ToolTip = InfoTip(text)
        };
        ToolTipService.SetInitialShowDelay(glyph, 150);
        ToolTipService.SetShowDuration(glyph, 60000);
        glyph.MouseLeftButtonUp += (_, e) => e.Handled = true;      // inside a tick row or a card: don't click it
        return glyph;
    }

    /// <summary>The ⓘ pop-up, Windows 11 style, in the light or dark colors Windows uses right now (checked each time it opens).</summary>
    static ToolTip InfoTip(string text)
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(Border.PaddingProperty, new Thickness(9, 6, 9, 7));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
        var tip = new ToolTip
        {
            Content = new TextBlock { Text = text, MaxWidth = 280, TextWrapping = TextWrapping.Wrap, FontSize = 12 },
            Template = new ControlTemplate(typeof(ToolTip)) { VisualTree = border },
            HasDropShadow = false
        };
        void Paint()
        {
            bool dark = MainWindow.IsDarkMode();
            tip.Background = new SolidColorBrush(dark ? Color.FromRgb(0x2C, 0x2C, 0x2C) : Color.FromRgb(0xF9, 0xF9, 0xF9));
            tip.BorderBrush = new SolidColorBrush(dark ? Color.FromRgb(0x45, 0x45, 0x45) : Color.FromRgb(0xDC, 0xDC, 0xDC));
            tip.Foreground = new SolidColorBrush(dark ? Colors.White : Color.FromRgb(0x1B, 0x1B, 0x1B));
        }
        Paint();
        tip.Opened += (_, _) => Paint();
        return tip;
    }

    /// <summary>Switches this same window to the "Advanced settings" page; its Back button returns to Settings
    /// (which then shows the times for the new choices).</summary>
    void OpenAdvanced() => ShowAdvancedPage();

    void ShowAdvancedPage()
    {
        onAdvancedPage = true;
        Title = Program.AppName + " - Advanced settings";
        Content = BuildAdvanced();
        Refresh();
    }

    /// <summary>The "Advanced settings" page: AI on/off, the AI models, the AI files and this PC.</summary>
    UIElement BuildAdvanced()
    {
        var body = new StackPanel { Margin = new Thickness(16, 14, 16, 16) };
        body.Children.Add(Heading("Advanced settings"));
        body.Children.Add(Tick("Use the built-in AI", "",
            () => Settings.UseAi, v => { Settings.UseAi = v; ShowAdvancedPage(); },
            info: "Reads the text in pictures, screenshots and handwriting. When off, a quick built-in reader does it (faster, less accurate)."));
        aiStatus.Foreground = Sub;
        Detach(aiStatus);
        Detach(modelList);
        body.Children.Add(aiStatus);
        body.Children.Add(modelList);
        body.Children.Add(Divider());
        body.Children.Add(AiFolderSection());
        body.Children.Add(Divider());
        body.Children.Add(PcInfoLine());
        return Frame(body, null);
    }

    /// <summary>A title with ⓘ, one grey line under it, and a button on the right.</summary>
    UIElement InfoRow(string title, string info, string line, string button, Action click)
    {
        var texts = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(new TextBlock { Text = title, FontSize = 13 });
        head.Children.Add(Info(info));
        texts.Children.Add(head);
        texts.Children.Add(new TextBlock { Text = line, FontSize = 12, Foreground = Sub, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(texts);
        if (button != null)
        {
            var b = MakeButton(button, click, false);
            b.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(b, 1);
            row.Children.Add(b);
        }
        return row;
    }

    string folderNote;                                // what the last folder change did, shown under the AI files row
    bool movingFiles;

    /// <summary>"AI files: folder · size · Change…": where the AI model files are used from (in place, never copied).</summary>
    UIElement AiFolderSection()
    {
        var panel = new StackPanel();
        long bytes = Ai.ModelBytes;
        string line = Ai.ModelDir + (bytes > 0 ? $"  ·  {Ai.Gb(bytes)}" : "");     // where the files really are
        string info = Ai.ModelOutsideApp
            ? "If you uninstall Convert to Markdown, these AI files are NOT deleted: they stay in this folder. To remove them, use Delete above before uninstalling."
            : "If you uninstall Convert to Markdown, these AI files are deleted with it. To keep them, move them to another folder with Change….";
        var row = (Grid)InfoRow("AI files", info, line, "Change…", () => _ = ChangeAiFolderAsync());
        if (Ai.ModelOutsideApp)
        {
            // not in the app's own folder: say so in one visible line, and offer the way back
            var texts = (StackPanel)row.Children[0];
            texts.Children.Add(new TextBlock { Text = "Stays on your PC if you uninstall the app.", FontSize = 12, Foreground = Fg, Margin = new Thickness(0, 4, 0, 0) });
            var change = (FrameworkElement)row.Children[1];
            row.Children.Remove(change);
            var buttons = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            change.HorizontalAlignment = HorizontalAlignment.Stretch;
            buttons.Children.Add(change);
            var back = MakeButton("Use default", () => _ = UseAiFolderAsync(Ai.DefaultModelDir), false);
            back.HorizontalAlignment = HorizontalAlignment.Stretch;
            back.Margin = new Thickness(8, 6, 0, 0);
            buttons.Children.Add(back);
            Grid.SetColumn(buttons, 1);
            row.Children.Add(buttons);
        }
        panel.Children.Add(row);

        var sub = new List<string>();
        if (!string.IsNullOrWhiteSpace(Settings.AiFolder) && !Directory.Exists(Settings.AiFolder))
            sub.Add("This folder can't be found (a drive unplugged?). Plug it back in, or choose the folder again.");
        if (!string.IsNullOrEmpty(folderNote)) sub.Add(folderNote);
        foreach (var s in sub)
            panel.Children.Add(new TextBlock { Text = s, FontSize = 12, Foreground = Sub, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        return panel;
    }

    async Task ChangeAiFolderAsync()
    {
        if (movingFiles) return;
        string folder = PickAiFolder(this, Ai.ModelDir);
        if (folder != null) await UseAiFolderAsync(folder);
    }

    /// <summary>
    /// Asks for the AI files folder with a window that also shows the files in it (a plain folder picker hides them, so
    /// the AI folder looked empty). The folder that is open is used; picking a file means its folder. Null = cancelled.
    /// </summary>
    internal static string PickAiFolder(Window owner, string start)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Go to the folder for the AI files, then click Open",
            Filter = "All files|*.*",
            FileName = "Use this folder",               // stands for "no file": Open then means the open folder
            CheckFileExists = false,
            CheckPathExists = true,
            ValidateNames = false
        };
        if (Directory.Exists(start)) dlg.InitialDirectory = start;
        return dlg.ShowDialog(owner) == true ? Path.GetDirectoryName(dlg.FileName) : null;
    }

    /// <summary>Uses (or moves the AI files to) another folder, showing the progress in the note under the row.</summary>
    async Task UseAiFolderAsync(string folder)
    {
        if (movingFiles) return;
        movingFiles = true;
        folderNote = "Checking the folder…";
        ShowAdvancedPage();
        int shown = -1;                                // redraw only when the whole percent changes
        var progress = new Progress<double>(f =>
        {
            int pct = (int)(f * 100);
            if (pct == shown) return;
            shown = pct;
            folderNote = $"Moving the AI files…  {pct}%";
            Dispatcher.BeginInvoke(ShowAdvancedPage);
        });
        try { folderNote = await Task.Run(() => Ai.UseFolderAsync(folder, progress, CancellationToken.None)); }
        catch (Exception e) { Log.Write("AI folder: " + e); folderNote = e is FriendlyException ? e.Message : "The AI files couldn't be moved there: " + e.Message; }
        finally { movingFiles = false; }
        ShowAdvancedPage();
    }

    /// <summary>The window around a page: title bar with close button, the page, a line, and at the bottom an optional link and the buttons.</summary>
    UIElement Frame(UIElement body, UIElement footLeft)
    {
        var root = new StackPanel();

        var head = new Grid { Height = 32, Background = Head };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var logo = new Image { Source = MainWindow.LoadLogo(16), Width = 16, Height = 16, Margin = new Thickness(12, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
        var title = new TextBlock { Text = Program.AppName, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(title, 1);
        var close = CloseButton();
        Grid.SetColumn(close, 2);
        head.Children.Add(logo);
        head.Children.Add(title);
        head.Children.Add(close);
        root.Children.Add(head);
        Detach(body);                                  // the PC page's body is reused when the page is opened again
        root.Children.Add(body);

        root.Children.Add(new Border { Height = 1, Background = Line });
        var foot = new Grid { Margin = new Thickness(16, 12, 16, 12), ColumnDefinitions = { new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }, new ColumnDefinition { Width = GridLength.Auto } } };
        Detach(buttons);                               // the same buttons row moves to the new page
        Grid.SetColumn(buttons, 1);
        if (footLeft != null) foot.Children.Add(footLeft);
        foot.Children.Add(buttons);
        root.Children.Add(foot);
        return root;
    }

    /// <summary>Takes a piece off the page it is on, so it can be put on a new page.</summary>
    static void Detach(UIElement e) => (VisualTreeHelper.GetParent(e) as Panel ?? LogicalTreeHelper.GetParent(e) as Panel)?.Children.Remove(e);

    /// <summary>A Windows 11 style tick with a title, an optional grey line under it and an optional ⓘ.</summary>
    UIElement Tick(string text, string explanation, Func<bool> get, Action<bool> set, string costWarning = null, bool recommended = false, string info = null)
    {
        var glyph = new TextBlock
        {
            Text = "", FontFamily = Icons, FontSize = 12, Foreground = AccentFg,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        var box = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Child = glyph, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 12, 0) };
        void Show()
        {
            bool on = get();
            box.Background = on ? Accent : Brushes.Transparent;
            box.BorderBrush = on ? Accent : Sub;
            glyph.Visibility = on ? Visibility.Visible : Visibility.Hidden;
        }
        Show();

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var title = new TextBlock { FontSize = 13 };
        title.Inlines.Add(new System.Windows.Documents.Run(text));
        if (recommended) title.Inlines.Add(new System.Windows.Documents.Run("   Recommended for this PC") { Foreground = AccentText, FontSize = 12, FontWeight = FontWeights.SemiBold });
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(title);
        if (info != null) head.Children.Add(Info(info));
        texts.Children.Add(head);
        if (explanation.Length > 0 || costWarning != null)
        {
            var expl = new TextBlock { FontSize = 12, Foreground = Sub, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
            if (explanation.Length > 0) expl.Inlines.Add(new System.Windows.Documents.Run(explanation + " "));
            if (costWarning != null)                   // the time cost, in red so it's easy to spot
                expl.Inlines.Add(new System.Windows.Documents.Run(costWarning)
                {
                    Foreground = Danger
                });
            texts.Children.Add(expl);
        }
        var row = new Grid { Background = Brushes.Transparent, Margin = new Thickness(0, 6, 0, 6), Cursor = Cursors.Hand };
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

    /// <summary>Updates the model choice (Advanced page) and the buttons.</summary>
    void Refresh()
    {
        modelList.Children.Clear();
        var installed = Ai.Models.Where(Ai.HasModel).ToList();
        bool setUp = Ai.ServerExe != null && installed.Count > 0;
        aiStatus.Text = setUp ? "" : "The AI is not set up yet.";
        aiStatus.Visibility = setUp ? Visibility.Collapsed : Visibility.Visible;

        if (Settings.UseAi)
        {
            modelList.Children.Add(Divider());
            modelList.Children.Add(new TextBlock { Text = "AI model", FontSize = 13, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 2) });
            foreach (var m in Ai.Models) modelList.Children.Add(ModelRow(m));
        }

        buttons.Children.Clear();
        if (onAdvancedPage)                            // the Advanced page: back to Settings, or close
        {
            buttons.Children.Add(MakeButton("Back", ShowSettingsPage, false));
            buttons.Children.Add(MakeButton("Close", Close, true));
            return;
        }
        if (!setUp)
            buttons.Children.Add(MakeButton("Set up AI", SetUpAi, false));
        buttons.Children.Add(MakeButton("Convert files…", ConvertFiles, true));
        buttons.Children.Add(MakeButton("Close", Close, false));
    }

    /// <summary>One AI model: tick to use it, plus Download or Delete.</summary>
    UIElement ModelRow(Ai.Model m)
    {
        bool has = Ai.HasModel(m);
        bool inUse = has && Ai.Current.Id == m.Id;
        string note = !has ? $"Not downloaded  ·  {m.Size}"
                    : inUse ? $"In use  ·  {m.Size} on disk"
                    : $"Installed  ·  {m.Size} on disk";
        pcInfo ??= PcCheck.Look();
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var tick = Tick(m.Name, note, () => Ai.HasModel(m) && Ai.Current.Id == m.Id, _ =>
        {
            if (!Ai.HasModel(m)) return;                  // download it first
            Settings.Model = m.Id;
            Refresh();
        }, recommended: m.Id == PcCheck.SuggestedModel(pcInfo),
           info: m.Id == "gemma" ? "On graphics cards with 6 GB or more it is about 15% faster and reads handwriting and small text better."
                                 : "Smaller download, runs on smaller graphics cards, adds the fewest extra words.");
        grid.Children.Add(tick);
        UIElement button = null;
        if (!has)
            button = MakeButton("Download", () => { Program.BackToSettings = true; Program.Pending.Enqueue(Program.SetupAiJob + ":" + m.Id); OpenConversion(); }, false);
        else
            button = MakeButton("Delete", () =>
            {
                var other = Ai.Models.FirstOrDefault(x => x.Id != m.Id && Ai.HasModel(x));
                string after = !inUse ? ""
                    : other != null ? $"\nThe app will switch to {other.Name}."
                    : "\nNo AI model will be left: pictures will be read by the quick built-in reader until you download one again.";
                Confirm($"Delete {m.Name}?", $"This frees {m.Size} of space.{after.Replace("\n", " ")} You can download it again later.", "Delete", () =>
                {
                    Ai.RemoveModel(m);
                    Refresh();
                });
            }, false);
        if (button is FrameworkElement fe)
        {
            fe.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(fe, 1);
            grid.Children.Add(fe);
        }
        return grid;
    }

    // ================= actions =================
    void ConvertFiles()
    {
        var files = Program.AskForFiles();
        if (files.Count == 0) return;
        foreach (var f in files) Program.Pending.Enqueue(f);
        OpenConversion();
    }

    void SetUpAi()
    {
        pcInfo ??= PcCheck.Look();
        Program.BackToSettings = true;
        Program.Pending.Enqueue(Program.SetupAiJob + ":" + PcCheck.SuggestedModel(pcInfo));
        OpenConversion();
    }

    /// <summary>Hands over to the progress window, which converts everything waiting.</summary>
    void OpenConversion()
    {
        if (switching || Program.Pending.IsEmpty) return;
        switching = true;
        var w = new MainWindow();
        Application.Current.MainWindow = w;
        Hide();
        w.ContentRendered += (_, _) => Close();               // close Settings only once the progress window is drawn
        w.Show();
    }

    // ================= look =================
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
        b.MouseLeftButtonUp += (_, _) => Close();
        return b;
    }

    Border MakeButton(string text, Action click, bool primary)
    {
        Brush bg = primary ? Accent : BtnBg;
        var t = new TextBlock { Text = text, FontSize = 12, Foreground = primary ? AccentFg : Fg, HorizontalAlignment = HorizontalAlignment.Center };
        var b = new Border
        {
            CornerRadius = new CornerRadius(4), Background = bg, BorderBrush = primary ? Accent : BtnEdge, BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 5, 12, 6), MinWidth = 80, Margin = new Thickness(8, 0, 0, 0), Child = t
        };
        b.MouseEnter += (_, _) => b.Opacity = primary ? 0.9 : 1;
        b.MouseEnter += (_, _) => { if (!primary) b.Background = BtnHover; };
        b.MouseLeave += (_, _) => { b.Background = bg; b.Opacity = 1; };
        b.MouseLeftButtonDown += (_, e) => { if (!primary) b.Background = BtnPress; else b.Opacity = 0.8; b.CaptureMouse(); e.Handled = true; };
        b.MouseLeftButtonUp += (_, e) =>
        {
            var p = e.GetPosition(b);
            bool inside = p.X >= 0 && p.Y >= 0 && p.X <= b.ActualWidth && p.Y <= b.ActualHeight;
            b.ReleaseMouseCapture();
            b.Background = bg;
            b.Opacity = 1;
            if (inside) click();
        };
        return b;
    }

    /// <summary>
    /// A question inside this window (Windows 11 style: the page dims, a card asks). Cancel is the safe choice:
    /// Enter and Esc both cancel; only a click on the first button does it.
    /// </summary>
    void Confirm(string question, string explanation, string yes, Action onYes)
    {
        if (Content is not UIElement page) return;
        Content = null;
        var layer = new Grid();
        layer.Children.Add(page);

        var text = new StackPanel { Margin = new Thickness(20, 18, 20, 20) };
        text.Children.Add(new TextBlock { Text = question, FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        text.Children.Add(new TextBlock { Text = explanation, FontSize = 12, Foreground = Sub, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });

        void Done(bool ok)
        {
            PreviewKeyDown -= Keys;
            layer.Children.Clear();
            Content = page;
            if (ok) onYes();
        }
        void Keys(object s, KeyEventArgs e)
        {
            if (e.Key is Key.Escape or Key.Enter) { e.Handled = true; Done(false); }
        }
        var doIt = MakeButton(yes, () => Done(true), true);
        var cancel = MakeButton("Cancel", () => Done(false), false);
        doIt.Margin = new Thickness(0);
        var row = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Children = { doIt, cancel } };
        var foot = new Border { Background = Solid, Padding = new Thickness(20, 16, 20, 16), CornerRadius = new CornerRadius(0, 0, 8, 8), Child = row };

        var card = new Border
        {
            Background = Dialog, BorderBrush = BtnEdge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
            Margin = new Thickness(24), MaxWidth = 340, VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel { Children = { text, foot } }
        };
        layer.Children.Add(new Border { Background = Dim, Child = card });
        Content = layer;
        PreviewKeyDown += Keys;
    }

    static SolidColorBrush C(byte a, byte r, byte g, byte b) => new(Color.FromArgb(a, r, g, b));

    void UseTheme(bool isDark) => MainWindow.Recolor(this, () => { dark = isDark; MakeBrushes(); });

    void MakeBrushes()
    {
        Danger = dark ? C(255, 0xFF, 0x99, 0xA4) : C(255, 0xC4, 0x2B, 0x1C);
        Warn = dark ? C(255, 0xFC, 0xE1, 0x00) : C(255, 0x9D, 0x5D, 0x00);
        if (dark)
        {
            Fg = C(255, 255, 255, 255); Sub = C(255, 0xC5, 0xC5, 0xC5);
            Head = C(0x1F, 255, 255, 255); Line = C(0x26, 255, 255, 255);
            BtnBg = C(0x0F, 255, 255, 255); BtnHover = C(0x15, 255, 255, 255); BtnPress = C(0x08, 255, 255, 255); BtnEdge = C(0x18, 255, 255, 255);
            Accent = C(255, 0x2A, 0x78, 0xD6); AccentText = C(255, 0x6C, 0xA8, 0xF0); AccentFg = C(255, 255, 255, 255);
            Hover = C(0x15, 255, 255, 255);
            Solid = C(255, 0x20, 0x20, 0x20); Glass = C(0xCC, 0x20, 0x20, 0x20); Card = C(0x0D, 255, 255, 255);
            Dialog = C(255, 0x2B, 0x2B, 0x2B); Dim = C(0x80, 0, 0, 0);
        }
        else
        {
            Fg = C(255, 0x1B, 0x1B, 0x1B); Sub = C(255, 0x5C, 0x5C, 0x5C);
            Head = C(0x99, 255, 255, 255); Line = C(0x1A, 0, 0, 0);
            BtnBg = C(0xB3, 255, 255, 255); BtnHover = C(0x80, 0xF9, 0xF9, 0xF9); BtnPress = C(0x4D, 0xF9, 0xF9, 0xF9); BtnEdge = C(0x29, 0, 0, 0);
            Accent = C(255, 0x2A, 0x78, 0xD6); AccentText = C(255, 0x1F, 0x66, 0xBD); AccentFg = C(255, 255, 255, 255);
            Hover = C(0x0F, 0, 0, 0);
            Solid = C(255, 0xF3, 0xF3, 0xF3); Glass = C(0xCC, 0xF3, 0xF3, 0xF3); Card = C(0xB3, 255, 255, 255);
            Dialog = C(255, 255, 255, 255); Dim = C(0x4D, 0, 0, 0);
        }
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
            style &= ~(0x00080000L | 0x00020000L | 0x00010000L);       // only our own close button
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
        catch (Exception ex) { Log.Write("settings window effects: " + ex.Message); }
    }
}
