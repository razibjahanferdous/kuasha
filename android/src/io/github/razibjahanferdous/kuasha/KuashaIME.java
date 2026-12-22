package io.github.razibjahanferdous.kuasha;

import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.inputmethodservice.InputMethodService;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.text.InputType;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.view.ViewGroup;
import android.view.inputmethod.EditorInfo;
import android.view.inputmethod.InputConnection;
import android.view.inputmethod.InputMethodManager;
import android.widget.HorizontalScrollView;
import android.widget.LinearLayout;
import android.widget.TextView;

import java.io.BufferedReader;
import java.io.File;
import java.io.IOException;
import java.io.InputStreamReader;
import java.util.List;

/** The keyboard service: turns key presses into Bangla with the same engine as the Windows app. */
public final class KuashaIME extends InputMethodService implements KeyboardView.Listener {
    static final String PREFS = "kuasha";

    private static WordDict shared;                 // the word lists, loaded once per process
    private static boolean loading;

    private final Handler main = new Handler(Looper.getMainLooper());
    private SharedPreferences prefs;
    private WordDict dict = new WordDict();         // empty until the lists are read: plain phonetic typing works meanwhile
    private Composer composer;
    private KeyboardView kv;
    private LinearLayout root, chips;
    private HorizontalScrollView scroll;
    private Theme th = Theme.of("kuasha");

    private boolean bangla = true, remember = true, noSuggest, autoSpaced, nextWords = true;
    private String pkg = "";
    private int inputType;
    private long lastEdit;

    @Override public void onCreate() {
        super.onCreate();
        prefs = getSharedPreferences(PREFS, Context.MODE_PRIVATE);
        composer = new Composer(dict, new Composer.Output() { public void replace(int backspaces, String text) { } });
        if (shared != null) { dict = shared; composer.setDict(dict); }
        else loadWords();
    }

    private void loadWords() {
        if (loading) return;
        loading = true;
        final Context app = getApplicationContext();
        new Thread(new Runnable() {
            public void run() {
                final WordDict d = new WordDict();
                try {
                    d.load(new WordDict.Opener() {
                        public BufferedReader open(String name) throws IOException {
                            try { return new BufferedReader(new InputStreamReader(app.getAssets().open(name), "UTF-8"), 1 << 16); }
                            catch (java.io.FileNotFoundException e) { return null; }
                        }
                    }, new File(app.getFilesDir(), "user-words.txt"));
                } catch (Throwable e) { loading = false; return; }
                main.post(new Runnable() {
                    public void run() { shared = d; loading = false; dict = d; composer.setDict(d); }
                });
            }
        }, "kuasha-words").start();
    }

    private int dp(float v) { return Math.round(v * getResources().getDisplayMetrics().density); }

