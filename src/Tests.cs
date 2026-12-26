using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Kuasha
{
    class FakeOut : IOutput
    {
        public StringBuilder Text = new StringBuilder();
        public int Calls, Backspaces;
        public void Replace(int bs, string t) { Calls++; Backspaces += bs; Text.Length -= bs; Text.Append(t); }
    }

    static class Tests
    {
        static int fail, pass;
        static StringBuilder log = new StringBuilder();

        static void Eq(string what, string got, string want)
        {
            if (got == want) pass++;
            else { fail++; log.AppendLine("FAIL " + what + " -> got [" + got + "] want [" + want + "]"); }
        }

        static string TypeAll(Composer c, FakeOut o, string keys)
        {
            foreach (char ch in keys)
            {
                if (ch == ' ') { c.Commit(); o.Text.Append(' '); }
                else if (ch == '\b') { if (c.Active) c.Backspace(); else if (o.Text.Length > 0) o.Text.Length--; }
                else if (ch == '\t') c.Cycle(1);
                else if (ch == '\x1b') c.Escape();
                else c.TypeChar(ch);
            }
            c.Commit();
            return o.Text.ToString();
        }

        static bool EvalCtx = true;
        static int Main(string[] args)
        {
            if (args.Length == 4 && args[0] == "--pairs")
            {
                // count which known word follows which: input is one run of words per line
                var d = new WordDict(); d.Completions = false; d.Load(AppDomain.CurrentDomain.BaseDirectory);
                int min = int.Parse(args[3]);
                var cnt = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
                foreach (string line in File.ReadLines(args[1], Encoding.UTF8))
                {
                    string[] w = line.Split(' ');
                    for (int i = 1; i < w.Length; i++)
                    {
                        if (!d.Has(w[i - 1]) || !d.Has(w[i])) continue;
                        Dictionary<string, int> m;
                        if (!cnt.TryGetValue(w[i - 1], out m)) { m = new Dictionary<string, int>(StringComparer.Ordinal); cnt[w[i - 1]] = m; }
                        int c; m.TryGetValue(w[i], out c); m[w[i]] = c + 1;
                    }
                }
                var sb = new StringBuilder("# Kuasha: which word follows which, counted from OpenSubtitles 2018 Bangla (opus.nlpl.eu). Format: word<TAB>next:count next:count\n");
                int kept = 0;
                foreach (var kv in cnt)
                {
                    int before = sb.Length; sb.Append(kv.Key).Append('\t'); bool any = false;
                    foreach (var p in kv.Value) if (p.Value >= min) { if (any) sb.Append(' '); sb.Append(p.Key).Append(':').Append(p.Value); any = true; kept++; }
                    if (any) sb.Append('\n'); else sb.Length = before;
                }
                File.WriteAllText(args[2], sb.ToString(), new UTF8Encoding(false));
                Console.WriteLine("pairs kept " + kept);
                return 0;
            }
            if (args.Length == 5 && args[0] == "--eval") { WordDict.CtxMin = int.Parse(args[3].Split(',')[0]); WordDict.CtxMul = int.Parse(args[3].Split(',')[1]); WordDict.CtxAdd = int.Parse(args[3].Split(',')[2]); EvalCtx = args[4] != "no"; if (args[4].StartsWith("loose")) WordDict.CtxLoose = int.Parse(args[4].Substring(5)); args = new[] { args[0], args[1], args[2] }; }
            if (args.Length == 3 && args[0] == "--eval")
            {
                // how often does the intended word come out? input lines: typed<TAB>word<TAB>rank<TAB>variant
                var d = new WordDict(); d.Completions = false;
                string home = AppDomain.CurrentDomain.BaseDirectory, tmp = Path.Combine(Path.GetTempPath(), "kuasha-eval-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tmp);
                foreach (string f in new[] { "words.txt", "words-big.txt", "words-verbs.txt", "english.txt", "english-big.txt", "pairs.txt" }) if (File.Exists(Path.Combine(home, f))) File.Copy(Path.Combine(home, f), Path.Combine(tmp, f));
                d.Load(tmp); d.UseContext = EvalCtx;
                int n = 0, top1 = 0, top3 = 0, any = 0, n2 = 0, t2 = 0; var miss = new StringBuilder();
                foreach (string line in File.ReadAllLines(args[1], Encoding.UTF8))
                {
                    string[] p = line.Split('\t'); if (p.Length < 4) continue;
                    string want = Phonetic.Norm(p[1]); d.Prev = p.Length > 4 ? Phonetic.Norm(p[4]) : null; CandSet cs = d.Build(p[0], true);
                    int at = cs.Cores.IndexOf(want); n++;
                    bool top = int.Parse(p[2]) < 3000; if (top) n2++;
                    if (at == 0) { top1++; if (top) t2++; } if (at >= 0 && at < 3) top3++; if (at >= 0) any++;
                    if (at != 0) miss.Append(at < 0 ? "MISS" : "LOW" + at).Append('\t').Append(line).Append('\t').Append(string.Join(" | ", cs.Cores.ToArray())).Append("\r\n");
                }
                try { Directory.Delete(tmp, true); } catch { }
                File.WriteAllText(args[2], "cases " + n + "  first " + (100.0 * top1 / n).ToString("0.0") + "%  top3 " + (100.0 * top3 / n).ToString("0.0") + "%  anywhere " + (100.0 * any / n).ToString("0.0") +
                    "%  | most common 3000 words: first " + (100.0 * t2 / Math.Max(1, n2)).ToString("0.0") + "%\r\n" + miss, Encoding.UTF8);
                return 0;
            }
            string dir = args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory;
            string[,] ph = {
                {"ami banglay gan gai", "আমি বাংলায় গান গাই"}, {"amar sOnar bangla", "আমার সোনার বাংলা"},
                {"kormo", "করম"}, {"korrmo", "কর্ম"}, {"bidya", "বিদ্যা"}, {"shroddha", "শ্রদ্ধা"}, {"kkhoma", "ক্ষমা"},
                {"biggan", "বিজ্ঞান"}, {"onko", "অঙ্ক"}, {"rriN", "ঋণ"}, {"krriShi", "কৃষি"}, {"boi", "বই"}, {"bou", "বউ"},
                {"khaoa", "খাওয়া"}, {"dui", "দুই"}, {"keu", "কেউ"}, {"hoy", "হয়"}, {"meye", "মেয়ে"}, {"ei", "এই"},
                {"123", "১২৩"}, {"1.5", "১.৫"}, {"hoThat``", "হঠাৎ"}, {"du:kho", "দুঃখ"}, {"ca^d", "চাঁদ"}, {"somoy:", "সময়:"},
                {"bhalo.", "ভাল।"}, {"sundor", "সুন্দর"}, {"bondhu", "বন্ধু"}, {"icche", "ইচ্ছে"}, {"uttor", "উত্তর"},
                {"juddho", "যুদ্ধ".Replace("য", "জ")}, {"zuddho", "যুদ্ধ"}, {"bangali", "বাঙালি"}, {"ronger", "রঙের"}, {"songbad", "সংবাদ"},
                {"singho", "সিংহ"}, {"bonggo", "বঙ্গ"}, {"prokrriti", "প্রকৃতি"}, {"sUrzo", "সূরয"}, {"sUrrzo", "সূর্য"},
                {"rZab", "র\u200D্যাব"}, {"oZakaunT", "অ্যাকাউন্ট".Replace("উ", "উ")}, {"poshcim", "পশ্চিম"}, {"koShTo", "কষ্ট"}, {"sTeshon", "স্টেশন"},
                {"niye", "নিয়ে"}, {"khawa", "খাওয়া"}, {"swadhIn", "স্বাধীন"}, {"OOI", "ঐ"}, {"kOU", "কৌ"}, {"rupee$", "রুপী৳"},
                {"kok,,", "কক্\u200C"}, {"amra", "আম্রা"}, {"gYan", "গয়ান"}, {"Dhaka", "ঢাকা"}, {"x", "এক্স"},
                {"lombA", "লম্বা"}, {"jNGan", "জ্ঞান"}, {"NGc", "ঞ্চ"}, {"ponco", "পঞ্চ"}, {"a..", "আ."}, {"a...", "আ..."},
            };
            for (int i = 0; i < ph.GetLength(0); i++)
            {
                string want = Phonetic.Norm(ph[i, 1]);
                var sb = new StringBuilder();
                foreach (string w in ph[i, 0].Split(' ')) { if (sb.Length > 0) sb.Append(' '); sb.Append(Phonetic.Convert(w)); }
                Eq("phonetic " + ph[i, 0], sb.ToString(), want);
            }

            var dict = new WordDict();
            var sw = Stopwatch.StartNew();
            dict.Load(dir);
            log.AppendLine("dictionary: " + dict.Count + " words, loaded in " + sw.ElapsedMilliseconds + " ms");

            // smart suggestions: typed roman -> what ends up in the document
            string[,] smart = {
                {"Kabbik", "কাব্যিক"}, {"kabbo", "কাব্য"}, {"shotto", "সত্য"}, {"moddho", "মধ্য"}, {"bakko", "বাক্য"}, {"mittha", "মিথ্যা"}, {"shikkha", "শিক্ষা"},
                {"abba", "আব্বা"}, {"songroho", "সংগ্রহ"}, {"bongo", "বঙ্গ"}, {"mongol", "মঙ্গল"}, {"songe", "সঙ্গে"}, {"rongin", "রঙিন"}, {"beautiful", "বিউটিফুল"}, {"people", "পিপল"}, {"because", "বিকজ"}, {"knowledge", "নলেজ"}, {"through", "থ্রু"}, {"make", "মাকে"}, {"rate", "রাতে"}, {"more", "মরে"}, {"kobita", "কবিতা"}, {"pulTi", "পুল্টি"}, {"pulti", "পুলটি"}, {"GitHub", "গিটহাব"}, {"balti", "বালতি"}, {"ulTa", "উল্টা"}, {"koThin", "কঠিন"}, {"biShoy", "বিষয়"}, {"kOI", "কৈ"}, {"bOU", "বৌ"}, {"Ora", "ওরা"}, {"Tar", "তার"},
                {"suggestion", "সাজেশন"}, {"social", "সোশ্যাল"}, {"status", "স্ট্যাটাস"}, {"agey", "আগে"}, {"hotey", "হতে"}, {"baad", "বাদ"}, {"aro", "আরো"}, {"kokhono", "কখনো"}, {"emonki", "এমনকি"}, {"mehman", "মেহমান"}, {"lokjon", "লোকজন"}, {"shondhay", "সন্ধ্যায়"}, {"sobbho", "সভ্য"}, {"sahajjo", "সাহায্য"}, {"o", "ও"}, {"AI", "AI"}, {"Ta", "টা"}, {"Tumi", "তুমি"}, {"tal", "তাল"}, {"he", "হে"}, {"ar", "আর"}, {"kokhon", "কখন"}, {"hoya", "হওয়া"}, {"songram", "সংগ্রাম"}, {"songothon", "সংগঠন"}, {"bongobondhu", "বঙ্গবন্ধু"}, {"gonga", "গঙ্গা"}, {"shiksha", "শিক্ষা"}, {"poriksha", "পরীক্ষা"}, {"bebohar", "ব্যবহার"}, {"bepar", "ব্যাপার"}, {"byabohar", "ব্যবহার"}, {"shojjo", "সহ্য"}, {"songrokkhon", "সংরক্ষণ"}, {"bangali", "বাঙালি"}, {"uttor", "উত্তর"}, {"juddho", "যুদ্ধ"}, {"bidda", "বিদ্যা"}, {"sobbhota", "সভ্যতা"}, {"mukkho", "মুখ্য"}, {"obbhas", "অভ্যাস"}, {"songkha", "সংখ্যা"}, {"icche", "ইচ্ছে"}, {"buddhi", "বুদ্ধি"}, {"dabbik", "দাব্যিক"}, {"dhakka", "ধাক্কা"},
                {"sundr", "সুন্দর"}, {"bangladsh", "বাংলাদেশ"}, {"prithbi", "পৃথিবী"}, {"dhonnbad", "ধন্যবাদ"}, {"shadhinota", "স্বাধীনতা"}, {"porikha", "পরীক্ষা"},
                {"shobder", "শব্দের"}, {"boier", "বইয়ের"}, {"maer", "মায়ের"}, {"shobdo", "শব্দ"}, {"shobai", "সবাই"}, {"shobar", "সবার"}, {"bondhuder", "বন্ধুদের"}, {"rakib", "রাকিব"}, {"tisha", "তিশা"},
                {"amra", "আমরা"}, {"kosto", "কষ্ট"}, {"tomar", "তোমার"}, {"manush", "মানুষ"}, {"dhonnobad", "ধন্যবাদ"},
                {"jante", "জানতে"}, {"apni", "আপনি"}, {"ekta", "একটা"}, {"kormo", "কর্ম"}, {"prithibi", "পৃথিবী"},
                {"shomoy", "সময়"}, {"jonno", "জন্য"}, {"karon", "কারণ"}, {"valo", "ভালো"}, {"bhalobasi", "ভালোবাসি"},
                {"sadhin", "স্বাধীন"}, {"bisshas", "বিশ্বাস"}, {"bristi", "বৃষ্টি"}, {"kon", "কোন"}, {"cholo", "চলো"},
                {"manushke", "মানুষকে"}, {"deshgulo", "দেশগুলো"}, {"bondhuder", "বন্ধুদের"}, {"korechi", "করেছি"}, {"korbo", "করব"},
                {"ghumacchi", "ঘুমাচ্ছি"}, {"dariye", "দাঁড়িয়ে"}, {"hothat", "হঠাৎ"}, {"songe", "সঙ্গে"}, {"dhaka", "ঢাকা"},
                {"bangladesh", "বাংলাদেশ"}, {"kemon", "কেমন"}, {"acho", "আছ"}, {"ami,", "আমি,"}, {"bhalo.", "ভালো।"},
                {"xyzq", Phonetic.Convert("xyzq")}, {"sokale", "সকালে"}, {"bolte", "বলতে"}, {"shikkha", "শিক্ষা"},
            };
            for (int i = 0; i < smart.GetLength(0); i++)
            {
                var o = new FakeOut(); var c = new Composer(dict, o);
                Eq("smart " + smart[i, 0], TypeAll(c, o, smart[i, 0]), Phonetic.Norm(smart[i, 1]));
            }

            // composer behaviour
            {
                var o = new FakeOut(); var c = new Composer(dict, o);
                Eq("sentence", TypeAll(c, o, "ami tomake bhalobasi."), Phonetic.Norm("আমি তোমাকে ভালোবাসি।"));
                o = new FakeOut(); c = new Composer(dict, o);
                Eq("backspace", TypeAll(c, o, "amix\b\b\bpni"), "আপনি");
                o = new FakeOut(); c = new Composer(dict, o);
                Eq("escape", TypeAll(c, o, "hello\x1b ami"), "hello আমি");
                o = new FakeOut(); c = new Composer(dict, o);
                Eq("plain mode", TypeAll(Plain(c), o, "amra"), "আম্রা");
                // Tab picks the next suggestion and it is remembered next time
                string tmp = Path.Combine(Path.GetTempPath(), "kuasha-test-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tmp);
                File.Copy(Path.Combine(dir, "words.txt"), Path.Combine(tmp, "words.txt"));
                var d2 = new WordDict(); d2.Load(tmp);
                o = new FakeOut(); c = new Composer(d2, o);
                string first = TypeAll(c, o, "kono\t");
                o = new FakeOut(); c = new Composer(d2, o);
                Eq("learned pick", TypeAll(c, o, "kono"), first);
                log.AppendLine("kono + Tab -> " + first);
                System.Threading.Thread.Sleep(200);
                try { Directory.Delete(tmp, true); } catch { }
            }

            // speed: full pipeline per keystroke
            {
                var o = new FakeOut(); var c = new Composer(dict, o);
                string text = "ami tomake onek bhalobasi ebong bangladesh amar prio desh kintu somossa onek ";
                int keys = 0; sw = Stopwatch.StartNew();
                for (int r = 0; r < 200; r++) { o.Text.Length = 0; foreach (char ch in text) { if (ch == ' ') c.Commit(); else c.TypeChar(ch); keys++; } }
                sw.Stop();
                log.AppendLine("speed: " + (sw.Elapsed.TotalMilliseconds * 1000.0 / keys).ToString("0.0") + " microseconds per keystroke (" + keys + " keys)");
            }

            // show a few suggestion lists
            foreach (string r in new[] { "kono", "bol", "kosto", "shobder", "shobe", "kajer", "boier", "sundr", "porikha", "shomossa", "obosso", "sahitto", "rakib", "bishoy", "onek", "kotha", "manus", "Kabbik", "dabbik", "dhakka", "bidda", "sobbo", "bangl", "shundo", "tara", "rana", "koro" })
            {
                CandSet s = dict.Build(r, true);
                log.AppendLine(r + " => " + string.Join(" | ", s.Full.ToArray()));
            }

            { string t9 = Path.Combine(Path.GetTempPath(), "kuasha-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(t9);
              File.Copy(Path.Combine(dir, "words.txt"), Path.Combine(t9, "words.txt")); var d9 = new WordDict(); d9.Load(t9); CandSet s9 = d9.Build("shobder", true); log.AppendLine("fresh shobder => " + string.Join(" | ", s9.Full.ToArray()));
              Eq("exact stem first", s9.Full[0], Phonetic.Norm("শব্দের")); d9.Touch("সব"); s9 = d9.Build("shobder", true); Eq("topic memory", s9.Full[0], Phonetic.Norm("সবদের")); }
            // ---- Bijoy <-> Unicode ----
            string[,] bj = {
                {"Avwg evsjvq Mvb MvB", "আমি বাংলায় গান গাই"}, {"evsjv‡`k", "বাংলাদেশ"}, {"wk¶v", "শিক্ষা"}, {"cÖ_g", "প্রথম"}, {"we`¨vjq", "বিদ্যালয়"},
                {"ag©", "ধর্ম"}, {"my›`i", "সুন্দর"}, {"B”Qv", "ইচ্ছা"}, {"Avjøvn", "আল্লাহ"}, {"iv¯Ív", "রাস্তা"}, {"kvwšÍ", "শান্তি"}, {"¯^vaxb", "স্বাধীন"},
                {"m¤§vb", "সম্মান"}, {"cÖkœ", "প্রশ্ন"}, {"eÜz", "বন্ধু"}, {"†Kv_vq", "কোথায়"}, {"†gŠwjK", "মৌলিক"}, {"KZ©v", "কর্তা"}, {"wK¬wbK", "ক্লিনিক"},
                {"P›`ª", "চন্দ্র"}, {"ïiæ", "শুরু"}, {"ü`q", "হৃদয়"}, {"Pvu`", "চাঁদ"}, {"m¤úK©", "সম্পর্ক"}, {"¯‹zj", "স্কুল"}, {"MÖš’", "গ্রন্থ"}, {"12 UvKv|", "১২ টাকা।"},
            };
            for (int i = 0; i < bj.GetLength(0); i++) Eq("bijoy->unicode " + bj[i, 0], Bijoy.ToUnicode(bj[i, 0]), Phonetic.Norm(bj[i, 1]));
            string[,] ub = {
                {"আমি বাংলায় গান গাই", "Avwg evsjvq Mvb MvB"}, {"বাংলাদেশ", "evsjv‡`k"}, {"শিক্ষা", "wk¶v"}, {"প্রথম", "cÖ_g"}, {"বিদ্যালয়", "we`¨vjq"}, {"ধর্ম", "ag©"},
                {"সুন্দর", "my›`i"}, {"ইচ্ছা", "B”Qv"}, {"রাস্তা", "iv¯Ív"}, {"শান্তি", "kvwšÍ"}, {"স্বাধীন", "¯^vaxb"}, {"সম্মান", "m¤§vb"}, {"প্রশ্ন", "cÖkœ"},
                {"কোথায়", "†Kv_vq"}, {"কর্তা", "KZ©v"}, {"চন্দ্র", "P›`ª"}, {"শুরু", "ïiæ"}, {"হৃদয়", "ü`q"}, {"সম্পর্ক", "m¤úK©"}, {"আল্লাহ", "Avjøvn"},
            };
            for (int i = 0; i < ub.GetLength(0); i++) Eq("unicode->bijoy " + ub[i, 0], Bijoy.ToBijoy(ub[i, 0]), ub[i, 1]);
            {
                // every dictionary word must survive Unicode -> Bijoy -> Unicode
                int bad = 0, total = 0; var shown = new StringBuilder();
                foreach (string raw in File.ReadAllLines(Path.Combine(dir, "words.txt"), Encoding.UTF8))
                {
                    if (raw.StartsWith("#") || raw.StartsWith("@")) continue;
                    foreach (string w0 in raw.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string w = Phonetic.Norm(w0.Trim('\uFEFF')); total++;
                        string back = Bijoy.ToUnicode(Bijoy.ToBijoy(w));
                        if (back != w) { bad++; if (bad <= 12) shown.Append(w + " -> " + Bijoy.ToBijoy(w) + " -> " + back + "; "); }
                    }
                }
                log.AppendLine("bijoy round trip: " + (total - bad) + " of " + total + " words. " + shown);
                Eq("bijoy round trip", bad.ToString(), "0");
            }

            // ---- AI plumbing (no network) ----
            {
                AiResult r;
                Eq("replies split", string.Join("|", Prompts.SplitReplies("ঠিক আছে।\n###\nদুঃখিত, পারব না।\n###\nকখন?").ToArray()), "ঠিক আছে।|দুঃখিত, পারব না।|কখন?");
                r = Speech.ReadReply("{\"id\":\"x\",\"outputs\":[{\"type\":\"thought\"},{\"type\":\"text\",\"text\":\"আমি বাংলায় কথা বলি।\"}]}");
                Eq("speech reply", r.Ok ? r.Text : r.Error, "আমি বাংলায় কথা বলি।");
                Eq("gemini text body", Json.Get(((object[])Json.Get(Json.Parse(Speech.BuildTextBody("m", "sys", "আমি")), "input"))[0], "text") as string, "sys\n\nআমি");
                r = Speech.ReadReply("{\"id\":\"x\",\"status\":\"completed\",\"steps\":[{\"signature\":\"abc\",\"type\":\"thought\"},{\"content\":[{\"text\":\"আমি যাব না।\",\"type\":\"text\"}],\"type\":\"model_output\"}],\"model\":\"m\"}");
                Eq("gemini real reply shape", r.Ok ? r.Text : r.Error, "আমি যাব না।");
                Eq("speech body", Json.Get(Json.Parse(Speech.BuildBody("m", new byte[] { 1, 2, 3 })), "model") as string, "m");
                string enc = Secret.Protect("test-value-123");
                Eq("secret round trip", Secret.Reveal(enc), "test-value-123");
                Eq("secret is not plain", enc.Contains("test-value") ? "plain" : "hidden", "hidden");
            }

            if (File.Exists(Path.Combine(dir, "words-big.txt")))
            {
                // words that only the big list knows
                string[] eng = { "board", "Board", "school", "schoole", "computer", "phone", "office", "officer", "doctor", "keyboard", "meeting", "boarder", "boat", "street", "back", "tree", "road", "kar", "kal", "man", "amar", "tomar", "more", "like", "team", "time" };
                foreach (string pr in eng) log.AppendLine("eng " + pr + " => " + string.Join(" | ", dict.Build(pr, true).Full.ToArray()));
                string[] ri = { "ridoy", "ridoyer", "hridoy", "hridoyer", "ridoye", "ridoyhin", "rin", "ritu", "rishi", "amrito", "sristi", "dristi", "bristi", "kripa", "prithibi", "rid", "rini", "rikto", "rong", "rasta", "ridoybidarok" };
                foreach (string pr in ri) log.AppendLine("ri " + pr + " => " + string.Join(" | ", dict.Build(pr, true).Full.ToArray()));
                Eq("ridoy", dict.Build("ridoy", true).Full[0], Phonetic.Norm("হৃদয়"));
                Eq("ridoyer", dict.Build("ridoyer", true).Full[0], Phonetic.Norm("হৃদয়ের"));
                Eq("rasta stays", dict.Build("rasta", true).Full[0], "রাস্তা");
                string[] intent = { "ora", "oke", "or", "oder", "okhane", "ase", "ashe", "kisu", "korsi", "korchi", "silo", "bosor", "posondo", "taka", "lok", "bor", "koro", "bolo", "keno", "kono", "durbol", "surjo", "purbo", "chinho", "ridoyer", "to", "asa", "hosse", "hocche", "jacchi", "jassi", "valo", "bhalobasha" };
                foreach (string pr in intent) log.AppendLine("intent " + pr + " => " + string.Join(" | ", dict.Build(pr, true).Full.ToArray()));
                Eq("ora", dict.Build("ora", true).Full[0], "ওরা");
                Eq("kisu", dict.Build("kisu", true).Full[0], "কিছু");
                Eq("taka", dict.Build("taka", true).Full[0], "টাকা");
                Eq("durbol", dict.Build("durbol", true).Full[0], "দুর্বল");
                Eq("keno", dict.Build("keno", true).Full[0], "কেন");
                Eq("ashe", dict.Build("ashe", true).Full[0], "আসে");
                Eq("ase", dict.Build("ase", true).Full[0], "আছে");
                string[] gaps = { "amrito", "omrito", "sriti", "smriti", "shoron", "bissoy", "bismoy", "lokkhi", "grissho", "smart", "ami", "amar", "onek", "anek", "obostha", "abostha", "ojana", "adhunik", "ottachar", "attachar" };
                foreach (string pr in gaps) log.AppendLine("gap " + pr + " => " + string.Join(" | ", dict.Build(pr, true).Full.ToArray()));
                Eq("amrito", dict.Build("amrito", true).Full[0], "অমৃত");
                Eq("sriti", dict.Build("sriti", true).Full[0], "স্মৃতি");
                Eq("ami stays", dict.Build("ami", true).Full[0], "আমি");
                {
                    // context memory: the same typed word can mean two things after two different words
                    string t7 = Path.Combine(Path.GetTempPath(), "kuasha-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(t7);
                    File.Copy(Path.Combine(dir, "words.txt"), Path.Combine(t7, "words.txt")); File.Copy(Path.Combine(dir, "words-big.txt"), Path.Combine(t7, "words-big.txt"));
                    var d7 = new WordDict(); d7.Load(t7);
                    d7.Learn("ase", "আসে", "বাড়ি"); d7.Learn("ase", "আছে", "কেমন");
                    d7.Prev = "বাড়ি"; Eq("context bari ase", d7.Build("ase", true).Full[0], "আসে");
                    d7.Prev = "কেমন"; Eq("context kemon ase", d7.Build("ase", true).Full[0], "আছে");
                    d7.Prev = "সে"; Eq("context other ase", d7.Build("ase", true).Full[0], "আছে");
                    System.Threading.Thread.Sleep(400);
                    var d8 = new WordDict(); d8.Load(t7); d8.Prev = "বাড়ি";
                    Eq("context survives restart", d8.Build("ase", true).Full[0], "আসে");
                    try { Directory.Delete(t7, true); } catch { }
                }
                Eq("shift o", Phonetic.Convert("O"), "ো"); Eq("shift e", Phonetic.Convert("E"), "ে"); Eq("shift ou", Phonetic.Convert("OU"), "ৌ");
                Eq("shift a", Phonetic.Convert("A"), "া"); Eq("shift oi", Phonetic.Convert("OI"), "ৈ"); Eq("shift i", Phonetic.Convert("I"), "ি"); Eq("shift u", Phonetic.Convert("U"), "ু"); Eq("kI", Phonetic.Convert("kI"), "কী"); Eq("kU", Phonetic.Convert("kU"), "কূ");
                Eq("shift i alone", dict.Build("I", true).Full[0], "ি"); Eq("shift u alone", dict.Build("U", true).Full[0], "ু");
                Eq("avro caps in a word", Phonetic.Convert("khaOa"), "খাও\u09DFা"); Eq("avro Ora", Phonetic.Convert("Ora"), "ওরা"); Eq("avro Id", Phonetic.Convert("Id"), "ঈদ"); Eq("avro OUShodh", Phonetic.Convert("OUShodh"), "ঔষধ"); Eq("solo O", Phonetic.Convert("O"), "ো"); Eq("solo OI", Phonetic.Convert("OI"), "ৈ"); Eq("solo I", Phonetic.Convert("I"), "ি"); Eq("avro kI", Phonetic.Convert("kI"), "কী"); Eq("avro jNG", Phonetic.Convert("jNGan"), "জ্ঞান"); Eq("avro kSh", Phonetic.Convert("kShoma"), "ক্ষমা"); Eq("avro NGc", Phonetic.Convert("oNGcol"), "অঞ্চল"); Eq("avro rri", Phonetic.Convert("krriShok"), "কৃষক"); Eq("avro w", Phonetic.Convert("bishwo"), "বিশ্ব"); Eq("kar after cons", Phonetic.Convert("kO"), "কো"); Eq("kE", Phonetic.Convert("kE"), "কে");
                Eq("full o", Phonetic.Convert("OO"), "ও"); Eq("full oi", Phonetic.Convert("OOI"), "ঐ"); Eq("full ou", Phonetic.Convert("OOU"), "ঔ"); Eq("long i sign", Phonetic.Convert("II"), "ী"); Eq("long u sign", Phonetic.Convert("UU"), "ূ"); Eq("full ii", Phonetic.Convert("III"), "ঈ"); Eq("full uu", Phonetic.Convert("UUU"), "ঊ");
                Eq("kII", Phonetic.Convert("kII"), "কী"); Eq("II alone", dict.Build("II", true).Full[0], "ী"); Eq("UU alone", dict.Build("UU", true).Full[0], "ূ"); Eq("eid", dict.Build("eid", true).Full[0], "ঈদ");
                Eq("capital Ami", dict.Build("Ami", true).Full[0], "আমি"); Eq("capital Ekta", dict.Build("Ekta", true).Full[0], "একটা");
                Eq("capital Ora", dict.Build("Ora", true).Full[0], "ওরা"); Eq("capital Id", dict.Build("Id", true).Full[0], "ঈদ");
                Eq("capital Amar.", dict.Build("Amar.", true).Full[0], "আমার।");
                Eq("kar alone stays", dict.Build("O", true).Full[0], "ো"); Eq("kar alone stays 2", dict.Build("E", true).Full[0], "ে");
                if (dict.PairCount > 0)
                {
                    string[,] ctx = { {"কেমন","ase"}, {"বাড়ি","ase"}, {"ফিরে","ase"}, {"বই","pore"}, {"তার","pore"}, {"একটু","pore"}, {"আমি","kor"}, {"তুমি","koro"}, {"কি","korso"}, {"কে","ase"}, {"কোথায়","ase"}, {"মনে","pore"}, {"ভাত","khai"}, {"আমার","kase"}, {"সব","kisu"}, {"এখানে","aso"}, {"চলে","aso"}, {"কখন","asbe"}, {"কাজ","sara"}, {"তাকে","sara"} };
                    for (int i = 0; i < ctx.GetLength(0); i++) { dict.Prev = Phonetic.Norm(ctx[i, 0]); log.AppendLine("ctx " + ctx[i, 0] + " + " + ctx[i, 1] + " => " + string.Join(" | ", dict.Build(ctx[i, 1], true).Full.ToArray())); }
                    dict.Prev = "ফিরে"; Eq("ctx fire ase", dict.Build("ase", true).Full[0], "আসে");
                    dict.Prev = "কেমন"; Eq("ctx kemon ase", dict.Build("ase", true).Full[0], "আছে");
                    dict.Prev = "আমি"; Eq("ctx ami kor", dict.Build("kor", true).Full[0], "কর");
                    dict.Prev = null;
                }
                Eq("english board", dict.Build("board", true).Full[0], "বোর্ড");
                Eq("english school", dict.Build("school", true).Full[0], "স্কুল");
                Eq("english computer", dict.Build("computer", true).Full[0], "কম্পিউটার");
                Eq("bangla wins amar", dict.Build("amar", true).Full[0], "আমার");
                string[] probe = { "ovinetri", "tapmatra", "siddhante", "orthopurno", "bibaho", "protisruti", "odhikar", "shongbad", "porikolpona", "obhiggota", "shorkar", "tisha", "razib", "nusrat", "kon", "karon", "valo", "bari", "shadhinotar", "bishshobiddaloy", "onusthan", "proshno", "uttor", "jonmodin", "hashpatal", "daktar" };
                foreach (string pr in probe) log.AppendLine("big " + pr + " => " + string.Join(" | ", dict.Build(pr, true).Full.ToArray()));
            }
            log.AppendLine("PASS " + pass + "  FAIL " + fail);
            File.WriteAllText(Path.Combine(dir, "test-results.txt"), log.ToString(), Encoding.UTF8);
            return fail == 0 ? 0 : 1;
        }

        static Composer Plain(Composer c) { c.Smart = false; return c; }
    }
}
