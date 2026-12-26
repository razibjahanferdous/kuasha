using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace Kuasha
{
    public class CandSet
    {
        public List<string> Full = new List<string>();     // what gets typed (with punctuation)
        public List<string> Cores = new List<string>();    // the word part only
        public List<bool> IsCompletion = new List<bool>();
        public string Core;                                // roman word part (null = no dictionary word)
    }

    public class WordDict
    {
        readonly List<string> words = new List<string>();
        readonly List<string> keys = new List<string>();
        readonly Dictionary<string, int> index = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly Dictionary<string, List<int>> byKey = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        readonly Dictionary<string, string> learned = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> after = new Dictionary<string, string>(StringComparer.Ordinal);    // "previous word|typed" -> the word picked there
        /// <summary>The word typed just before this one, when known. Lets a pick depend on what came before (কেমন আছে, বাড়ি আসে).</summary>
        public string Prev;
        readonly Dictionary<string, string> engBig = new Dictionary<string, string>(StringComparer.Ordinal);    // every English word: status -> +স্ট্যাটাস (worked out from its sound)
        readonly Dictionary<string, string> english = new Dictionary<string, string>(StringComparer.Ordinal);   // board -> বোর্ড
        readonly HashSet<string> impO = new HashSet<string>(StringComparer.Ordinal);
        string userFile;
        int curated = int.MaxValue;      // words before this index are hand-checked or the user's own; the rest come from the big frequency list
        readonly object ioLock = new object();

        public bool Completions = true;
        public int Count { get { return words.Count; } }
        public int LearnedCount { get { return learned.Count; } }

        public void ForgetLearned()
        {
            learned.Clear(); after.Clear(); mine.Clear(); pairsDirty = false;
            try { lock (ioLock) { if (File.Exists(userFile)) File.Delete(userFile); if (pairFile != null && File.Exists(pairFile)) File.Delete(pairFile); } } catch { }
        }

        static readonly string[] VL = { "", "ো", "ে", "েন", "া", "ার", "া\u09DF", "েনি", "ানো" };
        static readonly string[] VH = { "ি", "িস", "ছি", "ছ", "ছো", "ছে", "ছেন", "ছিস", "লাম", "লে", "ল", "লো", "লেন", "লি",
            "ছিলাম", "ছিলে", "ছিল", "ছিলো", "ছিলেন", "তাম", "তে", "ত", "তো", "তেন", "ব", "বো", "বে", "বেন", "বি",
            "ুন", "ুক", "িনি", "বার", "তেই", "লেই", "লেও" };
        static readonly string[] VP = { "ে", "েছি", "েছ", "েছো", "েছে", "েছেন", "েছিস", "েছিলাম", "েছিলে", "েছিল", "েছিলো", "েছিলেন", "েই", "েও" };
        static readonly string[] AS = { "ই", "ও", "\u09DF", "ন", "চ্ছি", "চ্ছ", "চ্ছো", "চ্ছে", "চ্ছেন", "লাম", "লে", "ল", "লো", "লেন",
            "ব", "বো", "বে", "বেন", "তে", "তাম", "ত", "তো", "তেন", "নো", "নোর", "চ্ছিল", "চ্ছিলাম", "চ্ছিলেন", "" };
        static readonly string[] AP = { "\u09DFে", "\u09DFেছি", "\u09DFেছ", "\u09DFেছো", "\u09DFেছে", "\u09DFেছেন", "\u09DFেছিল", "\u09DFেছিলাম", "\u09DFেছিলেন" };

        // roman suffix, bangla suffix, condition on stem ending: c = consonant, v = vowel, "" = any
        static readonly string[][] Suffixes = {
            new[]{"derke","দেরকে",""}, new[]{"gulo","গুলো",""}, new[]{"guli","গুলি",""}, new[]{"gula","গুলা",""},
            new[]{"take","টাকে",""}, new[]{"Take","টাকে",""}, new[]{"tar","টার",""}, new[]{"Tar","টার",""},
            new[]{"tay","টা\u09DF",""}, new[]{"Tay","টা\u09DF",""}, new[]{"tir","টির",""}, new[]{"Tir","টির",""},
            new[]{"der","দের",""}, new[]{"tei","তেই",""}, new[]{"keo","কেও",""}, new[]{"rao","রাও",""}, new[]{"rai","রাই",""},
            new[]{"eri","েরই","c"}, new[]{"ero","েরও","c"}, new[]{"ta","টা",""}, new[]{"Ta","টা",""}, new[]{"ti","টি",""}, new[]{"Ti","টি",""},
            // verb endings on a stem the list knows (posha+be = পোষাবে): only tried when the whole word was not found
            new[]{"chchhe","চ্ছে","v"}, new[]{"cchhe","চ্ছে","v"}, new[]{"chche","চ্ছে","v"}, new[]{"cche","চ্ছে","v"}, new[]{"cchi","চ্ছি","v"}, new[]{"ccho","চ্ছো","v"}, new[]{"cchen","চ্ছেন","v"},
            new[]{"ben","বেন","v"}, new[]{"len","লেন","v"}, new[]{"lam","লাম","v"}, new[]{"tam","তাম","v"}, new[]{"ten","তেন","v"},
            new[]{"be","বে","v"}, new[]{"bo","বো","v"}, new[]{"bi","বি","v"}, new[]{"lo","লো","v"}, new[]{"le","লে","v"}, new[]{"no","নো","v"},
            new[]{"ga","গা",""}, new[]{"ra","রা",""}, new[]{"er","ের","c"}, new[]{"er","\u09DFের","v"}, new[]{"yer","\u09DFের","v"}, new[]{"ke","কে",""}, new[]{"te","তে",""}, new[]{"ei","েই","c"}, new[]{"eo","েও","c"},
            new[]{"r","র","v"}, new[]{"e","ে","c"}, new[]{"y","\u09DF","v"}, new[]{"o","ও",""}, new[]{"i","ই",""},
        };

        // endings on an English word: what was typed, the ending after a consonant, the ending after a vowel
        static readonly string[][] EngEndings = {
            new[]{"gulo","গুলো","গুলো"}, new[]{"guli","গুলি","গুলি"}, new[]{"take","টাকে","টাকে"}, new[]{"tar","টার","টার"}, new[]{"tay","টা\u09DF","টা\u09DF"},
            new[]{"der","দের","দের"}, new[]{"tei","তেই","তেই"}, new[]{"eri","েরই","রই"}, new[]{"ero","েরও","রও"}, new[]{"ta","টা","টা"}, new[]{"ti","টি","টি"},
            new[]{"er","ের","র"}, new[]{"ke","কে","কে"}, new[]{"te","তে","তে"}, new[]{"ei","েই","তেই"}, new[]{"eo","েও","তেও"},
            new[]{"r","ের","র"}, new[]{"e","ে","তে"},
        };

        void Add(string w)
        {
            if (w.Length == 0 || index.ContainsKey(w)) return;
            int id = words.Count;
            string k = Phonetic.Key(w);
            words.Add(w); keys.Add(k); index[w] = id;
            List<int> l;
            if (!byKey.TryGetValue(k, out l)) { l = new List<int>(2); byKey[k] = l; }
            l.Add(id);
            // স্মৃতি is said "sriti" and স্মরণ "shoron": also file the word under its sound without the silent ম
            if (w.IndexOf("\u09CDম", StringComparison.Ordinal) > 0)
            {
                string w2 = w.Replace("স\u09CDম", "স").Replace("শ\u09CDম", "শ").Replace("ষ\u09CDম", "ষ");
                string k2 = w2 == w ? k : Phonetic.Key(w2);
                if (k2 != k)
                {
                    if (!byKey.TryGetValue(k2, out l)) { l = new List<int>(2); byKey[k2] = l; }
                    l.Add(id);
                }
            }
            // ব্যবহার is said "bebohar" and ব্যাপার "bepar": also file the word under that sound
            if (w.Length > 3 && w[1] == HAS && w[2] == 'য')
            {
                string k3 = Phonetic.Key(w.Substring(0, 1) + "ে" + w.Substring(w[3] == 'া' ? 4 : 3));
                if (k3 != k)
                {
                    if (!byKey.TryGetValue(k3, out l)) { l = new List<int>(2); byKey[k3] = l; }
                    l.Add(id);
                }
            }
        }

        /// <param name="userDir">Where the learned words are kept, when that is not the folder of the word lists.</param>
        public void Load(string dir, string userDir = null)
        {
            string wf = Path.Combine(dir, "words.txt");
            if (File.Exists(wf))
            {
                foreach (string raw in File.ReadAllLines(wf, Encoding.UTF8))
                {
                    string line = Phonetic.Norm(raw.Trim().TrimStart('\uFEFF'));
                    if (line.Length == 0 || line[0] == '#') continue;
                    string[] p = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p[0] == "@verb" && p.Length >= 4)
                    {
                        foreach (string s in VL) Add(p[2] + s);
                        impO.Add(p[2] + "ো");                       // করো, বলো, চলো: the "you" command form
                        foreach (string s in VH) Add(p[1] + s);
                        foreach (string s in VP) Add(p[3] + s);
                    }
                    else if (p[0] == "@averb" && p.Length >= 3)
                    {
                        foreach (string s in AS) Add(p[1] + s);
                        foreach (string s in AP) Add(p[2] + s);
                    }
                    else foreach (string w in p) Add(w);
                }
            }
            var engWords = new List<string>();      // known words, but filed after the big list: টোটাল must not win "tal" from তাল by sound
            string ef = Path.Combine(dir, "english.txt");
            if (File.Exists(ef))
                foreach (string raw in File.ReadAllLines(ef, Encoding.UTF8))
                {
                    string[] p = raw.Trim().TrimStart('\uFEFF').Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length != 2 || p[0][0] == '#') continue;
                    string b = Phonetic.Norm(p[1]);
                    english[p[0].ToLowerInvariant()] = b; engWords.Add(b);
                }
            userFile = Path.Combine(userDir ?? dir, "user-words.txt");
            if (File.Exists(userFile))
            {
                foreach (string raw in File.ReadAllLines(userFile, Encoding.UTF8))
                {
                    string[] p = raw.Split('\t');
                    if (p.Length == 2 && p[0].IndexOf('|') > 0 && p[1].Length > 0) { after[p[0]] = p[1]; Add(p[1]); }
                    else if (p.Length == 2 && p[0].Length > 0 && p[1].Length > 0) { learned[p[0]] = p[1]; Add(p[1]); }
                    else if (p.Length == 1 && p[0].Trim().Length > 0 && p[0][0] != '#') Add(Phonetic.Norm(p[0].Trim()));
                }
            }
            curated = words.Count;
            LoadBig(Path.Combine(dir, "words-big.txt"));
            genFrom = words.Count;
            string vf = Path.Combine(dir, "words-verbs.txt");
            if (File.Exists(vf))
                foreach (string raw in File.ReadAllLines(vf, Encoding.UTF8))
                    if (raw.Length >= 2 && raw[0] != '#') Add(Phonetic.Norm(raw.Trim()));
            LoadEmoji(Path.Combine(dir, "emoji.txt"));
            string ebf = Path.Combine(dir, "english-big.txt");
            if (File.Exists(ebf))
                foreach (string raw in File.ReadAllLines(ebf, Encoding.UTF8))
                {
                    int sp = raw.IndexOf(' ');
                    if (sp < 3 || raw[0] == '#' || sp + 2 >= raw.Length) continue;
                    engBig[raw.Substring(0, sp)] = Phonetic.Norm(raw.Substring(sp + 1));
                }
            foreach (string w in engWords) Add(w);
            LoadPairs(Path.Combine(dir, "pairs.txt"));
            LoadMine(Path.Combine(userDir ?? dir, "user-pairs.txt"));
        }

        /// <summary>The big frequency list: one word per line, most used first. Loaded last, so the hand-checked words keep priority.</summary>
        /// <summary>Offer the word once more with a fitting emoji after it.</summary>
        public bool Emoji = true;
        /// <summary>Offer an English word in its own letters too.</summary>
        public bool Latin = true;
        readonly Dictionary<string, string> emoji = new Dictionary<string, string>();
        void LoadEmoji(string file)
        {
            try
            {
                if (!File.Exists(file)) return;
                foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
                {
                    string t = line.Trim(); int sp = t.IndexOf(' ');
                    if (t.Length == 0 || t[0] == '#' || sp <= 0) continue;
                    emoji[t.Substring(0, sp)] = t.Substring(sp + 1).Trim();
                }
            }
            catch { }
        }
        void LoadBig(string file)
        {
            if (!File.Exists(file)) return;
            int r = 0;
            foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
            {
                string w = raw.Trim().TrimStart('\uFEFF');
                if (w.Length < 2 || w[0] == '#') continue;
                w = Phonetic.Norm(w);
                if (!rankOf.ContainsKey(w)) rankOf[w] = r;
                r++;
                Add(w);
            }
        }

        // ---- which word usually follows which (counted from real sentences): lets the word before decide between sound-alikes ----
        readonly Dictionary<long, int> pairs = new Dictionary<long, int>();
        public bool UseContext = true;
        public static int CtxMin = 2, CtxMul = 2, CtxAdd = 1;
        public static bool CtxCurated = true;
        public static int CtxLoose = 6;
        /// <summary>Words from here on were built by rule (verb forms), not counted from real text.</summary>
        int genFrom = int.MaxValue;
        public bool Has(string w) { return index.ContainsKey(w); }
        public int PairCount { get { return pairs.Count; } }

        void LoadPairs(string file)
        {
            pairs.Clear();
            if (!File.Exists(file)) return;
            foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
            {
                if (raw.Length < 3 || raw[0] == '#') continue;
                int tab = raw.IndexOf('\t'); if (tab <= 0) continue;
                int a; if (!index.TryGetValue(raw.Substring(0, tab).TrimStart('\uFEFF'), out a)) continue;
                int i = tab + 1;
                while (i < raw.Length)
                {
                    int sp = raw.IndexOf(' ', i); if (sp < 0) sp = raw.Length;
                    int col = raw.LastIndexOf(':', sp - 1, sp - i);
                    int b, n;
                    if (col > i && index.TryGetValue(raw.Substring(i, col - i), out b) && int.TryParse(raw.Substring(col + 1, sp - col - 1), out n))
                        pairs[((long)a << 32) | (uint)b] = n;
                    i = sp + 1;
                }
            }
        }

        static string CtxKey(string k)
        {
            k = k.Replace('s', 'c');
            return k.Length > 0 && k[0] == 'a' ? "o" + k.Substring(1) : k;
        }

        /// <summary>Position of a word in the lists; a word that is in no list (a stem + ending built on the fly) counts as unchecked.</summary>
        int Idx(string w) { int i; return index.TryGetValue(w, out i) ? i : int.MaxValue; }

        int Pair(int prevId, string w)
        {
            int b, n, m;
            if (!index.TryGetValue(w, out b)) return 0;
            long k = ((long)prevId << 32) | (uint)b;
            pairs.TryGetValue(k, out n);
            // what this person writes counts three times as much as what the films say
            if (LearnPairs && mine.TryGetValue(k, out m)) n += m * 3;
            return n;
        }

        // ---- the user's own word pairs: which word they write after which ----
        readonly Dictionary<long, int> mine = new Dictionary<long, int>();
        string pairFile; bool pairsDirty;
        public bool LearnPairs = true;
        public int MineCount { get { return mine.Count; } }
        /// <summary>The user wrote w right after prev.</summary>
        public void Saw(string prev, string w)
        {
            int a, b, n;
            if (!LearnPairs || prev == null || w == null || !index.TryGetValue(prev, out a) || !index.TryGetValue(w, out b)) return;
            long k = ((long)a << 32) | (uint)b;
            mine.TryGetValue(k, out n);
            if (n < 1000) { mine[k] = n + 1; pairsDirty = true; }
        }
        void LoadMine(string file)
        {
            pairFile = file; mine.Clear();
            if (!File.Exists(file)) return;
            try
            {
                foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
                {
                    string[] p = raw.Split('\t'); int a, b, n;
                    if (p.Length == 3 && index.TryGetValue(p[0].TrimStart('\uFEFF'), out a) && index.TryGetValue(p[1], out b) && int.TryParse(p[2], out n)) mine[((long)a << 32) | (uint)b] = n;
                }
            }
            catch { }
        }
        /// <summary>Writes the user's word pairs to disk when something changed.</summary>
        public void SaveMine(bool wait)
        {
            if (!pairsDirty || pairFile == null) return;
            pairsDirty = false;
            var sb = new StringBuilder();
            foreach (KeyValuePair<long, int> kv in mine)
                sb.Append(words[(int)(kv.Key >> 32)]).Append('\t').Append(words[(int)(kv.Key & 0xFFFFFFFF)]).Append('\t').Append(kv.Value).Append("\r\n");
            string text = sb.ToString();
            if (wait) { try { lock (ioLock) File.WriteAllText(pairFile, text, Encoding.UTF8); } catch { } }
            else ThreadPool.QueueUserWorkItem(delegate { try { lock (ioLock) File.WriteAllText(pairFile, text, Encoding.UTF8); } catch { } });
        }

        // ---- how common a word is (0 = the most used word); words the big list does not have count as uncommon ----
        readonly Dictionary<string, int> rankOf = new Dictionary<string, int>(StringComparer.Ordinal);
        /// <summary>A spoken verb form with ছ: খাইছি, যাইতাছে, করতেছি, গেছে, দিছি.</summary>
        static bool Spoken(string w)
        {
            return w.IndexOf("ইছ", StringComparison.Ordinal) > 0 || w.IndexOf("তাছ", StringComparison.Ordinal) > 0 || w.IndexOf("তেছ", StringComparison.Ordinal) > 0
                || w.StartsWith("গেছ", StringComparison.Ordinal) || w.StartsWith("দিছ", StringComparison.Ordinal) || w.StartsWith("নিছ", StringComparison.Ordinal);
        }
        int Rank(string w) { int r; return rankOf.TryGetValue(w, out r) ? r : 15000; }

        /// <summary>Other ways the typed sounds are commonly meant. Today: "s" typed for ছ (ase = আছে, kisu = কিছু).</summary>
        static List<string> AltKeys(string key)
        {
            var alt = new List<string>(4); int n = 0;
            for (int i = 0; i < key.Length && n < 3; i++)
                if (key[i] == 's') { alt.Add(key.Substring(0, i) + "c" + key.Substring(i + 1)); n++; }
            if (n > 1) alt.Add(key.Replace('s', 'c'));
            return alt;
        }

        public void Learn(string roman, string bangla) { Learn(roman, bangla, null); }

        public void Learn(string roman, string bangla, string prev)
        {
            string old, line = "";
            if (!string.IsNullOrEmpty(prev) && prev.IndexOf('|') < 0 && prev.IndexOf('\t') < 0)
            {
                string ck = prev + "|" + roman;
                if (!(after.TryGetValue(ck, out old) && old == bangla)) { after[ck] = bangla; line = ck + "\t" + bangla + "\r\n"; }
            }
            if (!(learned.TryGetValue(roman, out old) && old == bangla)) { learned[roman] = bangla; line += roman + "\t" + bangla + "\r\n"; }
            if (line.Length == 0) return;
            Add(bangla);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { lock (ioLock) File.AppendAllText(userFile, line, Encoding.UTF8); } catch { }
            });
        }

        static bool IsAsciiLetter(char c) { return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'); }
        static bool EndsWithConsonant(string w)
        {
            char c = w[w.Length - 1];
            return (c >= '\u0995' && c <= '\u09B9') || c == '\u09DC' || c == '\u09DD' || c == '\u09DF';
        }

        const char HAS = '\u09CD';
        /// <summary>Spelling with ya-phola in place of a doubled consonant, or null. strong = a true double is rare for this letter.</summary>
        static string YaVariant(string s, out bool strong)
        {
            strong = false; StringBuilder sb = null;
            for (int i = 0; i + 1 < s.Length; i++)
            {
                char a = s[i];
                if (a == 'ব' && s[i + 1] == 'ভ')                  // sobbhota -> সভ্যতা, sobbho -> সভ্য
                {
                    if (sb == null) sb = new StringBuilder(s);
                    sb[i] = 'ভ'; sb[i + 1] = HAS; sb.Insert(i + 2, 'য'); s = sb.ToString(); strong = true; i += 2; continue;
                }
                if (i + 2 >= s.Length) break;
                char c = s[i + 2];
                if (s[i + 1] != HAS || a < '\u0995' || a > '\u09B9') continue;
                if (i > 0 && s[i - 1] == HAS) continue;
                char keep;
                if (a == c) keep = a;
                else if (a == 'দ' && c == 'ধ') keep = 'ধ';       // moddho -> মধ্য
                else if (a == 'ত' && c == 'থ') keep = 'থ';       // mittha -> মিথ্যা
                else if (a == 'ব' && c == 'ভ') keep = 'ভ';       // sobbhota -> সভ্যতা
                else if (a == 'গ' && c == 'ঘ') keep = 'ঘ';
                else if (a == 'ক' && c == 'ষ') keep = 'খ';       // mukkho -> মুখ্য
                else continue;
                if (sb == null) sb = new StringBuilder(s);
                sb[i] = keep; sb[i + 2] = 'য';
                if ("কচজটতদনপমলখধ".IndexOf(keep) < 0) strong = true;
                i += 2;
            }
            return sb == null ? null : sb.ToString();
        }

        /// <summary>The spelling with the g put back after ঙ or ং. strong = the usual reading (not after আ: বাঙালি, ভাঙা keep the bare ঙ).</summary>
        static string GaVariant(string s, out bool strong)
        {
            strong = false; StringBuilder sb = null;
            for (int i = s.Length - 1; i > 0; i--)
            {
                char c = s[i], nx = i + 1 < s.Length ? s[i + 1] : '\0';
                if (c == 'ঙ' && nx != HAS)
                {
                    if (sb == null) sb = new StringBuilder(s);
                    sb.Insert(i + 1, "\u09CDগ");
                    if (s[i - 1] != 'া') strong = true;
                }
                else if (c == 'ং' && nx == 'র')
                {
                    if (sb == null) sb = new StringBuilder(s);
                    sb.Insert(i + 1, "গ\u09CD");
                    if (s[i - 1] == 'স') strong = true;      // সংগ্রহ, সংগ্রাম and their forms
                }
            }
            return sb == null ? null : sb.ToString();
        }

        // ---- short-term memory of the words being used, so the current topic wins ties ----
        readonly Dictionary<string, int> recent = new Dictionary<string, int>(StringComparer.Ordinal);
        int tick;
        public void Touch(string w) { if (!string.IsNullOrEmpty(w)) { recent[w] = ++tick; if (recent.Count > 4000) recent.Clear(); } }
        bool IsRecent(string w) { int t; return recent.TryGetValue(w, out t) && tick - t < 300; }
        /// <summary>Move recently used words ahead of the others, keeping the order otherwise. Never past an exact match at 'from'.</summary>
        void SortRecent(List<string> list, int from)
        {
            int at = from;
            for (int i = from; i < list.Count; i++)
                if (IsRecent(list[i])) { string w = list[i]; list.RemoveAt(i); list.Insert(at++, w); }
        }

        /// <summary>How far apart two sound keys are: 0 = not close, 1 = one vowel slip, 2 = one consonant slip.</summary>
        static int Slip(string a, string b)
        {
            int la = a.Length, lb = b.Length;
            if (la - lb > 1 || lb - la > 1 || a[0] != b[0]) return 0;
            int p = 0, m = Math.Min(la, lb);
            while (p < m && a[p] == b[p]) p++;
            char x, y = '\0';
            if (la == lb)
            {
                if (p == la || string.CompareOrdinal(a, p + 1, b, p + 1, la) != 0) return 0;
                x = a[p]; y = b[p];
            }
            else if (la < lb) { if (string.CompareOrdinal(a, p, b, p + 1, lb) != 0) return 0; x = b[p]; }
            else { if (string.CompareOrdinal(a, p + 1, b, p, la) != 0) return 0; x = a[p]; }
            const string V = "aeiouIUEO";
            return V.IndexOf(x) >= 0 && (y == '\0' || V.IndexOf(y) >= 0) ? 1 : 2;
        }

        /// <summary>Rewrites common English spelling habits the way they sound (board -> bord, phone -> fon), or null if nothing changes.</summary>
        static readonly System.Text.RegularExpressions.Regex EnglishLook = new System.Text.RegularExpressions.Regex(
            "c(?!h)|q|w|x|tion|sion|ck|ght|ture|ph|(ment|ing|ly|ness|ful|ous|ity|ive|able|ible|ize|ise|ed|er|or|al|age|ance|ence|ate|ee|ey|ay)$", System.Text.RegularExpressions.RegexOptions.Compiled);
        /// <summary>Spelling habits English has and typed Bangla does not.</summary>
        static bool LooksEnglish(string w) { return EnglishLook.IsMatch(w); }

        static readonly string[] SoloVowels = { "O", "OI", "OU", "I", "U", "A", "E" }, SoloFull = { "ও", "ঐ", "ঔ", "ঈ", "ঊ", "আ", "এ" };

        // typed with a final o these mean the -ো word: without it one would type ar, kokhon, ekhon
        const string OWords = " আরো কখনো এখনো তখনো যখনো ";

        /// <summary>AI, API, PDF: capitals typed on purpose stay English. The Shift+vowel codes (OI, OU, II ...) are not acronyms.</summary>
        static bool IsAcronym(string c)
        {
            if (c.Length < 2 || c.Length > 6) return false;
            foreach (char ch in c) if (ch < 'A' || ch > 'Z') return false;
            return " OI OU OO II UU EE AA OOI OOU III UUU NG ".IndexOf(" " + c + " ", StringComparison.Ordinal) < 0;
        }

        static string Respell(string core)
        {
            string s = core.ToLowerInvariant(), o = s;
            s = s.Replace("tion", "shon").Replace("sion", "shon").Replace("ight", "ait").Replace("oa", "o").Replace("ee", "i").Replace("ea", "i")
                 .Replace("oo", "u").Replace("ck", "k").Replace("ph", "f").Replace("x", "ks").Replace("q", "k");
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i], n = i + 1 < s.Length ? s[i + 1] : '\0';
                if (c == 'c' && n != 'h') sb.Append(n == 'e' || n == 'i' || n == 'y' ? 's' : 'k'); else sb.Append(c);
            }
            s = sb.ToString();
            if (s.Length > 3 && s[s.Length - 1] == 'e' && "aeiou".IndexOf(s[s.Length - 2]) < 0) s = s.Substring(0, s.Length - 1);   // silent e
            return s == o ? null : s;
        }

        /// <summary>Best dictionary word for a roman stem, or null.</summary>
        string Best(string roman, string ph)
        {
            string l;
            if (learned.TryGetValue(roman, out l)) return l;
            int id;
            if (english.TryGetValue(roman.ToLowerInvariant(), out l) && !(index.TryGetValue(ph, out id) && id < curated)) return l;
            if (index.ContainsKey(ph)) return ph;
            string k = Phonetic.Key(ph);
            List<int> ids;
            if (k.Length >= 2 && byKey.TryGetValue(k, out ids)) return words[ids[0]];
            return null;
        }

        public CandSet Build(string roman, bool smart)
        {
            // Shift + vowel alone is a vowel sign. At the start of a longer word it is just a capital letter (Ami, Ekta, Ora):
            // read it as the full vowel and keep the sign spelling as a last suggestion.
            if (smart)
            {
                string c0 = roman.TrimEnd('.', ',', ':');
                if (IsAcronym(c0))
                {
                    CandSet a = Build(roman, smart, 0);
                    string full = c0 + Phonetic.Convert(roman.Substring(c0.Length));
                    int at = a.Full.IndexOf(full);
                    if (at >= 0) { a.Full.RemoveAt(at); a.Cores.RemoveAt(at); a.IsCompletion.RemoveAt(at); }
                    a.Full.Insert(0, full); a.Cores.Insert(0, c0); a.IsCompletion.Insert(0, false);
                    return a;
                }
                // baad, raat, bhaat: a doubled a is just a long a
                if (c0.Length >= 3 && c0.IndexOf("aa", StringComparison.Ordinal) >= 0 && !index.ContainsKey(Phonetic.Convert(c0)))
                {
                    CandSet a = Build(roman.Replace("aa", "a"), smart);
                    string lit2 = Phonetic.Convert(roman);
                    if (!a.Full.Contains(lit2)) { a.Full.Add(lit2); a.Cores.Add(lit2); a.IsCompletion.Add(true); }
                    return a;
                }
            }
            string rw = smart ? FullVowelStart(roman) : null;
            if (rw == null) return Build(roman, smart, 0);
            CandSet s = Build(rw, smart, 0);
            string lit = Phonetic.Convert(roman);
            if (!s.Full.Contains(lit)) { s.Full.Add(lit); s.Cores.Add(lit); s.IsCompletion.Add(true); }
            return s;
        }

        static string FullVowelStart(string r)
        {
            if (r.Length < 2 || "AEIOU".IndexOf(r[0]) < 0) return null;
            char a = r[0], b = r[1];
            if (a == 'O' && (b == 'I' || b == 'U')) return r.Length > 2 && IsAsciiLetter(r[2]) ? "O" + r : null;
            if (b == a || !IsAsciiLetter(b)) return null;
            if (a == 'A' || a == 'E') return char.ToLowerInvariant(a) + r.Substring(1);
            return a == 'O' ? "O" + r : new string(a, 2) + r;       // O -> OO (ও), I -> III (ঈ), U -> UUU (ঊ)
        }

        CandSet Build(string roman, bool smart, int depth)
        {
            var set = new CandSet();
            string ph = Phonetic.Convert(roman);

            int end = roman.Length;
            while (end > 0 && ".,:".IndexOf(roman[end - 1]) >= 0) end--;
            string core = roman.Substring(0, end), trail = roman.Substring(end);
            bool plain = core.Length > 0;
            for (int i = 0; i < core.Length && plain; i++) if (!IsAsciiLetter(core[i])) plain = false;
            string pc = null, pt = null;
            if (plain)
            {
                pc = Phonetic.Convert(core); pt = Phonetic.Convert(trail);
                if (pc + pt != ph) plain = false;
            }
            // a word that starts with a vowel sign was typed that way on purpose (Shift + vowel): leave it alone
            if (plain && pc.Length > 0 && pc[0] >= '\u09BE' && pc[0] <= '\u09CC') plain = false;
            if (!plain)
            {
                set.Full.Add(ph); set.Cores.Add(ph); set.IsCompletion.Add(false);
                // Shift + vowel alone gives the sign; Avro's full letter is one Tab away (O = ও, OI = ঐ)
                int fv = Array.IndexOf(SoloVowels, core);
                if (smart && fv >= 0) { string f = SoloFull[fv] + Phonetic.Convert(trail); set.Full.Add(f); set.Cores.Add(f); set.IsCompletion.Add(false); }
                return set;
            }

            set.Core = core;
            var list = new List<string>(8);
            var comp = new List<string>(2);
            string l, general;
            // what you picked after this same word last time beats your general pick
            if (Prev != null && depth == 0 && after.TryGetValue(Prev + "|" + core, out l))
            {
                list.Add(l);
                if (learned.TryGetValue(core, out general) && general != l) list.Add(general);
            }
            else if (learned.TryGetValue(core, out l)) list.Add(l);
            int pcId;
            if (!index.TryGetValue(pc, out pcId)) pcId = -1;
            bool inDict = pcId >= 0 && pcId < curated;       // a hand-checked word typed exactly
            if (inDict && !list.Contains(pc)) list.Add(pc);
            string en;                                        // typed with its English spelling: board, school, phone
            if (english.TryGetValue(core.ToLowerInvariant(), out en) && !list.Contains(en)) list.Add(en);
            // agey, hotey, ditey: a final "ey" that only means the e sound
            if (pcId < 0 && pc.Length > 2 && core.EndsWith("ey", StringComparison.Ordinal) && pc.EndsWith("ে\u09DF", StringComparison.Ordinal))
            {
                string noY = pc.Substring(0, pc.Length - 1);
                if (index.ContainsKey(noY) && !list.Contains(noY)) list.Add(noY);
            }
            // byabohar, byakti: the a after the ya-phola is a typing habit, the word is ব্যবহার, ব্যক্তি
            if ((pcId < 0 || pcId >= curated) && pc.Length > 4 && pc[1] == HAS && pc[2] == 'য' && pc[3] == 'া')
            {
                string noA = pc.Remove(3, 1);
                if (index.ContainsKey(noA) && !list.Contains(noA) && (pcId < 0 || Rank(noA) < Rank(pc))) list.Add(noA);
            }
            string key = Phonetic.Key(pc);
            List<int> ids;
            var altLate = new List<string>(2);

            if ((key.Length >= 2 || (key.Length == 1 && core.Length >= 2)) && byKey.TryGetValue(key, out ids))
            {
                // same sound: hand-checked words first, then the big list; in each, words that also match the doubled sounds come first
                string tk = Phonetic.Key(pc, true);
                // typed the way it is said (bepar, bebohar): the real word leads when it is far more common than the spelling as typed
                if (pcId >= curated && key.Length >= 4)
                    for (int i = 0; i < ids.Count && list.Count < 5; i++)
                        if (keys[ids[i]] != key && (long)Rank(words[ids[i]]) * 4 < Rank(pc) && !list.Contains(words[ids[i]])) list.Add(words[ids[i]]);
                for (int pass = 0; pass < 4; pass++)
                {
                    int from = list.Count; bool big = pass >= 2;
                    if (big && pcId >= curated && !list.Contains(pc))
                    {
                        // the exact spelling is a known word: it leads unless a same-sounding word is used far more often
                        if (pass == 2)
                            for (int i = 0; i < ids.Count && list.Count < 5; i++)
                            {
                                int id = ids[i];
                                if (id < curated || id >= pcId) continue;
                                if ((long)(id - curated) * 4 < pcId - curated && (Phonetic.Key(words[id], true) == tk || words[id].Replace("\u09CDয", "") == pc) && !list.Contains(words[id])) list.Add(words[id]);      // same doubled sounds, or the typed spelling only lacks the ya-phola (shondhay)
                            }
                        list.Add(pc); from = list.Count;
                    }
                    for (int i = 0; i < ids.Count && list.Count < 5; i++)
                    {
                        if ((ids[i] >= curated) != big) continue;
                        string w = words[ids[i]];
                        // filed here under a second sound (ব্যাগ under "beg"): not ahead of a real word typed exactly, unless it is far more common
                        if (pcId >= 0 && keys[ids[i]] != key) { if (!altLate.Contains(w) && !list.Contains(w)) altLate.Add(w); continue; }
                        if ((Phonetic.Key(w, true) == tk) != (pass % 2 == 0)) continue;
                        if (!list.Contains(w)) list.Add(w);
                    }
                    SortRecent(list, from);
                }
            }
            // a sound that is often typed another way: the far more common word wins, anything else is offered after
            var late = new List<string>(2);
            bool bareS = false;       // an "s" typed without h: "ashe" clearly means আসে, but "ase" is often আছে
            for (int i = 0; i < core.Length && !bareS; i++)
                if ((core[i] == 's' || core[i] == 'S') && (i + 1 >= core.Length || (core[i + 1] != 'h' && core[i + 1] != 'H'))) bareS = true;
            if (bareS && key.Length >= 2 && key.IndexOf('s') >= 0)
            {
                string best = null, second = null; int br = int.MaxValue, sr = int.MaxValue;
                string tks = Phonetic.Key(pc, true), tkc = tks.Replace('s', 'c');
                foreach (string ak in AltKeys(key))
                {
                    if (!byKey.TryGetValue(ak, out ids)) continue;
                    for (int i = 0; i < ids.Count && i < 8; i++)
                    {
                        string w = words[ids[i]]; int r = Rank(w);
                        if (list.Contains(w) || w == best || w == second) continue;
                        string wt = Phonetic.Key(w, true);
                        if (wt.Length != tks.Length || wt.Replace('s', 'c') != tkc) r += 100000;      // doubled sounds differ (asa is not আচ্ছা): only a suggestion
                        if (r < br) { second = best; sr = br; best = w; br = r; } else if (r < sr) { second = w; sr = r; }
                    }
                }
                if (best != null)
                {
                    int lead = list.Count > 0 && list[0] == l ? 1 : 0;
                    if (list.Count <= lead && br < 100000) { list.Add(best); if (second != null) late.Add(second); }
                    else if (br < 100000 && (long)br * 4 < Rank(list[lead])) { list.Insert(lead, best); if (second != null) late.Add(second); }
                    else { late.Add(best); if (second != null) late.Add(second); }
                }
            }
            if (list.Count == 0 && core.Length >= 4)
            {
                // word + ending (shobd+er, manush+ke): an exact stem beats a sound-alike one, a recently used stem beats both
                var cand = new List<string>(4); var score = new List<int>(4);
                foreach (string[] sf in Suffixes)
                {
                    string rs = sf[0];
                    if (core.Length - rs.Length < 2 || !core.EndsWith(rs, StringComparison.Ordinal)) continue;
                    string stem = core.Substring(0, core.Length - rs.Length);
                    string sp = Phonetic.Convert(stem);
                    string b = Best(stem, sp);
                    // "chh" is one more way to write ছ (pichhlabe, chhitkabe)
                    if (b == null && stem.IndexOf("chh", StringComparison.Ordinal) >= 0) { string s2 = stem.Replace("chh", "ch"); b = Best(s2, Phonetic.Convert(s2)); }
                    if (b == null) continue;
                    bool cons = EndsWithConsonant(b);
                    if ((sf[2] == "c" && !cons) || (sf[2] == "v" && cons)) continue;
                    string w = b + sf[1];
                    if (cand.Contains(w)) continue;
                    int sc = (b == sp || learned.ContainsKey(stem) ? 0 : 2) + (IsRecent(b) ? -3 : 0);
                    int at = cand.Count;
                    while (at > 0 && score[at - 1] > sc) at--;
                    cand.Insert(at, w); score.Insert(at, sc);
                    if (cand.Count >= 4) break;
                }
                for (int i = 0; i < cand.Count && i < 3; i++) list.Add(cand[i]);
            }
            // among words that sound exactly like what was typed, a far more common one goes first (taka: টাকা, not তাকা)
            {
                int lead = list.Count > 0 && list[0] == l ? 1 : 0;
                if (list.Count > lead + 1)
                {
                    string tk2 = Phonetic.Key(pc, true); int bi = -1, br2 = Rank(list[lead]);
                    bool endO = core.Length >= 3 && core[core.Length - 1] == 'o' && !list[lead].EndsWith("ো", StringComparison.Ordinal);
                    for (int i = lead + 1; i < list.Count; i++)
                    {
                        string w = list[i]; int r = Rank(w);
                        // also a longer word whose only difference is the ya-phola the typist left out (shondhay: সন্ধ্যায়, not the misspelt সন্ধায়)
                        if (Phonetic.Key(w, true) != tk2 && !(list[lead].Length >= 5 && w.Replace("\u09CDয", "") == list[lead])) continue;
                        // a typed final "o" asks for the -ো form when that form is in common use (koro: করো)
                        bool oForm = endO && w.EndsWith("ো", StringComparison.Ordinal) && (OWords.IndexOf(" " + w + " ", StringComparison.Ordinal) >= 0 || (impO.Contains(w) && (long)r < (long)Rank(list[lead]) * 4 + 40));
                        if ((long)r * 4 < br2 || oForm) { bi = i; br2 = oForm ? 0 : r; if (oForm) break; }
                    }
                    if (bi > 0) { string w = list[bi]; list.RemoveAt(bi); list.Insert(lead, w); }
                }
            }
            // korlo, jirabo: when neither spelling is in the counted list, a typed final "o" gets the one written with ো
            {
                int lead = list.Count > 0 && list[0] == l ? 1 : 0;
                if (list.Count > lead + 1 && core[core.Length - 1] == 'o' && !list[lead].EndsWith("ো", StringComparison.Ordinal) && !rankOf.ContainsKey(list[lead]))
                {
                    int oi = list.IndexOf(list[lead] + "ো");
                    if (oi > lead && !rankOf.ContainsKey(list[oi])) { string w = list[oi]; list.RemoveAt(oi); list.Insert(lead, w); }
                }
            }
            // a word that starts with অ is often typed with "a" (amrito = অমৃত), and the other way round
            if (key.Length >= 3 && (key[0] == 'a' || key[0] == 'o'))
            {
                string ak = (key[0] == 'a' ? "o" : "a") + key.Substring(1), tka = Phonetic.Key(pc, true);
                int lead = list.Count > 0 && list[0] == l ? 1 : 0, put = 0;
                if (byKey.TryGetValue(ak, out ids))
                    for (int i = 0; i < ids.Count && put < 2; i++)
                    {
                        string w = words[ids[i]], wt = Phonetic.Key(w, true);
                        if (wt.Length != tka.Length || string.CompareOrdinal(wt, 1, tka, 1, wt.Length) != 0 || list.Contains(w)) continue;
                        if (list.Count <= lead) list.Add(w);
                        else if (put == 0 && (long)Rank(w) * 4 < Rank(list[lead])) list.Insert(lead, w);      // far more common than what was found
                        else late.Add(w);
                        put++;
                    }
            }
            // "ksh" is how many people write ক্ষ: shiksha = শিক্ষা, poriksha = পরীক্ষা
            if (key.IndexOf("ks", StringComparison.Ordinal) > 0 && byKey.TryGetValue(key.Replace("ks", "K"), out ids))
            {
                int lead = list.Count > 0 && list[0] == l ? 1 : 0;
                for (int i = 0, put = 0; i < ids.Count && put < 2; i++)
                {
                    string w = words[ids[i]];
                    if (list.Contains(w) || late.Contains(w)) continue;
                    if (list.Count <= lead) list.Add(w); else late.Add(w);
                    put++;
                }
            }
            // other typing habits, offered as suggestions: dhonso = ধ্বংস, ichchha = ইচ্ছা, emonki = এমনকি, mehman = মেহমান
            foreach (string ak in new[] { key.Replace("ns", "Ns"), key.Replace("ch", "c"), key.Replace("Nk", "nk"), key.Replace("mh", "hm") })
            {
                if (ak == key || !byKey.TryGetValue(ak, out ids)) continue;
                int lead = list.Count > 0 && list[0] == l ? 1 : 0;
                for (int i = 0, put = 0; i < ids.Count && put < 2; i++)
                {
                    string w = words[ids[i]];
                    if (list.Contains(w) || late.Contains(w)) continue;
                    if (list.Count <= lead) list.Add(w); else late.Add(w);
                    put++;
                }
            }
            // babohar: the ya-phola left out altogether (ব্যবহার)
            if (pcId < 0 && pc.Length > 3 && pc[1] == 'া')
            {
                string ya = pc.Substring(0, 1) + "\u09CDয" + pc.Substring(2);
                if (index.ContainsKey(ya) && !list.Contains(ya) && !late.Contains(ya))
                {
                    int lead = list.Count > 0 && list[0] == l ? 1 : 0;
                    if (list.Count <= lead) list.Add(ya); else late.Add(ya);
                }
            }
            // the word before decides between sound-alikes: কেমন + ase = আছে, বাড়ি + ase = আসে
            int prevId;
            if (UseContext && depth == 0 && Prev != null && (pairs.Count > 0 || mine.Count > 0) && index.TryGetValue(Prev, out prevId))
            {
                int lead = list.Count > 0 && list[0] == l ? 1 : 0;
                if (list.Count > lead && !(OWords.IndexOf(" " + list[lead] + " ", StringComparison.Ordinal) >= 0 && (core[core.Length - 1] == 'o')))      // aro stays আরো whatever came before
                {
                    int c0 = Pair(prevId, list[lead]), cb = 0; string bw = null;
                    // only words that fit the typed letters just as well may be moved up: "kor" never becomes করো
                    string tc = CtxKey(Phonetic.Key(pc, true)); bool typedO = core[core.Length - 1] == 'o' || core[core.Length - 1] == 'O';
                    for (int i = lead + 1; i <= list.Count + late.Count - 1; i++)
                    {
                        string w = i < list.Count ? list[i] : late[i - list.Count];
                        if (!typedO && w.EndsWith("ো", StringComparison.Ordinal)) continue;
                        if (CtxCurated && Idx(list[lead]) < curated && Idx(w) >= curated) continue;      // a loose spelling from the big list never replaces a checked one
                        int c = Pair(prevId, w);
                        if (c > cb && CtxKey(Phonetic.Key(w, true)) == tc) { cb = c; bw = w; }
                    }
                    if (bw != null && cb >= CtxMin && cb * 2 >= c0 * CtxMul + CtxAdd * 2) { list.Remove(bw); late.Remove(bw); list.Insert(lead, bw); }
                    else if (CtxLoose > 0 && c0 == 0 && list[lead] != pc)
                    {
                        // the leading guess never follows this word, but a near sound-alike very often does: that one is meant
                        cb = 0; bw = null;
                        for (int i = lead + 1; i < list.Count; i++)
                        {
                            string w = list[i];
                            if (!typedO && w.EndsWith("ো", StringComparison.Ordinal)) continue;
                            int c = Pair(prevId, w);
                            if (c > cb) { cb = c; bw = w; }
                        }
                        if (bw != null && cb >= CtxLoose) { list.Remove(bw); list.Insert(lead, bw); }
                    }
                }
            }
            var tail = new List<string>(4);
            tail.AddRange(late); tail.AddRange(altLate);
            // a doubled letter often stands for a ya-phola: kabbik -> কাব্যিক, moddho -> মধ্য
            bool strong, joFirst = false; string jo = YaVariant(pc, out strong);
            if (jo != null && index.ContainsKey(jo) && jo != l) list.Remove(jo);
            if (jo != null && !list.Contains(jo))
            {
                if (index.ContainsKey(jo))
                {
                    // not ahead of a far more common word that sounds the same (sahajjo: সাহায্য, not the rare সাহাজ্য)
                    int at = list.Count > 0 && list[0] == l ? 1 : 0;
                    if (list.Count > at && (long)Rank(list[at]) * 4 < Rank(jo) && Phonetic.Key(list[at], true) == Phonetic.Key(jo, true)) at++;
                    list.Insert(at, jo);
                }
                else if (strong && list.Count == 0) joFirst = true;
                else tail.Add(jo);
            }
            // "ng" before a vowel or r swallows the g: bongo -> বঙ্গ, gonga -> গঙ্গা
            bool gaStrong; string ga = GaVariant(pc, out gaStrong);
            if (ga != null && pcId < 0 && index.ContainsKey(ga))
            {
                // the typed letters spell exactly this word (bongo = বঙ্গ): it goes ahead of words that only sound alike (ব্যঙ্গ)
                list.Remove(ga); list.Insert(list.Count > 0 && list[0] == l ? 1 : 0, ga);
            }
            else if (ga != null && !list.Contains(ga))
            {
                if (gaStrong && list.Count == 0) list.Add(ga); else tail.Add(ga);
            }
            // nothing sounds the same: look for a known word one small slip away
            if (list.Count == 0 && key.Length >= 4)
            {
                int soft = 0, hard = 0;
                for (int i = 0; i < keys.Count && (soft < 2 || hard < 2); i++)
                {
                    int d = Slip(key, keys[i]);
                    // from the big list only a dropped or extra vowel is trusted enough to go first (sundr); a changed vowel is just a suggestion
                    if (d == 1 && i >= curated && keys[i].Length == key.Length) { if (hard < 2 && !tail.Contains(words[i])) { tail.Add(words[i]); hard++; } }
                    else if (d == 1 && soft < 2) { if (!list.Contains(words[i])) { list.Add(words[i]); soft++; } }
                    else if (d == 2 && hard < 2 && key.Length >= 5) { if (!tail.Contains(words[i])) { tail.Add(words[i]); hard++; } }
                }
            }
            // হৃ is said "ri", so people type ridoy for হৃদয়: try the word again with the silent h in front
            if (depth == 0 && core.Length >= 3 && (core[0] == 'r' || core[0] == 'R'))
            {
                string hc = "h" + core.ToLowerInvariant();
                CandSet hs = Build(hc, smart, 1);
                string hw = hs.Cores.Count > 0 ? hs.Cores[0] : null;
                if (hw != null && hw.StartsWith("হৃ", StringComparison.Ordinal) && hw != l && !list.Contains(hw)
                    && (hw != Phonetic.Convert(hc) || index.ContainsKey(hw)))
                {
                    if (list.Count == 0) list.Add(hw); else tail.Insert(0, hw);
                }
            }
            // English spelling habits: read "board" as "bord" and look that up
            string rs2 = core.Length >= 4 ? Respell(core) : null;
            if (rs2 != null)
            {
                string rp = Phonetic.Convert(rs2), rk = Phonetic.Key(rp);
                bool lead = list.Count == 0; int added = 0;
                if (index.ContainsKey(rp) && !list.Contains(rp)) { if (lead) list.Add(rp); else tail.Insert(0, rp); added++; }
                if (rk.Length >= 3 && byKey.TryGetValue(rk, out ids))
                    for (int i = 0; i < ids.Count && added < 2; i++)
                    {
                        string w = words[ids[i]];
                        if (list.Contains(w) || tail.Contains(w)) continue;
                        if (lead) list.Add(w); else tail.Insert(added, w);
                        added++;
                    }
            }
            if (joFirst) { if (list.Count == 0) list.Add(jo); else tail.Insert(0, jo); }
            if (!list.Contains(pc)) list.Add(pc);
            foreach (string w in tail) if (list.Count < 12 && !list.Contains(w)) list.Add(w);
            if (!smart && list[0] != pc) { list.Remove(pc); list.Insert(0, pc); }

            if (smart && depth == 0)
            {
                // a lone "o" is the word ও; "ta" and "ti" written apart after a word are টা and টি (shobdo ta, chele ti)
                string lone = core == "o" ? "ও" : Prev != null && core == "ta" ? "টা" : Prev != null && core == "ti" ? "টি" : null;
                // a capital typed on purpose (Ta, Dak, poRa) keeps its own letter when that spelling is a common word too
                bool midCap = core.Length > 1 && core.Substring(1) != core.Substring(1).ToLowerInvariant() && !english.ContainsKey(core.ToLowerInvariant());
                // a capital inside a word is Avro typing: what was typed leads, joined letters and all (pulTi = পুল্টি, kOI = কৈ)
                if (lone == null && list.Count > 0 && list[0] != l && list[0] != pc && (midCap || (core != core.ToLowerInvariant() && index.ContainsKey(pc) && (long)Rank(pc) < (long)Rank(list[0]) * 4 + 40)))
                {
                    list.Remove(pc); list.Insert(0, pc);
                }
                if (lone != null && !(list.Count > 0 && list[0] == l))
                {
                    list.Remove(lone); list.Insert(0, lone);
                }
                // any English word: it leads when nothing Bangla was found for these letters, otherwise it waits among the suggestions
                string eb, low = core.ToLowerInvariant();
                if (lone == null && !midCap && low.Length >= 3 && !english.ContainsKey(low) && engBig.TryGetValue(low, out eb))
                {
                    bool trusted = eb[0] == '+'; eb = eb.Substring(1);
                    bool leadKnown = list.Count > 0 && (list[0] == l || index.ContainsKey(list[0]));
                    // a word ending in a, i or u may be a Bangla name the list does not have (rina, sumi): there the English guess stays second
                    int at = Math.Min(list.Count, leadKnown ? (trusted ? 2 : Math.Min(list.Count, 5)) : trusted || LooksEnglish(low) || "aiu".IndexOf(low[low.Length - 1]) < 0 ? 0 : 1), had = list.IndexOf(eb);
                    if (had < 0 || had > at)
                    {
                        if (had >= 0) list.RemoveAt(had);
                        list.Insert(at, eb);
                        if (list.Count > 13) list.RemoveAt(list.Count - 1);
                    }
                }
            }
            // an English word with a Bangla ending: clauder = ক্লডের, windowe = উইন্ডোতে, filer = ফাইলের
            if (smart && depth == 0 && core.Length >= 4 && core == core.ToLowerInvariant() && !english.ContainsKey(core))
            {
                string made = null; bool loose = false;
                foreach (string[] es in EngEndings)
                {
                    if (core.Length - es[0].Length < 3 || !core.EndsWith(es[0], StringComparison.Ordinal)) continue;
                    string stem = core.Substring(0, core.Length - es[0].Length), sb;
                    // "claude" + "er" is typed clauder: the stem's own silent e and the ending's e share one letter
                    if (!english.TryGetValue(stem, out sb) && !(es[0][0] == 'e' && english.TryGetValue(stem + "e", out sb)) && !(es[0] == "r" && stem.EndsWith("e", StringComparison.Ordinal) && english.TryGetValue(stem, out sb)))
                    {
                        // the big English list knows far more words (change, theme); its spellings are less sure, so such a word never pushes ahead of a whole word
                        string se = null;
                        bool viaE = es[0][0] == 'e' && engBig.TryGetValue(stem + "e", out se);
                        if (stem.Length < 4 || !(engBig.TryGetValue(stem, out sb) || viaE)) continue;
                        if (viaE && (sb == null || se[0] == '+' || sb[0] != '+')) sb = se;      // chang+er or change+r: the surer word wins, then the one with the silent e
                        if (list.Count > 0 && Idx(list[0]) < genFrom) continue;                  // korte, bolte: a real Bangla word was typed
                        sb = sb.Substring(1); loose = true;
                    }
                    made = sb + (EndsWithConsonant(sb) ? es[1] : es[2]); break;
                }
                if (made != null && !(list.Count > 0 && list[0] == made))
                {
                    // it leads unless what was typed is itself a known Bangla word (chate = চাটতে stays first)
                    string whole; bool exact = Idx(pc) < genFrom || (engBig.TryGetValue(core, out whole) && whole[0] == '+') || (list.Count > 0 && (list[0] == l || (list[0] != pc && Idx(list[0]) < genFrom && Phonetic.Key(list[0], true) == Phonetic.Key(pc, true))));
                    int put = exact ? Math.Min(1, list.Count) : 0;
                    // after the whole English word when there is one: changer = চেঞ্জার, then চেঞ্জের
                    if (loose && engBig.TryGetValue(core, out whole)) { list.Remove(made); put = Math.Min(list.Count, list.IndexOf(whole.Substring(1)) + 1); if (put == 0) put = Math.Min(1, list.Count); }
                    list.Remove(made); list.Insert(put, made);
                    if (list.Count > 13) list.RemoveAt(list.Count - 1);
                }
            }
            // khaisi, jaitase: "s" typed for ছ in a spoken verb form. The spelling with ছ leads over a rare one with স
            if (smart && depth == 0 && list.Count > 1 && list[0] != l && list[0].IndexOf('স') > 0 && Idx(list[0]) >= curated && Rank(list[0]) >= 3000)
            {
                string flat = list[0].Replace('ছ', 'স');
                for (int i = 1; i < list.Count; i++)
                    if (list[i].Length == list[0].Length && list[i] != list[0] && index.ContainsKey(list[i]) && list[i].Replace('ছ', 'স') == flat && Spoken(list[i])) { string w = list[i]; list.RemoveAt(i); list.Insert(0, w); break; }
            }
            // verb forms built by rule are many: past the first place they stay only when they sound just like what was typed
            if (depth == 0 && list.Count > 2)
            {
                string tk = CtxKey(Phonetic.Key(pc, true)), lc = core.ToLowerInvariant();
                int rc = 0;
                for (int i = 0; i < lc.Length; i++)
                {
                    char ch = lc[i];
                    if (ch < 'a' || ch > 'z' || "aeiou".IndexOf(ch) >= 0) continue;
                    if (ch == 'h' && i > 0 && "aeiou".IndexOf(lc[i - 1]) < 0) continue;      // kh, ch, sh are one letter
                    rc += ch == 'x' ? 2 : 1;
                }
                bool endsO = lc[lc.Length - 1] == 'o';
                for (int i = list.Count - 1; i >= 1; i--)
                {
                    string w = list[i]; int id = Idx(w);
                    if (id < genFrom || id == int.MaxValue) continue;
                    int bc = 0;
                    foreach (char ch in w) if ((ch >= '\u0995' && ch <= '\u09B9') || (ch >= '\u09DC' && ch <= '\u09DF') || ch == '\u09CE') bc++;
                    if (bc > rc || (!endsO && w.EndsWith("ো", StringComparison.Ordinal)) || CtxKey(Phonetic.Key(w, true)) != tk) list.RemoveAt(i);
                }
            }
            if (Completions && key.Length >= 3)
            {
                for (int i = 0; i < keys.Count && comp.Count < 4; i++)
                {
                    string k = keys[i];
                    if (k.Length > key.Length && k.StartsWith(key, StringComparison.Ordinal) && !list.Contains(words[i])) comp.Add(words[i]);
                }
            }
            foreach (string w in list) { set.Cores.Add(w); set.Full.Add(w + pt); set.IsCompletion.Add(false); }
            // an English word can also stay English: example -> এক্সাম্পল | example
            string elow = core.ToLowerInvariant();
            string ebig;
            if (Latin && smart && depth == 0 && core.Length >= 2 && (english.ContainsKey(elow) || (engBig.TryGetValue(elow, out ebig) && ebig.Substring(1) != pc && list.IndexOf(ebig.Substring(1)) >= 0 && list.IndexOf(ebig.Substring(1)) < 3)) && !set.Full.Contains(roman))
            { set.Cores.Add(core); set.Full.Add(roman); set.IsCompletion.Add(false); }
            foreach (string w in comp) { set.Cores.Add(w); set.Full.Add(w + pt); set.IsCompletion.Add(true); }
            string em;
            if (Emoji && list.Count > 0 && emoji.TryGetValue(list[0], out em)) { set.Cores.Add(list[0]); set.Full.Add(list[0] + pt + " " + em); set.IsCompletion.Add(true); }
            return set;
        }
    }

    public interface IOutput { void Replace(int backspaces, string text); }

    /// <summary>Tracks the word being typed and keeps the text in the app in sync with the chosen candidate.</summary>
    public class Composer
    {
        readonly WordDict dict; readonly IOutput o;
        readonly StringBuilder roman = new StringBuilder();
        string shown = ""; CandSet set; int sel; bool cycled;
        public bool Smart = true;
        public Action Changed;
        /// <summary>Told each time a word is finished.</summary>
        public Action<string> Committed;

        public Composer(WordDict d, IOutput output) { dict = d; o = output; }
        public bool Active { get { return roman.Length > 0; } }
        public string Roman { get { return roman.ToString(); } }
        public CandSet Set { get { return set; } }
        public int Selected { get { return sel; } }
        public int Count { get { return set == null ? 0 : set.Full.Count; } }

        public void TypeChar(char c)
        {
            if (roman.Length >= 48) Commit();
            roman.Append(c); Recompute();
        }
        string prev;        // the word committed just before, while the typing is still one unbroken run
        /// <summary>The cursor moved, a line ended or the app changed: the next word has no known neighbour.</summary>
        public void ClearContext() { prev = null; }
        void Recompute() { dict.Prev = prev; set = dict.Build(roman.ToString(), Smart); sel = 0; cycled = false; Show(); }
        void Show()
        {
            string t = set.Full[sel];
            int p = 0, m = Math.Min(t.Length, shown.Length);
            while (p < m && t[p] == shown[p]) p++;
            int bs = Presses(ref p);
            if (bs > 0 || p < t.Length) o.Replace(bs, t.Substring(p));
            shown = t;
            Fire();
        }
        public void Backspace()
        {
            if (!Active) return;
            roman.Length--;
            if (roman.Length == 0) { if (shown.Length > 0) { int z = 0; o.Replace(Presses(ref z), ""); } Reset(); }
            else Recompute();
        }
        public bool Cycle(int d)
        {
            if (!Active || set.Full.Count < 2) return false;
            int n = set.Full.Count;
            sel = (sel + d + n) % n; cycled = true; Show(); return true;
        }
        public void Pick(int i)
        {
            if (!Active || i < 0 || i >= set.Full.Count) return;
            sel = i; cycled = true; Show();
        }
        /// <summary>Put back the plain English letters that were typed.</summary>
        public void Escape()
        {
            if (!Active) return;
            string r = roman.ToString();
            int p = 0, m = Math.Min(r.Length, shown.Length);
            while (p < m && r[p] == shown[p]) p++;
            int bsp = Presses(ref p);
            o.Replace(bsp, r.Substring(p));
            Reset();
        }
        public void Commit()
        {
            if (!Active) return;
            if (cycled && set.Core != null && !set.IsCompletion[sel]) dict.Learn(set.Core, set.Cores[sel], prev);
            if (set != null && set.Core != null) dict.Touch(set.Cores[sel]);
            if (set != null && set.Core != null && prev != null) dict.Saw(prev, set.Cores[sel]);
            if (set != null && set.Core != null && Committed != null) Committed(set.Cores[sel]);
            // a word that ended with a full stop or comma starts a fresh context
            prev = set != null && set.Core != null && set.Full[sel] == set.Cores[sel] ? set.Cores[sel] : null;
            Reset();
        }
        /// <summary>Backspaces needed to rub out what is shown from position p on; p never lands inside an emoji.</summary>
        int Presses(ref int p)
        {
            if (p > 0 && p < shown.Length && char.IsLowSurrogate(shown[p])) p--;
            int n = 0; for (int i = p; i < shown.Length; i++) if (!char.IsLowSurrogate(shown[i])) n++;
            return n;
        }
        void Reset() { roman.Length = 0; shown = ""; set = null; sel = 0; cycled = false; Fire(); }
        void Fire() { if (Changed != null) Changed(); }
    }
}
