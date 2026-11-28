// The built-in AI: the same Gemma 4 vision model used before with Ollama, run by llama.cpp,
// which lives inside the app's own folder. It only runs while files are being converted
// (it is closed with the app, even if the app crashes) - nothing stays running in the background.

using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ConvertToMarkdown;

static class Ai
{
    /// <summary>The vision models the app can use; both can be installed side by side.</summary>
    public record Model(string Id, string Name, string Url, string File, string Vision, string Size);

    public static readonly Model[] Models =
    {
        new("gemma", "Gemma 4", "https://huggingface.co/ggml-org/gemma-4-E4B-it-GGUF/resolve/main/",
            "gemma-4-E4B-it-Q4_0.gguf", "mmproj-gemma-4-E4B-it-Q8_0.gguf", "about 5.2 GB"),
        new("qwen", "Qwen3-VL 4B", "https://huggingface.co/Qwen/Qwen3-VL-4B-Instruct-GGUF/resolve/main/",
            "Qwen3VL-4B-Instruct-Q4_K_M.gguf", "mmproj-Qwen3VL-4B-Instruct-Q8_0.gguf", "about 3 GB")
    };

    public static Model Find(string id) => Models.FirstOrDefault(m => m.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    /// <summary>The chosen model if it is installed, otherwise any installed one.</summary>
    public static Model Current =>
        Find(Settings.Model) is { } m && HasModel(m) ? m : Models.FirstOrDefault(HasModel) ?? Find(Settings.Model) ?? Models[1];
    public static string ModelFile => Current.File;
    public static string VisionFile => Current.Vision;
    public static string ModelName => Current.Name;
    public static bool HasModel(Model m) => HasModelIn(ModelDir, m);
    public static bool HasModelIn(string dir, Model m) => File.Exists(Path.Combine(dir, m.File)) && File.Exists(Path.Combine(dir, m.Vision));
    static bool AnyModelIn(string dir) => Models.Any(m => HasModelIn(dir, m));

    public static string Dir => Path.Combine(Program.DataDir, "ai");
    public static string EngineDir => Path.Combine(Dir, "engine");
    /// <summary>The app's own folder for the AI model (removed by Windows when the Store app is uninstalled).</summary>
    public static string DefaultModelDir => Path.Combine(Dir, "model");
    /// <summary>Where the Setup (non-Store) version keeps its models.</summary>
    static string OldModelDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ConvertToMarkdown", "ai", "model");

    /// <summary>
    /// The folder the AI model files are used from, in place (never copied):
    /// 1. a folder the user chose (Advanced settings or setup);
    /// 2. the app's own folder, when it has a model;
    /// 3. the Store version: the folder of the earlier Setup / test version, when it has a model (used where it is,
    ///    so it isn't downloaded or copied again; uninstalling the Store app doesn't touch it);
    /// 4. else the app's own folder (downloads go there).
    /// </summary>
    public static string ModelDir
    {
        get
        {
            string chosen = Settings.AiFolder;
            if (!string.IsNullOrWhiteSpace(chosen)) return chosen;
            if (AnyModelIn(DefaultModelDir)) return DefaultModelDir;
            if (Program.IsStore && AnyModelIn(OldModelDir)) return OldModelDir;
            return DefaultModelDir;
        }
    }

    /// <summary>True when the model files are in a folder Windows won't remove on uninstall (chosen, or the old version's).</summary>
    public static bool ModelOutsideApp => !SameFolder(ModelDir, DefaultModelDir);

    static bool SameFolder(string a, string b) =>
        string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

    /// <summary>Size on disk of the installed models in the current folder.</summary>
    public static long ModelBytes => Models.Where(HasModel).Sum(m => new FileInfo(Path.Combine(ModelDir, m.File)).Length + new FileInfo(Path.Combine(ModelDir, m.Vision)).Length);

    /// <summary>
    /// Uses another folder for the AI model files. If the files are already there they are used where they are;
    /// otherwise the installed ones are moved there (a move, not a copy); with nothing installed, later downloads go
    /// there. Returns a short note for the window.
    /// </summary>
    public static async Task<string> UseFolderAsync(string target, IProgress<double> progress, CancellationToken ct)
    {
        target = Path.GetFullPath(target);
        string from = ModelDir;
        string save = SameFolder(target, DefaultModelDir) ? "" : target;
        if (SameFolder(target, from)) return "The AI files are already in this folder.";
        Directory.CreateDirectory(target);
        if (AnyModelIn(target))
        {
            Settings.AiFolder = save;
            return "Found the AI files in this folder: they are used from here.";
        }
        var files = Models.Where(m => HasModelIn(from, m)).SelectMany(m => new[] { m.File, m.Vision }).ToList();
        if (files.Count == 0)
        {
            Settings.AiFolder = save;
            return "AI downloads will be saved in this folder.";
        }
        long total = files.Sum(f => new FileInfo(Path.Combine(from, f)).Length);
        bool sameDrive = string.Equals(Path.GetPathRoot(target), Path.GetPathRoot(from), StringComparison.OrdinalIgnoreCase);
        if (!sameDrive)
        {
            long free = new DriveInfo(Path.GetPathRoot(target)).AvailableFreeSpace;
            if (free < total + (200L << 20))
                throw new FriendlyException($"Not enough free space there: the AI files need {Gb(total)}, and {Gb(free)} is free.");
        }
        Stop();                                                   // the AI engine may be using the files
        long done = 0;
        foreach (var f in files)
        {
            string src = Path.Combine(from, f), dest = Path.Combine(target, f);
            long size = new FileInfo(src).Length;
            if (sameDrive) File.Move(src, dest, true);            // instant on the same drive
            else
            {
                string part = dest + ".part";
                await using (var a = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, true))
                await using (var b = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, true))
                {
                    var buf = new byte[1 << 20];
                    int n;
                    while ((n = await a.ReadAsync(buf, ct)) > 0)
                    {
                        await b.WriteAsync(buf.AsMemory(0, n), ct);
                        done += n;
                        progress?.Report((double)done / total);
                    }
                }
                File.Move(part, dest, true);
                File.Delete(src);
                continue;
            }
            done += size;
            progress?.Report((double)done / total);
        }
        Settings.AiFolder = save;
        Log.Write($"AI files moved from {from} to {target}");
        return $"Moved the AI files ({Gb(total)}) to this folder.";
    }

    /// <summary>The Store version carries the engine inside its package (Store rules: no downloaded programs).</summary>
    static string PackagedEngineDir => Path.Combine(AppContext.BaseDirectory, "engine");

    public static string ServerExe =>
        Program.IsStore ? (File.Exists(Path.Combine(PackagedEngineDir, "llama-server.exe")) ? Path.Combine(PackagedEngineDir, "llama-server.exe") : null)
        : Directory.Exists(EngineDir) ? Directory.GetFiles(EngineDir, "llama-server.exe", SearchOption.AllDirectories).FirstOrDefault() : null;

    public static bool Installed =>
        ServerExe != null && File.Exists(Path.Combine(ModelDir, ModelFile)) && File.Exists(Path.Combine(ModelDir, VisionFile));

    public static bool Enabled => Installed && Settings.UseAi && !broken;

    static Process server;
    static int port;
    static bool broken;                         // failed once in this run: use Windows OCR for the rest
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromMinutes(6) };
    static readonly SemaphoreSlim gate = new(1, 1);

    // ---------------- prompts (the ones tuned in the Python version) ----------------
    /// <summary>Small models skip signs drawn as little icons (a plus or minus in a circle next to a word).</summary>
    const string Symbols =
        "Copy every mark at the start of a line exactly as drawn (-, ~, *, x, arrows). " +
        "Signs drawn as small icons next to a word, such as a plus or minus in a circle, are written as (+) and (-) after that word.";
    public const string DescribePrompt =
        "This is one page of a document. In at most 3 short lines describe only how it LOOKS: how the content is laid out " +
        "(title, columns, boxes, table, flowchart, diagram, pictures) and any coloured boxes, banners, borders or shapes " +
        "and what they surround. Do not copy the page's text and do not mention handwriting. Plain text only.";
    /// <summary>With "Describe" ticked: what the picture shows, then its text.</summary>
    public const string PicturePrompt =
        "This picture comes from a document. Answer in exactly this format:\n" +
        "DESCRIPTION: what the picture shows, in 1 to 3 short lines (for example: \"Flowchart of the steps of an order\", " +
        "\"Photo of a building at night\", \"Logo of a company\", \"Bar chart of sales by month\").\n" +
        "TEXT:\n" +
        "every piece of text inside the picture exactly, in English or Arabic, in reading order, one per line, " +
        "keeping arrows as -> and every symbol exactly as drawn. " + Symbols + " Copy only text you can clearly see; never add words or numbers that are not in the picture. " +
        "Write [unclear] for unreadable words. If the picture has no text, write NONE after TEXT:. Plain text only.";

    /// <summary>Without "Describe": only the text inside the picture.</summary>
    public const string PictureTextPrompt =
        "Copy every piece of text inside this picture exactly, in English or Arabic, in reading order, one per line, " +
        "keeping arrows as -> and every symbol exactly as drawn. " + Symbols + " Copy only text you can clearly see; never add words or numbers that are not in the picture. " +
        "Write [unclear] for unreadable words. If the picture has no text, write exactly: NONE. Plain text only.";

    /// <summary>Splits an answer to <see cref="PicturePrompt"/> (or <see cref="PictureTextPrompt"/>) into description and text.</summary>
    public static (string description, string text) SplitPicture(string answer, bool describe)
    {
        string a = (answer ?? "").Trim();
        if (!describe) return ("", IsNone(a) ? "" : DropNoneLines(a));
        var m = Regex.Match(a, @"DESCRIPTION\s*:\s*(.*?)\s*TEXT\s*:\s*(.*)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        string desc, text;
        if (m.Success) { desc = m.Groups[1].Value; text = m.Groups[2].Value.Trim(); }
        else
        {
            var lines = a.Split('\n');                  // no markers: the first line is the description
            desc = Regex.Replace(lines[0], @"^\s*DESCRIPTION\s*:\s*", "", RegexOptions.IgnoreCase);
            text = string.Join("\n", lines.Skip(1)).Trim();
        }
        return (Regex.Replace(desc, @"\s+", " ").Trim(), IsNone(text) ? "" : DropNoneLines(text));
    }

    /// <summary>A leftover "NONE" line (the AI's word for "no text") next to real text is removed.</summary>
    static string DropNoneLines(string text) =>
        string.Join("\n", text.Split('\n').Where(l => !(l.Trim().Length > 0 && IsNone(l)))).Trim();

    static bool IsNone(string t) => t.Trim().Length == 0 || Regex.IsMatch(t.Trim(), @"^\(?\s*(none|no text)\s*\)?\.?$", RegexOptions.IgnoreCase);

    public const string FullPrompt =
        "Transcribe ALL the text in this image exactly as written, in reading order, one line per line of the image, " +
        "in the language it is written (English or Arabic). " + Symbols + " Keep each question and each answer option on its own line. " +
        "After an answer option that is highlighted, circled, ticked or written in red, add (marked). " +
        "If a word is hard to read write [unclear]; never guess and never add text that is not in the image. Plain text only.";

    // ---------------- starting and stopping ----------------
    /// <summary>Why the AI was not used (empty when it was).</summary>
    public static string Status { get; private set; } = "";
    /// <summary>Where the AI runs: on the graphics card, or on the processor when the card failed.</summary>
    public static string Device { get; private set; } = "";

    static string WhyNot =>
        ServerExe == null ? "the AI is not set up yet - run \"Set up AI\" once"
        : !File.Exists(Path.Combine(ModelDir, ModelFile)) || !File.Exists(Path.Combine(ModelDir, VisionFile))
            ? (!string.IsNullOrWhiteSpace(Settings.AiFolder)
                ? $"the AI files were not found in {Settings.AiFolder} - plug the drive back in, or choose the folder again in Advanced settings"
                : "the AI model files are missing - run \"Set up AI\" again (it continues where it stopped)")
        : !Settings.UseAi ? "the AI is turned off (turn it on with --ai on)"
        : Status;

    /// <summary>The graphics card stopped working during this run, so the AI moved to the processor for the rest of it.</summary>
    static bool forceProcessor;
    /// <summary>Set when the AI had to switch to the processor; the converter resets it for each file and notes it.</summary>
    public static bool SwitchedToProcessor { get; set; }

    /// <summary>
    /// The graphics cards the AI engine itself can use, with their free memory (it can differ from what Windows lists:
    /// an old or unsupported card is not usable). Empty when there is none.
    /// </summary>
    public static List<(string name, long freeMb)> UsableGraphicsCards()
    {
        var list = new List<(string, long)>();
        if (ServerExe == null) return list;
        try
        {
            var psi = new ProcessStartInfo(ServerExe, "--list-devices")
            {
                WorkingDirectory = Path.GetDirectoryName(ServerExe), UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            using var p = Process.Start(psi);
            string text = p.StandardOutput.ReadToEnd() + "\n" + p.StandardError.ReadToEnd();
            p.WaitForExit(15000);
            // "  Vulkan0: NVIDIA GeForce GTX 1070 (8281 MiB, 7512 MiB free)"
            foreach (Match m in Regex.Matches(text, @"^\s*(?:Vulkan|CUDA|Metal|SYCL)\d+:\s*(.+?)\s*\((\d+)\s*MiB,\s*(\d+)\s*MiB free\)", RegexOptions.Multiline))
                list.Add((m.Groups[1].Value, long.Parse(m.Groups[3].Value)));
        }
        catch (Exception e) { Log.Write("list devices: " + e.Message); }
        return list;
    }

    /// <summary>Graphics memory the current model needs: its files plus room for its working memory.</summary>
    static long NeededMb()
    {
        try { return (new FileInfo(Path.Combine(ModelDir, ModelFile)).Length + new FileInfo(Path.Combine(ModelDir, VisionFile)).Length) / (1 << 20) + 1200; }
        catch { return 4500; }
    }

    /// <summary>Starts the AI if it is not running yet: on the graphics card, else on the processor.</summary>
    public static async Task<bool> EnsureRunningAsync(IProgress<Step> progress, CancellationToken ct)
    {
        if (!Enabled) { Status = WhyNot; return false; }
        await gate.WaitAsync(ct);
        try
        {
            if (server != null && !server.HasExited) return true;
            string why = "";
            // try the graphics card only when the engine can use one with enough free memory (else it would crash
            // or quietly run on the processor while the app says "graphics card")
            bool tryGpu = !forceProcessor;
            if (tryGpu)
            {
                var cards = await Task.Run(UsableGraphicsCards, ct);
                long need = NeededMb();
                if (cards.Count == 0) { tryGpu = false; Log.Write("AI: no graphics card the AI engine can use - using the processor"); }
                else if (cards.Max(c => c.freeMb) < need)
                {
                    tryGpu = false;
                    Log.Write($"AI: the graphics card has {cards.Max(c => c.freeMb)} MB free, the model needs about {need} MB - using the processor");
                }
            }
            foreach (bool gpu in tryGpu ? new[] { true, false } : new[] { false })
            {
                progress?.Report(new Step(gpu ? "Starting the AI on the graphics card (takes a moment)" : "Starting the AI on the processor (slower)", 0));
                why = await TryStartAsync(gpu, ct);
                if (why == null)
                {
                    Device = gpu ? "graphics card" : "processor";
                    Status = "";
                    Log.Write("AI running on the " + Device);
                    return true;
                }
                Log.Write($"AI did not start on the {(gpu ? "graphics card" : "processor")}: {why}");
            }
            Status = "the AI did not start: " + (why.Length > 300 ? why[^300..] : why);
            broken = true;
            return false;
        }
        finally { gate.Release(); }
    }

    /// <summary>null when the AI started; otherwise the last lines it printed.</summary>
    static async Task<string> TryStartAsync(bool gpu, CancellationToken ct)
    {
        Stop();
        port = FreePort();
        var psi = new ProcessStartInfo(ServerExe)
        {
            WorkingDirectory = Path.GetDirectoryName(ServerExe),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var a in new[]
        {
            "-m", Path.Combine(ModelDir, ModelFile),
            "--mmproj", Path.Combine(ModelDir, VisionFile),
            "--host", "127.0.0.1", "--port", port.ToString(),
            "-ngl", gpu ? "99" : "0",          // 99 = the whole model on the graphics card, 0 = processor only
            "-c", "8192"
        }) psi.ArgumentList.Add(a);

        var tail = new Queue<string>();
        void Keep(string line) { if (line == null) return; lock (tail) { tail.Enqueue(line); while (tail.Count > 40) tail.Dequeue(); } }
        try
        {
            server = new Process { StartInfo = psi };
            server.OutputDataReceived += (_, e) => Keep(e.Data);
            server.ErrorDataReceived += (_, e) => Keep(e.Data);
            server.Start();
            server.BeginOutputReadLine();
            server.BeginErrorReadLine();
            JobObject.Attach(server);
        }
        catch (Exception e) { return "could not run llama-server.exe: " + e.Message; }

        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < TimeSpan.FromMinutes(4))
        {
            ct.ThrowIfCancellationRequested();
            if (server.HasExited) break;
            try
            {
                using var r = await http.GetAsync($"http://127.0.0.1:{port}/health", ct);
                if (r.IsSuccessStatusCode) return null;
            }
            catch (HttpRequestException) { }
            await Task.Delay(500, ct);
        }
        string why;
        lock (tail) why = string.Join(" | ", tail.Where(l => l.Trim().Length > 0));
        if (server != null && !server.HasExited) why = "did not get ready in 4 minutes | " + why;
        Stop();
        return why.Length > 0 ? why : "it closed without a message";
    }

    /// <summary>For --check-ai: what is installed and whether it starts.</summary>
    public static async Task<string> CheckAsync()
    {
        var sb = new StringBuilder();
        sb.AppendLine("AI folder: " + Dir);
        sb.AppendLine("Engine (llama-server.exe): " + (ServerExe ?? "NOT FOUND"));
        foreach (var f in new[] { ModelFile, VisionFile })
        {
            string path = Path.Combine(ModelDir, f);
            sb.AppendLine($"{f}: " + (File.Exists(path) ? Gb(new FileInfo(path).Length) : File.Exists(path + ".part") ? "only partly downloaded" : "NOT FOUND"));
        }
        sb.AppendLine("Turned on: " + (Settings.UseAi ? "yes" : "no"));
        sb.AppendLine("Model in use: " + ModelName + "   (installed: " +
                      string.Join(", ", Models.Where(HasModel).Select(m => m.Name).DefaultIfEmpty("none")) + ")");
        if (!Enabled)
        {
            sb.AppendLine().AppendLine("The AI is not used because " + WhyNot + ".");
            return sb.ToString();
        }
        sb.AppendLine();
        bool ok = await EnsureRunningAsync(null, CancellationToken.None);
        sb.AppendLine(ok ? $"The AI started on the {Device}. It is working." : "Problem: " + Status);
        Stop();
        return sb.ToString();
    }

    public static void Stop()
    {
        try { if (server != null && !server.HasExited) server.Kill(true); } catch { }
        server = null;
    }

    static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int p = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return p;
    }

    // ---------------- asking ----------------
    /// <summary>
    /// Sends one picture and an instruction; returns the model's cleaned answer. If the graphics card fails (the AI
    /// engine crashed or ran out of graphics memory), the AI restarts on the processor and asks again, and stays on
    /// the processor for the rest of this run: the file keeps going instead of losing the AI.
    /// </summary>
    public static async Task<string> AskAsync(string prompt, byte[] png, int maxTokens, bool oneLine, CancellationToken ct)
    {
        try { return await AskOnceAsync(prompt, png, maxTokens, oneLine, ct); }
        catch (Exception e) when (!ct.IsCancellationRequested && Device == "graphics card" && !forceProcessor
                                  && (server == null || server.HasExited || e is HttpRequestException || e.Message.StartsWith("AI error 5")))
        {
            Log.Write("AI on the graphics card failed (" + e.Message + ") - switching to the processor");
            forceProcessor = true;
            SwitchedToProcessor = true;
            Stop();
            if (!await EnsureRunningAsync(null, ct)) throw;
            return await AskOnceAsync(prompt, png, maxTokens, oneLine, ct);
        }
    }

    static async Task<string> AskOnceAsync(string prompt, byte[] png, int maxTokens, bool oneLine, CancellationToken ct)
    {
        if (server == null || server.HasExited)
            throw new HttpRequestException("the AI engine is not running");
        var body = new
        {
            model = "local",
            messages = new object[]
            {
                new
                {
                    role = "user",
                    content = new object[]
                    {
                        new { type = "image_url", image_url = new { url = "data:image/png;base64," + Convert.ToBase64String(png) } },
                        new { type = "text", text = prompt }
                    }
                }
            },
            temperature = 0,
            repeat_penalty = 1.1,
            max_tokens = maxTokens,
            chat_template_kwargs = new { enable_thinking = false }
        };
        var clock = Stopwatch.StartNew();
        using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var resp = await http.PostAsync($"http://127.0.0.1:{port}/v1/chat/completions", content, ct);
        string json = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) throw new InvalidOperationException($"AI error {(int)resp.StatusCode}: {json[..Math.Min(json.Length, 200)]}");
        using var doc = JsonDocument.Parse(json);
        string text = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
        string usage = doc.RootElement.TryGetProperty("usage", out var u)
            ? $"{u.GetProperty("prompt_tokens").GetInt32()} in / {u.GetProperty("completion_tokens").GetInt32()} out" : "";
        Log.Write($"AI {ModelName}: {clock.Elapsed.TotalSeconds:0.0} s, {png.Length / 1024} KB picture, tokens {usage}");
        return Clean(CollapseRepeats(text), oneLine);
    }

    static readonly Dictionary<string, string> Latex = new()
    {
        ["leftrightarrow"] = "↔", ["Leftrightarrow"] = "⇔", ["rightarrow"] = "→", ["Rightarrow"] = "⇒",
        ["leftarrow"] = "←", ["Leftarrow"] = "⇐", ["uparrow"] = "↑", ["downarrow"] = "↓", ["nearrow"] = "↗",
        ["searrow"] = "↘", ["to"] = "→", ["neq"] = "≠", ["ne"] = "≠", ["geq"] = "≥", ["ge"] = "≥",
        ["leq"] = "≤", ["le"] = "≤", ["mu"] = "μ", ["approx"] = "≈", ["times"] = "×", ["pm"] = "±",
        ["circ"] = "°", ["cdot"] = "·", ["alpha"] = "α", ["beta"] = "β", ["Delta"] = "Δ", ["percent"] = "%"
    };

    static string Clean(string s, bool oneLine)
    {
        s = Regex.Replace(s, @"<think>.*?</think>", "", RegexOptions.Singleline);
        s = Regex.Replace(s, @"\\(?:text|mathrm|mathbf)\{([^}]*)\}", "$1");
        s = Regex.Replace(s, @"\\([A-Za-z]+)", m => Latex.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Groups[1].Value);
        s = s.Replace("$", "").Replace("**", "").Replace("\\%", "%").Replace("^{", "").Replace("_{", "").Replace("```", "");
        if (oneLine) return Regex.Replace(s, @"\s+", " ").Trim();
        var outp = new List<string>();
        foreach (var raw in s.Split('\n'))
        {
            string ln = Regex.Replace(raw, @"\s+", " ").Trim();
            if (ln.Length > 0 || (outp.Count > 0 && outp[^1].Length > 0)) outp.Add(ln);
        }
        return string.Join("\n", CollapseRepeatedBlocks(outp)).Trim();
    }

    /// <summary>
    /// A small model sometimes gets stuck writing the same group of lines again and again (e.g. six bone names 40
    /// times). A group of lines repeated right after itself is kept once, with a short note: 3+ copies of a group
    /// of 3 or more lines, 4+ copies of 2 lines, 6+ copies of 1 line (real pictures rarely repeat that much in a row).
    /// </summary>
    static List<string> CollapseRepeatedBlocks(List<string> lines)
    {
        static bool Same(List<string> l, int a, int b, int n)
        {
            for (int k = 0; k < n; k++)
                if (!string.Equals(l[a + k], l[b + k], StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }
        var outp = new List<string>();
        int i = 0;
        while (i < lines.Count)
        {
            bool collapsed = false;
            for (int size = 1; size <= 12 && !collapsed; size++)
            {
                if (i + 2 * size > lines.Count) break;
                if (!lines.Skip(i).Take(size).Any(l => Regex.IsMatch(l, @"[A-Za-z؀-ۿ]"))) continue;
                int copies = 1;
                while (i + (copies + 1) * size <= lines.Count && Same(lines, i, i + copies * size, size)) copies++;
                int needed = size >= 3 ? 3 : size == 2 ? 4 : 6;
                if (copies < needed) continue;
                outp.AddRange(lines.Skip(i).Take(size));
                outp.Add($"[the AI repeated the lines above {copies} times; the extra copies were removed]");
                i += copies * size;
                collapsed = true;
            }
            if (!collapsed) outp.Add(lines[i++]);
        }
        return outp;
    }

    /// <summary>Cuts off a model that got stuck repeating the same few characters.</summary>
    static string CollapseRepeats(string s)
    {
        foreach (Match m in Regex.Matches(s, @"(.{1,30}?)(?:[\s,;.]*\1){7,}", RegexOptions.Singleline))
        {
            if (!Regex.IsMatch(m.Groups[1].Value, @"[0-9A-Za-z\u0600-\u06FF]")) continue;   // dotted or dashed lines are fine
            return s[..m.Index] + m.Groups[1].Value + " [model got stuck repeating - check the page]";
        }
        return s;
    }

    // ---------------- one-time setup: download the engine and the model ----------------
    public static async Task<string> SetupAsync(Model model, IProgress<Step> progress, CancellationToken ct)
    {
        Directory.CreateDirectory(ModelDir);
        using var dl = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        dl.DefaultRequestHeaders.UserAgent.ParseAdd("ConvertToMarkdown/2.0");

        // 1. the engine (llama.cpp for Windows, graphics-card version), about 50 MB
        if (ServerExe == null && Program.IsStore)
            throw new InvalidOperationException("The AI engine is missing from the app. Reinstall Convert to Markdown from the Microsoft Store.");
        if (ServerExe == null)
        {
            progress.Report(new Step("Finding the AI engine", 0.01));
            // llama.cpp publishes many versions a day, and the newest one often has no Windows files yet:
            // take the newest version that already has the Windows graphics-card (Vulkan) build.
            string api = await dl.GetStringAsync("https://api.github.com/repos/ggml-org/llama.cpp/releases?per_page=15", ct);
            using var rels = JsonDocument.Parse(api);
            string zipUrl = null;
            foreach (var rel in rels.RootElement.EnumerateArray())
            {
                if (rel.TryGetProperty("draft", out var d) && d.GetBoolean()) continue;
                foreach (var a in rel.GetProperty("assets").EnumerateArray())
                {
                    string name = (a.GetProperty("name").GetString() ?? "").ToLowerInvariant();
                    if (name.Contains("win-vulkan-x64") && name.EndsWith(".zip"))
                    {
                        zipUrl = a.GetProperty("browser_download_url").GetString();
                        break;
                    }
                }
                if (zipUrl != null) break;
            }
            if (zipUrl == null) throw new InvalidOperationException("The AI engine download was not found. Try again later.");
            string zip = Path.Combine(Dir, "engine.zip");
            await DownloadFileAsync(dl, zipUrl, zip, "Downloading the AI engine", progress, 0.02, 0.06, ct);
            if (Directory.Exists(EngineDir)) Directory.Delete(EngineDir, true);
            System.IO.Compression.ZipFile.ExtractToDirectory(zip, EngineDir);
            File.Delete(zip);
            if (ServerExe == null) throw new InvalidOperationException("The AI engine download did not contain llama-server.exe.");
        }

        // (a model the earlier Setup / test version downloaded is used where it is: see ModelDir, nothing is copied)

        // 2. the model and its picture reader (resumes if interrupted). First: the official size and fingerprint of
        // each file, and is there enough free space for what is still to download?
        var official = new Dictionary<string, (long size, string sha)>();
        long need = 0;
        foreach (var f in new[] { model.Vision, model.File })
        {
            string dest = Path.Combine(ModelDir, f);
            if (File.Exists(dest)) continue;
            var o = await OfficialFileAsync(model.Url + f, ct);
            official[f] = o;
            long have = File.Exists(dest + ".part") ? new FileInfo(dest + ".part").Length : 0;
            need += Math.Max(0, o.size - have);
        }
        if (need > 0)
        {
            string root = Path.GetPathRoot(Path.GetFullPath(ModelDir));
            long free = new DriveInfo(root).AvailableFreeSpace;
            if (free < need + (500L << 20))
                throw new FriendlyException($"Not enough free space for {model.Name}: it needs {Gb(need)}, and {root.TrimEnd('\\')} has {Gb(free)} free. " +
                                            "Free some space, or choose another folder for the AI files.");
        }
        await DownloadAsync(dl, model.Url + model.Vision, Path.Combine(ModelDir, model.Vision), $"Downloading {model.Name}'s picture reader",
                            official.GetValueOrDefault(model.Vision), progress, 0.06, 0.16, ct);
        await DownloadAsync(dl, model.Url + model.File, Path.Combine(ModelDir, model.File), $"Downloading {model.Name}",
                            official.GetValueOrDefault(model.File), progress, 0.16, 0.95, ct);
        Settings.Model = model.Id;                       // switch to the model just set up
        Stop();

        // 3. a quick test run
        Settings.UseAi = true;
        broken = false;
        progress.Report(new Step("Testing the AI on your graphics card", 0.96));
        if (!await EnsureRunningAsync(null, ct))
            throw new InvalidOperationException("The AI was downloaded but did not start: " + Status);
        Stop();
        return "AI";
    }

    /// <summary>
    /// The size and SHA-256 fingerprint the model website publishes for a file (Hugging Face sends them with the
    /// redirect to the download). (0, null) when they can't be read: the download then still works, without the check.
    /// </summary>
    static async Task<(long size, string sha)> OfficialFileAsync(string url, CancellationToken ct)
    {
        try
        {
            using var noRedirect = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };
            noRedirect.DefaultRequestHeaders.UserAgent.ParseAdd("ConvertToMarkdown/2.0");
            using var resp = await noRedirect.SendAsync(new HttpRequestMessage(HttpMethod.Head, url), ct);
            long size = resp.Headers.TryGetValues("X-Linked-Size", out var s) && long.TryParse(s.FirstOrDefault(), out long n) ? n : 0;
            string sha = resp.Headers.TryGetValues("X-Linked-ETag", out var e) ? e.FirstOrDefault()?.Trim('"', ' ').ToLowerInvariant() : null;
            if (sha != null && !Regex.IsMatch(sha, "^[0-9a-f]{64}$")) sha = null;
            return (size, sha);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { Log.Write("official file info: " + ex.Message); return (0, null); }
    }

    static async Task DownloadAsync(HttpClient dl, string url, string dest, string label, (long size, string sha) official,
                                    IProgress<Step> progress, double from, double to, CancellationToken ct)
    {
        await DownloadFileAsync(dl, url, dest, label, progress, from, to, ct);
        if (official.size == 0 && official.sha == null) return;     // already there before, or the website gave no info
        // the finished file must be exactly the official one: else it is damaged (it would fail later in a confusing way)
        string part = dest;
        long size = new FileInfo(part).Length;
        bool ok = official.size == 0 || size == official.size;
        if (ok && official.sha != null)
        {
            progress.Report(new Step(label + "  ·  checking the download", to));
            await using var s = new FileStream(part, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, true);
            string got = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(s, ct)).ToLowerInvariant();
            ok = got == official.sha;
        }
        if (!ok)
        {
            Log.Write($"download check failed: {Path.GetFileName(dest)} ({size} bytes)");
            File.Delete(dest);
            throw new FriendlyException("The download was damaged (it doesn't match the official file), so it was deleted. Please try again.");
        }
    }

    static async Task DownloadFileAsync(HttpClient dl, string url, string dest, string label,
                                        IProgress<Step> progress, double from, double to, CancellationToken ct)
    {
        if (File.Exists(dest)) { progress.Report(new Step(label + "  ·  already done", to)); return; }
        string part = dest + ".part";
        long have = File.Exists(part) ? new FileInfo(part).Length : 0;
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        if (have > 0) req.Headers.Range = new RangeHeaderValue(have, null);
        using var resp = await dl.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        if (resp.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable && have > 0)
        {
            File.Move(part, dest, true);                // it had already finished
            return;
        }
        resp.EnsureSuccessStatusCode();
        if (have > 0 && resp.StatusCode != HttpStatusCode.PartialContent) have = 0;   // server restarted from zero
        long total = (resp.Content.Headers.ContentLength ?? 0) + have;

        await using (var src = await resp.Content.ReadAsStreamAsync(ct))
        await using (var dst = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
        {
            var buf = new byte[1 << 20];
            long done = have, lastDone = have;
            var clock = Stopwatch.StartNew();
            double lastTick = 0, speed = 0;
            int n;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                done += n;
                double now = clock.Elapsed.TotalSeconds;
                if (now - lastTick >= 0.5)
                {
                    double inst = (done - lastDone) / Math.Max(now - lastTick, 0.001);
                    speed = speed == 0 ? inst : 0.8 * speed + 0.2 * inst;
                    lastDone = done;
                    lastTick = now;
                    double f = total > 0 ? (double)done / total : 0;
                    string size = total > 0 ? $"{Gb(done)} of {Gb(total)}" : Gb(done);
                    progress.Report(new Step($"{label}  ·  {size}  ·  {speed / 1e6:0.0} MB/s", from + (to - from) * f));
                }
            }
        }
        File.Move(part, dest, true);
    }

    public static string Gb(long b) => b >= 1e9 ? $"{b / 1e9:0.00} GB" : $"{b / 1e6:0} MB";

    public static void RemoveModel(Model m)
    {
        Stop();
        foreach (var f in new[] { m.File, m.Vision })
        {
            string path = Path.Combine(ModelDir, f);
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".part")) File.Delete(path + ".part");
        }
        if (Settings.Model == m.Id)
        {
            var other = Models.FirstOrDefault(HasModel);
            if (other != null) Settings.Model = other.Id;
        }
    }

    public static void Remove()
    {
        Stop();
        if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
    }
}

