package io.github.razibjahanferdous.kuasha;

import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.res.ColorStateList;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.Bundle;
import android.provider.Settings;
import android.text.InputType;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.inputmethod.InputMethodInfo;
import android.view.inputmethod.InputMethodManager;
import android.widget.CompoundButton;
import android.widget.EditText;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.Switch;
import android.widget.TextView;

/** The app you open from the launcher: turn the keyboard on, try it, and set it up. */
public final class SettingsActivity extends Activity {
    private static final int INK = 0xFF0A2226, INK2 = 0xFF0E3A3A, TEAL = 0xFF0F766E, MINT = 0xFF5EEAD4, TEXT = 0xFFF2FBF9, DIM = 0xFF9DB8B4, CARD = 0xFF10302F;
    private static final String SITE = "https://github.com/razibjahanferdous/kuasha";

    private SharedPreferences prefs;
    private TextView step1, step2, btn1, btn2;
    private LinearLayout themeRow1, themeRow2, sizeRow;

    private int dp(float v) { return Math.round(v * getResources().getDisplayMetrics().density); }

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        prefs = getSharedPreferences(KuashaIME.PREFS, Context.MODE_PRIVATE);
        getWindow().setStatusBarColor(INK);
        getWindow().setNavigationBarColor(INK);

        ScrollView sv = new ScrollView(this);
        sv.setBackgroundColor(INK);
        sv.setFillViewport(true);
        LinearLayout col = new LinearLayout(this);
        col.setOrientation(LinearLayout.VERTICAL);
        col.setPadding(dp(18), dp(22), dp(18), dp(28));
        sv.addView(col, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));

        // header
        LinearLayout head = new LinearLayout(this);
        head.setGravity(Gravity.CENTER_VERTICAL);
        ImageView logo = new ImageView(this);
        logo.setImageResource(R.drawable.logo);
        head.addView(logo, new LinearLayout.LayoutParams(dp(64), dp(64)));
        LinearLayout names = new LinearLayout(this);
        names.setOrientation(LinearLayout.VERTICAL);
        names.setPadding(dp(14), 0, 0, 0);
        names.addView(text("কুয়াশা", 34, TEXT, true));
        names.addView(text("বাংলা কিবোর্ড  ·  Kuasha", 14, MINT, false));
        head.addView(names);
        col.addView(head);
        col.addView(space(18));

        // 1. turn it on
        LinearLayout c1 = card(col, "কিবোর্ড চালু করুন");
        step1 = text("", 16, TEXT, false);
        c1.addView(step1);
        btn1 = button("সেটিংস খুলুন", new View.OnClickListener() {
            public void onClick(View v) { startActivity(new Intent(Settings.ACTION_INPUT_METHOD_SETTINGS)); }
        });
        c1.addView(btn1);
        c1.addView(space(12));
        step2 = text("", 16, TEXT, false);
        c1.addView(step2);
        btn2 = button("কিবোর্ড বেছে নিন", new View.OnClickListener() {
            public void onClick(View v) {
                InputMethodManager imm = (InputMethodManager) getSystemService(Context.INPUT_METHOD_SERVICE);
                if (imm != null) imm.showInputMethodPicker();
            }
        });
        c1.addView(btn2);
        c1.addView(space(10));
        c1.addView(text("চালু করার সময় Android একটা সতর্কবার্তা দেখায়, সব কিবোর্ডের জন্যই। কুয়াশার ইন্টারনেট ব্যবহারের অনুমতিই নেই, তাই আপনার লেখা ফোনের বাইরে যায় না।", 13, DIM, false));

        // 2. try it
        LinearLayout c2 = card(col, "লিখে দেখুন");
        EditText box = new EditText(this);
        box.setHint("ami banglay gan gai");
        box.setHintTextColor(0xFF6F8E8A);
        box.setTextColor(TEXT);
        box.setTextSize(18);
        box.setMinLines(2);
        box.setGravity(Gravity.TOP);
        box.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_FLAG_MULTI_LINE | InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);
        box.setPadding(dp(12), dp(10), dp(12), dp(10));
        box.setBackground(round(INK, dp(10), 0x335EEAD4));
        c2.addView(box, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));
        c2.addView(space(8));
        c2.addView(text("ইংরেজি অক্ষরে যেমন বলেন তেমন লিখুন। ridoy লিখলে হৃদয়, board লিখলে বোর্ড।", 13, DIM, false));

        // 3. theme
        LinearLayout c3 = card(col, "থিম");
        themeRow1 = row(); themeRow2 = row();
        c3.addView(themeRow1); c3.addView(space(8)); c3.addView(themeRow2);

        // 4. preferences
        LinearLayout c4 = card(col, "পছন্দ");
        toggle(c4, "বুদ্ধিমান বানান", "ভুল বানানে টাইপ করলেও আসল শব্দটা আগে আসে", "smart");
        toggle(c4, "পরের শব্দের সাজেশন", "একটা শব্দ লেখার পর সম্ভাব্য পরের শব্দ দেখায়", "next");
        toggle(c4, "বাংলা সংখ্যা", "1 2 3 চাপলে ১ ২ ৩", "digits");
        toggle(c4, "ডট দিলে দাঁড়ি", ". চাপলে ।", "dari");
        toggle(c4, "চাপ দিলে কম্পন", null, "vibrate");
        c4.addView(space(6));
        c4.addView(text("কি-এর আকার", 16, TEXT, false));
        c4.addView(space(6));
        sizeRow = row();
        c4.addView(sizeRow);

        // 5. tips
        LinearLayout c5 = card(col, "কাজের কৌশল");
        c5.addView(text("•  কোনো অক্ষর চেপে ধরলে বড় হাতের অক্ষর হয়: t চেপে ধরলে ট, d ধরলে ড, n ধরলে ণ, s ধরলে শ।\n\n"
            + "•  সাজেশনের শেষে আপনার টাইপ করা ইংরেজি অক্ষরগুলো থাকে। ওটা চাপলে শব্দটা ইংরেজিতেই থাকে।\n\n"
            + "•  বাং / EN বোতামে ভাষা বদলায়। প্রতিটি অ্যাপে শেষ ভাষাটা মনে থাকে।\n\n"
            + "•  স্পেস চেপে ধরলে অন্য কিবোর্ডে যাওয়া যায়, বাং / EN চেপে ধরলে এই পাতা খোলে।", 14, DIM, false));

        col.addView(space(18));
        TextView dev = text("Developer: Razib Jahan Ferdous", 14, TEXT, false);
        dev.setGravity(Gravity.CENTER);
        col.addView(dev);
        TextView ver = text("Kuasha for Android " + version() + "  ·  free and open source", 12, DIM, false);
        ver.setGravity(Gravity.CENTER);
        col.addView(ver);
        col.addView(space(10));
        TextView link = button("GitHub-এ দেখুন", new View.OnClickListener() {
            public void onClick(View v) { try { startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(SITE))); } catch (Exception e) { } }
        });
        col.addView(link);

        setContentView(sv);
        drawChoices();
    }

    private String version() {
        try { return getPackageManager().getPackageInfo(getPackageName(), 0).versionName; } catch (Exception e) { return ""; }
    }

    @Override protected void onResume() { super.onResume(); status(); }
    @Override public void onWindowFocusChanged(boolean has) { super.onWindowFocusChanged(has); if (has) status(); }

    private void status() {
        boolean on = false, chosen = false;
        try {
            InputMethodManager imm = (InputMethodManager) getSystemService(Context.INPUT_METHOD_SERVICE);
            for (InputMethodInfo i : imm.getEnabledInputMethodList()) if (getPackageName().equals(i.getPackageName())) on = true;
            String cur = Settings.Secure.getString(getContentResolver(), Settings.Secure.DEFAULT_INPUT_METHOD);
            chosen = cur != null && cur.startsWith(getPackageName() + "/");
        } catch (Exception e) { }
        step1.setText((on ? "✓  " : "১.  ") + (on ? "কুয়াশা চালু আছে" : "সেটিংসে গিয়ে Kuasha চালু করুন"));
        step1.setTextColor(on ? MINT : TEXT);
        btn1.setVisibility(on ? View.GONE : View.VISIBLE);
        step2.setText((chosen ? "✓  " : "২.  ") + (chosen ? "এখন কুয়াশা দিয়েই লিখছেন" : "কিবোর্ড হিসেবে Kuasha বেছে নিন"));
        step2.setTextColor(chosen ? MINT : TEXT);
        btn2.setVisibility(chosen ? View.GONE : View.VISIBLE);
        btn2.setAlpha(on ? 1f : .45f);
    }

    // ---- small builders ----

    private TextView text(String s, int sp, int color, boolean bold) {
        TextView t = new TextView(this);
        t.setText(s); t.setTextSize(sp); t.setTextColor(color);
        if (bold) t.setTypeface(Typeface.DEFAULT_BOLD);
        t.setLineSpacing(dp(3), 1f);
        return t;
    }

    private View space(int h) {
        View v = new View(this);
        v.setLayoutParams(new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, dp(h)));
        return v;
    }

    private GradientDrawable round(int fill, int radius, int stroke) {
        GradientDrawable g = new GradientDrawable();
        g.setColor(fill); g.setCornerRadius(radius);
        if (stroke != 0) g.setStroke(dp(1.2f), stroke);
        return g;
    }

    private LinearLayout card(LinearLayout parent, String title) {
        LinearLayout c = new LinearLayout(this);
        c.setOrientation(LinearLayout.VERTICAL);
        c.setPadding(dp(16), dp(14), dp(16), dp(16));
        c.setBackground(round(CARD, dp(16), 0x1FFFFFFF));
        TextView t = text(title, 13, MINT, true);
        t.setLetterSpacing(.04f);
        c.addView(t);
        c.addView(space(10));
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        lp.setMargins(0, 0, 0, dp(12));
        parent.addView(c, lp);
        return c;
    }

    private TextView button(String s, View.OnClickListener l) {
        TextView t = text(s, 16, INK, true);
        t.setGravity(Gravity.CENTER);
        t.setPadding(dp(16), dp(11), dp(16), dp(11));
        t.setBackground(round(MINT, dp(12), 0));
        t.setOnClickListener(l);
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        lp.setMargins(0, dp(8), 0, 0);
        t.setLayoutParams(lp);
        return t;
    }

    private LinearLayout row() {
        LinearLayout r = new LinearLayout(this);
        r.setOrientation(LinearLayout.HORIZONTAL);
        return r;
    }

    private void toggle(LinearLayout parent, String title, String sub, final String key) {
        LinearLayout r = row();
        r.setGravity(Gravity.CENTER_VERTICAL);
        r.setPadding(0, dp(5), 0, dp(5));
        LinearLayout words = new LinearLayout(this);
        words.setOrientation(LinearLayout.VERTICAL);
        words.addView(text(title, 16, TEXT, false));
        if (sub != null) words.addView(text(sub, 12, DIM, false));
        r.addView(words, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1));
        final Switch s = new Switch(this);
        s.setChecked(prefs.getBoolean(key, true));
        int[][] st = { { android.R.attr.state_checked }, { } };
        s.setThumbTintList(new ColorStateList(st, new int[] { MINT, 0xFF8FA3A0 }));
        s.setTrackTintList(new ColorStateList(st, new int[] { TEAL, 0xFF3A4D4B }));
        s.setOnCheckedChangeListener(new CompoundButton.OnCheckedChangeListener() {
            public void onCheckedChanged(CompoundButton b, boolean on) { prefs.edit().putBoolean(key, on).apply(); }
        });
        r.addView(s);
        r.setOnClickListener(new View.OnClickListener() { public void onClick(View v) { s.toggle(); } });
        parent.addView(r);
    }

    /** The theme tiles and the key-size buttons: redrawn after every choice. */
    private void drawChoices() {
        String cur = prefs.getString("theme", "kuasha");
        themeRow1.removeAllViews(); themeRow2.removeAllViews();
        for (int i = 0; i < Theme.IDS.length; i++) {
            final String id = Theme.IDS[i];
            int[] c = Theme.BASE[i];
            boolean sel = id.equals(cur);
            LinearLayout tile = new LinearLayout(this);
            tile.setOrientation(LinearLayout.VERTICAL);
            tile.setGravity(Gravity.CENTER);
            tile.setPadding(dp(6), dp(10), dp(6), dp(8));
            tile.setBackground(round(0xFF000000 | c[0], dp(12), sel ? MINT : 0x33FFFFFF));
            LinearLayout dots = row();
            dots.setGravity(Gravity.CENTER);
            View pill = new View(this); pill.setBackground(round(0xFF000000 | c[2], dp(8), 0));
            dots.addView(pill, new LinearLayout.LayoutParams(dp(30), dp(14)));
            View dot = new View(this); dot.setBackground(round(0xFF000000 | c[1], dp(8), 0));
            LinearLayout.LayoutParams dl = new LinearLayout.LayoutParams(dp(14), dp(14)); dl.setMargins(dp(5), 0, 0, 0);
            dots.addView(dot, dl);
            tile.addView(dots);
            TextView n = text(Theme.NAMES[i], 14, 0xFFFFFFFF, sel);
            n.setGravity(Gravity.CENTER);
            n.setPadding(0, dp(6), 0, 0);
            tile.addView(n);
            tile.setOnClickListener(new View.OnClickListener() {
                public void onClick(View v) { prefs.edit().putString("theme", id).apply(); drawChoices(); }
            });
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1);
            lp.setMargins(i % 3 == 0 ? 0 : dp(8), 0, 0, 0);
            (i < 3 ? themeRow1 : themeRow2).addView(tile, lp);
        }
        sizeRow.removeAllViews();
        String[] sizes = { "ছোট", "মাঝারি", "বড়" };
        int size = prefs.getInt("size", 1);
        for (int i = 0; i < 3; i++) {
            final int at = i;
            TextView t = text(sizes[i], 15, i == size ? INK : TEXT, i == size);
            t.setGravity(Gravity.CENTER);
            t.setPadding(0, dp(9), 0, dp(9));
            t.setBackground(round(i == size ? MINT : INK, dp(10), i == size ? 0 : 0x33FFFFFF));
            t.setOnClickListener(new View.OnClickListener() {
                public void onClick(View v) { prefs.edit().putInt("size", at).apply(); drawChoices(); }
            });
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1);
            lp.setMargins(i == 0 ? 0 : dp(8), 0, 0, 0);
            sizeRow.addView(t, lp);
        }
    }
}
