using System;
using System.Collections.Generic;
using System.Text;

namespace Kuasha
{
    /// <summary>Converts between Unicode Bangla and the old Bijoy encoding used by SutonnyMJ and similar fonts.</summary>
    public static class Bijoy
    {
        const char HAS = '\u09CD', REPH = '\uE000', ZWNJ = '\u200C', ZWJ = '\u200D';

        // ---------- Bijoy -> Unicode ----------
        static readonly Dictionary<string, string> B2U = new Dictionary<string, string>(StringComparer.Ordinal);
        // ---------- Unicode -> Bijoy ----------
        static readonly Dictionary<string, string> Full = new Dictionary<string, string>(StringComparer.Ordinal);   // whole conjuncts
        static readonly Dictionary<char, string> Base = new Dictionary<char, string>();
        static readonly Dictionary<char, string> Lead = new Dictionary<char, string>();                           // half form before another letter
        static readonly Dictionary<char, string> Other = new Dictionary<char, string>();                          // vowels, signs, digits

        static void B(string pairs)
        {
            string[] p = pairs.Split(' ');
            for (int i = 0; i + 1 < p.Length; i += 2) B2U[p[i]] = Phonetic.Norm(p[i + 1]);
        }
        static void F(string pairs)
        {
            string[] p = pairs.Split(' ');
            for (int i = 0; i + 1 < p.Length; i += 2) Full[p[i]] = p[i + 1];
        }

        static Bijoy()
        {
            B("Av আ A অ B ই C ঈ D উ E ঊ F ঋ G এ H ঐ I ও J ঔ");
            B("K ক L খ M গ N ঘ O ঙ P চ Q ছ R জ S ঝ T ঞ U ট V ঠ W ড X ঢ Y ণ Z ত _ থ ` দ a ধ b ন c প d ফ e ব f ভ g ম h য i র j ল k শ l ষ m স n হ");
            B("o ড় p ঢ় q য় r ৎ s ং t ঃ u ঁ");
            B("v া w ি x ী y ু z ু “ ু – ু ~ ূ ƒ ূ ‚ ূ „ ৃ … ৃ † ে ‡ ে ˆ ৈ ‰ ৈ Š ৗ");
            B("0 ০ 1 ১ 2 ২ 3 ৩ 4 ৪ 5 ৫ 6 ৬ 7 ৭ 8 ৮ 9 ৯ | ।");
            B("¨ ্য ª ্র « ্র Ö ্র ¬ ্ল \u00AD ্ল ø ্ল ® ষ্ ¯ স্ š ন্ › ন্ œ ্ন ™ দ্ ˜ দ্ • ঙ্ ” চ্ ¤ ম্ ¥ ্ম § ্ম ¦ ্ব ¡ ্ব Ÿ ্ব ^ ্ব ¢ ্ভ £ ্ভ্র ‹ ্ক Œ ্ক্র ’ ্থ ‘ ্তু — ্ত Í ্ত ú ্প è ্ণ");
            B("° ক্ক ± ক্ট ² ক্ষ্ম ³ ক্ত ´ ক্ম µ ক্র ¶ ক্ষ · ক্স ¸ গু ¹ জ্ঞ º গ্দ » গ্ধ ¼ ঙ্ক ½ ঙ্গ ¾ জ্জ ¿ ্ত্র À জ্ঝ Á জ্ঞ Â ঞ্চ Ã ঞ্ছ Ä ঞ্জ Å ঞ্ঝ Æ ট্ট Ç ড্ড È ণ্ট É ণ্ঠ Ê ণ্ড");
            B("Ë ত্ত Ì ত্থ Î ত্র Ï দ্দ × দ্ধ Ø দ্ব Ù দ্ম Ú ন্ঠ Û ন্ড Ü ন্ধ Ý ন্স Þ প্ট ß প্ত à প্প á প্স â ব্জ ã ব্দ ä ব্ধ å ভ্র æ ম্ন ç ম্ফ");
            B("é ল্ক ê ল্গ ë ল্ট ì ল্ড í ল্প î ল্ফ ï শু ð শ্চ ñ শ্ছ ò ষ্ণ ó ষ্ট ô ষ্ঠ õ ষ্ফ ö স্খ ÷ স্ট ù স্ফ û হু ü হৃ ý হ্ন þ হ্ম iæ রু");
            B("Ð - Ñ — Ò “ Ó ” Ô ‘ Õ ’");
            B2U["©"] = REPH.ToString();
            B2U["&"] = HAS.ToString() + ZWNJ;

            F("ক্ক ° ক্ট ± ক্ত ³ ক্ম ´ ক্র µ ক্ষ ¶ ক্স · ক্ল K¬ জ্ঞ Á গ্দ º গ্ধ » ঙ্ক ¼ ঙ্গ ½ জ্জ ¾ জ্ঝ À ঞ্চ Â ঞ্ছ Ã ঞ্জ Ä ঞ্ঝ Å ট্ট Æ ড্ড Ç ণ্ট È ণ্ঠ É ণ্ড Ê");
            F("ত্ত Ë ত্থ Ì ত্র Î দ্দ Ï দ্ধ × দ্ব Ø দ্ম Ù ন্ঠ Ú ন্ড Û ন্ধ Ü ন্স Ý প্ট Þ প্ত ß প্প à প্স á ব্জ â ব্দ ã ব্ধ ä ভ্র å ম্ন æ ম্ফ ç");
            F("ল্ক é ল্গ ê ল্ট ë ল্ড ì ল্প í ল্ফ î শ্চ ð শ্ছ ñ ষ্ণ ò ষ্ট ó ষ্ঠ ô ষ্ফ õ স্খ ö স্ট ÷ স্ফ ù হ্ন ý হ্ণ ý হ্ম þ");

            string cons = "কখগঘঙচছজঝঞটঠডঢণতথদধনপফবভমযরলশষসহ", bj = "KLMNOPQRSTUVWXYZ_`abcdefghijklmn";
            for (int i = 0; i < cons.Length; i++) Base[cons[i]] = bj[i].ToString();
            Base['\u09DC'] = "o"; Base['\u09DD'] = "p"; Base['\u09DF'] = "q";
            Lead['ন'] = "›"; Lead['স'] = "¯"; Lead['ষ'] = "®"; Lead['দ'] = "˜"; Lead['চ'] = "”"; Lead['ঙ'] = "•"; Lead['ম'] = "¤";

            string u = "অইঈউঊঋএঐওঔািীুূৃৗংঃঁৎ।০১২৩৪৫৬৭৮৯", b = "ABCDEFGHIJvwxy~…Šstur|0123456789";
            for (int i = 0; i < u.Length; i++) Other[u[i]] = b[i].ToString();
            Other['আ'] = "Av";
        }