/// <summary>Small settings file (settings.json in the app's data folder).</summary>
static class Settings
{
    static string FilePath => Path.Combine(Program.DataDir, "settings.json");

    /// <summary>False until the first choices are saved (the Store version then shows its welcome screens).</summary>
    public static bool Exists => File.Exists(FilePath);

    class Data
    {
        public bool UseAi { get; set; } = true;
        public string Model { get; set; } = "qwen";
        public bool Describe { get; set; } = false;
        public bool HandwritingAi { get; set; } = true;
        public bool PcSetupDone { get; set; } = false;
        public string PcTest { get; set; } = "";      // last speed test (see PcCheck.Save)
        public string AiFolder { get; set; } = "";    // a folder the user chose for the AI model files ("" = the app's own)
    }

    static Data Load()
    {
        try { return JsonSerializer.Deserialize<Data>(File.ReadAllText(FilePath)) ?? new Data(); }
        catch { return new Data(); }
    }

    static void Save(Data d)
    {
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(d)); } catch { }
    }

    public static bool UseAi
    {
        get => Load().UseAi;
        set { var d = Load(); d.UseAi = value; Save(d); }
    }

    /// <summary>The "Describe layout and pictures" tick.</summary>
    public static bool Describe
    {
        get => Load().Describe;
        set { var d = Load(); d.Describe = value; Save(d); }
    }

    /// <summary>Read pen handwriting with the AI (more accurate, slower) or with Windows handwriting recognition (fast).</summary>
    public static bool HandwritingAi
    {
        get => Load().HandwritingAi;
        set { var d = Load(); d.HandwritingAi = value; Save(d); }
    }

    /// <summary>A folder the user chose for the AI model files; "" = the app's own folder.</summary>
    public static string AiFolder
    {
        get => Load().AiFolder ?? "";
        set { var d = Load(); d.AiFolder = value ?? ""; Save(d); }
    }

    /// <summary>True once the "Set up for this PC" test has run and a speed was chosen.</summary>
    public static bool PcSetupDone
    {
        get => Load().PcSetupDone;
        set { var d = Load(); d.PcSetupDone = value; Save(d); }
    }

    /// <summary>The last speed test result, kept so the window can show it again without testing.</summary>
    public static string PcTest
    {
        get => Load().PcTest ?? "";
        set { var d = Load(); d.PcTest = value; Save(d); }
    }

    public static string Model
    {
        get => Load().Model;
        set { var d = Load(); d.Model = value; Save(d); }
    }
}

/// <summary>Ties the AI process to this app, so Windows closes it whenever the app closes.</summary>
static class JobObject
{
    [StructLayout(LayoutKind.Sequential)]
    struct BasicLimits
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass, SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct IoCounters { public ulong R, W, O, RB, WB, OB; }

    [StructLayout(LayoutKind.Sequential)]
    struct ExtendedLimits
    {
        public BasicLimits Basic;
        public IoCounters Io;
        public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr attributes, string name);
    [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref ExtendedLimits info, int size);
    [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

    static IntPtr job;

    public static void Attach(Process p)
    {
        try
        {
            if (job == IntPtr.Zero)
            {
                job = CreateJobObject(IntPtr.Zero, null);
                var info = new ExtendedLimits();
                info.Basic.LimitFlags = 0x2000;                  // kill the AI when the app closes
                SetInformationJobObject(job, 9, ref info, Marshal.SizeOf<ExtendedLimits>());
            }
            AssignProcessToJobObject(job, p.Handle);
        }
        catch (Exception e) { Log.Write("job object: " + e.Message); }
    }
}
