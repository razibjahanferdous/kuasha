package io.github.razibjahanferdous.kuasha;

import java.io.BufferedReader;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.OutputStreamWriter;
import java.io.Writer;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/** The word lists and the logic that picks the intended word. Same logic as the Windows app (src/Dict.cs). */
public final class WordDict {
    /** Opens one of the word-list files by name, or returns null when it does not exist. */
    public interface Opener { BufferedReader open(String name) throws IOException; }

    static final class IntList {
        int[] a = new int[2]; int n;
        void add(int v) { if (n == a.length) a = java.util.Arrays.copyOf(a, n * 2); a[n++] = v; }
    }

    private final ArrayList<String> words = new ArrayList<String>();
    private final ArrayList<String> keys = new ArrayList<String>();
    private final HashMap<String, Integer> index = new HashMap<String, Integer>();
    private final HashMap<String, IntList> byKey = new HashMap<String, IntList>();
    private final HashMap<String, String> learned = new HashMap<String, String>();
    private final HashMap<String, String> after = new HashMap<String, String>();      // "previous word|typed" -> the word picked there
    /** The word typed just before this one, when known. */
    public String prev;
    private final HashMap<String, String> english = new HashMap<String, String>();    // board -> বোর্ড
    private final HashSet<String> impO = new HashSet<String>();
    private File userFile;
    private int curated = Integer.MAX_VALUE;     // words before this index are hand-checked or the user's own
    private final Object ioLock = new Object();
    private final ExecutorService io = Executors.newSingleThreadExecutor();

    public boolean completions = true;
    public int count() { return words.size(); }
    public int learnedCount() { return learned.size(); }

    public void forgetLearned() {
        learned.clear(); after.clear();
        try { synchronized (ioLock) { if (userFile != null && userFile.exists()) userFile.delete(); } } catch (Exception e) { }
    }

    static final String[] VL = { "", "ো", "ে", "েন", "া", "ার", "া\u09DF", "েনি", "ানো" };
    static final String[] VH = { "ি", "িস", "ছি", "ছ", "ছো", "ছে", "ছেন", "ছিস", "লাম", "লে", "ল", "লো", "লেন", "লি",
            "ছিলাম", "ছিলে", "ছিল", "ছিলো", "ছিলেন", "তাম", "তে", "ত", "তো", "তেন", "ব", "বো", "বে", "বেন", "বি",
            "ুন", "ুক", "িনি", "বার", "তেই", "লেই", "লেও" };
    static final String[] VP = { "ে", "েছি", "েছ", "েছো", "েছে", "েছেন", "েছিস", "েছিলাম", "েছিলে", "েছিল", "েছিলো", "েছিলেন", "েই", "েও" };
    static final String[] AS = { "ই", "ও", "\u09DF", "ন", "চ্ছি", "চ্ছ", "চ্ছো", "চ্ছে", "চ্ছেন", "লাম", "লে", "ল", "লো", "লেন",
            "ব", "বো", "বে", "বেন", "তে", "তাম", "ত", "তো", "তেন", "নো", "নোর", "চ্ছিল", "চ্ছিলাম", "চ্ছিলেন", "" };
    static final String[] AP = { "\u09DFে", "\u09DFেছি", "\u09DFেছ", "\u09DFেছো", "\u09DFেছে", "\u09DFেছেন", "\u09DFেছিল", "\u09DFেছিলাম", "\u09DFেছিলেন" };

        // roman suffix, bangla suffix, condition on stem ending: c = consonant, v = vowel, "" = any
    static final String[][] Suffixes = {
        {"derke","দেরকে",""}, {"gulo","গুলো",""}, {"guli","গুলি",""}, {"gula","গুলা",""},
        {"take","টাকে",""}, {"Take","টাকে",""}, {"tar","টার",""}, {"Tar","টার",""},
        {"tay","টা\u09DF",""}, {"Tay","টা\u09DF",""}, {"tir","টির",""}, {"Tir","টির",""},
        {"der","দের",""}, {"tei","তেই",""}, {"keo","কেও",""}, {"rao","রাও",""}, {"rai","রাই",""},
        {"eri","েরই","c"}, {"ero","েরও","c"}, {"ta","টা",""}, {"Ta","টা",""}, {"ti","টি",""}, {"Ti","টি",""},
        {"ra","রা",""}, {"er","ের","c"}, {"er","\u09DFের","v"}, {"yer","\u09DFের","v"}, {"ke","কে",""}, {"te","তে",""}, {"ei","েই","c"}, {"eo","েও","c"},
        {"r","র","v"}, {"e","ে","c"}, {"y","\u09DF","v"}, {"o","ও",""}, {"i","ই",""},
        };

