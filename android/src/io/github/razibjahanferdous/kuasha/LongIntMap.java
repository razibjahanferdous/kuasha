package io.github.razibjahanferdous.kuasha;

/** A small long -> int hash map without boxing (the word-pair counts are a few hundred thousand entries). */
final class LongIntMap {
    private long[] k; private int[] v; private int n, mask;

    LongIntMap(int cap) { k = new long[cap]; v = new int[cap]; mask = cap - 1; }
    int size() { return n; }
    void clear() { java.util.Arrays.fill(k, 0L); n = 0; }

    private static int mix(long x) { x ^= x >>> 33; x *= 0xff51afd7ed558ccdL; x ^= x >>> 33; return (int) x; }

    /** Returns 0 when the key is absent. */
    int get(long key) {
        long s = key + 1;
        for (int i = mix(s) & mask; ; i = (i + 1) & mask) {
            if (k[i] == 0) return 0;
            if (k[i] == s) return v[i];
        }
    }

    void put(long key, int val) {
        if ((n + 1) * 10 > k.length * 7) grow();
        long s = key + 1;
        for (int i = mix(s) & mask; ; i = (i + 1) & mask) {
            if (k[i] == 0) { k[i] = s; v[i] = val; n++; return; }
            if (k[i] == s) { v[i] = val; return; }
        }
    }

    private void grow() {
        long[] ok = k; int[] ov = v;
        k = new long[ok.length * 2]; v = new int[ok.length * 2]; mask = k.length - 1; n = 0;
        for (int i = 0; i < ok.length; i++) if (ok[i] != 0) put(ok[i] - 1, ov[i]);
    }
}
