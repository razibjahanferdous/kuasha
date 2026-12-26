using System;
using System.Collections.Generic;
using System.Text;

namespace Kuasha
{
    /// <summary>Roman -> Bangla phonetic conversion (Avro-style key rules).</summary>
    public static class Phonetic
    {
        enum Prev { None, Cons, Vowel, Other }
        enum Kind { Cons, Vowel, Special }
        class Tok { public Kind kind; public string a; public string b; }

        static readonly Dictionary<string, Tok> T = new Dictionary<string, Tok>(StringComparer.Ordinal);
        static readonly HashSet<int> Pairs = new HashSet<int>();
        static readonly Dictionary<char, string> KM = new Dictionary<char, string>();
        const int MaxTok = 4;
        public static bool DariOnDot = true, BanglaDigits = true;
        const string CaseKeep = "oiudgjnrstyzae";

        const char HAS = '\u09CD';
        const string YY = "\u09DF";   // য় (precomposed)

        static bool ForceKar(string k)
        {
            return k == "A" || k == "I" || k == "E" || k == "U" || k == "O" || k == "OI" || k == "OU";
        }

        public static string Norm(string s)
        {
            return s.Replace("\u09A1\u09BC", "\u09DC").Replace("\u09A2\u09BC", "\u09DD").Replace("\u09AF\u09BC", "\u09DF");
        }

        static void C(string r, string b) { T[r] = new Tok { kind = Kind.Cons, a = Norm(b) }; }
        static void V(string r, string ind, string kar) { T[r] = new Tok { kind = Kind.Vowel, a = ind, b = kar }; }
        static void S(string r) { T[r] = new Tok { kind = Kind.Special }; }
        static void P(string first, string seconds)
        {
            first = Norm(first);
            foreach (char c in seconds) if (c != ' ') Pairs.Add((first[0] << 16) | c);
        }
        static void K(string chars, string key)
        {
            foreach (char c in Norm(chars)) if (c != ' ') KM[c] = key;
        }