    private void add(String w) {
        if (w.length() == 0 || index.containsKey(w)) return;
        int id = words.size();
        String k = Phonetic.key(w);
        words.add(w); keys.add(k); index.put(w, id);
        IntList l = byKey.get(k);
        if (l == null) { l = new IntList(); byKey.put(k, l); }
        l.add(id);
        // স্মৃতি is said "sriti" and স্মরণ "shoron": also file the word under its sound without the silent ম
        if (w.indexOf("\u09CDম") > 0) {
            String w2 = w.replace("স\u09CDম", "স").replace("শ\u09CDম", "শ").replace("ষ\u09CDম", "ষ");
            String k2 = w2.equals(w) ? k : Phonetic.key(w2);
            if (!k2.equals(k)) {
                l = byKey.get(k2);
                if (l == null) { l = new IntList(); byKey.put(k2, l); }
                l.add(id);
            }
        }
    }

    private static boolean isSpace(char c) { return c <= ' ' || c == '\u00A0' || c == '\u3000' || Character.isWhitespace(c); }
    private static String trim(String s) {
        int a = 0, b = s.length();
        while (a < b && isSpace(s.charAt(a))) a++;
        while (b > a && isSpace(s.charAt(b - 1))) b--;
        while (a < b && s.charAt(a) == '\uFEFF') a++;
        return s.substring(a, b);
    }
    private static String[] split(String s) {
        ArrayList<String> p = new ArrayList<String>(4);
        int i = 0, n = s.length();
        while (i < n) {
            while (i < n && (s.charAt(i) == ' ' || s.charAt(i) == '\t')) i++;
            int j = i;
            while (j < n && s.charAt(j) != ' ' && s.charAt(j) != '\t') j++;
            if (j > i) p.add(s.substring(i, j));
            i = j;
        }
        return p.toArray(new String[p.size()]);
    }
    private static ArrayList<String> lines(Opener o, String name) throws IOException {
        ArrayList<String> out = new ArrayList<String>();
        BufferedReader r = o.open(name);
        if (r == null) return null;
        try {
            String s; boolean first = true;
            while ((s = r.readLine()) != null) {
                if (first) { first = false; if (s.length() > 0 && s.charAt(0) == '\uFEFF') s = s.substring(1); }
                out.add(s);
            }
        } finally { r.close(); }
        return out;
    }

    /** Reads the word lists. userWords is where picks are remembered (may be null). */
    public void load(Opener o, File userWords) throws IOException {
        ArrayList<String> f = lines(o, "words.txt");
        if (f != null) {
            for (String raw : f) {
                String line = Phonetic.norm(trim(raw));
                if (line.length() == 0 || line.charAt(0) == '#') continue;
                String[] p = split(line);
                if (p.length == 0) continue;
                if (p[0].equals("@verb") && p.length >= 4) {
                    for (String s : VL) add(p[2] + s);
                    impO.add(p[2] + "ো");                       // করো, বলো, চলো: the "you" command form
                    for (String s : VH) add(p[1] + s);
                    for (String s : VP) add(p[3] + s);
                }
                else if (p[0].equals("@averb") && p.length >= 3) {
                    for (String s : AS) add(p[1] + s);
                    for (String s : AP) add(p[2] + s);
                }
                else for (String w : p) add(w);
            }
        }
        f = lines(o, "english.txt");
        if (f != null)
            for (String raw : f) {
                String[] p = split(trim(raw));
                if (p.length != 2 || p[0].charAt(0) == '#') continue;
                String b = Phonetic.norm(p[1]);
                english.put(p[0].toLowerCase(Locale.ROOT), b); add(b);
            }
        userFile = userWords;
        if (userFile != null && userFile.exists()) {
            final File uf = userFile;
            f = lines(new Opener() {
                public BufferedReader open(String name) throws IOException {
                    return new BufferedReader(new java.io.InputStreamReader(new java.io.FileInputStream(uf), "UTF-8"));
                }
            }, "");
            for (String raw : f) {
                String[] p = raw.split("\t", -1);
                if (p.length == 2 && p[0].indexOf('|') > 0 && p[1].length() > 0) { after.put(p[0], p[1]); add(p[1]); }
                else if (p.length == 2 && p[0].length() > 0 && p[1].length() > 0) { learned.put(p[0], p[1]); add(p[1]); }
                else if (p.length == 1 && trim(p[0]).length() > 0 && p[0].charAt(0) != '#') add(Phonetic.norm(trim(p[0])));
            }
        }
        curated = words.size();
        loadBig(lines(o, "words-big.txt"));
        loadPairs(lines(o, "pairs.txt"));
    }

