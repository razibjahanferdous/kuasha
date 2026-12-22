package io.github.razibjahanferdous.kuasha;

/** The colour themes (the same six as the Windows app) and the colours derived from them. */
final class Theme {
    static final String[] IDS = { "kuasha", "godhuli", "akash", "shimul", "shorshe", "raat" };
    static final String[] NAMES = { "কুয়াশা", "গোধূলি", "আকাশ", "শিমুল", "সর্ষে", "রাত" };
    // dark, accent, highlight
    static final int[][] BASE = {
        { 0x0A2226, 0x0F766E, 0x5EEAD4 }, { 0x2A1838, 0x8B4FB8, 0xFFB86B }, { 0x0C1E3E, 0x2563D6, 0x8FD0FF },
        { 0x34101A, 0xC2334D, 0xFFB3A8 }, { 0x2B2408, 0xA87B06, 0xFFD85A }, { 0x15181D, 0x4A5565, 0xC3CEDD },
    };

    final int bg, key, keySpecial, keyPressed, text, textDim, accent, onAccent, high, onHigh, strip, line;

    Theme(int dark, int acc, int hi) {
        bg = 0xFF000000 | dark;
        key = mix(dark, 0xFFFFFF, .13f);
        keySpecial = mix(dark, 0xFFFFFF, .055f);
        keyPressed = mix(dark, 0xFFFFFF, .30f);
        text = mix(0xFFFFFF, hi, .10f);
        textDim = mix(dark, 0xFFFFFF, .58f);
        accent = 0xFF000000 | acc;
        onAccent = 0xFFFFFFFF;
        high = 0xFF000000 | hi;
        onHigh = mix(dark, 0x000000, .15f);
        strip = mix(dark, 0x000000, .22f);
        line = mix(dark, 0xFFFFFF, .10f);
    }

    static int indexOf(String id) {
        for (int i = 0; i < IDS.length; i++) if (IDS[i].equals(id)) return i;
        return 0;
    }

    static Theme of(String id) { int[] c = BASE[indexOf(id)]; return new Theme(c[0], c[1], c[2]); }

    static int mix(int a, int b, float t) {
        int r = Math.round(((a >> 16) & 255) * (1 - t) + ((b >> 16) & 255) * t);
        int g = Math.round(((a >> 8) & 255) * (1 - t) + ((b >> 8) & 255) * t);
        int bl = Math.round((a & 255) * (1 - t) + (b & 255) * t);
        return 0xFF000000 | (r << 16) | (g << 8) | bl;
    }
}
