package io.github.razibjahanferdous.kuasha;

import java.util.HashMap;
import java.util.HashSet;

/** Roman -> Bangla phonetic conversion (Avro-style key rules). Same rules as the Windows app (src/Phonetic.cs). */
public final class Phonetic {
    private static final int NONE = 0, CONS = 1, VOWEL = 2, OTHER = 3;
    private static final int K_CONS = 0, K_VOWEL = 1, K_SPECIAL = 2;
    private static final class Tok { int kind; String a, b; }

    private static final HashMap<String, Tok> T = new HashMap<String, Tok>();
    private static final HashSet<Integer> Pairs = new HashSet<Integer>();
    private static final HashMap<Character, String> KM = new HashMap<Character, String>();
    private static final int MaxTok = 4;
    public static boolean dariOnDot = true, banglaDigits = true;
    private static final String CaseKeep = "oiudgjnrstyzae";

    private static final char HAS = '\u09CD';
    private static final String YY = "\u09DF";

    private static boolean forceKar(String k) {
        return k.equals("A") || k.equals("I") || k.equals("E") || k.equals("U") || k.equals("O") || k.equals("OI") || k.equals("OU");
    }

    public static String norm(String s) {
        return s.replace("\u09A1\u09BC", "\u09DC").replace("\u09A2\u09BC", "\u09DD").replace("\u09AF\u09BC", "\u09DF");
    }

    private static void C(String r, String b) { Tok t = new Tok(); t.kind = K_CONS; t.a = norm(b); T.put(r, t); }
    private static void V(String r, String ind, String kar) { Tok t = new Tok(); t.kind = K_VOWEL; t.a = ind; t.b = kar; T.put(r, t); }
    private static void S(String r) { Tok t = new Tok(); t.kind = K_SPECIAL; T.put(r, t); }
    private static void P(String first, String seconds) {
        first = norm(first);
        for (int i = 0; i < seconds.length(); i++) { char c = seconds.charAt(i); if (c != ' ') Pairs.add((first.charAt(0) << 16) | c); }
    }
    private static void K(String chars, String key) {
        chars = norm(chars);
        for (int i = 0; i < chars.length(); i++) { char c = chars.charAt(i); if (c != ' ') KM.put(c, key); }
    }

