package io.github.razibjahanferdous.kuasha;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.RectF;
import android.graphics.Typeface;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.view.HapticFeedbackConstants;
import android.view.MotionEvent;
import android.view.View;

import java.util.ArrayList;

/** The keys. Draws itself, so every theme and size works without image files. */
public final class KeyboardView extends View {
    public interface Listener {
        void onChar(char c);
        void onKey(int code);
        void onLongKey(int code);
    }

    public static final int SHIFT = -1, DEL = -2, SYM = -3, LANG = -4, ENTER = -5, SPACE = -6, SYM2 = -7, ABC = -8;

    private static final class Key {
        final int code; final char out; final String label; final float w;
        final RectF box = new RectF(), hit = new RectF();
        Key(int code, char out, String label, float w) { this.code = code; this.out = out; this.label = label; this.w = w; }
    }

    private static final String[] LETTERS = { "qwertyuiop", "asdfghjkl", "zxcvbnm" };
    private static final String[] SYM_1 = { "1234567890", "@#$_&-+()/", "*\"':;!?" };
    private static final String[] SYM_2 = { "~`|\u2022\u00F7\u00D7\u00B0^=\\", "\u00A3\u20AC\u00A5{}[]<>%", "\u0964\u0981\u0983\u0982\u09CE\u09CD\u2026" };

    private final float d;
    private Key[][] rows = new Key[0][];
    private int page, shift;            // shift: 0 off, 1 next letter, 2 locked
    private boolean bangla = true, vibrate = true;
    private float scale = 1f;
    private Theme th = Theme.of("kuasha");
    private Listener listener;
    private final Paint fill = new Paint(Paint.ANTI_ALIAS_FLAG), ink = new Paint(Paint.ANTI_ALIAS_FLAG), line = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path path = new Path();
    private final Handler h = new Handler(Looper.getMainLooper());

    private Key down; private int pid = -1; private boolean fired, flash; private long shiftAt;

    public KeyboardView(Context c) {
        super(c);
        d = c.getResources().getDisplayMetrics().density;
        ink.setTextAlign(Paint.Align.CENTER);
        line.setStyle(Paint.Style.STROKE); line.setStrokeCap(Paint.Cap.ROUND); line.setStrokeJoin(Paint.Join.ROUND);
        setHapticFeedbackEnabled(true);
        build();
    }

    public void setListener(Listener l) { listener = l; }
    public void setTheme(Theme t) { th = t; invalidate(); }
    public void setVibrate(boolean on) { vibrate = on; }
    public void setScale(float s) { if (s != scale) { scale = s; requestLayout(); } }
    public void setBangla(boolean on) { bangla = on; invalidate(); }
    public int page() { return page; }
    public void setPage(int p) { if (p != page) { page = p; build(); layoutKeys(); invalidate(); } }
    /** Turn the one-letter shift on or off (used for capitals at the start of an English sentence). A locked shift stays. */
    public void setAutoShift(boolean on) { if (shift != 2 && page == 0 && (shift == 1) != on) { shift = on ? 1 : 0; invalidate(); } }

    private float keyH() { return 54 * d * scale; }
    private float pad() { return 5 * d; }

    private static Key[] chars(String s, float lead) {
        ArrayList<Key> k = new ArrayList<Key>();
        if (lead > 0) k.add(new Key(0, (char) 0, null, lead));
        for (int i = 0; i < s.length(); i++) {
            char c = s.charAt(i);
            boolean mark = c == '\u0981' || c == '\u0983' || c == '\u0982' || c == '\u09CD';
            k.add(new Key(0, c, mark ? "\u25CC" + c : String.valueOf(c), 1));
        }
        if (lead > 0) k.add(new Key(0, (char) 0, null, lead));
        return k.toArray(new Key[k.size()]);
    }

    private void build() {
        String[] src = page == 0 ? LETTERS : page == 1 ? SYM_1 : SYM_2;
        Key[][] r = new Key[4][];
        r[0] = chars(src[0], 0);
        r[1] = chars(src[1], page == 0 ? .5f : 0);
        Key[] mid = chars(src[2], 0);
        r[2] = new Key[mid.length + 2];
        r[2][0] = page == 0 ? new Key(SHIFT, (char) 0, null, 1.5f) : page == 1 ? new Key(SYM2, (char) 0, "=\\<", 1.5f) : new Key(SYM, (char) 0, "?123", 1.5f);
        System.arraycopy(mid, 0, r[2], 1, mid.length);
        r[2][mid.length + 1] = new Key(DEL, (char) 0, null, 1.5f);
        r[3] = new Key[] {
            page == 0 ? new Key(SYM, (char) 0, "?123", 1.5f) : new Key(ABC, (char) 0, "ABC", 1.5f),
            new Key(LANG, (char) 0, null, 1.25f), new Key(0, ',', ",", 1), new Key(SPACE, (char) 0, null, 3.75f),
            new Key(0, '.', ".", 1), new Key(ENTER, (char) 0, null, 1.5f),
        };
        rows = r;
    }