    /** The big frequency list: one word per line, most used first. Loaded last, so the hand-checked words keep priority. */
    private void loadBig(ArrayList<String> f) {
        if (f == null) return;
        int r = 0;
        for (String raw : f) {
            String w = trim(raw);
            if (w.length() < 2 || w.charAt(0) == '#') continue;
            w = Phonetic.norm(w);
            if (!rankOf.containsKey(w)) rankOf.put(w, r);
            r++;
            add(w);
        }
    }

    // ---- which word usually follows which (counted from real sentences) ----
    private final LongIntMap pairs = new LongIntMap(1 << 16);
    private final HashMap<Integer, int[]> nextTop = new HashMap<Integer, int[]>();     // the words most often typed after a word
    public boolean useContext = true;
    public static int ctxMin = 2, ctxMul = 2, ctxAdd = 1;
    public static boolean ctxCurated = true;
    public boolean has(String w) { return index.containsKey(w); }
    public int pairCount() { return pairs.size(); }

    private void loadPairs(ArrayList<String> f) {
        pairs.clear(); nextTop.clear();
        if (f == null) return;
        int[] tb = new int[4], tn = new int[4];
        for (String raw : f) {
            if (raw.length() < 3 || raw.charAt(0) == '#') continue;
            int tab = raw.indexOf('\t'); if (tab <= 0) continue;
            String head = raw.substring(0, tab);
            while (head.length() > 0 && head.charAt(0) == '\uFEFF') head = head.substring(1);
            Integer a = index.get(head); if (a == null) continue;
            int i = tab + 1, top = 0;
            while (i < raw.length()) {
                int sp = raw.indexOf(' ', i); if (sp < 0) sp = raw.length();
                int col = sp - 1 >= i ? raw.lastIndexOf(':', sp - 1) : -1;
                if (col > i) {
                    Integer b = index.get(raw.substring(i, col));
                    int n = parseInt(raw, col + 1, sp);
                    if (b != null && n != Integer.MIN_VALUE) {
                        pairs.put(((long) a << 32) | (b & 0xffffffffL), n);
                        int at = top < 4 ? top : -1;                       // keep the four most frequent followers
                        if (at < 0) { int lo = 0; for (int q = 1; q < 4; q++) if (tn[q] < tn[lo]) lo = q; if (tn[lo] < n) at = lo; }
                        if (at >= 0) { tb[at] = b; tn[at] = n; if (top < 4) top++; }
                    }
                }
                i = sp + 1;
            }
            if (top > 0) {
                int[] best = new int[top];
                for (int q = 0; q < top; q++) {            // strongest first
                    int hi = -1;
                    for (int z = 0; z < top; z++) if (tn[z] >= 0 && (hi < 0 || tn[z] > tn[hi])) hi = z;
                    best[q] = tb[hi]; tn[hi] = -1;
                }
                nextTop.put(a, best);
            }
        }
    }

    private static int parseInt(String s, int from, int to) {
        if (from >= to) return Integer.MIN_VALUE;
        long v = 0; int i = from; boolean neg = false;
        if (s.charAt(i) == '-' || s.charAt(i) == '+') { neg = s.charAt(i) == '-'; i++; if (i >= to) return Integer.MIN_VALUE; }
        for (; i < to; i++) {
            char c = s.charAt(i);
            if (c < '0' || c > '9') return Integer.MIN_VALUE;
            v = v * 10 + (c - '0');
            if (v > Integer.MAX_VALUE) return Integer.MIN_VALUE;
        }
        return (int) (neg ? -v : v);
    }

    /** The words most often typed after this one (most likely first), for next-word suggestions. */
    public List<String> next(String word) {
        ArrayList<String> out = new ArrayList<String>(4);
        Integer id = word == null ? null : index.get(word);
        int[] t = id == null ? null : nextTop.get(id);
        if (t != null) for (int b : t) out.add(words.get(b));
        return out;
    }

    private static String ctxKey(String k) {
        k = k.replace('s', 'c');
        return k.length() > 0 && k.charAt(0) == 'a' ? "o" + k.substring(1) : k;
    }

    private int pair(int prevId, String w) {
        Integer b = index.get(w);
        return b == null ? 0 : pairs.get(((long) prevId << 32) | (b & 0xffffffffL));
    }

    private int idx(String w) { Integer i = index.get(w); return i == null ? Integer.MAX_VALUE : i; }