        static bool IsCons(char c) { return (c >= '\u0995' && c <= '\u09B9') || c == '\u09DC' || c == '\u09DD' || c == '\u09DF'; }
        static bool IsBangla(char c) { return c >= '\u0980' && c <= '\u09FF'; }

        /// <summary>True when the text looks like Unicode Bangla (so the useful direction is "to Bijoy").</summary>
        public static bool LooksUnicode(string s)
        {
            foreach (char c in s) if (IsBangla(c)) return true;
            return false;
        }

        public static string ToUnicode(string s)
        {
            var sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                string v;
                if (i + 1 < s.Length && B2U.TryGetValue(s.Substring(i, 2), out v)) { sb.Append(v); i++; }
                else if (B2U.TryGetValue(s[i].ToString(), out v)) sb.Append(v);
                else sb.Append(s[i]);
            }
            sb.Replace(HAS.ToString() + HAS, HAS.ToString());       // half form + joining form (ন্ + ্ত)
            // reph is typed after its letter in Bijoy and comes first in Unicode
            for (int k = 0; k < sb.Length; k++)
            {
                if (sb[k] != REPH) continue;
                int j = k - 1;
                while (j >= 0 && "\u09BE\u09C0\u09C1\u09C2\u09C3\u09D7\u0981".IndexOf(sb[j]) >= 0) j--;
                if (j < 0 || !IsCons(sb[j])) { sb.Remove(k, 1); sb.Insert(k, "র" + HAS); k++; continue; }
                while (j >= 2 && sb[j - 1] == HAS && IsCons(sb[j - 2])) j -= 2;
                sb.Remove(k, 1); sb.Insert(j, "র" + HAS); k++;
            }
            // i-kar, e-kar and oi-kar are typed before the letters they belong to
            for (int i = 0; i + 1 < sb.Length; i++)
            {
                char c = sb[i];
                if ((c != 'ি' && c != 'ে' && c != 'ৈ') || !IsCons(sb[i + 1])) continue;
                int j = i + 1;
                while (j + 2 < sb.Length && sb[j + 1] == HAS && IsCons(sb[j + 2])) j += 2;
                sb.Remove(i, 1); sb.Insert(j, c);
                i = j;
            }
            sb.Replace("ে\u09BE", "ো").Replace("ে\u09D7", "ৌ").Replace("অ\u09BE", "আ");
            for (int i = 0; i + 1 < sb.Length; i++)       // candrabindu goes after the vowel sign
                if (sb[i] == 'ঁ' && "\u09BE\u09BF\u09C0\u09C1\u09C2\u09C3\u09C7\u09C8\u09CB\u09CC".IndexOf(sb[i + 1]) >= 0) { sb[i] = sb[i + 1]; sb[i + 1] = 'ঁ'; i++; }
            sb.Replace(HAS.ToString() + HAS, HAS.ToString());
            return Phonetic.Norm(sb.ToString());
        }