    @Override public View onCreateInputView() {
        root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        scroll = new HorizontalScrollView(this);
        scroll.setHorizontalScrollBarEnabled(false);
        scroll.setOverScrollMode(View.OVER_SCROLL_NEVER);
        chips = new LinearLayout(this);
        chips.setGravity(Gravity.CENTER_VERTICAL);
        chips.setPadding(dp(6), 0, dp(6), 0);
        scroll.addView(chips, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.MATCH_PARENT));
        root.addView(scroll, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, dp(46)));
        kv = new KeyboardView(this);
        kv.setListener(this);
        root.addView(kv, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));
        applySettings();
        return root;
    }

    @Override public boolean onEvaluateFullscreenMode() { return false; }

    private void applySettings() {
        th = Theme.of(prefs.getString("theme", "kuasha"));
        Phonetic.banglaDigits = prefs.getBoolean("digits", true);
        Phonetic.dariOnDot = prefs.getBoolean("dari", true);
        composer.smart = prefs.getBoolean("smart", true);
        nextWords = prefs.getBoolean("next", true);
        if (kv == null) return;
        kv.setTheme(th);
        kv.setVibrate(prefs.getBoolean("vibrate", true));
        int size = prefs.getInt("size", 1);
        kv.setScale(size == 0 ? .9f : size == 2 ? 1.12f : 1f);
        scroll.setBackgroundColor(th.strip);
        root.setBackgroundColor(th.bg);
        try { if (getWindow() != null && getWindow().getWindow() != null) getWindow().getWindow().setNavigationBarColor(th.bg); } catch (Throwable e) { }
    }

    @Override public void onStartInputView(EditorInfo info, boolean restarting) {
        super.onStartInputView(info, restarting);
        dropWord();
        composer.clearContext();
        autoSpaced = false;
        applySettings();
        inputType = info.inputType;
        pkg = info.packageName == null ? "" : info.packageName;
        int cls = inputType & InputType.TYPE_MASK_CLASS, var = inputType & InputType.TYPE_MASK_VARIATION;
        boolean secret = cls == InputType.TYPE_CLASS_TEXT && (var == InputType.TYPE_TEXT_VARIATION_PASSWORD
            || var == InputType.TYPE_TEXT_VARIATION_VISIBLE_PASSWORD || var == InputType.TYPE_TEXT_VARIATION_WEB_PASSWORD);
        boolean latin = secret || (cls == InputType.TYPE_CLASS_TEXT && (var == InputType.TYPE_TEXT_VARIATION_EMAIL_ADDRESS
            || var == InputType.TYPE_TEXT_VARIATION_WEB_EMAIL_ADDRESS || var == InputType.TYPE_TEXT_VARIATION_URI));
        boolean numeric = cls == InputType.TYPE_CLASS_NUMBER || cls == InputType.TYPE_CLASS_PHONE || cls == InputType.TYPE_CLASS_DATETIME;
        noSuggest = secret;
        remember = !(latin || numeric);
        // each app keeps the language you last used in it; passwords, e-mail and number boxes always start in English
        bangla = remember && !"en".equals(prefs.getString("lang." + pkg, "bn"));
        kv.setBangla(bangla);
        kv.setPage(numeric ? 1 : 0);
        kv.setAutoShift(false);
        autoCaps();
        showStrip();
    }

    @Override public void onFinishInputView(boolean finishing) {
        super.onFinishInputView(finishing);
        dropWord();
    }

    /** Forget the word being typed without touching the text (the app already has it). */
    private void dropWord() { if (composer.active()) composer.commit(); }

    @Override public void onUpdateSelection(int oldSelStart, int oldSelEnd, int newSelStart, int newSelEnd, int candStart, int candEnd) {
        super.onUpdateSelection(oldSelStart, oldSelEnd, newSelStart, newSelEnd, candStart, candEnd);
        if (!composer.active()) { if (newSelStart != oldSelStart && SystemClock.uptimeMillis() - lastEdit > 300) { composer.clearContext(); autoSpaced = false; showStrip(); } return; }
        // reports of our own edits can arrive late, after the next key: only a report well after the last key means the user moved the cursor
        if (SystemClock.uptimeMillis() - lastEdit < 300) return;
        boolean moved = candStart < 0 || newSelStart != candEnd || newSelEnd != candEnd;
        if (!moved) return;
        composer.commit(); composer.clearContext();
        InputConnection ic = getCurrentInputConnection();
        if (ic != null) ic.finishComposingText();
        showStrip();
    }

    // ---- keys ----

    private static boolean letter(char c) { return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'); }
    private static boolean digit(char c) { return c >= '0' && c <= '9'; }

    private void sync(InputConnection ic) {
        if (composer.active()) ic.setComposingText(composer.shown(), 1);
        else { ic.setComposingText("", 1); ic.finishComposingText(); }
    }

    /** Puts the word being typed into the text for good. */
    private void commitWord(InputConnection ic) {
        if (!composer.active()) return;
        String t = composer.shown();
        composer.commit();
        ic.commitText(t, 1);
    }

    /** A space we added after a picked word goes away when punctuation follows. */
    private void eatAutoSpace(InputConnection ic, char c) {
        if (autoSpaced && !composer.active() && ".,?!;:)\u0964".indexOf(c) >= 0) {
            CharSequence b = ic.getTextBeforeCursor(1, 0);
            if (b != null && b.length() == 1 && b.charAt(0) == ' ') ic.deleteSurroundingText(1, 0);
        }
        autoSpaced = false;
    }

    @Override public void onChar(char c) {
        InputConnection ic = getCurrentInputConnection();
        if (ic == null) return;
        lastEdit = SystemClock.uptimeMillis();
        ic.beginBatchEdit();
        eatAutoSpace(ic, c);
        if (bangla) {
            boolean mine;
            if (composer.active()) mine = letter(c) || digit(c) || "`^:,.$".indexOf(c) >= 0;
            else mine = letter(c) || (digit(c) && Phonetic.banglaDigits) || (c == '.' && Phonetic.dariOnDot) || c == '$';
            if (mine) {
                if (composer.roman().length() >= 48) commitWord(ic);
                composer.typeChar(c);
                sync(ic);
            }
            else { commitWord(ic); composer.clearContext(); ic.commitText(String.valueOf(c), 1); }
        }
        else ic.commitText(String.valueOf(c), 1);
        ic.endBatchEdit();
        autoCaps();
        showStrip();
    }

    @Override public void onKey(int code) {
        InputConnection ic = getCurrentInputConnection();
        if (ic == null) return;
        lastEdit = SystemClock.uptimeMillis();
        switch (code) {
            case KeyboardView.SPACE:
                ic.beginBatchEdit();
                commitWord(ic);
                ic.commitText(" ", 1);
                ic.endBatchEdit();
                autoSpaced = false;
                if (kv.page() != 0 && (inputType & InputType.TYPE_MASK_CLASS) == InputType.TYPE_CLASS_TEXT) kv.setPage(0);
                break;
            case KeyboardView.DEL:
                if (composer.active()) { composer.backspace(); sync(ic); }
                else {
                    composer.clearContext(); autoSpaced = false;
                    CharSequence sel = ic.getSelectedText(0);
                    if (sel != null && sel.length() > 0) ic.commitText("", 1);
                    else sendDownUpKeyEvents(KeyEvent.KEYCODE_DEL);
                }
                break;
            case KeyboardView.ENTER: {
                commitWord(ic); composer.clearContext(); autoSpaced = false;
                EditorInfo info = getCurrentInputEditorInfo();
                int action = info == null ? EditorInfo.IME_ACTION_NONE : info.imeOptions & EditorInfo.IME_MASK_ACTION;
                boolean plain = info == null || (info.imeOptions & EditorInfo.IME_FLAG_NO_ENTER_ACTION) != 0
                    || action == EditorInfo.IME_ACTION_NONE || action == EditorInfo.IME_ACTION_UNSPECIFIED;
                if (plain) sendDownUpKeyEvents(KeyEvent.KEYCODE_ENTER); else ic.performEditorAction(action);
                break;
            }
            case KeyboardView.LANG:
                commitWord(ic); composer.clearContext(); autoSpaced = false;
                bangla = !bangla;
                if (remember) prefs.edit().putString("lang." + pkg, bangla ? "bn" : "en").apply();
                kv.setBangla(bangla);
                kv.setAutoShift(false);
                break;
        }
        autoCaps();
        showStrip();
    }

    @Override public void onLongKey(int code) {
        if (code == KeyboardView.SPACE) {
            InputMethodManager imm = (InputMethodManager) getSystemService(Context.INPUT_METHOD_SERVICE);
            if (imm != null) imm.showInputMethodPicker();
        }
        else if (code == KeyboardView.LANG) {
            Intent i = new Intent(this, SettingsActivity.class);
            i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            startActivity(i);
        }
    }

    /** English only: a capital at the start of a sentence, where the text box asks for it. */
    private void autoCaps() {
        if (kv == null || bangla || kv.page() != 0) return;
        InputConnection ic = getCurrentInputConnection();
        if (ic == null || (inputType & InputType.TYPE_MASK_CLASS) != InputType.TYPE_CLASS_TEXT) return;
        int want = inputType & (InputType.TYPE_TEXT_FLAG_CAP_SENTENCES | InputType.TYPE_TEXT_FLAG_CAP_WORDS | InputType.TYPE_TEXT_FLAG_CAP_CHARACTERS);
        if (want == 0) return;
        kv.setAutoShift(ic.getCursorCapsMode(inputType) != 0);
    }

    // ---- the suggestion strip ----

    private void showStrip() {
        if (chips == null) return;
        chips.removeAllViews();
        scroll.scrollTo(0, 0);
        if (noSuggest) return;
        if (bangla && composer.active()) {
            final CandSet set = composer.set();
            for (int i = 0; i < set.full.size(); i++) {
                final int at = i;
                chip(set.full.get(i), i == composer.selected() ? 1 : set.isCompletion.get(i) ? 2 : 0, new View.OnClickListener() {
                    public void onClick(View v) { pick(at); }
                });
            }
            // what you typed, as English letters: for a name or an English word in the middle of Bangla
            final String roman = composer.roman();
            chip(roman, 3, new View.OnClickListener() { public void onClick(View v) { keepEnglish(); } });
            return;
        }
        List<String> next = bangla && nextWords && composer.prev() != null ? dict.next(composer.prev()) : null;
        if (next != null && next.size() > 0) {
            for (final String w : next)
                chip(w, 2, new View.OnClickListener() { public void onClick(View v) { enterWord(w); } });
            return;
        }
        String marks = bangla ? "\u0964?!,;:-\"()" : ".,?!'\"-:;()";
        for (int i = 0; i < marks.length(); i++) {
            final char c = marks.charAt(i);
            chip(String.valueOf(c), 2, new View.OnClickListener() { public void onClick(View v) { mark(c); } });
        }
    }

    /** style: 0 plain, 1 the chosen word, 2 quiet, 3 the typed English letters. */
    private void chip(String text, int style, View.OnClickListener click) {
        TextView t = new TextView(this);
        t.setText(text);
        t.setTextSize(style == 3 ? 15 : 19);
        t.setSingleLine(true);
        t.setGravity(Gravity.CENTER);
        t.setMinWidth(dp(44));
        t.setPadding(dp(14), 0, dp(14), 0);
        t.setTextColor(style == 1 ? th.onHigh : style == 0 ? th.text : th.textDim);
        if (style == 1) t.setTypeface(Typeface.DEFAULT_BOLD);
        if (style == 3) t.setTypeface(Typeface.MONOSPACE);
        if (style == 1 || style == 3) {
            GradientDrawable g = new GradientDrawable();
            g.setCornerRadius(dp(17));
            if (style == 1) g.setColor(th.high); else { g.setColor(0); g.setStroke(dp(1), th.line); }
            t.setBackground(g);
        }
        t.setOnClickListener(click);
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT, dp(34));
        lp.setMargins(dp(2), 0, dp(2), 0);
        chips.addView(t, lp);
    }

    private void pick(int i) {
        InputConnection ic = getCurrentInputConnection();
        if (ic == null || !composer.active()) return;
        lastEdit = SystemClock.uptimeMillis();
        composer.pick(i);
        String t = composer.shown();
        composer.commit();
        ic.commitText(t + " ", 1);
        autoSpaced = true;
        showStrip();
    }

    private void keepEnglish() {
        InputConnection ic = getCurrentInputConnection();
        if (ic == null || !composer.active()) return;
        lastEdit = SystemClock.uptimeMillis();
        String r = composer.roman();
        composer.escape(); composer.clearContext();
        ic.commitText(r + " ", 1);
        autoSpaced = true;
        showStrip();
    }

    private void enterWord(String w) {
        InputConnection ic = getCurrentInputConnection();
        if (ic == null) return;
        lastEdit = SystemClock.uptimeMillis();
        ic.commitText(w + " ", 1);
        composer.wordEntered(w);
        autoSpaced = true;
        showStrip();
    }

    private void mark(char c) {
        InputConnection ic = getCurrentInputConnection();
        if (ic == null) return;
        lastEdit = SystemClock.uptimeMillis();
        ic.beginBatchEdit();
        commitWord(ic);
        eatAutoSpace(ic, c);
        composer.clearContext();
        ic.commitText(String.valueOf(c), 1);
        ic.endBatchEdit();
        showStrip();
    }
}
