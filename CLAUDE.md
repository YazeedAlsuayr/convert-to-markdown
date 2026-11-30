# CLAUDE.md — Convert to Markdown

Read this whole file before doing anything. Then read `CLAUDE.local.md` (private notes: the owner's
preferences, local paths and private test files; it is not on GitHub).

---

## 0. Start here (state on 29 Nov 2026)

- **Branch:** work happens on **`dev`**. `main` = the safe copy (stage 1 only). Never commit to `main`.
- **Stage 3 (Excel)** is committed and pushed on `dev` (commit `3088263`).
- **Stage 4 (Word and PowerPoint)** is committed and pushed on `dev`.
- **Stage 5 (speed)** is committed and pushed on `dev`.
- **Stage 6 (error messages)** and **stage 7 (Speed settings, PC speed test, AI files folder, graphics card step-down, instant time left)** are committed and pushed on `dev`.
- **Stage 8 (compare AI models)** is committed and pushed on `dev` (29 Nov).
- **Simpler Settings and setup** (section 7, after stage 8; new blue, background, light/dark switching, AI folder
  fixes) is committed and pushed on `dev` (29 Nov). The owner tried Settings; a real first start, a real download from
  Settings and a weak PC are still untested.
  Then stage 9 (parts 1-3 done; part 4 optional), then release 2.1.

- **Also committed on `dev`:** handwriting fix (no lost notes vs `main`), honest "time left", window closes 1 s
  after success. **Owner decided (27 Nov): keep everything on `dev` until ALL stages (6-9) are done, then merge to `main`.**
- **Next after that:** decide with the owner about merging `dev` → `main`, then stage 6.
- UI wording: never say "Windows OCR" / "Windows handwriting" to users; say "quick built-in reader" (owner's wish).
- **`Tests/` is in `.gitignore`**: the owner doesn't want any test file on GitHub. Never commit it.
- The owner may ask you to commit/push for him; then add the co-author line `Co-Authored-By: Claude …`.
- The owner is not a programmer. **Before doing anything, tell him in simple words what you will do and wait
  for "yes"** (details in section 1).

---

## 1. Rules for working with the owner (Yazeed)

**How to write to him and explain your work:** `talking-to-yazeed.local.md` (loaded automatically through
`CLAUDE.local.md`; private, not on GitHub). Follow it in every reply.

1. **Tell first, then wait.** Before changing files, running something that changes things, committing or
   pushing: say what you will do and why, in plain simple English, and wait for his OK.
2. **Never commit or push without being asked.** He commits himself in GitHub Desktop. When a stage is
   ready, give him the exact commit summary to type (e.g. `Stage 3: Excel number formats, hidden parts, charts`).
3. **Never work on `main`.** Check `git branch --show-current` says `dev` before editing.
4. **Test before calling anything done.** Build, run the test kit, grade against the key, compare with
   `Tests/baselines/` so nothing that passed before breaks. Report results as a short table.
5. **Keep his explanations simple**: short sentences, no jargon, step-by-step for GitHub Desktop and Windows.
   He writes fast with typos; read for meaning.
6. **Be honest about quality.** If a change is worse or only a small gain, say so with numbers.
7. **Don't control his screen or open his apps** unless he asks in that conversation.
8. **Line endings:** keep each file's existing line endings (most files are CRLF on disk; check with
   `git ls-files --eol`). Changing them makes GitHub Desktop show the whole file as changed.
9. The app must stay **general** (any document, any subject, any user): no medical or student-specific
   wording in the app, its AI prompts, README or Store text. Exception: `Vocabulary.cs` keeps its built-in
   medical word list (he asked to keep it).

---

## 2. What the app is