        static Phonetic()
        {
            // consonants
            C("k", "ক"); C("q", "ক"); C("kh", "খ"); C("kkh", "ক্ষ"); C("g", "গ"); C("G", "গ"); C("gh", "ঘ"); C("gg", "জ্ঞ");
            C("Ng", "ঙ"); C("NG", "ঞ"); C("ngg", "ঙ্গ"); C("nggh", "ঙ্ঘ"); C("ngk", "ঙ্ক"); C("ngkh", "ঙ্খ");
            C("c", "চ"); C("ch", "ছ"); C("j", "জ"); C("J", "জ"); C("jh", "ঝ");
            C("T", "ট"); C("Th", "ঠ"); C("D", "ড"); C("Dh", "ঢ"); C("N", "ণ");
            C("t", "ত"); C("th", "থ"); C("d", "দ"); C("dh", "ধ"); C("n", "ন");
            C("p", "প"); C("ph", "ফ"); C("f", "ফ"); C("b", "ব"); C("bh", "ভ"); C("v", "ভ"); C("m", "ম");
            C("z", "য"); C("l", "ল"); C("sh", "শ"); C("S", "শ"); C("Sh", "ষ"); C("s", "স"); C("h", "হ");
            C("R", "\u09DC"); C("Rh", "\u09DD"); C("Y", "\u09DF"); C("t``", "ৎ");
            S("r"); S("rr"); S("y"); S("Z"); S("w"); S("x"); S("ng");
            // vowels: independent, dependent (kar)
            V("o", "অ", ""); V("a", "আ", "া"); V("i", "ই", "ি"); V("I", "ঈ", "ী"); V("ee", "ঈ", "ী");
            V("u", "উ", "ু"); V("oo", "উ", "ু"); V("U", "ঊ", "ূ"); V("rri", "ঋ", "ৃ"); V("e", "এ", "ে");
            V("OI", "ঐ", "ৈ"); V("O", "ও", "ো"); V("OU", "ঔ", "ৌ");
            // Shift + a vowel always gives the sign (kar), wherever it is typed; the doubled capital gives the full letter
            V("A", "আ", "া"); V("E", "এ", "ে");
            V("OO", "ও", "ো"); V("II", "ঈ", "ী"); V("UU", "ঊ", "ূ"); V("EE", "এ", "ে"); V("AA", "আ", "া"); V("OOI", "ঐ", "ৈ"); V("OOU", "ঔ", "ৌ"); V("III", "ঈ", "ী"); V("UUU", "ঊ", "ূ"); V("aZ", "অ্যা", "্যা");

            // valid conjuncts (first consonant -> allowed second consonants)
            P("ক", "ক ট ত ম ল ষ স"); P("গ", "ণ ধ ন ম ল"); P("ঘ", "ন"); P("ঙ", "ক খ গ ঘ ম");
            P("চ", "চ ছ ঞ"); P("জ", "জ ঝ ঞ"); P("ঞ", "চ ছ জ ঝ"); P("ট", "ট"); P("ড", "ড");
            P("ণ", "ট ঠ ড ঢ ণ ম"); P("ত", "ত থ ন ম"); P("দ", "গ ঘ দ ধ ব ভ ম"); P("ধ", "ন ম");
            P("ন", "ট ঠ ড ত থ দ ধ ন ম স"); P("প", "ট ত ন প ল স"); P("ফ", "ল ট"); P("ব", "জ দ ধ ব ল");
            P("ভ", "ল"); P("ম", "ন প ফ ব ভ ম ল"); P("ল", "ক গ ট ড প ফ ব ম ল"); P("শ", "চ ছ ন ম ল");
            P("ষ", "ক ট ঠ ণ প ফ ম"); P("স", "ক খ ট ত থ ন প ফ ম ল"); P("হ", "ণ ন ম ল"); P("\u09DC", "গ");

            // fuzzy sound keys (used to match typed words against the dictionary)
            K("ক", "k"); K("খ", "K"); K("গ", "g"); K("ঘ", "G"); K("ঙ ং", "N"); K("চ ছ", "c"); K("জ য", "j"); K("ঝ", "J");
            K("ঞ ণ ন", "n"); K("ট ত ৎ", "t"); K("ঠ থ", "T"); K("ড দ", "d"); K("ঢ ধ", "D"); K("প", "p"); K("ফ", "f");
            K("ব", "b"); K("ভ", "v"); K("ম", "m"); K("র \u09DC \u09DD", "r"); K("ল", "l"); K("শ ষ স", "s"); K("হ", "h");
            K("\u09DF", "y"); K("অ", "o"); K("আ া", "a"); K("ই ঈ ৈ", "I"); K("ঐ", "oI"); K("ি ী", "i"); K("উ ঊ ৌ", "U"); K("ঔ", "oU"); K("ু ূ", "u");
            K("ঋ ৃ", "ri"); K("এ", "E"); K("ে", "e"); K("ও", "o"); K("ো", ""); K("ঁ ঃ \u200C \u200D \u09BC", "");
        }

        /// <summary>Shift + vowel typed by itself (O, OI, I, II) gives the bare sign. Inside a word the capitals follow Avro: Ora = ওরা, Id = ঈদ, khaOya = খাওয়া.</summary>
        static bool SoloCaps(string s, int i)
        {
            int a = i, b = i;
            while (a > 0 && IsLetter(s[a - 1])) a--;
            while (b < s.Length && IsLetter(s[b])) b++;
            for (int k = a; k < b; k++) if ("AEIOU".IndexOf(s[k]) < 0) return false;
            return true;
        }

        static bool IsLetter(char c) { return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'); }
        static bool IsDigit(char c) { return c >= '0' && c <= '9'; }
        static bool IsVowelLetter(char c) { return "aeiouAEIOU".IndexOf(c) >= 0; }

        static string Normalize(string s)
        {
            char[] a = null;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= 'A' && c <= 'Z' && CaseKeep.IndexOf((char)(c + 32)) < 0)
                {
                    if (a == null) a = s.ToCharArray();
                    a[i] = (char)(c + 32);
                }
            }
            return a == null ? s : new string(a);
        }

