// Words used to clean up handwriting readings: guesses come from the document's own words and a short medical list;
// big English (62,743) and medical (25,000) lists only say "this is a real word" (no needless guesses).

using System.Text.RegularExpressions;

namespace ConvertToMarkdown;

class Vocabulary
{
    static readonly string[] Medical = (
        // kidney / urinary
        "kidney kidneys renal nephron nephrons glomerulus glomeruli glomerular glomerulonephritis nephritis nephrotic nephritic " +
        "nephropathy nephrology nephrologist urine urinary urinalysis urethra urethral ureter ureters bladder proteinuria " +
        "hematuria haematuria oliguria anuria polyuria nocturia dysuria enuresis albumin albuminuria creatinine urea uremia " +
        "uremic azotemia dialysis hemodialysis peritoneal transplant transplantation filtration reabsorption clearance " +
        "insufficiency failure chronic acute injury obstruction obstructive hydronephrosis reflux vesicoureteral posterior " +
        "valves valve dysplasia hypoplasia polycystic cystic stone stones calculi nephrolithiasis prerenal postrenal intrinsic " +
        "tubular tubule tubules necrosis interstitial hemolytic syndrome erythropoietin osteodystrophy rickets " +
        // general medicine
        "congenital acquired autoimmune immune infection infections infectious inflammation inflammatory sepsis septic " +
        "dehydration hypovolemia hypovolemic bleeding hemorrhage haemorrhage perfusion reperfusion ischemia ischaemia " +
        "shock hypotension hypertension hypertensive edema oedema ascites effusion anemia anaemia normocytic microcytic " +
        "macrocytic petechiae purpura pallor platelet platelets thrombocytopenia leukocytosis neutrophil lymphocyte " +
        "hemoglobin haemoglobin hematocrit electrolyte electrolytes sodium potassium calcium phosphate phosphorus magnesium " +
        "bicarbonate acidosis alkalosis metabolic respiratory hyperkalemia hypokalemia hypernatremia hyponatremia " +
        "hypocalcemia hypercalcemia hyperphosphatemia fluid fluids diuretic diuretics furosemide steroid steroids " +
        "prednisolone antibiotic antibiotics toxic toxin toxins nephrotoxic drugs medication dose doses headache headaches " +
        "vomiting diarrhea diarrhoea nausea fever fatigue lethargy seizure seizures convulsion encephalopathy pruritus " +
        "growth retardation delay failure thrive weight height vitamin deficiency endocrine endocrinal hormone hormonal " +
        "parathyroid thyroid insulin diabetes diabetic tumor tumour tumors malignancy carcinoma lymphoma leukemia " +
        "biopsy ultrasound imaging scan diagnosis diagnostic differential management treatment therapy prognosis " +
        "complication complications symptoms symptom signs sign syndrome disease diseases disorder pediatric paediatric " +
        "children child infant infants neonate neonatal newborn adolescent normal abnormal mild moderate severe " +
        "persistent recurrent reversible irreversible progressive stage stages early late months weeks years " +
        "systemic lupus vasculitis purpura henoch streptococcal glomerular cardiac heart failure pulmonary " +
        "cardiovascular stroke coma blood pressure serum plasma level levels high low increased decreased"
    ).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    // everyday words that should never be "corrected"
    static readonly HashSet<string> Common = new((
        "about after again also because before being between both come could does done down each even every from give " +
        "good have here into just know like long make many more most much must need never next only other over same " +
        "should show some such take than that then them there these they thing this those time very want well were " +
        "what when where which while will with without would your yes note notes page see also less more none only"
    ).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    // Built-in lists (Words\README.txt): 62,743 English words and 25,000 medical words (MeSH 2026 + the list above).
    // They only tell that a reading is a real word, so it gets no needless hint. Loaded once, when needed.
    static readonly Lazy<HashSet<string>> English = new(() => Load("english.txt"));
    static readonly Lazy<HashSet<string>> MedicalSet = new(() => { var s = Load("medical.txt"); s.UnionWith(Medical); return s; });
    // No Arabic hints: tested 30 Nov on real Arabic handwriting (3 homework PDFs) they gave 1 hint, and it was wrong.

    static HashSet<string> Load(string name)
    {
        var set = new HashSet<string>();
        try
        {
            using var s = typeof(Vocabulary).Assembly.GetManifestResourceStream(name);
            using var r = new StreamReader(s);
            for (string line; (line = r.ReadLine()) != null;)
                if (line.Length > 0) set.Add(line);
        }
        catch (Exception e) { Log.Write($"Word list {name} not loaded: {e.Message}"); }
        return set;
    }

    readonly HashSet<string> docWords = new();       // the document's own typed words

    // two words next to each other in the document ("acute kidney"): for each word, the words seen before and after it
    readonly Dictionary<string, HashSet<string>> wordsBefore = new(), wordsAfter = new();

    public Vocabulary(IEnumerable<string> lectureText)
    {
        foreach (var t in lectureText)
        {
            docWords.UnionWith(WordsOf(t));
            var w = Regex.Matches(t, "[A-Za-z]+").Select(m => m.Value.ToLowerInvariant()).ToList();
            for (int i = 0; i + 1 < w.Count; i++)
            {
                (wordsBefore.TryGetValue(w[i + 1], out var b) ? b : wordsBefore[w[i + 1]] = new()).Add(w[i]);
                (wordsAfter.TryGetValue(w[i], out var a) ? a : wordsAfter[w[i]] = new()).Add(w[i + 1]);
            }
        }
    }

    /// <summary>Does the document have <paramref name="guess"/> right after (or before) a word like the note's neighbour?
    /// The neighbour may itself be misspelled ("Kidny Filiar": "kidney failure" counts).</summary>
    bool Neighbour(string neighbour, string guess, bool neighbourIsBefore)
    {
        if (neighbour == null || neighbour.Length < 2) return false;
        if (!(neighbourIsBefore ? wordsBefore : wordsAfter).TryGetValue(guess, out var seen)) return false;
        if (seen.Contains(neighbour)) return true;
        return neighbour.Length >= 4 && seen.Any(x => x.Length >= 4 && Similar(neighbour, x) >= 0.75);
    }

    // extra score when the guess sits next to the same neighbour word in the document ("Acntc kidney" → acute)
    const double ContextBonus = 0.08;

    public static string Key(string s) => Regex.Replace(s.ToLowerInvariant(), "[^a-z]", "");

    /// <summary>
    /// For choosing between the quick reader's own guesses: only the document's words and the short list. (Tested: with the
    /// big lists it kept real-but-wrong words, "Breeding" instead of "Bleeding", "fracture" instead of "fractural/fractional".)
    /// </summary>
    public bool Knows(string word)
    {
        string k = Key(word);
        return k.Length < 4 || docWords.Contains(k) || Common.Contains(k) || ShortList.Contains(k);
    }

    static readonly HashSet<string> ShortList = new(Medical);

    // extra score for a guess, by where the word is: right next to the note > same page > anywhere in the document
    const double NearBonus = 0.12, PageBonus = 0.07, DocBonus = 0.04;

    /// <summary>English words of 4+ letters, lower case.</summary>
    static HashSet<string> WordsOf(string text) =>
        new(Regex.Matches(text ?? "", "[A-Za-z]{4,}").Select(m => m.Value.ToLowerInvariant()));

    bool IsReal(string w) => docWords.Contains(w) || Common.Contains(w) || MedicalSet.Value.Contains(w) || English.Value.Contains(w);

    /// <summary>
    /// "Endena → edema?" style guesses for a handwriting reading. <paramref name="near"/> = typed text right next to the
    /// note, <paramref name="page"/> = the page's typed text: words from there score higher.
    /// Guesses come from the document's own words and the short list above. The big lists only say "real word"
    /// (tested on the renal lecture: guessing from 25,000 medical words gave 14 wrong look-alikes such as "Endma -> enema").
    /// </summary>
    public List<string> Suggestions(string text, string near = null, string page = null, List<string> misspelled = null)
    {
        var nearWords = WordsOf(near);
        var pageWords = WordsOf(page);
        var outp = new List<string>();
        var seen = new HashSet<string>();
        var tokens = Regex.Matches(text, "[A-Za-z]+").ToList();
        var used = new HashSet<int>();

        // 1. a word written in two pieces: "A cute" → acute, "dista l" → distal, "Auto immune" → autoimmune
        for (int i = 0; i + 1 < tokens.Count; i++)
        {
            var a = tokens[i]; var b = tokens[i + 1];
            if (!string.IsNullOrWhiteSpace(text[(a.Index + a.Length)..b.Index])) continue;    // only a space between them
            string joined = (a.Value + b.Value).ToLowerInvariant();
            if (joined.Length < 5) continue;
            string al = a.Value.ToLowerInvariant(), bl = b.Value.ToLowerInvariant();
            bool tinyPiece = al.Length <= 2 || bl.Length <= 2;
            bool ours = nearWords.Contains(joined) || pageWords.Contains(joined) || docWords.Contains(joined) || ShortList.Contains(joined);
            bool piecesReal = IsReal(al) && IsReal(bl);
            string pick = null;
            // a joined word only from the document, the short list or everyday English (the big medical list has Latin
            // pieces: "Long A" became "longa")
            if (ours || (English.Value.Contains(joined) && (tinyPiece || !piecesReal))) pick = joined;
            else if (tinyPiece || !piecesReal)
            {
                var g = Guesses(joined, nearWords, pageWords, false);
                // not just one of the pieces again ("Common UP" → common)
                if (g.Count > 0 && g[0].score >= 0.85 && g[0].w != al && g[0].w != bl && g[0].w.Length >= joined.Length - 2) pick = g[0].w;
            }
            if (pick == null) continue;
            outp.Add($"{a.Value} {b.Value} → {pick}?");
            used.Add(i); used.Add(i + 1);
            i++;
        }

        // 2. single words
        for (int i = 0; i < tokens.Count; i++)
        {
            if (used.Contains(i)) continue;
            string word = tokens[i].Value, k = word.ToLowerInvariant();
            if (k.Length < 4 || !seen.Add(k)) continue;
            if (docWords.Contains(k) || nearWords.Contains(k) || pageWords.Contains(k) || Common.Contains(k) || MedicalSet.Value.Contains(k)) continue;
            bool realEnglish = English.Value.Contains(k);
            string before = i > 0 ? tokens[i - 1].Value.ToLowerInvariant() : null;
            string after = i + 1 < tokens.Count ? tokens[i + 1].Value.ToLowerInvariant() : null;
            var g = Guesses(k, nearWords, pageWords, realEnglish, before, after);
            if (g.Count == 0)
            {
                // not a real word and no close guess: say so ("maybe misspelled"); short ALL-CAPS words are abbreviations
                bool abbreviation = word.Length <= 6 && word.All(char.IsUpper);
                if (!realEnglish && !abbreviation) misspelled?.Add(word);
                continue;
            }
            // 4. one guess when it clearly wins; two when they are close
            var show = g.Count > 1 && g[1].score >= g[0].score - 0.05 ? g.Take(2) : g.Take(1);
            outp.Add($"{word} → {string.Join(" / ", show.Select(x => x.w))}?");
        }
        return outp;
    }

    /// <summary>The best guesses for one word, with their scores (closeness + where the word is from).</summary>
    List<(string w, double score)> Guesses(string k, HashSet<string> nearWords, HashSet<string> pageWords, bool english,
                                           string before = null, string after = null)
    {
        var cands = new Dictionary<string, (double score, double raw)>();
        void Add(IEnumerable<string> words, double bonus)
        {
            foreach (var w in words)
            {
                if (w == k) continue;
                double raw = Similar(k, w);
                if (raw < 0.55) continue;
                // context helps choose between fairly close guesses; it does not rescue a weak one
                // ("Volimme Distirbution": "volume depletion" on the slide, but it was "distribution")
                bool context = raw >= 0.65 && (Neighbour(before, w, true) || Neighbour(after, w, false));
                double score = raw + bonus + (context ? ContextBonus : 0);
                if (!cands.TryGetValue(w, out var old) || score > old.score) cands[w] = (score, raw);
            }
        }
        Add(nearWords, NearBonus);
        Add(pageWords, PageBonus);
        Add(docWords, DocBonus);
        Add(ShortList, 0);
        return cands
            .Where(x => english
                ? x.Value.score >= 0.85                                      // a real word: only when very close ("cute" → acute)
                : x.Value.score >= 0.8 || (x.Value.score >= 0.66 && SameStart(k, x.Key)))
            // an everyday word (not medical) must be closer: on real notes those guesses were mostly wrong
            // ("Presist → prevent", "Chintnin → contain"), the medical ones mostly right ("Endma → edema", "Umar → ulnar")
            .Where(x => ShortList.Contains(x.Key) || MedicalSet.Value.Contains(x.Key) || x.Value.raw >= 0.75)
            .OrderByDescending(x => x.Value.score)
            .ThenByDescending(x => MedicalSet.Value.Contains(x.Key) || English.Value.Contains(x.Key))   // a real word, not a typo
            .Take(2).Select(x => (x.Key, x.Value.score)).ToList();
    }

    static bool SameStart(string a, string b) => a[0] == b[0] || LookAlike(a[0], b[0]);

    // 3. letters that are easy to mix up in handwriting cost less than other changes
    static readonly HashSet<string> Pairs = new()
    {
        "ao", "au", "ou", "un", "uv", "ec", "ei", "il", "lt", "ij", "gq", "gy", "mn", "rv", "hk", "bh", "ce"
    };
    static readonly (string hand, string word)[] Shapes =
    {
        ("rn", "m"), ("nn", "m"), ("in", "m"), ("cl", "d"), ("ii", "u"), ("ri", "n"), ("vv", "w"), ("li", "h")
    };

    static bool LookAlike(char x, char y) => Pairs.Contains($"{x}{y}") || Pairs.Contains($"{y}{x}");

    /// <summary>1 = the same; 0 = nothing alike. A change between look-alike letters counts 0.4, a missing vowel 0.7,
    /// a missing doubled letter 0.5, any other change 1.</summary>
    static double Similar(string a, string b)
    {
        if (Math.Abs(a.Length - b.Length) > Math.Max(a.Length, b.Length) / 2) return 0;
        var d = new double[a.Length + 1, b.Length + 1];
        static double Gap(string s, int i) =>        // cost of a letter s[i-1] that the other word does not have
            i >= 2 && s[i - 1] == s[i - 2] ? 0.5 : "aeiou".Contains(s[i - 1]) ? 0.7 : 1;
        for (int i = 1; i <= a.Length; i++) d[i, 0] = d[i - 1, 0] + Gap(a, i);
        for (int j = 1; j <= b.Length; j++) d[0, j] = d[0, j - 1] + Gap(b, j);
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
            {
                char x = a[i - 1], y = b[j - 1];
                double v = Math.Min(d[i - 1, j] + Gap(a, i), d[i, j - 1] + Gap(b, j));
                v = Math.Min(v, d[i - 1, j - 1] + (x == y ? 0 : LookAlike(x, y) ? 0.4 : 1));
                foreach (var (h, w) in Shapes)
                {
                    if (i >= h.Length && j >= w.Length && a.AsSpan(i - h.Length, h.Length).SequenceEqual(h) && b.AsSpan(j - w.Length, w.Length).SequenceEqual(w))
                        v = Math.Min(v, d[i - h.Length, j - w.Length] + 0.4);
                    if (i >= w.Length && j >= h.Length && a.AsSpan(i - w.Length, w.Length).SequenceEqual(w) && b.AsSpan(j - h.Length, h.Length).SequenceEqual(h))
                        v = Math.Min(v, d[i - w.Length, j - h.Length] + 0.4);
                }
                d[i, j] = v;
            }
        return 1.0 - d[a.Length, b.Length] / Math.Max(a.Length, b.Length);
    }
}