    private void layoutKeys() {
        float w = getWidth(), kh = keyH(), u = w / 10f, gx = 2.6f * d, gy = 4.6f * d;
        if (w <= 0) return;
        for (int ri = 0; ri < rows.length; ri++) {
            float x = 0, y = pad() + ri * kh;
            Key[] row = rows[ri];
            for (int i = 0; i < row.length; i++) {
                Key k = row[i]; float kw = k.w * u;
                k.box.set(x + gx, y + gy, x + kw - gx, y + kh - gy);
                k.hit.set(x, y, x + kw, y + kh);
                x += kw;
            }
            // the gaps beside a short row belong to the keys next to them
            for (int i = 0; i < row.length; i++) {
                if (row[i].label != null || row[i].code != 0) continue;
                if (i == 0 && row.length > 1) row[1].hit.left = 0;
                if (i == row.length - 1 && i > 0) row[i - 1].hit.right = w;
            }
        }
    }

    @Override protected void onMeasure(int wSpec, int hSpec) {
        setMeasuredDimension(MeasureSpec.getSize(wSpec), Math.round(4 * keyH() + 2 * pad()));
    }

    @Override protected void onSizeChanged(int w, int hh, int ow, int oh) { layoutKeys(); }
    @Override protected void onLayout(boolean changed, int l, int t, int r, int b) { layoutKeys(); }

    private boolean real(Key k) { return k.code != 0 || k.label != null; }

    private Key find(float x, float y) {
        float top = pad(), kh = keyH();
        int ri = (int) Math.floor((y - top) / kh);
        if (ri < 0) ri = 0; if (ri >= rows.length) ri = rows.length - 1;
        Key[] row = rows[ri];
        for (Key k : row) if (real(k) && x >= k.hit.left && x < k.hit.right) return k;
        return null;
    }

    private void buzz() { if (vibrate) performHapticFeedback(HapticFeedbackConstants.KEYBOARD_TAP); }

    private final Runnable repeat = new Runnable() {
        public void run() { if (down != null && down.code == DEL && listener != null) { listener.onKey(DEL); h.postDelayed(this, 55); } }
    };

    private final Runnable longPress = new Runnable() {
        public void run() {
            if (down == null || listener == null) return;
            Key k = down;
            if (page == 0 && k.out >= 'a' && k.out <= 'z') {
                // holding a letter gives the other case: the capitals are separate Bangla letters (T ট, D ড, N ণ, S শ)
                fired = true; flash = true; buzz();
                listener.onChar(shift > 0 ? k.out : Character.toUpperCase(k.out));
                if (shift == 1) shift = 0;
                invalidate();
            }
            else if (k.code == SPACE || k.code == LANG) { fired = true; flash = true; buzz(); invalidate(); listener.onLongKey(k.code); }
        }
    };

    private void press(Key k) {
        down = k; fired = false; flash = false;
        if (k == null) return;
        buzz();
        if (k.code == DEL) { fired = true; if (listener != null) listener.onKey(DEL); h.postDelayed(repeat, 380); }
        else h.postDelayed(longPress, 320);
        invalidate();
    }

    private void finish(boolean fire) {
        h.removeCallbacks(repeat); h.removeCallbacks(longPress);
        Key k = down; down = null; pid = -1;
        if (fire && k != null && !fired) fire(k);
        invalidate();
    }

    private void fire(Key k) {
        if (k.out != 0) {
            char c = k.out;
            if (page == 0 && shift > 0) c = Character.toUpperCase(c);
            if (listener != null) listener.onChar(c);
            if (page == 0 && shift == 1) shift = 0;
            return;
        }
        switch (k.code) {
            case SHIFT: {
                long now = SystemClock.uptimeMillis();
                if (shift == 0) { shift = 1; shiftAt = now; }
                else if (shift == 1 && now - shiftAt < 450) shift = 2;
                else shift = 0;
                break;
            }
            case SYM: setPage(1); break;
            case SYM2: setPage(2); break;
            case ABC: setPage(0); break;
            default: if (listener != null) listener.onKey(k.code);
        }
    }

    @Override public boolean onTouchEvent(MotionEvent e) {
        int ix = e.getActionIndex();
        switch (e.getActionMasked()) {
            case MotionEvent.ACTION_DOWN:
            case MotionEvent.ACTION_POINTER_DOWN:
                if (down != null) finish(true);          // a second finger lands before the first lifts: type the first key now
                pid = e.getPointerId(ix);
                press(find(e.getX(ix), e.getY(ix)));
                break;
            case MotionEvent.ACTION_MOVE: {
                int i = e.findPointerIndex(pid);
                if (i < 0 || down == null || fired) break;
                Key k = find(e.getX(i), e.getY(i));
                if (k != null && k != down) {            // the finger slid to the next key before lifting
                    h.removeCallbacks(longPress); down = k;
                    if (k.code != DEL) h.postDelayed(longPress, 320);
                    invalidate();
                }
                break;
            }
            case MotionEvent.ACTION_UP:
            case MotionEvent.ACTION_POINTER_UP:
                if (e.getPointerId(ix) == pid) finish(true);
                break;
            case MotionEvent.ACTION_CANCEL:
                finish(false);
                break;
        }
        return true;
    }