**Convert to Markdown** is a Windows 10/11 desktop app (C#, WPF, .NET) by Yazeed Alsuayr. Right-click a file
→ **Convert to Markdown** → a `.md` file appears next to it. Everything runs locally; files are never uploaded.

Supported: `.pdf .docx .docm .pptx .pptm .xlsx .xlsm .png .jpg .jpeg .bmp .tif .tiff .gif`.
Old `.doc .ppt .xls` are **not** converted on purpose (the owner decided). They DO appear in the right-click menu (since stage 6, owner's wish) only to show "Old PowerPoint format. Save it as .pptx first." (per type).

What it reads:
- Typed text from the file itself (exact): reading order, columns, lists, tables, footnotes, links, highlights.
- Pen/ink annotations on PDFs (handwriting) and highlighter strokes.
- Text in pictures/screenshots/scans: the built-in AI, or Windows OCR when the AI is off.
- Optional "Describe layout and pictures" (AI writes a short description; about 2x slower).

Built-in AI (optional, offline): **llama.cpp** (`llama-server.exe`) running a vision model on the GPU
(`-ngl 99`, falls back to CPU `-ngl 0`), context `-c 8192`, OpenAI-style API on `127.0.0.1:<free port>`.
The server only runs while converting and is tied to the app with a Windows Job Object (dies with the app).

| Model id | Name | Files (in `<DataDir>\ai\model`) | Size |
|---|---|---|---|
| `qwen` (suggested under 6 GB or no card) | Qwen3-VL 4B | `Qwen3VL-4B-Instruct-Q4_K_M.gguf` + `mmproj-Qwen3VL-4B-Instruct-Q8_0.gguf` (from huggingface Qwen/Qwen3-VL-4B-Instruct-GGUF) | ~3 GB |
| `gemma` (suggested for 6 GB+ cards) | Gemma 4 | `gemma-4-E4B-it-Q4_0.gguf` + `mmproj-gemma-4-E4B-it-Q8_0.gguf` (ggml-org/gemma-4-E4B-it-GGUF) | ~5.2 GB |

---

## 3. Where things are

**Repo:** https://github.com/YazeedAlsuayr/convert-to-markdown (MIT License, © 2026 Yazeed Alsuayr)
- Local clone (the only project folder): `C:\Users\iHero\Documents\GitHub\convert-to-markdown`
- Branches: `main` (stage 1, safe), `dev` (stage 1 + 2 + "make it general" + 3 + 4 + 5).
  `Tests/` is local only (git-ignored), never on GitHub.
- GitHub Pages serves `docs/index.html` = the privacy policy:
  https://yazeedalsuayr.github.io/convert-to-markdown/

**Microsoft Store:** published, version 2.0.0.0. Store ID **9PGF0LSJNXQ4**
(https://apps.microsoft.com/detail/9PGF0LSJNXQ4). Identity is in `StoreIdentity.txt`
(Name `YazeedAlsuayr.ConverttoMarkdown`, Publisher `CN=C919B301-E998-4955-B8B5-C1FBD6C9758D`,
PublisherName `Yazeed Alsuayr`). Raise `Version` for every upload (last number stays 0): next is `2.1.0.0`.

**App data folders** (settings.json, `ai\engine`, `ai\model`, `cache`, `last_run.log`):
- Dev/Setup build (what `Test.cmd` runs): `%LOCALAPPDATA%\ConvertToMarkdown\`
  → log: `C:\Users\iHero\AppData\Local\ConvertToMarkdown\last_run.log` (reset at every app start).
- Store build: `%LOCALAPPDATA%\Packages\YazeedAlsuayr.ConverttoMarkdown_75xwfy8d804g8\LocalState\`
- The Store version (2.1 code) uses models already at `%LOCALAPPDATA%\ConvertToMarkdown\ai\model` IN PLACE (2.0
  copied them). The owner's backup/test AI is back in that folder (it was on F: for a test, moved back 28 Nov;
  fingerprints verified). An empty `F:\Convert to Markdown AI` folder may be left (the owner can delete it).

**Test kit and results:** `Tests/` in this repo (section 8). Private real-world files: see `CLAUDE.local.md`.

---

## 4. Code map

| File | What it does |
|---|---|
| `Program.cs` | Entry point. One window for many files (named pipe + mutex). Store detection (`IsStore`), `DataDir`, command-line flags (`--settings --setup-ai [qwen\|gemma] --remove-ai --check-ai --ai on\|off --ai-model --remove-model --install --uninstall -Embedding --trust-cert`), taskbar identity, `Log` class (`last_run.log`). |
| `MainWindow.cs` | The progress window (Windows 11 style). Runs conversions, shows errors. After success it shows "Conversion complete" and closes after 1 s; on failure it stays open. "Time left" uses the work count from `Converter.PdfAsync` (pictures and ink per page), measured from when real work starts; shows "Calculating time left…" first; logs its guess every 10 s. |
| `Converter.cs` | **PDF and pictures.** PDF pipeline (below), annotations (highlights, ink, notes), handwriting (`ReadHandwritingAsync`, `InkPng`, `GrayPng`, `RecognizeInkAsync`), picture regions, AI/OCR calls, header/footer detection (`RepeatedEdges`), links (`AddLinks`), `Engines` (Windows OCR + ink recognizer). |
| `TextLayer.cs` | **PDF typed-text layout engine** (stage 1): glyphs → lines → blocks → reading order; columns, Q&A tables, grid tables (`RenderGrid`), lists (`RenderBlock`), super/subscripts (`MergeScripts`, `Joined`), drawn bullets (`AddDrawnBullets`), Arabic/RTL (`ToLogical`), ligatures (`Clean`), `WordsIn`. |
| `OfficeConverter.cs` | **Word, PowerPoint, Excel** read directly from the zip/XML (no Office needed). Pictures inside go to the AI (or OCR). Excel part rewritten in stage 3 (`ExcelAsync`, `SheetBlocks`, `RenderBlock`, `DrawingAsync`, `ChartText`, `Points`). |
| `ExcelFormat.cs` | (stage 3, new) Excel number formats → displayed text: dates, times, %, currency, thousands, `(negatives)`, scientific, `General` (0.30000000000000004 → 0.3), built-in format ids, 1900/1904 dates. |
| `Ai.cs` | llama.cpp server start/stop, GPU→CPU fallback, `AskAsync`, prompts (`DescribePrompt`, `PicturePrompt`, `PictureTextPrompt`, `FullPrompt`, `Symbols`), answer cleanup, model download/setup (`SetupAsync`), `Settings` (UseAi, Model, Describe in `settings.json`), `JobObject`. |
| `Vocabulary.cs` | Handwriting "possible: …" hints. Guesses come from the document's own words + the short built-in medical list (keep it); the quick reader also picks between its guesses with only these. `Words/english.txt` (SCOWL, 62,743 words) and `Words/medical.txt` (MeSH 2026 + the short list, 25,000) are built in and only say "real word, no hint" (a real English word is still compared with the document's words at ≥ 0.75: "cute → acute"). Guessing from the 25,000 medical words gave 14 wrong look-alikes, and letting the quick reader use the big lists picked "Breeding" for "Bleeding", so neither is done. Hint rules (30 Nov): words written in two pieces are joined ("A cute → acute?", "Inter Phalangjel → interphalangeal?"); handwriting-aware closeness (`Similar`: look-alike letters a/o, u/n, e/c, rn/m, cl/d… cost 0.4, a missing vowel 0.7, a missing doubled letter 0.5); words next to the note (+0.12), on the page (+0.07), in the document (+0.04) score higher (Converter passes `WordsIn(margin 60)` and the page text); an everyday (non-medical) guess needs closeness ≥ 0.75; one guess unless the second is within 0.05. Tested on saved readings (renal AI + quick reader, forearm AI): right / wrong hints 34 / 5 → 48 / 6; with the AI off the .md only differs in "possible:" lines; renal with AI 90.8 → 87.7 s (no change). English words that are not real and get no guess are listed as "  - maybe misspelled: …" (ALL-CAPS ≤ 6 letters skipped as abbreviations): 10 of 10 marks on the renal/forearm notes were real mistakes. Context (30 Nov): a guess that sits next to the note's neighbour word in the document gets +0.08 (`Neighbour`: the neighbour may be misspelled, closeness ≥ 0.75), only when the guess itself is ≥ 0.65 close (without that, "Volimme Distirbution" became "depletion"). Small gain: notes are 1-4 words and the neighbours are often misspelled too; on the test notes only "foliar → failure / follow?" became "foliar → failure?".
No Arabic hints (tried and removed 30 Nov): an 80,000-word Arabic list (Leipzig Corpora) with prefix handling and dot look-alikes gave 1 hint, and it was wrong, on the owner's real Arabic handwriting (`Tests/private/arabic-hw/`: 3 Communication-skills homework PDFs, full pages of Arabic ink); the list also missed ~15% of real Arabic words (spoken Arabic, drug names). Test tool: scratchpad `vocabcheck`.
Arabic handwriting (same 3 PDFs): AI off → read as "pen marks" (the quick reader is English only); AI on (Gemma) → read line by line, ~70% of words right on neat writing, ~50% on dense writing, sometimes other words written instead ("يؤثر بالسلب على" → "يهاجم"). Times 44 / 81 / 30 s. Notes on one line were ordered left to right, so an Arabic title came out reversed ("الا نسان" before "جهاز المناعة لدي"); fixed 30 Nov (`Converter.RightToLeftRows`: after reading, a line whose notes are all Arabic is put right to left; English and mixed lines unchanged). Re-test: title right, AI text identical, times 42 / 81 / 30 s; renal (AI off) identical. Sources and licences: `Words/README.txt`, `THIRD-PARTY NOTICES.txt`. |
| `SetupWindow.cs` | First start (Store): one screen to choose the AI (Qwen / Gemma / No AI), Describe tick, folder, download, "Ready". |
| `SettingsWindow.cs` | Settings window (no file given): AI on/off, Describe, models (download/delete), "Convert files…". |
| `MenuCommand.cs` | The Windows 11 right-click entry of the Store package (COM `-Embedding` server); its file types must match `Store/AppxManifest.xml`. |
| `MakeStorePackage.ps1`, `1 - Test update.cmd`, `2 - Build Store package.cmd` | Store MSIX: stages files, includes the llama.cpp engine in the package (Store rule: no downloaded programs; cached in `engine-cache/`), runs makepri (`resources.pri`), makeappx. `-Test` (file 1) makes and installs the signed test copy "Convert to Markdown (Test)" (`StoreBuild\`). Without it (file 2) it asks for the version, saves it in `StoreIdentity.txt` and the csproj after a good build, output `Output\`. `-Version x.y.0.0` skips the question. |
| `Store/AppxManifest.xml`, `Package/Assets/` (58 PNGs) | Store manifest and its pictures (`BackgroundColor="#005FB8"` to avoid an orange tile plate). |
| `Test.cmd` | **Quick test:** drag files onto it → builds (`test-build.log`) → `dotnet run -c Release --no-build -- <files>`. |
| `README.md`, `STORE LISTING v2.1.txt`, `STORE STEPS.txt`, `PRIVACY POLICY.txt`, `THIRD-PARTY NOTICES.txt`, `LICENSE`, `docs/index.html` | Public text. README and Store listing were made general on `dev`. |

Target: `net8.0-windows10.0.19041.0`, WPF, `RollForward=Major`, PdfPig 0.1.9 (NuGet), Windows APIs
(`Windows.Data.Pdf` rendering, `Windows.Media.Ocr`, `Windows.UI.Input.Inking`). Version in csproj: 2.0.0.
The owner's PC has the **.NET 10 SDK** (the .NET 8 SDK is gone and its download page no longer exists).

---

## 5. How conversion works (short)

**PDF (`Converter.PdfAsync`)**
1. First pass over all pages: `TextLayer.Build(page)` → lines (PdfPig letters → glyph rows → lines, with
   combining marks attached, diagonal watermark glyphs dropped, super/subscripts merged, drawn bullets added).
2. Header/footer lines repeated on ≥3 pages and ≥50% of pages (top/bottom 9%, digits normalised) are removed
   and written once at the top (`> Header on every page: …`).
3. Per page: `TextLayer.PageText` → reading order; `AddLinks` → `[text](url)`; annotations (highlights via
   QuadPoints → `### Highlights (exact)`, ink → handwriting, notes); pictures (`PictureRects`) → AI with
   `PictureTextPrompt` (or `PicturePrompt` when Describe is on) else Windows OCR; picture-only pages (scans)
   → `PicturePageAsync` with `FullPrompt`; blank pages → `*(blank page)*`.
4. Handwriting (stage 2, on `dev`): ink strokes → `SplitMarks` (lines/arrows/brackets vs letters; upright
   l/I/1 kept as letters) → `Cluster` (rows; tails of g/y and i-dots join their word) → 1–2 stroke notes that
   Windows ink says are marks are skipped → up to 8 notes drawn black-on-white, stacked, one PNG → AI
   (`NotesPrompt`: one line per note; mismatch → ask one by one with `NotePrompt`) → fallback Windows ink.
   Output: `### Handwriting (pen) - verify`, with "next to:" typed words, "possible:" spelling suggestions,
   `[highlighted]`, and pen-mark counts / "pen mark on: …".

**PDF page coordinates:** PdfPig y goes up; the code flips to y-down (`H - y`). `R` = rectangle record in TextLayer.cs.

**Office:** zip + XML. Word: styles → headings, numbering, tables, links, pictures. PowerPoint: slides in
order, titles, bullets/levels, tables, speaker notes, pictures (repeated logos shown once). Excel: section 8.3.

**AI answers** are cleaned (`Ai.Clean`: LaTeX → symbols, `<think>` removed, repeats cut).

---

## 6. Build, test, release

- **Build:** `dotnet build ConvertToMarkdown.csproj -c Release -nologo -v q`
- **Run a conversion:** `dotnet run -c Release --no-build -- "<file1>" "<file2>"` (opens the progress window;
  it closes 1 s after success, stays open after an error). Output `.md` is written next to each input file.
  Timing and AI calls: `%LOCALAPPDATA%\ConvertToMarkdown\last_run.log` (only the last app run).
- **Settings for the test kit:** AI on, model Qwen3-VL 4B, Describe off.
- **`Test.cmd`** does the same for drag-and-drop (writes `test-build.log`).
- **Store package (release):** run `2 - Build Store package.cmd` (asks the version, press Enter) →
  `Output\*.msix` → the owner uploads it in Partner Center.
- **Test copy:** `1 - Test update.cmd` installs "Convert to Markdown (Test)" next to the Store app (own package name,
  menu id, window names and single-window lock; `Program.IsTest`). Dev builds (`Test.cmd`) are "(Test)" too.
  The test copy uses downloaded AI models in place: same files as the installed app.
- **No window:** `ConvertToMarkdown.exe --quiet <files>` → exit code 0 all converted, 1 something failed, 2 no file;
  details in `last_run.log`. It uses the AI and settings like a normal run (tell the owner before AI tests).

---

## 7. Version 2.1 plan (9 stages) and status

Order agreed: 1 → 9. After each stage: owner runs tests (or you do), you grade, he commits to `dev`.
Merge `dev` → `main` only after ALL stages are done (owner decided 27 Nov; earlier plan was after stage 5).

### Stage 1 — PDF layout ✅ done (on `main` and `dev`)
Done: columns (incl. 3 columns with unequal starts), Q&A tables, grid tables (spanning header in first
column it covers), nested/numbered lists, drawn bullets (incl. right-side bullets for Arabic, RTL indent
measured from the right), super/subscripts (strict: ≤4 chars, touching, not overlapping — student notes on
top of slide text must NOT become `^`/`_`), watermark skipped, ﬁ/ﬂ ligatures, exact highlights (QuadPoints),
links, header/footer once, Arabic `%10` → `10%`, tanween, blank pages, "—" not a bullet.
Known leftovers (lecture PDF, see CLAUDE.local.md): "Causes of AKI" slide — some Renal items land in the
Pre-renal list (columns too close, words merged into one line); KDIGO table squeezed into one column (same
cause: the line builder joins cells across columns); "••• – GFR <60" and duplicate "IMP!!"; Arabic heading
"7." moves to the end; P5.1 "Reference range" sits over Child instead of spanning Adult/Child.

### Stage 2 — handwriting read by the AI ✅ done (on `dev` only)
Challenge PDF page 11: 0/4 → 4/4 correct. Owner's real lecture notes: exact words ~30% → ~42%,
understandable ~70% → ~73%; lecture time 76 s → ~110 s (+45%). Messy handwriting is the limit.
Known issues: 2 notes lost on lecture page 7 (multi-line note merged; "Chronic kidney failure",
"Creatinine 3"); tiny stacked notes on page 12 still weak; occasional invented medical words.
**Decision:** after stage 5/7 make it a setting: "Read handwriting with: Windows (fast) / AI (more accurate)",
chosen automatically by the stage-7 setup window. Fix the lost-notes problem before merging to `main`.

### "Make it general" ✅ done (on `dev`)
Prompts, UI text, .md header, setup window, README made general; `STORE LISTING v2.1.txt` written
(update its "What's new" at release). `Vocabulary.cs` medical list kept on purpose.

### Stage 3 — Excel ✅ done (committed and pushed on `dev`, 26 Nov)
Kit: all X1–X7 checks pass (old code ~5 of 18). Owner's real Excel file converts well; a 2-column block whose
first row has a sentence on the right (> 30 chars or ends with ".") is a label/value list, not a table.
Implemented: number formats (`ExcelFormat.cs`), skip hidden sheets/rows/columns, sheet split into separate
tables (8-neighbour cell groups, cut where a new all-text header row with a different column span starts
right under a row with numbers), title/note rows above a table → `### title` + text, 2-column label/value
blocks → `- **label:** value`, single-row blocks → `a · b · c`, cell links `[text](url)`, cell notes
(comments) → `**Notes**` list, charts (title, kind, data ranges; values table only if data is on another
sheet), pictures in sheets → AI. Not done yet: side-by-side tables that share rows AND touch (gap of 0 cols).
Expected output for the kit: section 8.3.

### Stage 4 — Word and PowerPoint ✅ done (committed and pushed on `dev`, 26 Nov)
Also: `Load` keeps text pieces that are only a space (PowerPoint `<a:t> </a:t>` has no xml:space, so
"Diagnostic"+" "+"Criteria" became "DiagnosticCriteria"); only layout whitespace between tags is dropped.
Tested on the owner's real lecture `IBS 2026.pptx` (in `Tests/private/`): text 100% right; AI read "CAPSULES"
on the slide 1 drawing as "TOUCLES" (stage 8).
Word: list numbering is read from the paragraph style too (`StyleNumPr`, follows `basedOn`), so "List Number"
→ `1. 2. 3.` (real counters per list/level, `listCounters`) and "List Bullet 2" → indented one level (level from
the style name's digit) (W4 ✅); the `Title` style → `#` (W2 ✅). W1 already passed: headers/footers are not read,
so the header logo never reaches the AI (the body's brand logo is a real picture and is read).
PowerPoint: native charts → `ChartText(part, null)` (null = not Excel: always the values table, no cell ranges)
(S5 ✅); slides with `show="0"` skipped and one line at the end "*(Slide 9 hidden in the slide show, not
included.)*" (S9 ✅ ⭐); the 32×32 "Rx" logo is under the 40×25 px limit, so it never goes to the AI (S0 ✅).
Not done: nested numbered lists under a numbered parent use 2-space indent (CommonMark wants 3).

### Stage 5 — speed ✅ done (committed and pushed on `dev`, 26 Nov)
Owner's PC: **NVIDIA GTX 1070** (8 GB, Pascal). ~95% of conversion time is inside the AI; on this card the
Vulkan engine is slow at *reading the picture* (~100–200 picture tokens/s), answer writing ~50 tokens/s.
Measured "before": renal lecture 112 s (39 AI calls), challenge PDF 50 s, IBS pptx 31 s.
Done:
- AI starts in the background as soon as a file opens (`Converter.ConvertAsync`; Office only if it has
  `/media/` pictures, `OfficeConverter.HasPictures`). ~1–2 s.
- `AskOnceAsync`: exact same picture in one PDF asked once (SHA-256 of the PNG); almost-one-color pictures
  (< 1 in 2000 pixels differ, `IsPlainAsync`) skipped. 0 s on the 3 test files, helps logos/empty boxes.
- Handwriting retry: wrong line count → ask again in two halves (`ReadNotesAsync`), not one by one.
  Renal p4 became better aligned ("Dehydration →", "Bleeding → RePerfusion" now right).
- Setting **"Accurate handwriting reading (slower)"** (`Settings.HandwritingAi`, default on). Off = quick
  built-in reader (Windows ink): renal 111 s → 79 s (−29%), stage-1 handwriting quality. Stage 7 can pick it.
Tested and dropped: flash attention (`-fa` is `auto`; "not supported" on this Vulkan/GTX 1070, already off);
2 requests at once (`-np` auto = 4 slots; each answer ~half speed, no gain); smaller pictures (quality risk,
owner: quality first). Idea parked for stage 7: optional NVIDIA CUDA 12.4 engine (~750 MB, NVIDIA only;
CUDA 13 dropped Pascal) — not tested.
Results: renal 112 → 110 s (AI handwriting) / 79 s (fast handwriting); challenge PDF 50 → 49 s; IBS 31 → 31 s;
text identical except renal p4 handwriting (better). Office kit outputs identical.
After-stage-5 fixes: (1) pen-note grouping (`Cluster`) now joins strokes into lines first (`SameRow`), and only then attaches tiny 1-2 stroke pieces (`IsTailOf`: narrow, under/over ONE line) — stage 2 let whole short notes be pulled in stroke by stroke, losing renal p7 "Chronic kidney failure" and "Creatinine 3" and merging p4 "UTI"; now notes per page = `main` (p12 "to" sits inside "Differentiation Normal"). Challenge PDF handwriting text unchanged. (2) Time left: PDF progress is weighted by work per page; guess within ~3-12 s on the renal lecture after 20 s (before: always "Less than 2 min left").

### Stage 6 — clear error messages ✅ done (committed and pushed on `dev`, 27 Nov)
`FriendlyException` (Converter.cs) = a problem with the file, message written for the user. `Converter.Explain(e)`
turns any error into one plain sentence for the window (setup errors keep their own message); full error in the log.
Checks: missing / wrong type / old .doc-.ppt-.xls / 0-byte file; can it be read (locked = HResult 32/33, no permission);
PDF open (0x80048040 or "encrypt" = password, else damaged; 0 pages); Office not a zip -> `WhyNotZip`: OLE box
(D0 CF 11 E0) with "EncryptionInfo" = password, OLE without = old file renamed, else damaged; XML errors = damaged;
picture decoder fails = damaged picture; saving the .md fails = read-only folder / .md open elsewhere, or disk full
(HResult 112/39). AI warm-up moved to after the file opened (`Converter.WarmUpAi`). Window shows up to 4 reasons
(240 chars each) + "…and N more". Test files: `Tests/private/errors/` (A–I broken + Z good; F and G are simulated
Office headers, not real Office files; H is locked by PowerShell during the test; readonly-folder gets an icacls
write-deny during the test). All 9 give the right message; Z still converts; AI not started for A–H. Messages are short (one sentence + fix). Old .doc/.ppt/.xls added to the menu lists (Store and Package manifests, `MenuCommand.Types`, file picker) so the message is reachable; tested with J/K/L.

### Stage 7 — "Set up for your PC" ✅ done (parts A and B committed and pushed on `dev`, 28 Nov)
Part A (`PcSetup.cs`, a page of the Settings window — `partial class SettingsWindow`, shared `Frame()`):
`PcCheck.Look()` (graphics card + memory from the registry display-class keys, RAM via GlobalMemoryStatusEx, free
disk); speed test `PcCheck.TestAsync` with samples drawn by the app (4 slide-like pictures, 1 report page, 3 "Ink Free"
note pictures; each different so llama.cpp can't reuse its cache): warm-up, 2 pictures, 2 note groups, 1 page layout
(DescribePrompt), 1 picture described (PicturePrompt). Shown for a GENERAL example (owner: not his files): "a typical
20-page PDF with 10 pictures and some handwriting" = 11 s + 10 × picture + 8 × note group; with Describe: pictures use
the described time + 20 × layout. Times follow the Describe setting; the other case is shown under the choices.
GTX 1070 test: picture 4.4 s, note 1.7 s, layout 3.2 s, picture described 4.5 s. Model checked per file (real counts):
renal lecture 112 predicted / 110 real (Describe off), 174 / 168 (on); challenge PDF ~46 / 49 (off), ~95 / 98 (on). Recommends
More accurate on a graphics card when ≤ 1.6× Faster or ≤ 2 min; first test sets `Settings.HandwritingAi` to the
recommendation (`PcSetupDone`); result kept in `Settings.PcTest`. Opened by `--setup-pc`, the "Set up for this PC…"
button under the handwriting option (only when the AI is on), and the first-run setup's last screen. Describe on →
note "expect about twice these times". Checked on screen (screenshots): layout, Faster / More accurate, Back, reopen.
Not tested: a PC without a usable graphics card (the app can't tell yet when llama.cpp silently uses the processor),
the first-run setup button.
Settings redesign (owner's wish, 28 Nov): main Settings = "Speed" section (`RefreshSpeed` in PcSetup.cs): Faster / More
accurate with this PC's times, "*For a typical 20-page PDF…" line with the other Describe case, "AI: … · tested … Test again"
link; the test runs by itself the first time (`StartTestIfNeeded`). Everything else is on an "Advanced settings" page of the SAME window
(`ShowAdvancedPage`, owner's wish: switch, not a second window), with Back (→ Settings, times refreshed) and Close:
Describe, Use the built-in AI, Accurate handwriting, AI model list, "This PC: …" line. "Test again" / "Test this PC" / "Cancel" are real
buttons (`LineWithButton`; owner: a link was hard to spot). The window moves up when it grows. No separate PC page any
more (`ShowPcPage` = Settings). Checked on screen: layout, Advanced, live times, Test again.
Part B (done, tested, uncommitted): `Ai.ModelDir` = chosen folder (`Settings.AiFolder`) → app's own folder if it has a
model → Store: the old Setup/test folder used IN PLACE (no copy any more) → app's own folder. `Ai.UseFolderAsync`: files
already there = used there; else moved (same drive instant, other drive copied with progress then deleted; free-space
check); nothing installed = downloads go there. Advanced settings: "AI files: folder · size · Change…" (+ "Use the
app's own folder again", note that a chosen folder stays after uninstall). Setup model page: "AI files will be saved
in: … · needs … · … free · Change…", Gemma note when the graphics card has < 6 GB; `--preview-setup` shows the setup
screens without downloading or saving. Downloads: official size + SHA-256 from Hugging Face (X-Linked-Size /
X-Linked-ETag on the redirect) checked after download (damaged → deleted, clear message); free-space check before.
Graphics card: `Ai.UsableGraphicsCards()` (llama-server --list-devices) — none, or less free memory than the model
needs → start on the processor directly (honest "processor"). Mid-file failure → `AskAsync` restarts the AI on the
processor, asks again, stays there for the run; .md gets a note. `--ai-folder <folder|default>` (log only).
Tests (28 Nov): normal files identical; Word with the card hidden (`GGML_VK_VISIBLE_DEVICES=-1`, one run only) →
"processor", same text; engine killed after the first answer of the challenge PDF → switched, finished, note, text same
(3 tiny character variants); move to another folder + convert + move back OK; PC test without a card → processor,
picture 16.9 s, handwriting 5.7 s. Another drive tested later: C: → F: (NVMe), 2.95 GB in 3 s, SHA-256 identical, AI works
from there. Not tested: a real damaged download. Time costs
("About twice as slow", "Slower on files with handwriting") are red, not bold (`Tick(..., costWarning)`, Settings and setup); Describe IS on the setup screen again with
the red note; every time estimate in Settings is in the accent blue (`WithTimes`); the Describe tick is on the MAIN Settings page (under Speed,
with the red note; it updates the times), not in Advanced; free space always names the drive ("26 GB free on C:").
Instant time left (owner's wish): `Step.Estimate` = seconds from the speed test, sent once at the start (PDF: per page 0.3 s
+ each picture by its size `PcCheck.PictureSeconds` (area vs the 900×540 test picture, rendered size, 0.35-5×) + layout
with Describe + 1 handwriting question per page with ink + 4 s AI start; Office: media pictures > 3 KB by their pixel
size; picture files by size). `MainWindow.Tick` shows it at once, then blends to the live speed as the file goes on
(single file only; batches keep the old way). First guess vs real: renal 123/108 s, challenge PDF 54/50, IBS 29/32,
Word 9/10, screenshot 5/7 (was "Calculating time left…" for 15+ s). The shown number counts down every second like a timer
(whole seconds, "About 1 min 17 s left", no rounding to 5): between progress reports the guess is counted down with
the clock; it follows a longer guess fast (12%/tick) and a shorter one gently (3%/tick). With a speed test, PDF
progress is counted in expected seconds per page (`work[i] = pageSeconds`) so it counts down evenly. Trace (every 2 s in
the log): challenge PDF within 1-6 s all the way; renal +13 s at start, within 1-5 s from the middle. Uninstall
wording made explicit ("these AI files are deleted with it" / "are NOT deleted").
Earlier list: PC check + short speed test; recommended settings preselected with time estimates; Speed: Auto / Faster /
More accurate; automatic step-down if the GPU fails or runs out of memory; reopenable from Settings;
choose where AI files live (default inside the app's data folder, or a shared folder the user picks).
The owner wants the app to run on every PC, low-end to high-end: reliability first, then speed.

### After stage 7 — fixes from the owner's forearm lecture (41 pages, `Tests/private/forearm/`) ✅ committed
`Ai.CollapseRepeatedBlocks`: a group of lines repeated right after itself (3+ copies of 3+ lines, 4+ of 2, 6+ of 1)
is kept once + "[the AI repeated the lines above N times; the extra copies were removed]" (page 27 had 6 bone
names 32-40×). `Ai.DropNoneLines`: a stray "NONE" line next to real picture text is removed. An identical picture
already written out on an earlier page (same PNG fingerprint, > 3 lines of text) is shown as "*(same picture as page 7,
Picture 3)*" (`firstSeenAt`, `pictureWhere`, `sameAs` in Converter.cs). Forearm .md 3107 → 2798 lines; all kit files and
the renal lecture identical. Leftover: a cut-off partial copy after the note can remain (2 lines). Known, not fixed:
bits of pictures covered by other pictures ("D / of r / Super"), messy handwriting (~50% understandable).

### Stage 8 — compare AI models ✅ done (committed and pushed on `dev`)
Kit: `Tests/AI test kit/` (private; read `00 READ ME.md`): general G01-G15, bonus extra hard H01-H15, real crops
R01-R20, 63 handwriting notes + 7 drawings, describe/layout D01-D11, keys, run scripts, results. Scores use half A
(odd items, studied) and half B (even, unseen) so tuning to the kit shows up. Downloaded models: `F:\AI model tests`.
Results (GTX 1070; general / bonus / real / handwriting): Qwen3-VL 97 / 13.0 of 15 / 83 / 76%; Gemma 4 with its own
questions + 1.25x pictures 96 / 12.5 / 89 / 83%; Qwen3.5 91 / 11.1 / 80 / 75%; GLM-OCR 88 / - / 74 / 73%;
PaddleOCR-VL 84 / - / 79 / 59%; Granite-Docling 44 (unusable); quick built-in reader 84 / 6.8 / 62 (10 s).
Processor only: Gemma ~62 s per picture, Qwen ~72 s.
Full files (test PDF / renal / IBS): Qwen 53 / 104 / 27 s; Gemma 46 / 81 / 27 s; Gemma reads AKD and CAPSULES,
renal handwriting 82% vs 77%. "General" questions did not help Qwen on real files, so Qwen keeps its old questions.
**Decision:** keep both. The PC check suggests Gemma on graphics cards with 6 GB+ and Qwen otherwise
(`PcCheck.SuggestedModel`: setup screen, Advanced settings, tip for Qwen users, `--setup-ai`). An already
downloaded AI stays selected.
Gemma only (`Ai.cs`): own questions (`GemmaPrompt`), pictures 1.25x (`Enlarge`), extra answer cleanup
(`GemmaClean`). Both: about 140 LaTeX names turned into symbols.
**Keep `Enlarge` on the WPF method** (`TransformedBitmap` + `PngBitmapEncoder`): the WinRT encoder made different
pictures and Gemma read some worse ("Loperamide" -> "Lopressor", handwriting 82% -> 80%). The WPF version makes
the tested pictures byte for byte (41/41). Re-run after the fix: 44 / 81 / 27 s = 152 s, handwriting 82%, same text as
tested. Advanced settings shows "Recommended for this PC" in blue next to the AI's name.
Ideas not done: picture size chosen per picture; Gemma at normal size on the processor. The owner should check the
"?" items in `key-handwriting.txt`. Kit is still mostly medical outside the G/H sets.

### After stage 8 — simpler Settings ✅ built 29 Nov (committed and pushed on `dev`)
Owner found Settings too wordy. Main page: two boxed choices (More accurate "AI reads handwriting" / Faster "Quick
reading of handwriting", blue time on the right, blue "Recommended for this PC"), one example line, Describe tick with
red "About twice as slow.", "Advanced settings" link, Convert files, Close. Advanced: AI on/off, AI model, AI files,
This PC + Test again. Longer explanations are behind ⓘ (mouse-over, `Info()`). The "Accurate handwriting reading"
tick is gone (it was the same setting as Faster / More accurate); the choices show even without a speed test.
`Settings.PcTest` keeps one "v4|...|model|hardware" line per AI: each AI is tested once, switching back does not
test again; only a change of graphics card, processor or RAM does (owner's wish, `PcCheck.ForCurrentAi`). Cancel no longer restarts the test (`testDeclined`). After an AI download started from
Settings, Settings opens again (`Program.BackToSettings`, `ReturnToSettings`; failure or cancel: as before).
AI files: one folder for all AIs. Change… moves every AI the chosen folder does not have yet (`Ai.UseFolderAsync`);
an AI already there is used and its old copy is left (never deleted). When the AI is not in the app's own folder
(a chosen folder, or the old Setup folder used in place), Advanced settings and the setup folder row show a visible line
"Stays on your PC if you uninstall the app." and a **Use default** button under Change… (moves the AI to the app's own folder;
30 Nov, owner's wish). The ⓘ pop-ups are drawn by the app (`SettingsWindow.InfoTip`) in Windows' current light/dark colors. The picker (`SettingsWindow.PickAiFolder`, also on the setup screen) is a file window, so
the AI files are visible; the open folder is used, and picking a file means its folder (owner's wish). Layout checked by drawing the pages
to pictures without showing a window.
Setup (Store first start) is one screen now: logo + "never uploaded", three AI boxes (name, size, Recommended, details
behind ⓘ, visible warning when Gemma would be slow), Describe tick, folder + free space + Change…, Skip / Download.
Done screen: "Ready", Open Settings (speed test runs there), Finish. The old Setup.exe screens were removed in stage 9.
See it with `--preview-setup` (downloads and saves nothing).
Colors (owner's choice, Settings and setup): fills, borders and dots #2A78D6 with white on it, in both modes; small
blue text uses `AccentText` (#6CA8F0 dark, #1F66BD light) for readability. The logo and app icon stay #005FB8.
Light/dark: windows switch while open (`MainWindow.FollowTheme` on WM_SETTINGCHANGE "ImmersiveColorSet";
`MainWindow.Recolor` pours new colors into the same brush objects, so keep every themed color a `Brush` field). Checked:
a switched window is pixel-identical to a fresh one (Settings, Advanced, setup); progress window switches and back.
Background (owner picked sample 2 of 3, 29 Nov): acrylic (`DWMWA_SYSTEMBACKDROP_TYPE` 3) under the window color at
80% (`Glass` brush), header as its own strip, choice boxes and setup cards on a light `Card` fill.
Progress bar (progress window and setup download): slim (6 px), round ends, #2A78D6 (`Bar`), no border. It glides (`MainWindow.Glide`, 30 ms):
a sliding piece while nothing is done yet, then forward at the speed of "time left", never backwards, at most 25%
past what is really done, full only when saved. The bar had jumped page by page since the first version.

### Stage 9 — testing setup and tidy-up (parts 1-3 of 4 done)
Plan agreed 29 Nov, one part at a time: **1. remove old installer and helpers ✅** (Installer.cs, MenuPackage.cs,
MakeMenuPackage.ps1, Package/AppxManifest.xml, Build.cmd and 7 helper .cmd files; `MakeStorePackage.ps1` now restores
the packaging tools itself and makes/trusts the test certificate when missing; the command flags such as `--setup-ai`
stay). **2. .NET 10 ✅** (`net10.0-windows10.0.19041.0`; 16 kit and private files converted by the .NET 8 and .NET 10
Store-style builds: identical .md files, 358 s vs 359 s; package 7 MB smaller). **Also done: time left for several files** (`Converter.EstimateAsync` looks at every waiting file, `MainWindow.BatchLeft`;
bar weighted the same way). 16 files: first guess 358 s vs 346 s real, on average 14 s off, worst 36 s (before: up to
minutes off, "Almost done" for 2.5 min). **3. "(Test)" copy, `1 - Test update.cmd`,
`2 - Build Store package.cmd` with version question and `Output\`, `--quiet` mode ✅ built 29 Nov** (see section 6;
test package and trial 2.1.0.0 build made, quiet mode tried; installing the test copy is the owner's to try).
4. folders (optional, last). A leftover old Setup exe sits in
`%LOCALAPPDATA%\Programs\ConvertToMarkdown` on the owner's PC (not listed in Settings > Apps).

**New logo and Store pictures (29 Nov, committed and pushed on `dev`):** logo A (same blue tile, M and arrow with one weight and
height, flat tops; 2 px heavier and 1.14x larger mark at 32 px and below) is now in `markdown.ico` and the 58
`Package/Assets` PNGs (same pixel sizes and margins). Store pictures (6 light + 6 dark screenshots, wide art, 300x300
tile icon; made-up sample files only, no headlines; box/poster art are for games only) are in `Store pictures/`
(git-ignored locally) with a copy in a Desktop folder. Captions are in `STORE LISTING v2.1.txt`.

Earlier notes:
A "(Test)" named copy of the app so a test build doesn't clash with the installed one; `1 - Test update.cmd`;
`2 - Build Store package.cmd` with automatic version bump and an `Output\` folder; `Source\` and `Tools\`
folders; retire the Setup.exe/Installer path (Store only); move target to **.NET 10** (.NET 8 is out of
support); fix `Test.cmd`'s "no SDK" message (points to the dead .NET 8 page). Idea: a `--quiet` flag that
converts without showing the window and exits with a code (for automated tests).

**Release checks (30 Nov):** real first start of a fresh "(Test)" install with a real Qwen download into the app's own
folder ✅ (fingerprints OK, AI started on the graphics card); Gemma downloaded from Settings ✅ (Settings opens again);
uninstalling the Test app deleted both downloads ✅; no graphics card simulated (`GGML_VK_VISIBLE_DEVICES=-1`) →
"using the processor", Word kit file same text, 29 s vs 23 s ✅. A real weak PC is not tested (owner has none).
**To test a real download on the owner's PC, hide his AI folder first** (rename `ai\model`): otherwise the app uses it,
and setup's Use default / Change… MOVE it into the test app's folder (which an uninstall deletes) — this happened once
and was moved back. Download time left (30 Nov): bytes still to come (this file + the next) ÷ speed averaged over
~10 s by time (`SpeedWindow`; the first 10 s = plain average), + 3.5 s per GB for the fingerprint check and first AI
start (Gemma: 18 s after the last byte); reported every 0.5 s on a clock (`Step.Left`), so a stalled download shows
"Waiting for the internet connection…". Grey-line time only on the setup screen; the progress window shows it at the
bottom. Qwen download: first guess 69 s vs 82 s real, within 1-13 s throughout (before, Gemma: 59 s short at first).

**Store package 2.1.0.0 built (30 Nov):** `Output\ConvertToMarkdown_2.1.0.0_x64.msix` (109 MB; identity, version and
engine checked); `STORE LISTING v2.1.txt` updated (processor fallback, handwriting spelling hints, Arabic order, download
time left). New Store pictures in `Store pictures\New (30 Nov)` and the owner's Desktop folder "Convert to Markdown -
Store pictures": the right-click picture is a realistic Explorer with this PC's real file icons and Explorer's own menu
icons (SVGs from `C:\Windows\SystemApps\MicrosoftWindows.Client.FileExp_*\FileExplorerExtensions\Assets\images`),
made-up file names, no "(Test)", made-up user "Sam" in paths.

**Release 2.1 submitted (30 Nov):** `dev` merged into `main` (fast-forward, both at 61dae8c). Partner Center submission 2:
package 2.1.0.0 (validated; 2.0.0.0 removed), English listing (description, What's new, 9 features, 6 light screenshots
with captions, hero art, tile icon, short description, 6 keywords, copyright), privacy URL = GitHub Pages; runFullTrust
note kept from 2.0. Submitted for certification (usually hours, up to 3 business days; publishes automatically).

### Release 2.1 (after stage 9)
Partner Center → new submission: upload the 2.1 MSIX, paste `STORE LISTING v2.1.txt`, set Privacy policy
URL to https://yazeedalsuayr.github.io/convert-to-markdown/ (currently points elsewhere).

---

## 8. Tests

### 8.1 Files
- `Tests/Challenge test kit/` — 14 test files + `00 TEST KEY.md` (check IDs P0–P15, X1–X7, W1–W9, S0–S9,
  I5–I11, E12–E14, T1–T3; ✅ = must pass, ⭐ = ideal). Password for file 12: `study1234`.
  Converted `.md` files land next to the inputs (git-ignored).
- `Tests/baselines/` — latest known outputs, to spot regressions:
  - `01 Challenge - PDF.md` = stage 2 + general (26 Nov 19:00). Best current PDF result.
  - `02 Challenge - Excel (before stage 3).md`, `03 …Word`, `04 …PowerPoint`, `05–11 pictures`,
    `14 Edge - blank page.md`, `kit-run before stage 1 - last_run.log` = the first full kit run (before stage 1;
    Word/PowerPoint/pictures haven't changed since).
- `Tests/generator/` — Python scripts that made the kit (Playwright HTML→PDF, pikepdf annotations, skeleton
  handwriting strokes, openpyxl + LibreOffice recalculation, python-docx, python-pptx) and `img/`. Only needed
  to make new test files.

### 8.2 Current grade (latest runs)
PDF (`01`): passes P0.1, P1.x, P2.1–2.2, P3.1–3.2, P4.1–4.3, P5.2–5.3, P6.1–6.2, P7.x, P8.1–8.3, P9.x,
P10.x, P11.1, P11.3–11.5 (P11.4 on `dev`), P12.x, P13.1, P14.1, P15.1. Partial: P5.1 (spanning header over
Child), P6.2 ⭐ (not a Markdown table), P6.3 (Arabic: "البراسيستامول", "يوميا"), P11.2 (strike-through only
reported as "pen mark on"). Check P0.2/T2 in the log (tiny logo must not reach the AI).
Excel: all X1–X7 pass (stage 3). Word: all W1–W9 pass (stage 4). PowerPoint: all S0–S9 pass (stage 4).
AI pictures vary a little between runs ("ACADEMY · EST." vs "ACADEMY . EST."). Pictures: I7 Arabic error "بعد أقصى", I10
decorative gives `[unclear]` (should be nothing). Edge: E12/E13 fail (stage 6), E14 passes.

### 8.3 Expected Excel output after stage 3 (from the Python prototype)
- **Read me:** `### Electrolyte workbook - challenge test`, the two text lines,
  `- **Guideline link:** [National Kidney Foundation](https://www.kidney.org/atoz/content/hyperkalemia)`,
  and the logo picture read by the AI ("MedNotes / ACADEMY · EST. 2019").
- **Formats:** `### Ward stock and costs`, the note line, then the table Item | Unit price | … | Formula total
  (no "Hidden column", no "Hidden row"): $4.50 / $25.75 / $0.28; 12.5% / 40.0% / 3.3%; 3 Nov 2026 /
  28 Oct 2026 / 1 Sep 2026; 12,500 / 1,800 / 2,550,000; (350) / 120 / (1,500); 2.50E-05 / 3.50E-04 / 8.40E-03;
  08:30 / 08:50 / 14:00; TRUE TRUE FALSE; $56,250 / $46,350 / $714,000. Then a list: Rounding check: 0.3 ·
  Divide by zero: #DIV/0! · Text with \| pipe: Line one<br>Line two · Code kept as text: 00123 · Arabic text ·
  Total of all items: $816,600. Then **Notes**: `- **A5** (Calcium gluconate 10%): Checked by Dr. Sara on 3 Nov`.
- **Side by side:** `### Two tables next to each other, and one below`, then 3 separate tables:
  Corridor|Freight (t/yr) (90,000,000 …), Operator|Stations, Year|Trucks|Revenue ($M).
- **Merged:** one table (Test | Reference range | … / Adult | Child …). **Secret** (hidden sheet): absent.
- **Chart:** the data table, `**Chart: Potassium by group** (column chart)` + `Data: Chart!$A$2:$A$5, Chart!$B$2:$B$5`,
  `**Chart: Sodium by group** (line chart)` + its ranges, then the doses-table picture read by the AI.
- **Wide:** 30 columns Day 1–30, 6.8 … 4.48. **Empty:** `(empty sheet)`.

### 8.4 How to grade
Convert, open the `.md`, check every ID of that file in the key, report pass/partial/fail in a table,
compare with `Tests/baselines/` for regressions, and read `last_run.log` for times and AI calls.
Also run the owner's real files listed in `CLAUDE.local.md` — they matter more than the kit.

---

## 9. Decisions already made (don't re-ask)
- Open source, **MIT License**, his name kept in the copyright line.
- Distribution: **Microsoft Store** (so no "Unknown publisher" warning). Setup.exe path will be retired.
- Built-in AI via llama.cpp, no Ollama dependency. Default model Qwen3-VL 4B; Gemma 4 optional.
- Uninstall deletes the AI in the app's own folder (no pop-up asking). A folder the user chose stays (Windows can't
  delete it). The owner's backup AI: `%LOCALAPPDATA%\ConvertToMarkdown\ai\model` (keep it).
- One project folder: the GitHub clone.
- No conversion of old `.doc/.ppt/.xls`; but they are in the right-click menu to show how to re-save them (stage 6).
- App, README and Store text are general (all users, all subjects).
- Stage 2 lives on `dev` until stage 5; later becomes a Windows-vs-AI handwriting setting.

## 10. Lessons learned (avoid repeating)
- `Buffer` is ambiguous (`System.Buffer` vs `Windows.Storage.Streams.Buffer`) — write `System.Buffer`.
- PdfPig 0.1.9: `QuadPointsQuadrilateral.Points` is a `ReadOnlySpan<PdfPoint>` (loop it, no LINQ);
  `page.ExperimentalAccess.Paths`, `page.GetHyperlinks()`, `Letter.StartBaseLine/GlyphRectangle/TextOrientation`.
- XML booleans in xlsx can be `"1"` or `"true"` (LibreOffice writes `true`/`false`).
- In `.cmd` files, no parentheses inside `echo` text within `if (...)` blocks (it breaks the script); use goto labels.
- Small vision models "tidy" symbols; the slide really had `~` and `*`, so don't "fix" them. Ask for the real
  picture before changing prompts.
- When unsure what handwriting says, render the ink and look — often the writing itself is unclear.
- Telling the AI to "copy letters exactly" stops invented words but gives raw misspellings; the "possible:"
  suggestions handle those.
- Superscript detection must not touch text that overlaps other text (student notes typed over slides).