        public static string Convert(string input)
        {
            string s = Normalize(input);
            int n = s.Length;
            var sb = new StringBuilder(n * 2 + 4);
            Prev prev = Prev.None; char last = '\0'; bool noRa = false; string prevTok = "";
            int i = 0;
            while (i < n)
            {
                char c = s[i];
                if (IsDigit(c)) { sb.Append(BanglaDigits ? (char)(0x09E6 + (c - '0')) : c); prev = Prev.None; i++; continue; }
                if (c == '.' && !DariOnDot) { sb.Append('.'); prev = Prev.None; i++; continue; }
                if (c == '.')
                {
                    int j = i; while (j < n && s[j] == '.') j++;
                    int run = j - i;
                    if (run == 1)
                    {
                        bool dl = i > 0 && IsDigit(s[i - 1]), dr = i + 1 < n && IsDigit(s[i + 1]);
                        sb.Append(dl && dr ? '.' : '\u0964');
                    }
                    else if (run == 2) sb.Append('.');
                    else sb.Append('.', run);
                    prev = Prev.None; i = j; continue;
                }
                if (c == ',')
                {
                    if (prev == Prev.Cons && i + 1 < n && s[i + 1] == ',') { sb.Append(HAS).Append('\u200C'); prev = Prev.Other; i += 2; }
                    else { sb.Append(','); prev = Prev.None; i++; }
                    continue;
                }
                if (c == ':')
                {
                    if (prev != Prev.None && i + 1 < n && IsLetter(s[i + 1])) { sb.Append('\u0983'); prev = Prev.Other; }
                    else { sb.Append(':'); prev = Prev.None; }
                    i++; continue;
                }
                if (c == '^') { sb.Append('\u0981'); prev = Prev.Other; i++; continue; }
                if (c == '$') { sb.Append('\u09F3'); prev = Prev.None; i++; continue; }
                if (c == '`') { prev = Prev.None; prevTok = ""; i++; continue; }
                if (!IsLetter(c)) { sb.Append(c); prev = Prev.None; i++; continue; }

                Tok t = null; string key = null;
                for (int len = Math.Min(MaxTok, n - i); len >= 1; len--)
                {
                    key = s.Substring(i, len);
                    if (T.TryGetValue(key, out t)) break;
                    t = null;
                }
                if (t == null) { sb.Append(c); prev = Prev.None; i++; continue; }
                int next = i + key.Length;
                char nc = next < n ? s[next] : '\0';

                if (t.kind == Kind.Vowel)
                {
                    if (key == "o")
                    {
                        if (prev == Prev.Cons) { }
                        else if (prev == Prev.Vowel) sb.Append(prevTok == "o" ? "অ" : "ও");
                        else sb.Append("অ");
                    }
                    else if (key == "a")
                    {
                        if (prev == Prev.Cons) sb.Append("া");
                        else if (prev == Prev.Vowel && prevTok != "a") sb.Append(YY).Append("া");
                        else sb.Append("আ");
                    }
                    else if (key == "I" && prev != Prev.Cons && SoloCaps(s, i)) sb.Append("ি");      // Shift+i on its own: the short sign
                    else if (key == "U" && prev != Prev.Cons && SoloCaps(s, i)) sb.Append("ু");
                    else if (key == "II" && prev != Prev.Cons && SoloCaps(s, i)) sb.Append("ী");     // twice: the long sign on its own
                    else if (key == "UU" && prev != Prev.Cons && SoloCaps(s, i)) sb.Append("ূ");
                    else sb.Append(prev == Prev.Cons || (ForceKar(key) && SoloCaps(s, i)) ? t.b : t.a);
                    prev = Prev.Vowel; prevTok = key;
                }
                else if (t.kind == Kind.Cons)
                {
                    if (key == "t``") { sb.Append(t.a); prev = Prev.Other; }
                    else { AppendCons(sb, t.a, prev, last); prev = Prev.Cons; last = t.a[t.a.Length - 1]; noRa = (key == "Y"); }
                    prevTok = key;
                }
                else
                {
                    switch (key)
                    {
                        case "r":
                            if (prev == Prev.Cons && !noRa) sb.Append(HAS).Append('র'); else sb.Append('র');
                            prev = Prev.Cons; last = 'র'; noRa = true; break;
                        case "rr":
                            if (prev != Prev.Cons && IsLetter(nc) && !IsVowelLetter(nc) && "ryYwxZ".IndexOf(nc) < 0)
                            { sb.Append('র').Append(HAS); prev = Prev.Other; }
                            else
                            {
                                if (prev == Prev.Cons && !noRa) sb.Append(HAS);
                                sb.Append("রর"); prev = Prev.Cons; last = 'র'; noRa = true;
                            }
                            break;
                        case "y":
                            if (prev == Prev.Cons) { sb.Append(HAS).Append('য'); last = 'য'; }
                            else { if (prev == Prev.None) sb.Append('ই'); sb.Append(YY); last = '\u09DF'; }
                            prev = Prev.Cons; noRa = true; break;
                        case "Z":
                            if (prev == Prev.Cons && last == 'র' && sb.Length > 0 && sb[sb.Length - 1] == 'র'
                                && (sb.Length < 2 || sb[sb.Length - 2] != HAS)) sb.Append('\u200D');
                            sb.Append(HAS).Append('য'); prev = Prev.Cons; last = 'য'; noRa = true; break;
                        case "w":
                            if (prev == Prev.Cons) { sb.Append(HAS).Append('ব'); last = 'ব'; noRa = true; }
                            else if (IsVowelLetter(nc)) { sb.Append('ও').Append(YY); prev = Prev.Cons; last = '\u09DF'; noRa = true; }
                            else { sb.Append('ও'); prev = Prev.Vowel; key = "O"; }
                            break;
                        case "x":
                            if (prev == Prev.None) sb.Append('এ');
                            AppendCons(sb, "ক্স", prev, last); prev = Prev.Cons; last = 'স'; noRa = true; break;
                        case "ng":
                            if (IsVowelLetter(nc)) { sb.Append('ঙ'); prev = Prev.Cons; last = 'ঙ'; noRa = true; }
                            else { sb.Append('ং'); prev = Prev.Other; }
                            break;
                    }
                    prevTok = key;
                }
                i = next;
            }
            return sb.ToString();
        }

