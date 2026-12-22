package io.github.razibjahanferdous.kuasha;

/** Tracks the word being typed and keeps the text in the app in sync with the chosen candidate. */
public final class Composer {
    public interface Output { void replace(int backspaces, String text); }

    private WordDict dict; private final Output o;
    private final StringBuilder roman = new StringBuilder();
    private String shown = ""; private CandSet set; private int sel; private boolean cycled;
    public boolean smart = true;
    public Runnable changed;

    public Composer(WordDict d, Output output) { dict = d; o = output; }
    public void setDict(WordDict d) { dict = d; }
    public boolean active() { return roman.length() > 0; }
    public String roman() { return roman.toString(); }
    public String shown() { return shown; }
    public CandSet set() { return set; }
    public int selected() { return sel; }
    public int count() { return set == null ? 0 : set.full.size(); }

    public void typeChar(char c) {
        if (roman.length() >= 48) commit();
        roman.append(c); recompute();
    }
    private String prev;        // the word committed just before, while the typing is still one unbroken run
    /** The cursor moved, a line ended or the app changed: the next word has no known neighbour. */
    public void clearContext() { prev = null; }
    public String prev() { return prev; }
    /** A whole word was put in without typing it (a next-word suggestion). */
    public void wordEntered(String w) { dict.touch(w); prev = w; }
    private void recompute() { dict.prev = prev; set = dict.build(roman.toString(), smart); sel = 0; cycled = false; show(); }
    private void show() {
        String t = set.full.get(sel);
        int p = 0, m = Math.min(t.length(), shown.length());
        while (p < m && t.charAt(p) == shown.charAt(p)) p++;
        int bs = shown.length() - p;
        if (bs > 0 || p < t.length()) o.replace(bs, t.substring(p));
        shown = t;
        fire();
    }
    public void backspace() {
        if (!active()) return;
        roman.setLength(roman.length() - 1);
        if (roman.length() == 0) { if (shown.length() > 0) o.replace(shown.length(), ""); reset(); }
        else recompute();
    }
    public boolean cycle(int d) {
        if (!active() || set.full.size() < 2) return false;
        int n = set.full.size();
        sel = (sel + d + n) % n; cycled = true; show(); return true;
    }
    public void pick(int i) {
        if (!active() || i < 0 || i >= set.full.size()) return;
        sel = i; cycled = true; show();
    }
    /** Put back the plain English letters that were typed. */
    public void escape() {
        if (!active()) return;
        String r = roman.toString();
        int p = 0, m = Math.min(r.length(), shown.length());
        while (p < m && r.charAt(p) == shown.charAt(p)) p++;
        o.replace(shown.length() - p, r.substring(p));
        reset();
    }
    public void commit() {
        if (!active()) return;
        if (cycled && set.core != null && !set.isCompletion.get(sel)) dict.learn(set.core, set.cores.get(sel), prev);
        if (set != null && set.core != null) dict.touch(set.cores.get(sel));
        // a word that ended with a full stop or comma starts a fresh context
        prev = set != null && set.core != null && set.full.get(sel).equals(set.cores.get(sel)) ? set.cores.get(sel) : null;
        reset();
    }
    private void reset() { roman.setLength(0); shown = ""; set = null; sel = 0; cycled = false; fire(); }
    private void fire() { if (changed != null) changed.run(); }
}