    // ---- how common a word is (0 = the most used word) ----
    private final HashMap<String, Integer> rankOf = new HashMap<String, Integer>();
    private int rank(String w) { Integer r = rankOf.get(w); return r == null ? 15000 : r; }

    /** Other ways the typed sounds are commonly meant. Today: "s" typed for ছ (ase = আছে, kisu = কিছু). */
    private static ArrayList<String> altKeys(String key) {
        ArrayList<String> alt = new ArrayList<String>(4); int n = 0;
        for (int i = 0; i < key.length() && n < 3; i++)
            if (key.charAt(i) == 's') { alt.add(key.substring(0, i) + "c" + key.substring(i + 1)); n++; }
        if (n > 1) alt.add(key.replace('s', 'c'));
        return alt;
    }

    public void learn(String roman, String bangla) { learn(roman, bangla, null); }

    public void learn(String roman, String bangla, String prevWord) {
        String old, line = "";
        if (prevWord != null && prevWord.length() > 0 && prevWord.indexOf('|') < 0 && prevWord.indexOf('\t') < 0) {
            String ck = prevWord + "|" + roman;
            old = after.get(ck);
            if (!(old != null && old.equals(bangla))) { after.put(ck, bangla); line = ck + "\t" + bangla + "\r\n"; }
        }
        old = learned.get(roman);
        if (!(old != null && old.equals(bangla))) { learned.put(roman, bangla); line += roman + "\t" + bangla + "\r\n"; }
        if (line.length() == 0) return;
        add(bangla);
        if (userFile == null) return;
        final String text = line;
        io.execute(new Runnable() {
            public void run() {
                try {
                    synchronized (ioLock) {
                        Writer w = new OutputStreamWriter(new FileOutputStream(userFile, true), "UTF-8");
                        try { w.write(text); } finally { w.close(); }
                    }
                } catch (Exception e) { }
            }
        });
    }

