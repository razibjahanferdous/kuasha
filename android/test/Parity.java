import io.github.razibjahanferdous.kuasha.*;
import java.io.*;
import java.util.*;

/** Runs the Java engine over the same cases as the Windows engine, so the two outputs can be compared line by line. */
public class Parity {
    static String B(WordDict d, String roman, String prev) {
        d.prev = prev;
        try {
            CandSet cs = d.build(roman, true); StringBuilder f = new StringBuilder(), j = new StringBuilder();
            for (int i = 0; i < cs.full.size(); i++) { f.append(cs.isCompletion.get(i) ? '1' : '0'); if (i > 0) j.append('|'); j.append(cs.full.get(i)); }
            return "B\t" + roman + "\t" + (prev == null ? "" : prev) + "\t" + j + "\t" + f + "\t" + (cs.core == null ? "-" : cs.core);
        } catch (Exception e) { return "B\t" + roman + "\t" + (prev == null ? "" : prev) + "\tEXC " + e; }
    }
    public static void main(String[] a) throws Exception {
        final File dir = new File(a[0]);
        WordDict d = new WordDict();
        long t0 = System.nanoTime();
        d.load(new WordDict.Opener() { public BufferedReader open(String n) throws IOException {
            File f = new File(dir, n); return f.exists() ? new BufferedReader(new InputStreamReader(new FileInputStream(f), "UTF-8")) : null; } }, null);
        long loadMs = (System.nanoTime() - t0) / 1000000;
        StringBuilder sb = new StringBuilder(); ArrayList<String> romans = new ArrayList<String>(); String last = null;
        sb.append("N\t" + d.count() + "\t" + d.pairCount() + "\n");
        BufferedReader r = new BufferedReader(new InputStreamReader(new FileInputStream(a[1]), "UTF-8")); String line; long builds = 0, tb = 0;
        while ((line = r.readLine()) != null) {
            if (line.startsWith("\uFEFF")) line = line.substring(1);
            String[] p = line.split("\t", -1); if (p.length < 2) continue;
            String want = Phonetic.norm(p[1]);
            long t = System.nanoTime();
            sb.append(B(d, p[0], p.length > 4 ? Phonetic.norm(p[4]) : null)).append('\n');
            if (last != null) sb.append(B(d, p[0], last)).append('\n');
            tb += System.nanoTime() - t; builds += last != null ? 2 : 1;
            sb.append("P\t" + p[0] + "\t" + Phonetic.convert(p[0]) + "\t" + Phonetic.key(want) + "\t" + Phonetic.key(want, true) + "\n");
            last = want; romans.add(p[0]);
        }
        final StringBuilder text = new StringBuilder();
        Composer c = new Composer(d, new Composer.Output() { public void replace(int bs, String t) { text.setLength(text.length() - bs); text.append(t); } });
        for (int i = 0; i < romans.size(); i++) {
            String w = romans.get(i);
            for (int q = 0; q < w.length(); q++) c.typeChar(w.charAt(q));
            if (i % 7 == 3) c.cycle(1);
            if (i % 11 == 5) c.backspace();
            if (i % 13 == 6) c.typeChar('.');
            c.commit(); text.append(' ');
            if (i % 6 == 5) { sb.append("C\t" + text + "\n"); text.setLength(0); if (i % 12 == 11) c.clearContext(); }
        }
        sb.append("L\t" + d.learnedCount() + "\n");
        Writer w = new OutputStreamWriter(new FileOutputStream(a[2]), "UTF-8"); w.write(sb.toString()); w.close();
        System.out.println("load " + loadMs + " ms, " + builds + " builds, " + (tb / 1000 / Math.max(1, builds)) + " us each, next(আমি)=" + d.next("আমি").size());
    }
}