    static {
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

    private static boolean isLetter(char c) { return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'); }
    private static boolean isDigit(char c) { return c >= '0' && c <= '9'; }
    private static boolean isVowelLetter(char c) { return "aeiouAEIOU".indexOf(c) >= 0; }

    private static String normalize(String s) {
        char[] a = null;
        for (int i = 0; i < s.length(); i++) {
            char c = s.charAt(i);
            if (c >= 'A' && c <= 'Z' && CaseKeep.indexOf((char) (c + 32)) < 0) {
                if (a == null) a = s.toCharArray();
                a[i] = (char) (c + 32);
            }
        }
        return a == null ? s : new String(a);
    }

    public static String convert(String input) {
        String s = normalize(input);
        int n = s.length();
        StringBuilder sb = new StringBuilder(n * 2 + 4);
        int prev = NONE; char last = 0; boolean noRa = false; String prevTok = "";
        int i = 0;
        while (i < n) {
            char c = s.charAt(i);
            if (isDigit(c)) { sb.append(banglaDigits ? (char) (0x09E6 + (c - '0')) : c); prev = NONE; i++; continue; }
            if (c == '.' && !dariOnDot) { sb.append('.'); prev = NONE; i++; continue; }
            if (c == '.') {
                int j = i; while (j < n && s.charAt(j) == '.') j++;
                int run = j - i;
                if (run == 1) {
                    boolean dl = i > 0 && isDigit(s.charAt(i - 1)), dr = i + 1 < n && isDigit(s.charAt(i + 1));
                    sb.append(dl && dr ? '.' : '\u0964');
                }
                else if (run == 2) sb.append('.');
                else for (int q = 0; q < run; q++) sb.append('.');
                prev = NONE; i = j; continue;
            }
            if (c == ',') {
                if (prev == CONS && i + 1 < n && s.charAt(i + 1) == ',') { sb.append(HAS).append('\u200C'); prev = OTHER; i += 2; }
                else { sb.append(','); prev = NONE; i++; }
                continue;
            }
            if (c == ':') {
                if (prev != NONE && i + 1 < n && isLetter(s.charAt(i + 1))) { sb.append('\u0983'); prev = OTHER; }
                else { sb.append(':'); prev = NONE; }
                i++; continue;
            }
            if (c == '^') { sb.append('\u0981'); prev = OTHER; i++; continue; }
            if (c == '$') { sb.append('\u09F3'); prev = NONE; i++; continue; }
            if (c == '`') { prev = NONE; prevTok = ""; i++; continue; }
            if (!isLetter(c)) { sb.append(c); prev = NONE; i++; continue; }

            Tok t = null; String key = null;
            for (int len = Math.min(MaxTok, n - i); len >= 1; len--) {
                key = s.substring(i, i + len);
                t = T.get(key);
                if (t != null) break;
            }
            if (t == null) { sb.append(c); prev = NONE; i++; continue; }
            int next = i + key.length();
            char nc = next < n ? s.charAt(next) : 0;

            if (t.kind == K_VOWEL) {
                if (key.equals("o")) {
                    if (prev == CONS) { }
                    else if (prev == VOWEL) sb.append(prevTok.equals("o") ? "অ" : "ও");
                    else sb.append("অ");
                }
                else if (key.equals("a")) {
                    if (prev == CONS) sb.append("া");
                    else if (prev == VOWEL && !prevTok.equals("a")) sb.append(YY).append("া");
                    else sb.append("আ");
                }
                else if (key.equals("I") && prev != CONS) sb.append("ি");
                else if (key.equals("U") && prev != CONS) sb.append("ু");
                else if (key.equals("II") && prev != CONS) sb.append("ী");
                else if (key.equals("UU") && prev != CONS) sb.append("ূ");
                else sb.append(prev == CONS || forceKar(key) ? t.b : t.a);
                prev = VOWEL; prevTok = key;
            }
            else if (t.kind == K_CONS) {
                if (key.equals("t``")) { sb.append(t.a); prev = OTHER; }
                else { appendCons(sb, t.a, prev, last); prev = CONS; last = t.a.charAt(t.a.length() - 1); noRa = key.equals("Y"); }
                prevTok = key;
            }
            else {
                if (key.equals("r")) {
                    if (prev == CONS && !noRa) sb.append(HAS).append('র'); else sb.append('র');
                    prev = CONS; last = 'র'; noRa = true;
                }
                else if (key.equals("rr")) {
                    if (prev != CONS && isLetter(nc) && !isVowelLetter(nc) && "ryYwxZ".indexOf(nc) < 0) { sb.append('র').append(HAS); prev = OTHER; }
                    else {
                        if (prev == CONS && !noRa) sb.append(HAS);
                        sb.append("রর"); prev = CONS; last = 'র'; noRa = true;
                    }
                }
                else if (key.equals("y")) {
                    if (prev == CONS) { sb.append(HAS).append('য'); last = 'য'; }
                    else { if (prev == NONE) sb.append('ই'); sb.append(YY); last = '\u09DF'; }
                    prev = CONS; noRa = true;
                }
                else if (key.equals("Z")) {
                    if (prev == CONS && last == 'র' && sb.length() > 0 && sb.charAt(sb.length() - 1) == 'র'
                        && (sb.length() < 2 || sb.charAt(sb.length() - 2) != HAS)) sb.append('\u200D');
                    sb.append(HAS).append('য'); prev = CONS; last = 'য'; noRa = true;
                }
                else if (key.equals("w")) {
                    if (prev == CONS) { sb.append(HAS).append('ব'); last = 'ব'; noRa = true; }
                    else if (isVowelLetter(nc)) { sb.append('ও').append(YY); prev = CONS; last = '\u09DF'; noRa = true; }
                    else { sb.append('ও'); prev = VOWEL; key = "O"; }
                }
                else if (key.equals("x")) {
                    if (prev == NONE) sb.append('এ');
                    appendCons(sb, "ক্স", prev, last); prev = CONS; last = 'স'; noRa = true;
                }
                else if (key.equals("ng")) {
                    if (isVowelLetter(nc)) { sb.append('ঙ'); prev = CONS; last = 'ঙ'; noRa = true; }
                    else { sb.append('ং'); prev = OTHER; }
                }
                prevTok = key;
            }
            i = next;
        }
        return sb.toString();
    }

    private static void appendCons(StringBuilder sb, String b, int prev, char last) {
        if (prev == CONS && sb.length() > 0) {
            char f = b.charAt(0);
            if (last == 'ন' && sb.charAt(sb.length() - 1) == 'ন' && "চছজঝ".indexOf(f) >= 0) { sb.setCharAt(sb.length() - 1, 'ঞ'); sb.append(HAS); }
            else if (last == 'ন' && sb.charAt(sb.length() - 1) == 'ন' && "কখ".indexOf(f) >= 0) { sb.setCharAt(sb.length() - 1, 'ঙ'); sb.append(HAS); }
            else if (Pairs.contains((last << 16) | f)) sb.append(HAS);
        }
        sb.append(b);
    }

    /** Sound key of a Bangla word: words that sound alike share a key. */
    public static String key(String w) { return key(w, false); }

    /** tight = keep doubled sounds apart. */
    public static String key(String w, boolean tight) {
        StringBuilder sb = new StringBuilder(w.length() + 2);
        for (int i = 0; i < w.length(); i++) {
            char c = w.charAt(i);
            char nx = i + 1 < w.length() ? w.charAt(i + 1) : 0;
            char nx2 = i + 2 < w.length() ? w.charAt(i + 2) : 0;
            String k;
            if (nx == HAS && c == 'ক' && nx2 == 'ষ') { k = "K"; i += 2; }
            else if (nx == HAS && c == 'জ' && nx2 == 'ঞ') { k = "g"; i += 2; }
            else if (nx == HAS && c == 'ঙ' && nx2 == 'গ') { k = "N"; i += 2; }
            else if (nx == HAS && c == 'হ' && (nx2 == 'ন' || nx2 == 'ণ')) { k = "nh"; i += 2; }
            else if (nx == HAS && c == 'হ' && nx2 == 'ম') { k = "mh"; i += 2; }
            else if (c == HAS) {
                char p = i > 0 ? w.charAt(i - 1) : 0;
                boolean dbl = false;
                if (p == 'র') continue;
                if (nx == 'য') { i++; dbl = true; }
                else if (nx == 'ব' && p != 'ম' && p != 'ব' && p != 'ল') { i++; dbl = true; }
                else if (nx == 'ম' && (p == 'ত' || p == 'দ')) i++;
                if (tight && dbl && sb.length() > 1) sb.append(sb.charAt(sb.length() - 1));
                continue;
            }
            else { k = KM.get(c); if (k == null) k = String.valueOf(c); }
            if (k.length() == 0) continue;
            if (!tight && k.length() == 1 && sb.length() > 0 && sb.charAt(sb.length() - 1) == k.charAt(0) && "aeiouIUEO".indexOf(k.charAt(0)) < 0) continue;
            sb.append(k);
        }
        return sb.toString();
    }
}