    @Override protected void onDetachedFromWindow() { super.onDetachedFromWindow(); h.removeCallbacksAndMessages(null); down = null; }

    @Override protected void onDraw(Canvas c) {
        c.drawColor(th.bg);
        float r = 7 * d, kh = keyH();
        for (Key[] row : rows) for (Key k : row) {
            if (!real(k)) continue;
            boolean pressed = k == down, special = k.out == 0 && k.code != SPACE;
            int bg = k.code == ENTER ? th.accent : special ? th.keySpecial : th.key, fg = k.code == ENTER ? th.onAccent : th.text;
            if (k.code == SHIFT && shift > 0) { bg = th.high; fg = th.onHigh; }
            if (pressed) { bg = flash ? th.high : k.code == ENTER ? Theme.mix(th.accent, 0xFFFFFF, .25f) : th.keyPressed; if (flash) fg = th.onHigh; }
            fill.setColor(bg);
            c.drawRoundRect(k.box, r, r, fill);
            float cx = k.box.centerX(), cy = k.box.centerY();
            ink.setColor(fg); line.setColor(fg); line.setStrokeWidth(1.9f * d);
            if (k.out != 0) {
                String s = k.label;
                if (page == 0 && k.out >= 'a' && k.out <= 'z') s = String.valueOf(shift > 0 ? Character.toUpperCase(k.out) : k.out);
                ink.setTypeface(Typeface.DEFAULT); ink.setTextSize(kh * (page == 0 ? .43f : .39f));
                c.drawText(s, cx, cy - (ink.ascent() + ink.descent()) / 2, ink);
            }
            else if (k.code == SHIFT) icon(c, 0, cx, cy, kh * .40f, shift);
            else if (k.code == DEL) icon(c, 1, cx, cy, kh * .44f, 0);
            else if (k.code == ENTER) icon(c, 2, cx, cy, kh * .42f, 0);
            else {
                String s = k.code == LANG ? (bangla ? "বাং" : "EN") : k.code == SPACE ? (bangla ? "কুয়াশা" : "English") : k.label;
                ink.setTypeface(Typeface.DEFAULT_BOLD);
                ink.setTextSize(kh * (k.code == SPACE ? .27f : .29f));
                if (k.code == SPACE) { ink.setTypeface(Typeface.DEFAULT); ink.setColor(th.textDim); }
                if (k.code == LANG && !pressed) ink.setColor(th.high);
                c.drawText(s, cx, cy - (ink.ascent() + ink.descent()) / 2, ink);
            }
        }
    }

    /** kind 0 = shift arrow, 1 = backspace, 2 = enter. s = size of the square the icon sits in. */
    private void icon(Canvas c, int kind, float cx, float cy, float s, int state) {
        float x = cx - s / 2, y = cy - s / 2;
        path.reset();
        if (kind == 0) {
            path.moveTo(x + .5f * s, y + .08f * s); path.lineTo(x + .94f * s, y + .54f * s); path.lineTo(x + .69f * s, y + .54f * s);
            path.lineTo(x + .69f * s, y + (state == 2 ? .74f : .92f) * s); path.lineTo(x + .31f * s, y + (state == 2 ? .74f : .92f) * s);
            path.lineTo(x + .31f * s, y + .54f * s); path.lineTo(x + .06f * s, y + .54f * s); path.close();
            if (state > 0) { ink.setStyle(Paint.Style.FILL); c.drawPath(path, ink); } else c.drawPath(path, line);
            if (state == 2) c.drawLine(x + .31f * s, y + .93f * s, x + .69f * s, y + .93f * s, line);
        }
        else if (kind == 1) {
            path.moveTo(x + .34f * s, y + .2f * s); path.lineTo(x + .98f * s, y + .2f * s); path.lineTo(x + .98f * s, y + .8f * s);
            path.lineTo(x + .34f * s, y + .8f * s); path.lineTo(x + .02f * s, y + .5f * s); path.close();
            c.drawPath(path, line);
            c.drawLine(x + .52f * s, y + .38f * s, x + .76f * s, y + .62f * s, line);
            c.drawLine(x + .76f * s, y + .38f * s, x + .52f * s, y + .62f * s, line);
        }
        else {
            path.moveTo(x + .84f * s, y + .2f * s); path.lineTo(x + .84f * s, y + .6f * s); path.lineTo(x + .16f * s, y + .6f * s);
            path.moveTo(x + .36f * s, y + .4f * s); path.lineTo(x + .16f * s, y + .6f * s); path.lineTo(x + .36f * s, y + .8f * s);
            c.drawPath(path, line);
        }
    }
}