        static void AppendCons(StringBuilder sb, string b, Prev prev, char last)
        {
            if (prev == Prev.Cons && sb.Length > 0)
            {
                char f = b[0];
                if (last == 'ন' && sb[sb.Length - 1] == 'ন' && "চছজঝ".IndexOf(f) >= 0) { sb[sb.Length - 1] = 'ঞ'; sb.Append(HAS); }
                else if (last == 'ন' && sb[sb.Length - 1] == 'ন' && "কখ".IndexOf(f) >= 0) { sb[sb.Length - 1] = 'ঙ'; sb.Append(HAS); }
                else if (Pairs.Contains((last << 16) | f)) sb.Append(HAS);
            }
            sb.Append(b);
        }

        /// <summary>Sound key of a Bangla word: words that sound alike share a key.</summary>
        public static string Key(string w) { return Key(w, false); }

        /// <summary>tight = keep doubled sounds apart, so সত্য (shotto) and শত (shoto) get different keys.</summary>
        public static string Key(string w, bool tight)
        {
            var sb = new StringBuilder(w.Length + 2);
            for (int i = 0; i < w.Length; i++)
            {
                char c = w[i];
                char nx = i + 1 < w.Length ? w[i + 1] : '\0';
                char nx2 = i + 2 < w.Length ? w[i + 2] : '\0';
                string k;
                if (nx == HAS && c == 'ক' && nx2 == 'ষ') { k = "K"; i += 2; }
                else if (nx == HAS && c == 'জ' && nx2 == 'ঞ') { k = "g"; i += 2; }
                else if (nx == HAS && c == 'ঙ' && nx2 == 'গ') { k = "N"; i += 2; }
                else if (nx == HAS && c == 'হ' && (nx2 == 'ন' || nx2 == 'ণ')) { k = "nh"; i += 2; }      // চিহ্ন is said chinho
                else if (nx == HAS && c == 'হ' && nx2 == 'ম') { k = "mh"; i += 2; }
                else if (c == 'ং' && nx == 'গ') { k = "N"; i += 1; }                                     // সংগ্রহ is typed songroho: one g
                else if (i > 0 && nx == HAS && c == 'হ' && nx2 == 'য') { k = "j"; i += 2; }               // সহ্য is said shojjho
                else if (nx == HAS && c == 'জ' && nx2 == 'ঝ') { k = "j"; i += 2; }
                else if (c == HAS)
                {
                    char p = i > 0 ? w[i - 1] : '\0';
                    bool dbl = false;
                    if (p == 'র' && !(i >= 2 && w[i - 2] == HAS)) continue;                                   // reph: the next letter is said in full (দুর্বল, সূর্য)
                    if (nx == 'য') { i++; dbl = true; }
                    else if (nx == 'ব' && p != 'ম' && p != 'ব' && p != 'ল') { i++; dbl = true; }
                    else if (nx == 'ম' && (p == 'ত' || p == 'দ')) i++;
                    if (tight && dbl && sb.Length > 1) sb.Append(sb[sb.Length - 1]);
                    continue;
                }
                else if (!KM.TryGetValue(c, out k)) k = c.ToString();
                if (k.Length == 0) continue;
                if (!tight && k.Length == 1 && sb.Length > 0 && sb[sb.Length - 1] == k[0] && "aeiouIUEO".IndexOf(k[0]) < 0) continue;
                sb.Append(k);
            }
            return sb.ToString();
        }
    }
}