        static string Trail(char c, char prev)
        {
            switch (c)
            {
                case 'য': return "¨";
                case 'র': return prev == 'ফ' ? "«" : "বদডঢজছহমঠটসষ".IndexOf(prev) >= 0 ? "ª" : "Ö";
                case 'ব': return prev == 'স' || prev == 'ম' ? "^" : prev == 'ব' || prev == 'হ' ? "Ÿ" : prev == 'জ' || prev == 'ত' ? "¡" : "¦";
                case 'ম': return prev == 'স' || prev == 'ষ' || prev == 'ম' ? "§" : "¥";
                case 'ন': return "œ";
                case 'ণ': return "è";
                case 'ল': return prev == 'ক' ? "¬" : "ø";
                case 'ক': return "‹";
                case 'থ': return "’";
                case 'ত': return "Í";
                case 'প': return "ú";
                case 'ভ': return "¢";
            }
            return null;
        }

        /// <summary>Writes the letters of one joined group (ক্ষ, ন্ত্র, স্ব ...).</summary>
        static void Cluster(StringBuilder o, List<char> c)
        {
            int n = c.Count, i = 0; bool attach = false, afterLead = false;
            while (i < n)
            {
                string v;
                if (attach || afterLead)
                {
                    if (c[i] == 'ত' && i + 1 < n && c[i + 1] == 'র') { o.Append("¿"); i += 2; attach = i < n; afterLead = false; continue; }
                    string t = "যরবমনণলকথতপভ".IndexOf(c[i]) >= 0 ? Trail(c[i], c[i - 1]) : null;
                    if (t != null) { o.Append(t); i++; attach = i < n; afterLead = false; continue; }
                    if (attach) o.Append('&');
                    attach = false; afterLead = false;
                }
                if (i + 1 < n && Full.TryGetValue(c[i].ToString() + HAS + c[i + 1], out v)) { o.Append(v); i += 2; attach = i < n; continue; }
                if (i + 1 < n && Lead.TryGetValue(c[i], out v))
                {
                    char nx = c[i + 1];
                    bool always = c[i] == 'স' || c[i] == 'ষ' || c[i] == 'ম';
                    if (nx != 'য' && (always || "রবমনণল".IndexOf(nx) < 0))
                    {
                        if (c[i] == 'ন' && (nx == 'ত' || nx == 'থ')) v = "š";
                        if (c[i] == 'দ' && nx == 'ভ') v = "™";
                        o.Append(v); i++; afterLead = true; continue;
                    }
                }
                o.Append(Base.TryGetValue(c[i], out v) ? v : c[i].ToString()); i++; attach = i < n;
            }
        }

        public static string ToBijoy(string text)
        {
            string s = Phonetic.Norm(text).Replace("ো", "ে\u09BE").Replace("ৌ", "ে\u09D7");
            var o = new StringBuilder(s.Length + 8);
            var cl = new List<char>(4);
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (!IsCons(c))
                {
                    string v;
                    if (c == HAS && i + 1 < s.Length && s[i + 1] == 'য') { o.Append('¨'); i += 2; }     // অ্যা
                    else if (c == HAS) { o.Append('&'); i++; if (i < s.Length && s[i] == ZWNJ) i++; }
                    else if (c == ZWNJ || c == ZWJ) i++;
                    else if (c == 'ে' || c == 'ৈ' || c == 'ি') { o.Append(c == 'ি' ? "w" : c == 'ে' ? "‡" : "‰"); i++; }   // stray sign
                    else { o.Append(Other.TryGetValue(c, out v) ? v : c.ToString()); i++; }
                    continue;
                }
                // gather the joined letters
                cl.Clear(); cl.Add(c); i++;
                bool zwj = false, halant = false;
                while (i + 1 < s.Length && s[i] == HAS && IsCons(s[i + 1])) { cl.Add(s[i + 1]); i += 2; }
                if (i + 2 < s.Length && s[i] == ZWJ && s[i + 1] == HAS && IsCons(s[i + 2])) { zwj = true; cl.Add(s[i + 2]); i += 3; }
                if (i < s.Length && s[i] == HAS) { halant = true; i++; if (i < s.Length && s[i] == ZWNJ) i++; }
                bool reph = !zwj && cl.Count > 1 && cl[0] == 'র';
                if (reph) cl.RemoveAt(0);
                // the vowel sign that is written in front
                bool start = o.Length == 0 || char.IsWhiteSpace(o[o.Length - 1]);
                char pre = i < s.Length ? s[i] : '\0';
                if (pre == 'ি') { o.Append('w'); i++; }
                else if (pre == 'ে') { o.Append(start ? '†' : '‡'); i++; }
                else if (pre == 'ৈ') { o.Append(start ? 'ˆ' : '‰'); i++; }
                int at = o.Length;
                Cluster(o, cl);
                if (reph) o.Append('©');
                if (halant) o.Append('&');
                // a few letter + sign pairs have their own shape
                if (i < s.Length && o.Length - at == 1)
                {
                    char l = o[o.Length - 1], k = s[i];
                    string sp = null;
                    if (k == 'ু') sp = l == 'M' ? "¸" : l == 'k' ? "ï" : l == 'n' ? "û" : l == 'i' ? "iæ" : null;
                    else if (k == 'ৃ' && l == 'n') sp = "ü";
                    else if (k == 'ূ' && l == 'i') sp = "iƒ";
                    if (sp != null) { o.Length--; o.Append(sp); i++; }
                }
            }
            return o.ToString();
        }
    }
}