    private static boolean isAsciiLetter(char c) { return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'); }
    private static boolean endsWithConsonant(String w) {
        char c = w.charAt(w.length() - 1);
        return (c >= '\u0995' && c <= '\u09B9') || c == '\u09DC' || c == '\u09DD' || c == '\u09DF';
    }

    private static final char HAS = '\u09CD';
    /** Spelling with ya-phola in place of a doubled consonant, or null. strong = a true double is rare for this letter. */
    private static String yaVariant(String s, boolean[] strong) {
        strong[0] = false; StringBuilder sb = null;
        for (int i = 0; i + 2 < s.length(); i++) {
            char a = s.charAt(i), c = s.charAt(i + 2);
            if (a == 'ব' && s.charAt(i + 1) == 'ভ') {                  // sobbhota -> সভ্যতা
                if (sb == null) sb = new StringBuilder(s);
                sb.setCharAt(i, 'ভ'); sb.setCharAt(i + 1, HAS); sb.insert(i + 2, 'য'); s = sb.toString(); strong[0] = true; i += 2; continue;
            }
            if (s.charAt(i + 1) != HAS || a < '\u0995' || a > '\u09B9') continue;
            if (i > 0 && s.charAt(i - 1) == HAS) continue;
            char keep;
            if (a == c) keep = a;
            else if (a == 'দ' && c == 'ধ') keep = 'ধ';       // moddho -> মধ্য
            else if (a == 'ত' && c == 'থ') keep = 'থ';       // mittha -> মিথ্যা
            else if (a == 'ব' && c == 'ভ') keep = 'ভ';
            else if (a == 'গ' && c == 'ঘ') keep = 'ঘ';
            else if (a == 'ক' && c == 'ষ') keep = 'খ';       // mukkho -> মুখ্য
            else continue;
            if (sb == null) sb = new StringBuilder(s);
            sb.setCharAt(i, keep); sb.setCharAt(i + 2, 'য');
            if ("কচজটতদনপমলখধ".indexOf(keep) < 0) strong[0] = true;
            i += 2;
        }
        return sb == null ? null : sb.toString();
    }

    // ---- short-term memory of the words being used, so the current topic wins ties ----
    private final HashMap<String, Integer> recent = new HashMap<String, Integer>();
    private int tick;
    public void touch(String w) { if (w != null && w.length() > 0) { recent.put(w, ++tick); if (recent.size() > 4000) recent.clear(); } }
    private boolean isRecent(String w) { Integer t = recent.get(w); return t != null && tick - t < 300; }
    /** Move recently used words ahead of the others, keeping the order otherwise. */
    private void sortRecent(ArrayList<String> list, int from) {
        int at = from;
        for (int i = from; i < list.size(); i++)
            if (isRecent(list.get(i))) { String w = list.get(i); list.remove(i); list.add(at++, w); }
    }

    private static boolean tailEq(String a, int ia, String b, int ib) {
        int na = a.length() - ia, nb = b.length() - ib;
        return na == nb && (na <= 0 || a.regionMatches(ia, b, ib, na));
    }

    /** How far apart two sound keys are: 0 = not close, 1 = one vowel slip, 2 = one consonant slip. */
    private static int slip(String a, String b) {
        int la = a.length(), lb = b.length();
        if (la - lb > 1 || lb - la > 1 || a.charAt(0) != b.charAt(0)) return 0;
        int p = 0, m = Math.min(la, lb);
        while (p < m && a.charAt(p) == b.charAt(p)) p++;
        char x, y = 0;
        if (la == lb) {
            if (p == la || !tailEq(a, p + 1, b, p + 1)) return 0;
            x = a.charAt(p); y = b.charAt(p);
        }
        else if (la < lb) { if (!tailEq(a, p, b, p + 1)) return 0; x = b.charAt(p); }
        else { if (!tailEq(a, p + 1, b, p)) return 0; x = a.charAt(p); }
        final String V = "aeiouIUEO";
        return V.indexOf(x) >= 0 && (y == 0 || V.indexOf(y) >= 0) ? 1 : 2;
    }

    /** Rewrites common English spelling habits the way they sound (board -> bord, phone -> fon), or null if nothing changes. */
    private static String respell(String core) {
        String s = core.toLowerCase(Locale.ROOT), o = s;
        s = s.replace("tion", "shon").replace("sion", "shon").replace("ight", "ait").replace("oa", "o").replace("ee", "i").replace("ea", "i")
             .replace("oo", "u").replace("ck", "k").replace("ph", "f").replace("x", "ks").replace("q", "k");
        StringBuilder sb = new StringBuilder(s.length());
        for (int i = 0; i < s.length(); i++) {
            char c = s.charAt(i), n = i + 1 < s.length() ? s.charAt(i + 1) : 0;
            if (c == 'c' && n != 'h') sb.append(n == 'e' || n == 'i' || n == 'y' ? 's' : 'k'); else sb.append(c);
        }
        s = sb.toString();
        if (s.length() > 3 && s.charAt(s.length() - 1) == 'e' && "aeiou".indexOf(s.charAt(s.length() - 2)) < 0) s = s.substring(0, s.length() - 1);   // silent e
        return s.equals(o) ? null : s;
    }

    /** Best dictionary word for a roman stem, or null. */
    private String best(String roman, String ph) {
        String l = learned.get(roman);
        if (l != null) return l;
        l = english.get(roman.toLowerCase(Locale.ROOT));
        if (l != null) { Integer id = index.get(ph); if (!(id != null && id < curated)) return l; }
        if (index.containsKey(ph)) return ph;
        String k = Phonetic.key(ph);
        IntList ids;
        if (k.length() >= 2 && (ids = byKey.get(k)) != null) return words.get(ids.a[0]);
        return null;
    }

    public CandSet build(String roman, boolean smart) {
        // Shift + vowel alone is a vowel sign. At the start of a longer word it is just a capital letter (Ami, Ekta, Ora):
        // read it as the full vowel and keep the sign spelling as a last suggestion.
        String rw = smart ? fullVowelStart(roman) : null;
        if (rw == null) return build(roman, smart, 0);
        CandSet s = build(rw, smart, 0);
        String lit = Phonetic.convert(roman);
        if (!s.full.contains(lit)) { s.full.add(lit); s.cores.add(lit); s.isCompletion.add(true); }
        return s;
    }

    private static String fullVowelStart(String r) {
        if (r.length() < 2 || "AEIOU".indexOf(r.charAt(0)) < 0) return null;
        char a = r.charAt(0), b = r.charAt(1);
        if (a == 'O' && (b == 'I' || b == 'U')) return r.length() > 2 && isAsciiLetter(r.charAt(2)) ? "O" + r : null;
        if (b == a || !isAsciiLetter(b)) return null;
        if (a == 'A' || a == 'E') return Character.toLowerCase(a) + r.substring(1);
        return a == 'O' ? "O" + r : "" + a + a + r;       // O -> OO (ও), I -> III (ঈ), U -> UUU (ঊ)
    }

    private static int lead(ArrayList<String> list, String l) { return list.size() > 0 && list.get(0).equals(l) ? 1 : 0; }

    private CandSet build(String roman, boolean smart, int depth) {
        CandSet set = new CandSet();
        String ph = Phonetic.convert(roman);

        int end = roman.length();
        while (end > 0 && ".,:".indexOf(roman.charAt(end - 1)) >= 0) end--;
        String core = roman.substring(0, end), trail = roman.substring(end);
        boolean plain = core.length() > 0;
        for (int i = 0; i < core.length() && plain; i++) if (!isAsciiLetter(core.charAt(i))) plain = false;
        String pc = null, pt = null;
        if (plain) {
            pc = Phonetic.convert(core); pt = Phonetic.convert(trail);
            if (!(pc + pt).equals(ph)) plain = false;
        }
        // a word that starts with a vowel sign was typed that way on purpose (Shift + vowel): leave it alone
        if (plain && pc.length() > 0 && pc.charAt(0) >= '\u09BE' && pc.charAt(0) <= '\u09CC') plain = false;
        if (!plain) { set.full.add(ph); set.cores.add(ph); set.isCompletion.add(false); return set; }

        set.core = core;
        ArrayList<String> list = new ArrayList<String>(8);
        ArrayList<String> comp = new ArrayList<String>(2);
        String l;
        // what you picked after this same word last time beats your general pick
        String aft = prev != null && depth == 0 ? after.get(prev + "|" + core) : null;
        if (aft != null) {
            l = aft; list.add(l);
            String general = learned.get(core);
            if (general != null && !general.equals(l)) list.add(general);
        }
        else { l = learned.get(core); if (l != null) list.add(l); }
        Integer pcIdO = index.get(pc);
        int pcId = pcIdO == null ? -1 : pcIdO;
        boolean inDict = pcId >= 0 && pcId < curated;       // a hand-checked word typed exactly
        if (inDict && !list.contains(pc)) list.add(pc);
        String en = english.get(core.toLowerCase(Locale.ROOT));         // typed with its English spelling: board, school, phone
        if (en != null && !list.contains(en)) list.add(en);
        String key = Phonetic.key(pc);
        IntList ids = null;

        if ((key.length() >= 2 || (key.length() == 1 && core.length() >= 2)) && (ids = byKey.get(key)) != null) {
            // same sound: hand-checked words first, then the big list; in each, words that also match the doubled sounds come first
            String tk = Phonetic.key(pc, true);
            for (int pass = 0; pass < 4; pass++) {
                int from = list.size(); boolean big = pass >= 2;
                if (big && pcId >= curated && !list.contains(pc)) {
                    // the exact spelling is a known word: it leads unless a same-sounding word is used far more often
                    if (pass == 2)
                        for (int i = 0; i < ids.n && list.size() < 5; i++) {
                            int id = ids.a[i];
                            if (id < curated || id >= pcId) continue;
                            if ((long) (id - curated) * 4 < pcId - curated && Phonetic.key(words.get(id), true).equals(tk) && !list.contains(words.get(id))) list.add(words.get(id));
                        }
                    list.add(pc); from = list.size();
                }
                for (int i = 0; i < ids.n && list.size() < 5; i++) {
                    if ((ids.a[i] >= curated) != big) continue;
                    String w = words.get(ids.a[i]);
                    if (Phonetic.key(w, true).equals(tk) != (pass % 2 == 0)) continue;
                    if (!list.contains(w)) list.add(w);
                }
                sortRecent(list, from);
            }
        }
        // a sound that is often typed another way: the far more common word wins, anything else is offered after
        ArrayList<String> late = new ArrayList<String>(2);
        boolean bareS = false;       // an "s" typed without h: "ashe" clearly means আসে, but "ase" is often আছে
        for (int i = 0; i < core.length() && !bareS; i++)
            if ((core.charAt(i) == 's' || core.charAt(i) == 'S') && (i + 1 >= core.length() || (core.charAt(i + 1) != 'h' && core.charAt(i + 1) != 'H'))) bareS = true;
        if (bareS && key.length() >= 2 && key.indexOf('s') >= 0) {
            String bestW = null, second = null; int br = Integer.MAX_VALUE, sr = Integer.MAX_VALUE;
            String tks = Phonetic.key(pc, true), tkc = tks.replace('s', 'c');
            for (String ak : altKeys(key)) {
                ids = byKey.get(ak);
                if (ids == null) continue;
                for (int i = 0; i < ids.n && i < 8; i++) {
                    String w = words.get(ids.a[i]); int r = rank(w);
                    if (list.contains(w) || w.equals(bestW) || w.equals(second)) continue;
                    String wt = Phonetic.key(w, true);
                    if (wt.length() != tks.length() || !wt.replace('s', 'c').equals(tkc)) r += 100000;      // doubled sounds differ: only a suggestion
                    if (r < br) { second = bestW; sr = br; bestW = w; br = r; } else if (r < sr) { second = w; sr = r; }
                }
            }
            if (bestW != null) {
                int ld = lead(list, l);
                if (list.size() <= ld && br < 100000) { list.add(bestW); if (second != null) late.add(second); }
                else if (br < 100000 && (long) br * 4 < rank(list.get(ld))) { list.add(ld, bestW); if (second != null) late.add(second); }
                else { late.add(bestW); if (second != null) late.add(second); }
            }
        }
        if (list.size() == 0 && core.length() >= 4) {
            // word + ending (shobd+er, manush+ke): an exact stem beats a sound-alike one, a recently used stem beats both
            ArrayList<String> cand = new ArrayList<String>(4); ArrayList<Integer> score = new ArrayList<Integer>(4);
            for (String[] sf : Suffixes) {
                String rs = sf[0];
                if (core.length() - rs.length() < 2 || !core.endsWith(rs)) continue;
                String stem = core.substring(0, core.length() - rs.length());
                String sp = Phonetic.convert(stem);
                String b = best(stem, sp);
                if (b == null) continue;
                boolean cons = endsWithConsonant(b);
                if ((sf[2].equals("c") && !cons) || (sf[2].equals("v") && cons)) continue;
                String w = b + sf[1];
                if (cand.contains(w)) continue;
                int sc = (b.equals(sp) || learned.containsKey(stem) ? 0 : 2) + (isRecent(b) ? -3 : 0);
                int at = cand.size();
                while (at > 0 && score.get(at - 1) > sc) at--;
                cand.add(at, w); score.add(at, sc);
                if (cand.size() >= 4) break;
            }
            for (int i = 0; i < cand.size() && i < 3; i++) list.add(cand.get(i));
        }
        // among words that sound exactly like what was typed, a far more common one goes first (taka: টাকা, not তাকা)
        {
            int ld = lead(list, l);
            if (list.size() > ld + 1) {
                String tk2 = Phonetic.key(pc, true); int bi = -1, br2 = rank(list.get(ld));
                boolean endO = core.length() >= 3 && core.charAt(core.length() - 1) == 'o' && !list.get(ld).endsWith("ো");
                for (int i = ld + 1; i < list.size(); i++) {
                    String w = list.get(i); int r = rank(w);
                    if (!Phonetic.key(w, true).equals(tk2)) continue;
                    // a typed final "o" asks for the -ো form when that form is in common use (koro: করো)
                    boolean oForm = endO && w.endsWith("ো") && impO.contains(w) && (long) r < (long) rank(list.get(ld)) * 4 + 40;
                    if ((long) r * 4 < br2 || oForm) { bi = i; br2 = oForm ? 0 : r; if (oForm) break; }
                }
                if (bi > 0) { String w = list.get(bi); list.remove(bi); list.add(ld, w); }
            }
        }
        // a word that starts with অ is often typed with "a" (amrito = অমৃত), and the other way round
        if (key.length() >= 3 && (key.charAt(0) == 'a' || key.charAt(0) == 'o')) {
            String ak = (key.charAt(0) == 'a' ? "o" : "a") + key.substring(1), tka = Phonetic.key(pc, true);
            int ld = lead(list, l), put = 0;
            ids = byKey.get(ak);
            if (ids != null)
                for (int i = 0; i < ids.n && put < 2; i++) {
                    String w = words.get(ids.a[i]), wt = Phonetic.key(w, true);
                    if (wt.length() != tka.length() || wt.length() < 1 || !tailEq(wt, 1, tka, 1) || list.contains(w)) continue;
                    if (list.size() <= ld) list.add(w);
                    else if (put == 0 && (long) rank(w) * 4 < rank(list.get(ld))) list.add(ld, w);      // far more common than what was found
                    else late.add(w);
                    put++;
                }
        }
        // the word before decides between sound-alikes: কেমন + ase = আছে, বাড়ি + ase = আসে
        Integer prevId = useContext && depth == 0 && prev != null && pairs.size() > 0 ? index.get(prev) : null;
        if (prevId != null) {
            int ld = lead(list, l);
            if (list.size() > ld) {
                int c0 = pair(prevId, list.get(ld)), cb = 0; String bw = null;
                // only words that fit the typed letters just as well may be moved up: "kor" never becomes করো
                String tc = ctxKey(Phonetic.key(pc, true)); boolean typedO = core.charAt(core.length() - 1) == 'o' || core.charAt(core.length() - 1) == 'O';
                for (int i = ld + 1; i <= list.size() + late.size() - 1; i++) {
                    String w = i < list.size() ? list.get(i) : late.get(i - list.size());
                    if (!typedO && w.endsWith("ো")) continue;
                    if (ctxCurated && idx(list.get(ld)) < curated && idx(w) >= curated) continue;      // a loose spelling from the big list never replaces a checked one
                    int c = pair(prevId, w);
                    if (c > cb && ctxKey(Phonetic.key(w, true)).equals(tc)) { cb = c; bw = w; }
                }
                if (bw != null && cb >= ctxMin && cb * 2 >= c0 * ctxMul + ctxAdd * 2) { list.remove(bw); late.remove(bw); list.add(ld, bw); }
            }
        }
        ArrayList<String> tail = new ArrayList<String>(4);
        tail.addAll(late);
        // a doubled letter often stands for a ya-phola: kabbik -> কাব্যিক, moddho -> মধ্য
        boolean[] strong = new boolean[1]; boolean joFirst = false; String jo = yaVariant(pc, strong);
        if (jo != null && index.containsKey(jo) && !jo.equals(l)) list.remove(jo);
        if (jo != null && !list.contains(jo)) {
            if (index.containsKey(jo)) list.add(lead(list, l), jo);
            else if (strong[0] && list.size() == 0) joFirst = true;
            else tail.add(jo);
        }
        // nothing sounds the same: look for a known word one small slip away
        if (list.size() == 0 && key.length() >= 4) {
            int soft = 0, hard = 0;
            for (int i = 0; i < keys.size() && (soft < 2 || hard < 2); i++) {
                String ki = keys.get(i);
                int d = slip(key, ki);
                // from the big list only a dropped or extra vowel is trusted enough to go first (sundr); a changed vowel is just a suggestion
                if (d == 1 && i >= curated && ki.length() == key.length()) { if (hard < 2 && !tail.contains(words.get(i))) { tail.add(words.get(i)); hard++; } }
                else if (d == 1 && soft < 2) { if (!list.contains(words.get(i))) { list.add(words.get(i)); soft++; } }
                else if (d == 2 && hard < 2 && key.length() >= 5) { if (!tail.contains(words.get(i))) { tail.add(words.get(i)); hard++; } }
            }
        }
        // হৃ is said "ri", so people type ridoy for হৃদয়: try the word again with the silent h in front
        if (depth == 0 && core.length() >= 3 && (core.charAt(0) == 'r' || core.charAt(0) == 'R')) {
            String hc = "h" + core.toLowerCase(Locale.ROOT);
            CandSet hs = build(hc, smart, 1);
            String hw = hs.cores.size() > 0 ? hs.cores.get(0) : null;
            if (hw != null && hw.startsWith("হৃ") && !hw.equals(l) && !list.contains(hw)
                && (!hw.equals(Phonetic.convert(hc)) || index.containsKey(hw))) {
                if (list.size() == 0) list.add(hw); else tail.add(0, hw);
            }
        }
        // English spelling habits: read "board" as "bord" and look that up
        String rs2 = core.length() >= 4 ? respell(core) : null;
        if (rs2 != null) {
            String rp = Phonetic.convert(rs2), rk = Phonetic.key(rp);
            boolean first = list.size() == 0; int added = 0;
            if (index.containsKey(rp) && !list.contains(rp)) { if (first) list.add(rp); else tail.add(0, rp); added++; }
            if (rk.length() >= 3 && (ids = byKey.get(rk)) != null)
                for (int i = 0; i < ids.n && added < 2; i++) {
                    String w = words.get(ids.a[i]);
                    if (list.contains(w) || tail.contains(w)) continue;
                    if (first) list.add(w); else tail.add(added, w);
                    added++;
                }
        }
        if (joFirst) { if (list.size() == 0) list.add(jo); else tail.add(0, jo); }
        if (!list.contains(pc)) list.add(pc);
        for (String w : tail) if (list.size() < 6 && !list.contains(w)) list.add(w);
        if (!smart && !list.get(0).equals(pc)) { list.remove(pc); list.add(0, pc); }

        if (completions && key.length() >= 3) {
            for (int i = 0; i < keys.size() && comp.size() < 2; i++) {
                String k = keys.get(i);
                if (k.length() > key.length() && k.startsWith(key) && !list.contains(words.get(i))) comp.add(words.get(i));
            }
        }
        for (String w : list) { set.cores.add(w); set.full.add(w + pt); set.isCompletion.add(false); }
        for (String w : comp) { set.cores.add(w); set.full.add(w + pt); set.isCompletion.add(true); }
        return set;
    }
}
