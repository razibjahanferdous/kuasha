using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Kuasha
{
    /// <summary>The Kuasha look: morning mist over deep teal. Colours, shapes and the small hand-drawn controls.</summary>
    /// <summary>Where things live. The program's own files sit beside the exe. What the user makes (settings, learned words) sits there too,
    /// except in a Microsoft Store install, whose folder cannot be written to: then it goes to AppData\Local\Kuasha.</summary>
    static class Place
    {
        public static readonly string App = AppDomain.CurrentDomain.BaseDirectory;
        public static readonly bool Packaged = App.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) >= 0;
        public static readonly string Data = Find();
        static string Find()
        {
            if (!Packaged) return App;
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kuasha");
            try { Directory.CreateDirectory(d); } catch { }
            return d;
        }
        /// <summary>Font folders: the ones that came with Kuasha, and the user's own in a Store install.</summary>
        public static string[] FontDirs { get { return Packaged ? new[] { Path.Combine(App, "fonts"), Path.Combine(Data, "fonts") } : new[] { Path.Combine(App, "fonts") }; } }
    }

    static class Theme
    {
        // Every colour comes from three choices: a dark one (side panel, bar, pop-ups), an accent (switches, buttons) and a highlight (the chosen word).
        public static Color Ink, Ink2, Teal, TealDark, Mint, Mist, Card = Color.White, Text, Muted, Line, Soft;
        /// <summary>Light or dark window: "auto" follows Windows.</summary>
        public static string Mode = "auto"; public static bool Dark;
        public static Color Field, Track, KeyBg, BarBg, BarEdge, BarText, BarDim, BarPickBg, BarPickText;
        // ---- Bangla fonts: the one the user picked, fonts already on this PC, and any font file dropped in the "fonts" folder
        public static string BnFont = "Nirmala UI";
        static PrivateFontCollection extra; static List<string> bnFonts;
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern int AddFontResourceEx(string file, uint fl, IntPtr res);
        [DllImport("gdi32.dll")] static extern uint GetFontUnicodeRanges(IntPtr hdc, IntPtr set);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        static void LoadFonts()
        {
            if (extra != null) return;
            extra = new PrivateFontCollection();
            try
            {
                var found = new List<string>();
                foreach (string dir in Place.FontDirs) if (Directory.Exists(dir)) found.AddRange(Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories));
                foreach (string f in found)
                {
                    string e = Path.GetExtension(f).ToLowerInvariant();
                    if (e != ".ttf" && e != ".otf") continue;
                    try { extra.AddFontFile(f); AddFontResourceEx(f, 0x10, IntPtr.Zero); } catch { }
                }
            }
            catch { }
        }
        static FontStyle Usable(FontFamily f, FontStyle want)
        {
            if (f.IsStyleAvailable(want)) return want;
            foreach (FontStyle s in new[] { FontStyle.Regular, FontStyle.Bold, FontStyle.Italic }) if (f.IsStyleAvailable(s)) return s;
            return want;
        }
        /// <summary>The chosen Bangla font at a size.</summary>
        public static Font Bn(float size, FontStyle style = FontStyle.Regular)
        {
            LoadFonts();
            try { foreach (FontFamily f in extra.Families) if (f.Name == BnFont) return new Font(f, size, Usable(f, style)); } catch { }
            try { return new Font(BnFont, size, style); } catch { return new Font("Nirmala UI", size, style); }
        }
        static bool HasBangla(FontFamily fam, Graphics g)
        {
            IntPtr hdc = IntPtr.Zero, hf = IntPtr.Zero, old = IntPtr.Zero, buf = IntPtr.Zero; bool got = false;
            try
            {
                using (var f = new Font(fam, 10f, Usable(fam, FontStyle.Regular)))
                {
                    hf = f.ToHfont(); hdc = g.GetHdc(); old = SelectObject(hdc, hf);
                    uint size = GetFontUnicodeRanges(hdc, IntPtr.Zero);
                    if (size >= 16)
                    {
                        buf = Marshal.AllocHGlobal((int)size);
                        if (GetFontUnicodeRanges(hdc, buf) != 0)
                        {
                            int n = Marshal.ReadInt32(buf, 12);
                            for (int i = 0; i < n && 16 + i * 4 + 4 <= size; i++)
                            {
                                int lo = (ushort)Marshal.ReadInt16(buf, 16 + i * 4), c = (ushort)Marshal.ReadInt16(buf, 18 + i * 4);
                                if (lo <= 0x0995 && 0x0995 < lo + c) { got = true; break; }
                            }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (old != IntPtr.Zero) SelectObject(hdc, old);
                if (hdc != IntPtr.Zero) g.ReleaseHdc(hdc);
                if (hf != IntPtr.Zero) DeleteObject(hf);
                if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf);
            }
            return got;
        }
        /// <summary>Every font here that can write Bangla. Worked out once, the first time it is asked for.</summary>
        public static List<string> BnFonts()
        {
            if (bnFonts != null) return bnFonts;
            LoadFonts(); var list = new List<string>();
            // checking each font for Bangla letters is slow with hundreds of them, so the answer is kept until the fonts change
            string cache = Path.Combine(Place.Data, "fonts", "fontlist.txt"), key = "";
            try
            {
                int files = 0;
                foreach (string dir in Place.FontDirs) if (Directory.Exists(dir)) files += Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories).Length; if (File.Exists(cache)) files--;
                using (var all = new InstalledFontCollection()) key = "fonts=" + files + "," + all.Families.Length;
                if (File.Exists(cache))
                {
                    string[] lines = File.ReadAllLines(cache, System.Text.Encoding.UTF8);
                    if (lines.Length > 1 && lines[0] == key) { for (int i = 1; i < lines.Length; i++) if (lines[i].Length > 0) list.Add(lines[i]); return bnFonts = list; }
                }
            }
            catch { list.Clear(); }
            using (var bmp = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(bmp))
            {
                try { foreach (FontFamily f in extra.Families) if (!list.Contains(f.Name) && HasBangla(f, g)) list.Add(f.Name); } catch { }
                try { using (var all = new InstalledFontCollection()) foreach (FontFamily f in all.Families) if (!list.Contains(f.Name) && HasBangla(f, g)) list.Add(f.Name); } catch { }
            }
            if (!list.Contains("Nirmala UI")) list.Insert(0, "Nirmala UI");
            list.Sort(StringComparer.OrdinalIgnoreCase);
            try { if (key.Length > 0) { var o = new List<string>(); o.Add(key); o.AddRange(list); Directory.CreateDirectory(Path.GetDirectoryName(cache)); File.WriteAllLines(cache, o.ToArray(), System.Text.Encoding.UTF8); } } catch { }
            return bnFonts = list;
        }
        static bool SystemDark()
        {
            try
            {
                object v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                return v is int && (int)v == 0;
            }
            catch { return false; }
        }
        /// <summary>Colours for things drawn on the dark colour or on the two bright ones.</summary>
        public static Color OnDark, SoftOnDark, DimOnDark, Tint, Edge, OnMint, OnTeal, Surface, Pick;
        public static string Name = "kuasha";

        /// <summary>name, Bangla name, dark, accent, highlight</summary>
        public static readonly string[][] Presets = {
            new[] { "kuasha", "Kuasha", "কুয়াশা", "0A2226", "0F766E", "5EEAD4" },
            new[] { "godhuli", "Godhuli", "গোধূলি", "2A1838", "8B4FB8", "FFB86B" },
            new[] { "akash", "Akash", "আকাশ", "0C1E3E", "2563D6", "8FD0FF" },
            new[] { "shimul", "Shimul", "শিমুল", "34101A", "C2334D", "FFB3A8" },
            new[] { "shorshe", "Shorshe", "সর্ষে", "2B2408", "A87B06", "FFD85A" },
            new[] { "raat", "Raat", "রাত", "15181D", "4A5565", "C3CEDD" },
        };
        static Theme() { Use("kuasha", null, null, null); }

        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
        public static bool IsLight(Color c) { return c.R * 0.299 + c.G * 0.587 + c.B * 0.114 > 150; }
        public static string Hex(Color c) { return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
        public static Color Parse(string hex, Color fallback)
        {
            int v;
            if (hex == null || hex.Length != 6 || !int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out v)) return fallback;
            return Color.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255);
        }

        /// <summary>Switches the look: a ready-made theme by name, or "custom" with the three colours given.</summary>
        public static void Use(string name, string dark, string accent, string high)
        {
            string[] p = Presets[0];
            foreach (string[] q in Presets) if (q[0] == name) p = q;
            Color d = Parse(p[3], Color.Black), a = Parse(p[4], Color.Teal), h = Parse(p[5], Color.White);
            if (name == "custom") { d = Parse(dark, d); a = Parse(accent, a); h = Parse(high, h); Name = "custom"; } else Name = p[0];
            Ink = d; Ink2 = Mix(d, a, 0.42); Teal = a; TealDark = Mix(a, Color.Black, 0.2); Mint = h;
            Mist = Mix(Color.FromArgb(250, 250, 250), a, 0.035); Soft = Mix(Color.White, a, 0.11); Line = Mix(Color.White, Mix(a, Color.Gray, 0.6), 0.17);
            Text = Mix(Color.Black, d, 0.35); Muted = Mix(Color.FromArgb(108, 114, 116), a, 0.14);
            bool lightDark = IsLight(Mix(Ink, Ink2, 0.5));
            OnDark = lightDark ? Mix(Color.Black, d, 0.25) : Mix(Color.White, h, 0.08);
            Tint = lightDark ? Mix(a, Color.Black, 0.25) : Mix(h, Color.White, 0.3);
            SoftOnDark = Mix(OnDark, Ink2, 0.2); DimOnDark = Mix(OnDark, Ink2, 0.48); Edge = Mix(Ink2, lightDark ? Color.Black : h, 0.24);
            Surface = Mix(d, Ink2, 0.16); Pick = Mix(Surface, h, 0.16);
            Dark = Mode == "dark" || (Mode != "light" && SystemDark());
            if (Dark)
            {
                // Raat: neutral graphite, one bright accent, almost no edges
                Mist = Mix(Color.FromArgb(18, 20, 22), d, 0.06); Card = Mix(Color.FromArgb(26, 29, 32), d, 0.06); Line = Color.FromArgb(38, 42, 46);
                Soft = Mix(Card, h, 0.12); Text = Color.FromArgb(236, 238, 240); Muted = Color.FromArgb(138, 145, 151);
                Field = Color.FromArgb(12, 14, 16); Track = Color.FromArgb(58, 64, 70); KeyBg = Color.FromArgb(38, 43, 48);
                Teal = Mix(a, h, 0.34); TealDark = Mix(h, Color.White, 0.08);
                BarBg = Card; BarEdge = Color.FromArgb(46, 51, 56); BarText = Color.FromArgb(221, 225, 228); BarDim = Color.FromArgb(124, 132, 139);
                BarPickBg = Mix(BarBg, h, 0.20); BarPickText = IsLight(h) ? h : Color.White;
            }
            else
            {
                // Kagoj: warm paper, ink text, hairlines where other apps put boxes
                Mist = Mix(Color.FromArgb(246, 242, 234), a, 0.015); Card = Mist; Line = Color.FromArgb(224, 217, 204);
                Text = Color.FromArgb(31, 29, 26); Muted = Color.FromArgb(122, 116, 106);
                Teal = Mix(a, Color.Black, 0.14); TealDark = Mix(a, Color.Black, 0.32); Soft = Mix(Mist, Teal, 0.10);
                Field = Color.FromArgb(234, 228, 216); Track = Color.FromArgb(205, 197, 182); KeyBg = Color.FromArgb(255, 253, 248);
                BarBg = KeyBg; BarEdge = Color.FromArgb(214, 206, 190); BarText = Text; BarDim = Color.FromArgb(154, 147, 136);
                BarPickBg = Teal; BarPickText = IsLight(Teal) ? Text : Mist;
            }
            Wear();
            OnMint = IsLight(Mint) ? Mix(Color.Black, d, 0.5) : Color.White; OnTeal = IsLight(Teal) ? Mix(Color.Black, d, 0.5) : Color.White;
        }
        public static readonly Font FText = new Font("Segoe UI", 9.75f), FSub = new Font("Nirmala UI", 9f), FBold = new Font("Segoe UI Semibold", 9.5f),
            FKey = new Font("Segoe UI Semibold", 8.75f), FSmall = new Font("Segoe UI", 8.5f);
        public const TextFormatFlags One = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        public const TextFormatFlags Wrap = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.WordBreak;
        public const TextFormatFlags Mid = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine;

        /// <summary>The width a single line of text needs.</summary>
        public static int W(string text, Font f)
        {
            return TextRenderer.MeasureText(text, f, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
        }

        /// <summary>A style can square the corners and thicken the outlines of everything.</summary>
        public static float Corner = 1f; public static bool Bold; static string titleFace; static bool titleBold;
        public static void Fill(Graphics g, Rectangle r, int rad, Color c)
        {
            rad = Math.Min((int)(rad * Corner), Math.Min(r.Width, r.Height) / 2);
            if (rad < 1) { using (var b = new SolidBrush(c)) g.FillRectangle(b, r); return; }
            using (GraphicsPath p = FloatForm.Round(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
        }
        public static void Stroke(Graphics g, Rectangle r, int rad, Color c)
        {
            rad = Math.Min((int)(rad * Corner), Math.Min(r.Width, r.Height) / 2);
            using (var pen = new Pen(c, Bold ? 2f : 1f))
            {
                if (rad < 1) { g.DrawRectangle(pen, r); return; }
                using (GraphicsPath p = FloatForm.Round(r, rad)) g.DrawPath(pen, p);
            }
        }
        /// <summary>The font of the big titles: each style brings its own.</summary>
        public static Font Title(float light, float dark)
        {
            if (titleFace != null) return new Font(titleFace, light, titleBold ? FontStyle.Bold : FontStyle.Regular);
            return Dark ? new Font("Segoe UI Semibold", dark) : new Font("Georgia", light);
        }
        /// <summary>Any Bangla font by name, bundled or installed.</summary>
        public static Font Face(string name, float size)
        {
            string was = BnFont; BnFont = name;
            try { return Bn(size); } finally { BnFont = was; }
        }
        public static bool Has(string font)
        {
            LoadFonts();
            try { foreach (FontFamily f in extra.Families) if (f.Name == font) return true; using (var ff = new FontFamily(font)) return true; } catch { return false; }
        }
        // style, paper, ink, accent, accent as text, highlight, dark?, corner, bold outlines?, title font, bold title?
        static readonly string[][] Looks =
        {
            new[] { "paper",    "F4EDDC", "2A2622", "A67C00", "7A5A00", "FFE680", "0", "0.6", "0", "Georgia", "0" },
            new[] { "cartoon",  "FFFFFF", "111111", "FFC800", "A35F00", "FFE14D", "0", "1.4", "1", "Comic Sans MS", "1" },
            new[] { "hero",     "FFF4C2", "141414", "E11D2E", "B3121F", "FFD400", "0", "0.25", "1", "Impact", "0" },
            new[] { "jungle",   "123020", "EAF5E4", "8FD468", "B7E89A", "CBEF9E", "1", "1.5", "0", "Georgia", "0" },
            new[] { "rickshaw", "FFF0F6", "4A0A26", "D81B60", "AD1457", "FFEB3B", "0", "1.5", "0", "Georgia", "1" },
            new[] { "kantha",   "F3E6D0", "3A2A1A", "B3261E", "8E1E18", "1E4D8C", "0", "0.5", "0", "Georgia", "0" },
            new[] { "alpona",   "9E1B1B", "FFFFFF", "FFE08A", "FFE9B0", "FFFFFF", "1", "1.6", "0", "Georgia", "0" },
            new[] { "stamp",    "FDF8EE", "2B2B2B", "C0392B", "9C2B20", "C0392B", "0", "0", "0", "Courier New", "1" },
            new[] { "sticky",   "FFF6A8", "3B3200", "F08A00", "A85F00", "FFA740", "0", "0.2", "0", "Segoe Print", "1" },
            new[] { "chalk",    "2B5748", "F5F5F0", "FFF59D", "FFF59D", "FFF59D", "1", "0.4", "0", "Segoe Print", "0" },
            new[] { "neon",     "0B0B14", "F4E9FF", "FF2D95", "5CF0FF", "00E5FF", "1", "1.6", "0", "Segoe UI Light", "0" },
            new[] { "pixel",    "1D2B53", "FFF1E8", "FFEC27", "FFEC27", "FF004D", "1", "0", "0", "Consolas", "1" },
            new[] { "gold",     "15110A", "FBEFC8", "E3B341", "F2CD6B", "FFE9A0", "1", "1.4", "0", "Georgia", "0" },
            new[] { "cloud",    "EEF6FD", "2F4459", "4A9BE0", "1F6FB5", "C4E4FF", "0", "1.8", "0", "Segoe UI Light", "0" },
        };
        /// <summary>A style other than Plain repaints the whole app: this window, the menus, the tray icon.</summary>
        static void Wear()
        {
            Corner = 1f; Bold = false; titleFace = null; titleBold = false;
            foreach (string[] k in Looks)
            {
                if (k[0] != BarLook.Skin) continue;
                Color bg = Parse(k[1], Mist), tx = Parse(k[2], Text), ac = Parse(k[3], Teal), link = Parse(k[4], TealDark), hi = Parse(k[5], Mint);
                Dark = k[6] == "1"; Corner = float.Parse(k[7], System.Globalization.CultureInfo.InvariantCulture); Bold = k[8] == "1"; titleFace = k[9]; titleBold = k[10] == "1";
                Mist = bg; Card = Dark ? Mix(bg, Color.White, 0.07) : bg; Text = tx; Muted = Mix(tx, bg, 0.42);
                Line = Bold ? tx : Mix(bg, tx, 0.16); Teal = ac; TealDark = link; Mint = hi; Soft = Mix(bg, ac, 0.16);
                Field = Dark ? Mix(bg, Color.Black, 0.28) : Mix(bg, tx, 0.08); Track = Mix(bg, tx, 0.28); KeyBg = Dark ? Mix(bg, Color.White, 0.14) : Mix(bg, Color.White, 0.65);
                Ink = Dark ? Mix(bg, Color.Black, 0.3) : tx; Ink2 = Mix(Ink, ac, 0.4);
            }
        }

        /// <summary>Deep teal with soft drifting light: the mist the app is named after.</summary>
        public static void Fog(Graphics g, Rectangle r)
        {
            if (r.Width < 2 || r.Height < 2) return;
            // one flat, calm surface: no gradients, no glow
            using (var b = new SolidBrush(Surface)) g.FillRectangle(b, r);
        }
        static void Blob(Graphics g, float cx, float cy, float rad, Color c)
        {
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(cx - rad, cy - rad, rad * 2, rad * 2);
                using (var b = new PathGradientBrush(p)) { b.CenterColor = c; b.SurroundColors = new[] { Color.FromArgb(0, c) }; g.FillPath(b, p); }
            }
        }

        /// <summary>The ক mark, drawn as a shape so it stays crisp on any background.</summary>
        public static void Ka(Graphics g, Rectangle r, Color c, float fill)
        {
            using (var p = new GraphicsPath())
            {
                p.AddString("ক", new FontFamily("Nirmala UI"), 1, 100, new PointF(0, 0), StringFormat.GenericTypographic);
                RectangleF b = p.GetBounds(); float k = r.Width * fill / Math.Max(b.Width, b.Height);
                using (var m = new Matrix())
                {
                    m.Translate(r.X + (r.Width - b.Width * k) / 2 - b.X * k, r.Y + (r.Height - b.Height * k) / 2 - b.Y * k); m.Scale(k, k); p.Transform(m);
                }
                using (var br = new SolidBrush(c)) g.FillPath(br, p);
            }
        }
        static Bitmap mark; static bool markTried;
        public static void Logo(Graphics g, Rectangle r)
        {
            if (mark == null && !markTried)
            {
                markTried = true;
                try { using (Stream s = typeof(Theme).Assembly.GetManifestResourceStream("kuasha-mark.png")) if (s != null) mark = new Bitmap(s); } catch { }
            }
            if (mark != null)
            {
                var old = g.InterpolationMode; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(mark, r); g.InterpolationMode = old; return;
            }
            Fill(g, r, r.Width * 22 / 100, Teal);
            Ka(g, r, OnTeal, 0.58f);
        }

        /// <summary>Draws a shortcut as keyboard keys, ending at <paramref name="right"/>. Returns the left edge.</summary>
        public static int Keys(Graphics g, string combo, int right, int cy, float sc, bool draw)
        {
            string[] parts = combo.Split('+'); int h = (int)(26 * sc), gap = (int)(5 * sc), x = right;
            for (int i = parts.Length - 1; i >= 0; i--)
            {
                int w = Math.Max(h, W(parts[i], FKey) + (int)(16 * sc));
                x -= w;
                if (draw)
                {
                    var r = new Rectangle(x, cy - h / 2, w, h);
                    Fill(g, r, (int)(6 * sc), Dark ? KeyBg : Mist);
                    Stroke(g, r, (int)(6 * sc), Line);
                    TextRenderer.DrawText(g, parts[i], FKey, r, Text, Mid);
                }
                x -= gap;
            }
            return x + gap;
        }
    }

    /// <summary>How the suggestion bar looks. Shared by the real bar and the preview in Settings.</summary>
    static class BarLook
    {
        public static readonly float[] Sizes = { 11f, 13f, 16f };
        const TextFormatFlags TF = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
        public class Lay { public Rectangle[] Rects; public int RomanW, RomanX, HintX, HintW, Pad; public Size Size; }
        /// <summary>The bar's shape: plain, paper (torn), cartoon (speech bubble), hero (comic panel), jungle (leaf).</summary>
        public static string Skin = "plain";
        public static readonly string[] Skins = { "plain", "paper", "cartoon", "hero", "jungle", "rickshaw", "kantha", "alpona", "stamp", "sticky", "chalk", "neon", "pixel", "cloud", "gold", "custom" };
        public static readonly string[] SkinNames = { "Plain", "Paper", "Cartoon", "Comic book", "Jungle", "Rickshaw", "Kantha", "Alpona", "Stamp", "Sticky note", "Chalkboard", "Neon", "Pixel", "Cloud", "Gold", "Your picture" };
        public static readonly string[] SkinBn = { "সাদামাটা", "ছেঁড়া কাগজ", "কার্টুন", "কমিক বই", "জঙ্গল", "রিকশা আর্ট", "নকশিকাঁথা", "আলপনা", "ডাকটিকিট", "স্টিকি নোট", "চকবোর্ড", "নিয়ন", "পিক্সেল", "মেঘ", "সোনালি", "নিজের ছবি" };
        /// <summary>1 just after the chosen word changed, falling to 0: the little pop.</summary>
        public static float Kick;
        /// <summary>The picture behind the "custom" style.</summary>
        public static string CustomImage = "";
        static string loadedPath; static Bitmap loaded; static bool loadedBright;
        public static void Forget() { loadedPath = null; }
        static Bitmap Picture()
        {
            if (loadedPath == CustomImage) return loaded;
            loadedPath = CustomImage; if (loaded != null) { loaded.Dispose(); loaded = null; }
            try
            {
                if (CustomImage.Length == 0 || !File.Exists(CustomImage)) return null;
                // a small copy is all a bar needs, and it lets go of the file
                using (var fs = new FileStream(CustomImage, FileMode.Open, FileAccess.Read, FileShare.Read)) using (Image src = Image.FromStream(fs))
                {
                    double k = Math.Min(1.0, 900.0 / Math.Max(1, src.Width));
                    loaded = new Bitmap(Math.Max(1, (int)(src.Width * k)), Math.Max(1, (int)(src.Height * k)), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(loaded)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(src, 0, 0, loaded.Width, loaded.Height); }
                }
                using (var one = new Bitmap(1, 1)) { using (Graphics g = Graphics.FromImage(one)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(loaded, 0, 0, 1, 1); } loadedBright = Theme.IsLight(one.GetPixel(0, 0)); }
            }
            catch { if (loaded != null) { loaded.Dispose(); loaded = null; } }
            return loaded;
        }
        /// <summary>The Bangla font that suits a style, or null to keep the person's own.</summary>
        public static string FontFor(string skin)
        {
            switch (skin)
            {
                case "paper": case "stamp": return "Tiro Bangla";
                case "kantha": case "alpona": return "Noto Serif Bengali";
                case "cartoon": case "hero": case "rickshaw": case "sticky": case "jungle": return "Hind Siliguri";
                case "chalk": case "neon": case "pixel": case "cloud": return "Anek Bangla";
            }
            return null;
        }
        /// <summary>Lay photographed paper, cloth, leaf and so on over the drawn styles.</summary>
        public static bool Real = true;
        static readonly Dictionary<string, TextureBrush> texes = new Dictionary<string, TextureBrush>();
        /// <summary>Fills the shape with the photographed material of that name, if its picture is in the textures folder.</summary>
        static void Tex(Graphics g, GraphicsPath p, string name, float alpha, float sc)
        {
            if (!Real) return;
            string key = name + alpha; TextureBrush tb;
            if (!texes.TryGetValue(key, out tb))
            {
                tb = null;
                try
                {
                    string f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "textures", name + ".jpg");
                    if (File.Exists(f))
                        using (var src = new Bitmap(f))
                        {
                            var small = new Bitmap(704, 352, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                            using (Graphics sg = Graphics.FromImage(small)) { sg.InterpolationMode = InterpolationMode.HighQualityBicubic; sg.DrawImage(src, 0, 0, 704, 352); }
                            var ia = new System.Drawing.Imaging.ImageAttributes();
                            var cm = new System.Drawing.Imaging.ColorMatrix(); cm.Matrix33 = alpha; ia.SetColorMatrix(cm);
                            tb = new TextureBrush(small, new Rectangle(0, 0, 704, 352), ia); tb.WrapMode = WrapMode.TileFlipXY;
                        }
                }
                catch { tb = null; }
                texes[key] = tb;
            }
            if (tb == null) return;
            try { tb.ResetTransform(); tb.ScaleTransform(0.55f * sc, 0.55f * sc); g.FillPath(tb, p); } catch { }
        }
        /// <summary>Gold is earned by writing a thousand words.</summary>
        public static bool GoldLocked;
        /// <summary>True when the bar's words should be bold (comic styles).</summary>
        public static bool Heavy;
        /// <summary>The style to show right now: the chosen one, the night one after dark, a festival one on its day.</summary>
        public static string Effective(string day, string night, bool festive, DateTime now)
        {
            string s = night != null && night.Length > 0 && Array.IndexOf(Skins, night) >= 0 && (now.Hour >= 18 || now.Hour < 6) ? night : day;
            s = Seasonal(s, festive, now);
            return s == "gold" && GoldLocked ? "plain" : s;
        }
        /// <summary>Sets the style and its font. Call before Theme.Use, which takes its colours from the style.</summary>
        public static void Dress(string day, string night, bool festive, bool matchFont, string font, string image)
        {
            CustomImage = image ?? ""; Skin = Effective(day, night, festive, DateTime.Now);
            string f = matchFont ? FontFor(Skin) : null; bool fits = f != null && Theme.Has(f);
            Theme.BnFont = fits ? f : font; Heavy = fits && (Skin == "cartoon" || Skin == "hero" || Skin == "rickshaw");
        }
        /// <summary>The tray icon's tile and letter colours for the style.</summary>
        public static void IconColors(out Color bg, out Color fg)
        {
            bg = Theme.Teal; fg = Color.White;
            switch (Skin)
            {
                case "paper": bg = C(0xF4EDDC); fg = C(0x2A2622); break;
                case "cartoon": bg = C(0xFFC800); fg = Color.Black; break;
                case "hero": bg = C(0xE11D2E); fg = C(0xFFD400); break;
                case "jungle": bg = C(0x2E7D32); fg = C(0xEAF5E4); break;
                case "rickshaw": bg = C(0xD81B60); fg = C(0xFFEB3B); break;
                case "kantha": bg = C(0xF3E6D0); fg = C(0xB3261E); break;
                case "alpona": bg = C(0xB71C1C); fg = Color.White; break;
                case "stamp": bg = C(0xFDF8EE); fg = C(0xC0392B); break;
                case "sticky": bg = C(0xFFF176); fg = C(0x3B3200); break;
                case "chalk": bg = C(0x2B5748); fg = C(0xF5F5F0); break;
                case "neon": bg = C(0x0B0B14); fg = C(0xFF2D95); break;
                case "pixel": bg = C(0x1D2B53); fg = C(0xFFEC27); break;
                case "cloud": bg = C(0x6FB4EE); fg = Color.White; break;
                case "gold": bg = C(0x1A1408); fg = C(0xE3B341); break;
            }
        }
        public static int Pad(float sc) { return (int)(11 * sc); }
        /// <summary>How far a style's shape eats into its two ends.</summary>
        public static int Inset(float sc)
        {
            return (int)((Skin == "hero" ? 10 : Skin == "jungle" || Skin == "alpona" ? 16 : Skin == "rickshaw" ? 15 : Skin == "cloud" ? 9 : Skin == "gold" ? 7 : Skin == "stamp" || Skin == "neon" || Skin == "chalk" ? 5 : Skin == "cartoon" || Skin == "pixel" ? 3 : 0) * sc);
        }
        /// <summary>An empty piece of the style, w by h, for a pop-up to write on.</summary>
        public static Bitmap Plate(int w, int h, float sc, out Color ink, out Color dim)
        {
            int P = Pad(sc); Color pick;
            var a = new Bitmap(Math.Max(1, w), Math.Max(1, h), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(a))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.Clear(Color.Transparent);
                float co = Theme.Corner; bool bo = Theme.Bold; Theme.Corner = 1f; Theme.Bold = false;
                try { Body(g, new RectangleF(P, P, w - 2 * P - 1, h - 2 * P - 1), RectangleF.Empty, sc, 0, w, h, out ink, out dim, out pick); } finally { Theme.Corner = co; Theme.Bold = bo; }
            }
            return a;
        }

        /// <summary>On a few days of the year the bar dresses up by itself.</summary>
        public static string Seasonal(string chosen, bool festive, DateTime day)
        {
            if (!festive) return chosen;
            if (day.Month == 4 && day.Day >= 13 && day.Day <= 15) return "alpona";   // Pohela Boishakh
            if (day.Month == 2 && day.Day == 21) return "alpona";                    // Ekushey
            if (day.Month == 6 && day.Day >= 15 && day.Day <= 17) return "cloud";    // the rains begin
            return chosen;
        }
        static GraphicsPath Scallop(RectangleF r, float want, bool outward)
        {
            int nx = Math.Max(2, (int)Math.Round(r.Width / want)), ny = Math.Max(2, (int)Math.Round(r.Height / want));
            float w = r.Width / nx, h = r.Height / ny, s = outward ? 180 : -180; var p = new GraphicsPath();
            for (int i = 0; i < nx; i++) p.AddArc(r.Left + i * w, r.Top - w / 2, w, w, 180, s);
            for (int i = 0; i < ny; i++) p.AddArc(r.Right - h / 2, r.Top + i * h, h, h, 270, s);
            for (int i = nx - 1; i >= 0; i--) p.AddArc(r.Left + i * w, r.Bottom - w / 2, w, w, 0, s);
            for (int i = ny - 1; i >= 0; i--) p.AddArc(r.Left - h / 2, r.Top + i * h, h, h, 90, s);
            p.CloseFigure(); return p;
        }
        static void Flower(Graphics g, float cx, float cy, float r, Color petal, Color heart)
        {
            using (var b = new SolidBrush(petal))
                for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3; g.FillEllipse(b, cx + (float)Math.Cos(a) * r * 0.62f - r * 0.42f, cy + (float)Math.Sin(a) * r * 0.62f - r * 0.42f, r * 0.84f, r * 0.84f); }
            using (var b = new SolidBrush(heart)) g.FillEllipse(b, cx - r * 0.3f, cy - r * 0.3f, r * 0.6f, r * 0.6f);
        }
        static void Glow(Graphics g, GraphicsPath p, Color c, float sc)
        {
            float[] w = { 10f, 6.5f, 3.6f }; int[] al = { 26, 46, 80 };
            for (int i = 0; i < 3; i++) using (var pen = new Pen(Color.FromArgb(al[i], c), w[i] * sc)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); }
            using (var pen = new Pen(Theme.Mix(c, Color.White, 0.55), 1.7f * sc)) g.DrawPath(pen, p);
        }
        static GraphicsPath Pixels(RectangleF f, float s)
        {
            float L = (float)Math.Round(f.Left), T = (float)Math.Round(f.Top), R = (float)Math.Round(f.Right), B = (float)Math.Round(f.Bottom); s = (float)Math.Round(s);
            var p = new GraphicsPath();
            p.AddPolygon(new[] { new PointF(L + 2 * s, T), new PointF(R - 2 * s, T), new PointF(R - 2 * s, T + s), new PointF(R - s, T + s), new PointF(R - s, T + 2 * s), new PointF(R, T + 2 * s),
                new PointF(R, B - 2 * s), new PointF(R - s, B - 2 * s), new PointF(R - s, B - s), new PointF(R - 2 * s, B - s), new PointF(R - 2 * s, B), new PointF(L + 2 * s, B),
                new PointF(L + 2 * s, B - s), new PointF(L + s, B - s), new PointF(L + s, B - 2 * s), new PointF(L, B - 2 * s), new PointF(L, T + 2 * s), new PointF(L + s, T + 2 * s), new PointF(L + s, T + s), new PointF(L + 2 * s, T + s) });
            return p;
        }
        static GraphicsPath Cloud(RectangleF r, float sc)
        {
            var p = new GraphicsPath(FillMode.Winding); var rnd = new Random(11);
            RectangleF core = RectangleF.Inflate(r, -1 * sc, -5 * sc);
            using (GraphicsPath pill = FloatForm.Round(Rectangle.Round(core), (int)(core.Height / 2))) p.AddPath(pill, false);
            for (float x = r.Left + 16 * sc; x < r.Right - 12 * sc; )
            {
                float rr = (10 + (float)rnd.NextDouble() * 5) * sc;
                p.AddEllipse(x - rr, r.Top + 10 * sc - rr * 0.95f, rr * 2, rr * 2); x += rr * 1.45f;
            }
            for (float x = r.Left + 22 * sc; x < r.Right - 16 * sc; )
            {
                float rr = (8 + (float)rnd.NextDouble() * 4) * sc;
                p.AddEllipse(x - rr, r.Bottom - 9 * sc - rr * 1.02f, rr * 2, rr * 2); x += rr * 1.6f;
            }
            return p;
        }

        public static Lay Measure(string roman, IList<string> items, Font fB, Font fR, float sc, bool hint)
        {
            var l = new Lay(); l.Pad = (int)(11 * sc);
            int ex = Inset(sc);
            int x = l.Pad + ex + (int)(14 * sc);
            l.RomanX = x; l.RomanW = TextRenderer.MeasureText(roman, fR, Size.Empty, TF).Width;
            x += l.RomanW + (int)(20 * sc);
            int h = fB.Height + (int)(18 * sc);
            l.Rects = new Rectangle[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                int w = TextRenderer.MeasureText(items[i], fB, Size.Empty, TF).Width + (int)(22 * sc);
                l.Rects[i] = new Rectangle(x, l.Pad + (int)(5 * sc), w, h - (int)(10 * sc));
                x += w + (int)(2 * sc);
            }
            if (hint)
            {
                l.HintW = TextRenderer.MeasureText("Tab", fR, Size.Empty, TF).Width + (int)(12 * sc);
                l.HintX = x + (int)(6 * sc); x = l.HintX + l.HintW + (int)(4 * sc);
            }
            l.Size = new Size(x + (int)(8 * sc) + ex + l.Pad, h + l.Pad * 2);
            return l;
        }

        static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        static void Soft(Graphics g, GraphicsPath p, float sc)
        {
            // a soft shadow: the outline drawn wide and faint, a little lower
            GraphicsState st = g.Save(); g.TranslateTransform(0, 2.5f * sc);
            for (int k = 5; k >= 1; k--)
                using (var pen = new Pen(Color.FromArgb(9, 0, 0, 0), k * 2.2f * sc)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); }
            using (var b = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillPath(b, p);
            g.Restore(st);
        }
        static void Hard(Graphics g, GraphicsPath p, float d)
        {
            GraphicsState st = g.Save(); g.TranslateTransform(d, d);
            using (var b = new SolidBrush(Color.Black)) g.FillPath(b, p);
            g.Restore(st);
        }
        static GraphicsPath Torn(RectangleF r, float sc, int seed, float amp)
        {
            var rnd = new Random(seed); var pts = new List<PointF>(); float step = 4.5f * sc; amp *= sc;
            Func<float> j = delegate { return (float)(rnd.NextDouble() * 2 - 1) * amp; };
            Func<float> s = delegate { return step * (0.5f + (float)rnd.NextDouble()); };
            for (float x = r.Left; x < r.Right; x += s()) pts.Add(new PointF(x, r.Top + j()));
            for (float y = r.Top; y < r.Bottom; y += s()) pts.Add(new PointF(r.Right + j() * 0.7f, y));
            for (float x = r.Right; x > r.Left; x -= s()) pts.Add(new PointF(x, r.Bottom + j()));
            for (float y = r.Bottom; y > r.Top; y -= s()) pts.Add(new PointF(r.Left + j() * 0.7f, y));
            var p = new GraphicsPath(); p.AddPolygon(pts.ToArray()); return p;
        }
        static GraphicsPath Slant(RectangleF r, float s)
        {
            var p = new GraphicsPath();
            p.AddPolygon(new[] { new PointF(r.Left + s, r.Top), new PointF(r.Right, r.Top), new PointF(r.Right - s, r.Bottom), new PointF(r.Left, r.Bottom) });
            return p;
        }
        static GraphicsPath Leaf(RectangleF r)
        {
            // a long leaf: both ends come to a point
            float e = r.Height * 0.95f, cy = r.Top + r.Height / 2; var p = new GraphicsPath();
            p.AddBezier(r.Left, cy, r.Left + e * 0.25f, r.Top + r.Height * 0.1f, r.Left + e * 0.6f, r.Top, r.Left + e, r.Top);
            p.AddLine(r.Left + e, r.Top, r.Right - e, r.Top);
            p.AddBezier(r.Right - e, r.Top, r.Right - e * 0.6f, r.Top, r.Right - e * 0.25f, r.Top + r.Height * 0.1f, r.Right, cy);
            p.AddBezier(r.Right, cy, r.Right - e * 0.25f, r.Bottom - r.Height * 0.1f, r.Right - e * 0.6f, r.Bottom, r.Right - e, r.Bottom);
            p.AddLine(r.Right - e, r.Bottom, r.Left + e, r.Bottom);
            p.AddBezier(r.Left + e, r.Bottom, r.Left + e * 0.6f, r.Bottom, r.Left + e * 0.25f, r.Bottom - r.Height * 0.1f, r.Left, cy);
            p.CloseFigure(); return p;
        }
        static GraphicsPath Bubble(RectangleF r, float rad, float sc)
        {
            // a speech bubble: the little tail points up at what you are typing
            float d = rad * 2; var p = new GraphicsPath();
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddLines(new[] { new PointF(r.Left + rad + 4 * sc, r.Top), new PointF(r.Left + rad + 7 * sc, r.Top - 8 * sc), new PointF(r.Left + rad + 17 * sc, r.Top) });
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
        static void SmallLeaf(Graphics g, float x, float y, float len, float angle, Color c, Color vein)
        {
            GraphicsState st = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(angle);
            using (var p = new GraphicsPath())
            {
                p.AddBezier(0, 0, len * 0.3f, -len * 0.42f, len * 0.75f, -len * 0.3f, len, 0);
                p.AddBezier(len, 0, len * 0.75f, len * 0.3f, len * 0.3f, len * 0.42f, 0, 0);
                using (var b = new SolidBrush(c)) g.FillPath(b, p);
                using (var pen = new Pen(vein, 1f)) g.DrawLine(pen, len * 0.08f, 0, len * 0.9f, 0);
            }
            g.Restore(st);
        }

        /// <summary>Draws the whole bar, shadow and shape included, as a picture with see-through edges.</summary>
        public static Bitmap Compose(Lay l, string roman, IList<string> items, IList<bool> comp, int sel, Font fB, Font fR, float sc, bool hint)
        {
            int W = Math.Max(1, l.Size.Width), H = Math.Max(1, l.Size.Height), P = l.Pad;
            var a = new Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var body = new RectangleF(P, P, W - 2 * P - 1, H - 2 * P - 1);
            Color ink = Theme.BarText, dim = Theme.BarDim, pickInk = Theme.BarPickText;
            using (Graphics g = Graphics.FromImage(a))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.Clear(Color.Transparent);
                RectangleF pr = sel >= 0 && sel < l.Rects.Length ? (RectangleF)l.Rects[sel] : RectangleF.Empty;
                float kick = Math.Max(0, Math.Min(1, Kick));
                if (!pr.IsEmpty && kick > 0) pr.Inflate(kick * 3f * sc, kick * 1.6f * sc);
                float co = Theme.Corner; bool bo = Theme.Bold; Theme.Corner = 1f; Theme.Bold = false;
                try { Body(g, body, pr, sc, kick, W, H, out ink, out dim, out pickInk); } finally { Theme.Corner = co; Theme.Bold = bo; }
            }
            Color cInk = ink, cDim = dim, cPick = pickInk;
            Write(a, delegate(Graphics g)
            {
                    TextRenderer.DrawText(g, roman, fR, new Rectangle(l.RomanX, 0, l.RomanW + 2, H), cDim, TF);
                    for (int i = 0; i < l.Rects.Length; i++)
                    {
                        Color fg = i == sel ? cPick : comp != null && i < comp.Count && comp[i] ? cDim : cInk;
                        TextRenderer.DrawText(g, items[i], fB, l.Rects[i], fg, TF | TextFormatFlags.HorizontalCenter);
                    }
                    if (hint && l.Rects.Length > 0) TextRenderer.DrawText(g, "Tab", fR, new Rectangle(l.HintX, 0, l.HintW, H), cDim, TF | TextFormatFlags.HorizontalCenter);
            });
            return a;
        }

        /// <summary>Draws the shape of the current style into body, and the mark behind the chosen word at pr.</summary>
        static void Body(Graphics g, RectangleF body, RectangleF pr, float sc, float kick, int W, int H, out Color ink, out Color dim, out Color pickInk)
        {
            ink = Theme.BarText; dim = Theme.BarDim; pickInk = Theme.BarPickText;
                if (Skin == "paper")
                {
                    ink = C(0x2A2622); dim = C(0x9A8F7C); pickInk = ink;
                    using (GraphicsPath p = Torn(body, sc, W * 31 + 7 + (kick > 0.05f ? (int)(kick * 6) : 0), 2.4f))
                    {
                        Soft(g, p, sc);
                        using (var b = new SolidBrush(C(0xFBF6E9))) g.FillPath(b, p); Tex(g, p, "paper", 0.9f, sc);
                        // the paper's grain: a few faint fibres, and the darker lip where it was torn
                        var rnd = new Random(W);
                        using (var pen = new Pen(Color.FromArgb(16, 120, 96, 60), 1f))
                            for (int i = 0; i < W / 7; i++) { float x = Pad(sc) + (float)rnd.NextDouble() * body.Width, y = Pad(sc) + (float)rnd.NextDouble() * body.Height; g.DrawLine(pen, x, y, x + 5 * sc, y + (float)(rnd.NextDouble() - 0.5) * 2 * sc); }
                        using (var pen = new Pen(C(0xDDD2BA), 1.2f)) g.DrawPath(pen, p);
                    }
                    if (!pr.IsEmpty)
                        using (GraphicsPath m = Torn(RectangleF.Inflate(pr, -1 * sc, -3 * sc), sc, 5, 1.1f))
                        using (var b = new SolidBrush(Color.FromArgb(215, 255, 226, 84))) g.FillPath(b, m);   // a stroke of highlighter
                }
                else if (Skin == "cartoon")
                {
                    ink = C(0x111111); dim = C(0x6B6B6B); pickInk = ink;
                    using (GraphicsPath p = Bubble(body, Math.Min(body.Height / 2, 15 * sc), sc))
                    {
                        Hard(g, p, 3.5f * sc);
                        using (var b = new SolidBrush(Color.White)) g.FillPath(b, p);
                        using (var pen = new Pen(Color.Black, 2.4f * sc)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); }
                    }
                    if (!pr.IsEmpty)
                        using (GraphicsPath m = FloatForm.Round(Rectangle.Round(RectangleF.Inflate(pr, 0, -1 * sc)), (int)(pr.Height / 2 - sc)))
                        {
                            Hard(g, m, 1.6f * sc);
                            using (var b = new SolidBrush(C(0xFFD400))) g.FillPath(b, m);
                            using (var pen = new Pen(Color.Black, 1.7f * sc)) g.DrawPath(pen, m);
                        }
                }
                else if (Skin == "hero")
                {
                    ink = C(0x141414); dim = C(0x6A5200); pickInk = Color.White;
                    using (GraphicsPath p = Slant(body, 11 * sc))
                    {
                        Hard(g, p, 4 * sc);
                        using (var b = new SolidBrush(C(0xFFD60A))) g.FillPath(b, p);
                        // halftone: dots that grow toward the right, like a printed comic
                        GraphicsState st = g.Save(); g.SetClip(p);
                        using (var b = new SolidBrush(C(0xF7A400)))
                            for (float y = body.Top, row = 0; y < body.Bottom + 4; y += 5.5f * sc, row++)
                                for (float x = body.Left + body.Width * 0.38f + (row % 2) * 2.75f * sc; x < body.Right + 4; x += 5.5f * sc)
                                {
                                    float t = (x - body.Left - body.Width * 0.38f) / (body.Width * 0.62f), rr = 2.5f * sc * t;
                                    if (rr > 0.3f) g.FillEllipse(b, x - rr, y - rr, rr * 2, rr * 2);
                                }
                        g.Restore(st);
                        using (var pen = new Pen(Color.Black, 2.6f * sc)) { pen.LineJoin = LineJoin.Miter; g.DrawPath(pen, p); }
                    }
                    if (!pr.IsEmpty)
                        using (GraphicsPath m = Slant(RectangleF.Inflate(pr, 1 * sc, -1 * sc), 6 * sc))
                        {
                            Hard(g, m, 2 * sc);
                            using (var b = new SolidBrush(C(0xE11D2E))) g.FillPath(b, m);
                            using (var pen = new Pen(Color.Black, 1.8f * sc)) g.DrawPath(pen, m);
                            if (kick > 0.15f)
                            {
                                // "dhum!": a comic burst on the corner of the chosen word
                                float cx = pr.Right - 2 * sc, cy = pr.Top + 3 * sc, r1 = (9 + 5 * kick) * sc, r0 = r1 * 0.55f; var pts = new PointF[16];
                                for (int i = 0; i < 16; i++) { double an = i * Math.PI / 8 + kick; float rr = i % 2 == 0 ? r1 : r0; pts[i] = new PointF(cx + (float)Math.Cos(an) * rr, cy + (float)Math.Sin(an) * rr); }
                                using (var b = new SolidBrush(Color.White)) g.FillPolygon(b, pts);
                                using (var pen = new Pen(Color.Black, 1.5f * sc)) g.DrawPolygon(pen, pts);
                            }
                        }
                }
                else if (Skin == "jungle")
                {
                    ink = C(0xF1F5DC); dim = C(0x9CC79A); pickInk = C(0x16381E);
                    using (GraphicsPath p = Leaf(body))
                    {
                        // small leaves peeking out from behind the big one
                        float sway = (float)Math.Sin(kick * Math.PI * 2) * 16 * kick;
                        SmallLeaf(g, body.Left + 26 * sc, body.Top + 3 * sc, 20 * sc, -152 + sway, C(0x4CAF50), C(0x2E7D32));
                        SmallLeaf(g, body.Left + 34 * sc, body.Top + 2 * sc, 15 * sc, -62 - sway, C(0x7CC66A), C(0x3D8F3F));
                        SmallLeaf(g, body.Right - 30 * sc, body.Bottom - 3 * sc, 20 * sc, 28 + sway, C(0x4CAF50), C(0x2E7D32));
                        SmallLeaf(g, body.Right - 40 * sc, body.Bottom - 2 * sc, 14 * sc, 118 - sway, C(0x7CC66A), C(0x3D8F3F));
                        Soft(g, p, sc);
                        using (var b = new SolidBrush(C(0x1E5631))) g.FillPath(b, p); Tex(g, p, "jungle", 0.8f, sc);
                        GraphicsState st = g.Save(); g.SetClip(p);
                        using (var pen = new Pen(Color.FromArgb(34, 190, 230, 150), 1f))   // faint veins
                            for (float x = body.Left; x < body.Right + body.Height; x += 13 * sc) g.DrawLine(pen, x, body.Bottom, x - body.Height * 0.9f, body.Top);
                        g.Restore(st);
                        using (var pen = new Pen(C(0x123A20), 1.6f * sc)) g.DrawPath(pen, p);
                    }
                    if (!pr.IsEmpty)
                        using (GraphicsPath m = Leaf(RectangleF.Inflate(pr, 3 * sc, -1 * sc)))
                        using (var b = new SolidBrush(C(0xB9E36C))) g.FillPath(b, m);
                }
                else if (Skin == "rickshaw")
                {
                    ink = Color.White; dim = C(0xFFC4DA); pickInk = C(0x5A0030);
                    using (GraphicsPath p = Scallop(RectangleF.Inflate(body, -4 * sc, -4 * sc), 9 * sc, true))
                    {
                        Soft(g, p, sc);
                        using (var b = new SolidBrush(C(0xD81B60))) g.FillPath(b, p); Tex(g, p, "rickshaw", 0.85f, sc);
                        using (var pen = new Pen(C(0x8E0038), 1.4f * sc)) g.DrawPath(pen, p);
                    }
                    using (GraphicsPath inner = FloatForm.Round(Rectangle.Round(RectangleF.Inflate(body, -5 * sc, -5 * sc)), (int)(7 * sc)))
                    using (var pen = new Pen(C(0xFFD600), 1.6f * sc)) g.DrawPath(pen, inner);
                    float my = body.Top + body.Height / 2, fr = (6.5f + kick * 2) * sc;
                    SmallLeaf(g, body.Left + 12 * sc, my, 11 * sc, -60, C(0x2E9E4F), C(0x1B6B32)); SmallLeaf(g, body.Left + 12 * sc, my, 11 * sc, 60, C(0x2E9E4F), C(0x1B6B32));
                    SmallLeaf(g, body.Right - 12 * sc, my, 11 * sc, -120, C(0x2E9E4F), C(0x1B6B32)); SmallLeaf(g, body.Right - 12 * sc, my, 11 * sc, 120, C(0x2E9E4F), C(0x1B6B32));
                    Flower(g, body.Left + 12 * sc, my, fr, C(0xFFEB3B), C(0x00B8D4)); Flower(g, body.Right - 12 * sc, my, fr, C(0x40C4FF), C(0xFFEB3B));
                    if (!pr.IsEmpty) Theme.Fill(g, Rectangle.Round(RectangleF.Inflate(pr, 0, -1 * sc)), (int)(pr.Height / 2 - sc), C(0xFFEB3B));
                }
                else if (Skin == "kantha")
                {
                    ink = C(0x3A2A1A); dim = C(0x8C7A62); pickInk = C(0xFFF6E3);
                    using (GraphicsPath p = FloatForm.Round(Rectangle.Round(body), (int)(6 * sc)))
                    {
                        Soft(g, p, sc);
                        using (var b = new SolidBrush(C(0xF3E6D0))) g.FillPath(b, p); Tex(g, p, "kantha", 0.9f, sc);
                        GraphicsState st = g.Save(); g.SetClip(p);
                        using (var pen = new Pen(Color.FromArgb(14, 90, 60, 20), 1f)) for (float y = body.Top; y < body.Bottom; y += 3) g.DrawLine(pen, body.Left, y, body.Right, y);   // the weave
                        g.Restore(st);
                        using (var pen = new Pen(C(0xD9C7A8), 1f)) g.DrawPath(pen, p);
                    }
                    // running stitch: a row of thread round the edge, a second colour just inside
                    using (GraphicsPath s1 = FloatForm.Round(Rectangle.Round(RectangleF.Inflate(body, -3.5f * sc, -3.5f * sc)), (int)(4 * sc)))
                    using (var pen = new Pen(C(0xB3261E), 1.7f * sc)) { pen.DashPattern = new[] { 2.6f, 1.9f }; pen.DashOffset = kick * 4; pen.StartCap = pen.EndCap = LineCap.Round; pen.DashCap = DashCap.Round; g.DrawPath(pen, s1); }
                    if (!pr.IsEmpty)
                    {
                        Rectangle q = Rectangle.Round(RectangleF.Inflate(pr, 0, -2.5f * sc));
                        Theme.Fill(g, q, (int)(5 * sc), C(0x1E4D8C));
                        using (GraphicsPath s2 = FloatForm.Round(Rectangle.Inflate(q, -(int)(3 * sc), -(int)(3 * sc)), (int)(3 * sc)))
                        using (var pen = new Pen(C(0xF4D58D), 1.2f * sc)) { pen.DashPattern = new[] { 2.4f, 2f }; pen.DashCap = DashCap.Round; g.DrawPath(pen, s2); }
                    }
                }
                else if (Skin == "alpona")
                {
                    ink = Color.White; dim = C(0xF3B4AC); pickInk = C(0xA31515);
                    using (GraphicsPath p = FloatForm.Round(Rectangle.Round(body), (int)(body.Height / 2)))
                    {
                        Soft(g, p, sc);
                        using (var b = new SolidBrush(C(0xB71C1C))) g.FillPath(b, p); Tex(g, p, "alpona", 0.72f, sc);
                        GraphicsState st = g.Save(); g.SetClip(p);
                        float my = body.Top + body.Height / 2;
                        using (var pen = new Pen(Color.White, 1.25f * sc)) using (var wb = new SolidBrush(Color.White))
                        {
                            // a half lotus at each end, drawn in rice paste
                            foreach (float cx in new[] { body.Left, body.Right })
                            {
                                foreach (float rr in new[] { 7f, 12f, 17f }) g.DrawEllipse(pen, cx - rr * sc, my - rr * sc, rr * 2 * sc, rr * 2 * sc);
                                for (int i = 0; i < 12; i++) { double an = i * Math.PI / 6 + kick; g.FillEllipse(wb, cx + (float)Math.Cos(an) * 21 * sc - 1.3f * sc, my + (float)Math.Sin(an) * 21 * sc - 1.3f * sc, 2.6f * sc, 2.6f * sc); }
                            }
                            for (float x = body.Left + 30 * sc; x < body.Right - 28 * sc; x += 7 * sc) { g.FillEllipse(wb, x, body.Top + 2.2f * sc, 2 * sc, 2 * sc); g.FillEllipse(wb, x, body.Bottom - 4.2f * sc, 2 * sc, 2 * sc); }
                        }
                        g.Restore(st);
                    }
                    if (!pr.IsEmpty) Theme.Fill(g, Rectangle.Round(RectangleF.Inflate(pr, 0, -1.5f * sc)), (int)(pr.Height / 2 - 1.5f * sc), Color.White);
                }
                else if (Skin == "stamp")
                {
                    ink = C(0x2B2B2B); dim = C(0x8E8575); pickInk = Color.White;
                    using (GraphicsPath p = Scallop(RectangleF.Inflate(body, 1 * sc, 1 * sc), 6.5f * sc, false))
                    {
                        Soft(g, p, sc);
                        using (var b = new SolidBrush(C(0xFDF8EE))) g.FillPath(b, p); Tex(g, p, "paper", 0.6f, sc);
                        GraphicsState st = g.Save(); g.SetClip(p);
                        // the postmark: rings and wavy cancelling lines
                        float cx = body.Right - 20 * sc, cy = body.Top + body.Height / 2 + 2 * sc - kick * 3 * sc;
                        using (var pen = new Pen(Color.FromArgb(78, 40, 62, 100), 1.3f * sc))
                        {
                            g.DrawEllipse(pen, cx - 15 * sc, cy - 15 * sc, 30 * sc, 30 * sc); g.DrawEllipse(pen, cx - 10 * sc, cy - 10 * sc, 20 * sc, 20 * sc);
                            for (int k = -1; k <= 1; k++)
                            {
                                var wave = new List<PointF>();
                                for (float x = cx - 62 * sc; x < cx - 14 * sc; x += 3 * sc) wave.Add(new PointF(x, cy + k * 6 * sc + (float)Math.Sin(x / (3.4f * sc)) * 1.8f * sc));
                                if (wave.Count > 1) g.DrawCurve(pen, wave.ToArray());
                            }
                        }
                        g.Restore(st);
                    }
                    using (var pen = new Pen(C(0xC0392B), 1.1f * sc)) g.DrawRectangle(pen, body.Left + 5 * sc, body.Top + 4 * sc, body.Width - 10 * sc, body.Height - 8 * sc);
                    if (!pr.IsEmpty) using (var b = new SolidBrush(C(0xC0392B))) g.FillRectangle(b, RectangleF.Inflate(pr, 0, -2.5f * sc));
                }
                else if (Skin == "sticky")
                {
                    ink = C(0x3B3200); dim = C(0x9A8A2A); pickInk = ink;
                    float f = 10 * sc; GraphicsState rot = g.Save();
                    g.TranslateTransform(W / 2f, H / 2f); g.RotateTransform(-0.7f + (float)Math.Sin(kick * Math.PI * 2) * 0.5f * kick); g.TranslateTransform(-W / 2f, -H / 2f);
                    using (var p = new GraphicsPath())
                    {
                        p.AddPolygon(new[] { new PointF(body.Left, body.Top), new PointF(body.Right, body.Top), new PointF(body.Right, body.Bottom - f), new PointF(body.Right - f, body.Bottom), new PointF(body.Left, body.Bottom) });
                        Soft(g, p, sc);
                        using (var b = new SolidBrush(C(0xFFF176))) g.FillPath(b, p); Tex(g, p, "paper", 0.3f, sc);
                        using (var b = new SolidBrush(Color.FromArgb(46, 255, 255, 255))) g.FillRectangle(b, body.Left, body.Top, body.Width, 6 * sc);   // the gummed strip
                    }
                    using (var b = new SolidBrush(C(0xDCC844))) g.FillPolygon(b, new[] { new PointF(body.Right, body.Bottom - f), new PointF(body.Right - f, body.Bottom), new PointF(body.Right - f, body.Bottom - f) });
                    g.Restore(rot);
                    if (!pr.IsEmpty)
                        using (GraphicsPath m = Torn(RectangleF.Inflate(pr, -1 * sc, -3.5f * sc), sc, 9, 1f))
                        using (var b = new SolidBrush(Color.FromArgb(225, 255, 167, 64))) g.FillPath(b, m);
                }
                else if (Skin == "chalk")
                {
                    ink = C(0xF5F5F0); dim = C(0xA9C4B8); pickInk = C(0xFFF59D);
                    using (GraphicsPath p = FloatForm.Round(Rectangle.Round(body), (int)(5 * sc)))
                    {
                        Soft(g, p, sc);
                        using (var b = new SolidBrush(C(0x2B5748))) g.FillPath(b, p); Tex(g, p, "chalk", 0.9f, sc);
                        GraphicsState st = g.Save(); g.SetClip(p); var rnd = new Random(W);
                        using (var pen = new Pen(Color.FromArgb(15, 255, 255, 255), 5 * sc))   // where it was wiped
                            for (int i = 0; i < W / 40 + 2; i++) { float x = body.Left + (float)rnd.NextDouble() * body.Width, y = body.Top + (float)rnd.NextDouble() * body.Height; g.DrawLine(pen, x, y, x + 34 * sc, y - 7 * sc); }
                        g.Restore(st);
                        using (var pen = new Pen(C(0x8B5A2B), 4 * sc)) { pen.Alignment = PenAlignment.Inset; pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); }
                        using (var pen = new Pen(C(0x5E3B1A), 1f)) g.DrawPath(pen, p);
                    }
                    if (!pr.IsEmpty)
                    {
                        // ringed twice by hand, the second pass never quite on the first
                        RectangleF q = RectangleF.Inflate(pr, -1 * sc, -2.5f * sc);
                        using (var pen = new Pen(Color.FromArgb(235, 255, 245, 157), 1.5f * sc))
                        {
                            g.DrawEllipse(pen, q.Left, q.Top, q.Width, q.Height);
                            GraphicsState st = g.Save(); g.TranslateTransform(q.Left + q.Width / 2, q.Top + q.Height / 2); g.RotateTransform(-2.2f - kick * 4);
                            pen.Color = Color.FromArgb(150, 255, 245, 157); g.DrawEllipse(pen, -q.Width / 2 - sc, -q.Height / 2 + sc, q.Width + 2 * sc, q.Height - sc); g.Restore(st);
                        }
                    }
                }
                else if (Skin == "neon")
                {
                    ink = C(0xF4E9FF); dim = C(0x9187AD); pickInk = C(0xE3FCFF);
                    using (GraphicsPath p = FloatForm.Round(Rectangle.Round(RectangleF.Inflate(body, -3 * sc, -3 * sc)), (int)(body.Height / 2 - 3 * sc)))
                    {
                        using (var b = new SolidBrush(C(0x0B0B14))) g.FillPath(b, p); Tex(g, p, "neon", 0.9f, sc);
                        Glow(g, p, C(0xFF2D95), sc);
                    }
                    if (!pr.IsEmpty)
                        using (GraphicsPath m = FloatForm.Round(Rectangle.Round(RectangleF.Inflate(pr, -1 * sc, -3 * sc)), (int)(pr.Height / 2 - 3 * sc)))
                        {
                            using (var b = new SolidBrush(Color.FromArgb((int)(40 + 70 * kick), 0, 229, 255))) g.FillPath(b, m);
                            Glow(g, m, C(0x00E5FF), sc * 0.62f);
                        }
                }
                else if (Skin == "pixel")
                {
                    ink = C(0xFFF1E8); dim = C(0x9A8FBF); pickInk = C(0x1D2B53);
                    g.SmoothingMode = SmoothingMode.None; g.PixelOffsetMode = PixelOffsetMode.None; float s = (float)Math.Max(2, Math.Round(3 * sc));
                    using (GraphicsPath sh = Pixels(new RectangleF(body.Left + s, body.Top + s, body.Width, body.Height), s)) using (var b = new SolidBrush(Color.Black)) g.FillPath(b, sh);
                    using (GraphicsPath p = Pixels(body, s)) using (var b = new SolidBrush(C(0xFFF1E8))) g.FillPath(b, p);
                    using (GraphicsPath p = Pixels(RectangleF.Inflate(body, -s, -s), s)) using (var b = new SolidBrush(C(0x1D2B53))) g.FillPath(b, p);
                    if (!pr.IsEmpty)
                    {
                        RectangleF q = RectangleF.Inflate(pr, 0, -2 * sc); q = new RectangleF((float)Math.Round(q.X), (float)Math.Round(q.Y), (float)Math.Round(q.Width), (float)Math.Round(q.Height));
                        using (var b = new SolidBrush(C(0xFF004D))) g.FillRectangle(b, q.X + s * 0.7f, q.Y + s * 0.7f, q.Width, q.Height);
                        using (var b = new SolidBrush(C(0xFFEC27))) g.FillRectangle(b, q);
                    }
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                }
                else if (Skin == "cloud")
                {
                    ink = C(0x2F4459); dim = C(0x8FA3B5); pickInk = C(0x0F3B5C);
                    using (GraphicsPath p = Cloud(new RectangleF(body.Left, body.Top - kick * 2 * sc, body.Width, body.Height), sc))
                    {
                        Soft(g, p, sc);
                        using (var pen = new Pen(C(0xBFD2E6), 3 * sc)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); }
                        using (var b = new SolidBrush(C(0xFAFDFF))) g.FillPath(b, p);
                    }
                    if (!pr.IsEmpty) Theme.Fill(g, Rectangle.Round(RectangleF.Inflate(pr, 0, -2.5f * sc)), (int)(pr.Height / 2 - 2.5f * sc), C(0xC4E4FF));
                }
                else if (Skin == "gold")
                {
                    ink = C(0xFBEFC8); dim = C(0xA89362); pickInk = C(0x2A1E00);
                    using (GraphicsPath p = FloatForm.Round(Rectangle.Round(RectangleF.Inflate(body, -1 * sc, -1 * sc)), (int)(body.Height / 2 - sc)))
                    {
                        Soft(g, p, sc);
                        using (var b = new LinearGradientBrush(body, C(0x2E2412), C(0x120D04), 90f)) g.FillPath(b, p);
                        using (var gb = new LinearGradientBrush(body, C(0xFFE9A0), C(0xA8780A), 35f)) using (var pen = new Pen(gb, 2f * sc)) g.DrawPath(pen, p);
                    }
                    if (!pr.IsEmpty)
                        using (GraphicsPath m = FloatForm.Round(Rectangle.Round(RectangleF.Inflate(pr, 0, -2.5f * sc)), (int)(pr.Height / 2 - 2.5f * sc)))
                        using (var gb = new LinearGradientBrush(pr, C(0xFFEFB0), C(0xD9A520), 90f)) g.FillPath(gb, m);
                }
                else if (Skin == "custom")
                {
                    Bitmap pic = Picture(); bool bright = pic != null ? loadedBright : !Theme.Dark;
                    ink = bright ? C(0x1B1B1B) : Color.White; dim = bright ? C(0x5F5F5F) : C(0xD0D0D0); pickInk = Theme.OnTeal;
                    using (GraphicsPath p = FloatForm.Round(Rectangle.Round(body), (int)(10 * sc)))
                    {
                        Soft(g, p, sc);
                        if (pic == null) using (var b = new SolidBrush(Theme.BarBg)) g.FillPath(b, p);
                        else
                        {
                            GraphicsState st = g.Save(); g.SetClip(p); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            float k = Math.Max(body.Width / pic.Width, body.Height / pic.Height), dw = pic.Width * k, dh = pic.Height * k;
                            g.DrawImage(pic, body.Left + (body.Width - dw) / 2, body.Top + (body.Height - dh) / 2, dw, dh);
                            using (var b = new SolidBrush(bright ? Color.FromArgb(120, 255, 255, 255) : Color.FromArgb(105, 0, 0, 0))) g.FillPath(b, p);   // a veil so the words stay readable
                            g.Restore(st);
                        }
                        using (var pen = new Pen(Color.FromArgb(70, 0, 0, 0))) g.DrawPath(pen, p);
                    }
                    if (!pr.IsEmpty) Theme.Fill(g, Rectangle.Round(RectangleF.Inflate(pr, 0, -1 * sc)), (int)(7 * sc), Theme.Teal);
                }
                else
                {
                    float rad = (Theme.Dark ? 11 : 7) * sc;
                    using (GraphicsPath p = FloatForm.Round(Rectangle.Round(body), (int)rad))
                    {
                        Soft(g, p, sc);
                        using (var b = new SolidBrush(Theme.BarBg)) g.FillPath(b, p);
                        using (var pen = new Pen(Theme.BarEdge)) g.DrawPath(pen, p);
                    }
                    if (!pr.IsEmpty) Theme.Fill(g, Rectangle.Round(pr), (int)((Theme.Dark ? 8 : 5) * sc), Theme.BarPickBg);
                }
        }

        /// <summary>Lets draw put text on the picture with Windows' own text drawing, which shapes Bangla best.</summary>
        public static void Write(Bitmap a, Action<Graphics> draw)
        {
            int W = a.Width, H = a.Height;
            // the words go on with Windows' own text drawing (it shapes Bangla best), on a solid copy, then come back onto the see-through picture
            var full = new Rectangle(0, 0, W, H);
            IntPtr hb = IntPtr.Zero, mem = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                using (var o = new Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(o)) { g.Clear(Color.White); g.DrawImageUnscaled(a, 0, 0); }
                    hb = o.GetHbitmap();
                }
                mem = Theme.CreateCompatibleDC(IntPtr.Zero); old = Theme.SelectObject(mem, hb);
                using (Graphics g = Graphics.FromHdc(mem)) draw(g);
                Theme.SelectObject(mem, old); old = IntPtr.Zero;
                using (Bitmap o = Image.FromHbitmap(hb))
                {
                    var da = a.LockBits(full, System.Drawing.Imaging.ImageLockMode.ReadWrite, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    var dob = o.LockBits(full, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
                    int n = W * H * 4; var pa = new byte[n]; var po = new byte[n];
                    Marshal.Copy(da.Scan0, pa, 0, n);
                    for (int y = 0; y < H; y++) Marshal.Copy(new IntPtr(dob.Scan0.ToInt64() + (long)y * dob.Stride), po, y * W * 4, W * 4);
                    for (int i = 0; i < n; i += 4) if (pa[i + 3] == 255) { pa[i] = po[i]; pa[i + 1] = po[i + 1]; pa[i + 2] = po[i + 2]; }
                    Marshal.Copy(pa, 0, da.Scan0, n);
                    a.UnlockBits(da); o.UnlockBits(dob);
                }
            }
            finally
            {
                if (old != IntPtr.Zero) Theme.SelectObject(mem, old);
                if (mem != IntPtr.Zero) Theme.DeleteDC(mem);
                if (hb != IntPtr.Zero) Theme.DeleteObject(hb);
            }
        }
    }

    // ------------------------------------------------------------------ pieces of the Settings window

    class PillButton : Control
    {
        public bool Primary; bool hover, down; readonly float sc;
        public PillButton(string text, float scale, bool primary)
        {
            sc = scale; Primary = primary; Text = text; Font = Theme.FBold; Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable, true);
            Size = new Size(Theme.W(text, Font) + (int)(32 * sc), (int)(30 * sc));
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hover = down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Focus(); Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) OnClick(EventArgs.Empty); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Card);
            var r = new Rectangle(0, 0, Width - 1, Height - 1); int rad = (int)(8 * sc);
            Color bg = !Enabled ? Theme.Mist : Primary ? (down || hover ? Theme.TealDark : Theme.Teal) : (down || hover ? Theme.Soft : Theme.KeyBg);
            Theme.Fill(g, r, rad, bg);
            if (!Primary || !Enabled) Theme.Stroke(g, r, rad, Focused ? Theme.Teal : Theme.Line);
            else if (Focused) Theme.Stroke(g, Rectangle.Inflate(r, -2, -2), rad - 2, Color.FromArgb(160, 255, 255, 255));
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height - 1), !Enabled ? Theme.Muted : Primary ? Theme.OnTeal : Theme.TealDark, Theme.Mid);
        }
    }

    /// <summary>One line inside a card.</summary>
    class Row : Control
    {
        public bool First; protected readonly float sc;
        public Row(float scale)
        {
            sc = scale; BackColor = Theme.Card; Font = Theme.FText;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        protected int S(int v) { return (int)Math.Round(v * sc); }
        public virtual void Fit(int w) { Width = w; }
        protected Graphics Begin(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Card);
            if (!First) using (var pen = new Pen(Theme.Line)) g.DrawLine(pen, 0, 0, Width, 0);
            return g;
        }
        /// <summary>Title with an optional smaller line under it, in the space left of <paramref name="right"/>.</summary>
        protected void Titles(Graphics g, string title, string sub, int right, int height)
        {
            if (string.IsNullOrEmpty(sub)) TextRenderer.DrawText(g, title, Theme.FText, new Rectangle(0, 0, right, height), Theme.Text, Theme.One);
            else
            {
                TextRenderer.DrawText(g, title, Theme.FText, new Rectangle(0, S(9), right, S(21)), Theme.Text, Theme.One);
                TextRenderer.DrawText(g, sub, Theme.FSub, new Rectangle(0, S(30), right, S(20)), Theme.Muted, Theme.One);
            }
        }
    }

    class ToggleRow : Row
    {
        readonly string title, sub; bool on; readonly Action<bool> changed;
        public ToggleRow(float scale, string t, string s, bool value, Action<bool> set) : base(scale)
        {
            title = t; sub = s; on = value; changed = set; Height = S(s == null ? 44 : 58); Cursor = Cursors.Hand;
            SetStyle(ControlStyles.Selectable, true); TabStop = true;
            AccessibleRole = AccessibleRole.CheckButton; AccessibleName = t;
        }
        void Flip() { on = !on; Invalidate(); changed(on); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); Flip(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) Flip(); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Begin(e);
            int sw = S(40), sh = S(22); var t = new Rectangle(Width - sw - 1, (Height - sh) / 2, sw, sh);
            Titles(g, title, sub, t.X - S(16), Height);
            Theme.Fill(g, t, sh / 2, on ? Theme.Teal : Theme.Track);
            int d = sh - S(6); var knob = new Rectangle(on ? t.Right - d - S(3) : t.X + S(3), t.Y + S(3), d, d);
            using (var b = new SolidBrush(on ? Theme.OnTeal : Color.White)) g.FillEllipse(b, knob);
            if (Focused) Theme.Stroke(g, Rectangle.Inflate(t, 2, 2), sh / 2 + 2, Theme.Mint);
        }
    }

    class SegRow : Row
    {
        readonly string title; readonly string[] options; int sel; readonly Action<int> changed; Rectangle[] rects = new Rectangle[0];
        public SegRow(float scale, string t, string[] opts, int index, Action<int> set) : base(scale)
        {
            title = t; options = opts; sel = Math.Max(0, Math.Min(opts.Length - 1, index)); changed = set; Height = S(50);
        }
        void Layout2()
        {
            rects = new Rectangle[options.Length]; int total = 0; var w = new int[options.Length];
            for (int i = 0; i < options.Length; i++) { w[i] = Theme.W(options[i], Theme.FBold) + S(28); total += w[i]; }
            int x = Width - total - S(4), h = S(28), y = (Height - h) / 2;
            for (int i = 0; i < options.Length; i++) { rects[i] = new Rectangle(x, y, w[i], h); x += w[i]; }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            for (int i = 0; i < rects.Length; i++) if (rects[i].Contains(e.Location) && i != sel) { sel = i; Invalidate(); changed(i); }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool over = false; foreach (Rectangle r in rects) if (r.Contains(e.Location)) over = true;
            Cursor = over ? Cursors.Hand : Cursors.Default;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Begin(e); Layout2();
            Rectangle box = Rectangle.FromLTRB(rects[0].X - S(3), rects[0].Y - S(3), rects[rects.Length - 1].Right + S(3), rects[0].Bottom + S(3));
            Titles(g, title, null, box.X - S(12), Height);
            Theme.Fill(g, box, S(9), Theme.Field);
            for (int i = 0; i < rects.Length; i++)
            {
                // the chosen one is a raised chip, not a block of colour
                if (i == sel) { Theme.Fill(g, rects[i], S(7), Theme.KeyBg); Theme.Stroke(g, rects[i], S(7), Theme.Line); }
                TextRenderer.DrawText(g, options[i], Theme.FBold, rects[i], i == sel ? Theme.TealDark : Theme.Muted, Theme.Mid);
            }
        }
    }

    /// <summary>A shortcut shown as keys, with Change and Reset.</summary>
    class ShortcutRow : Row
    {
        readonly string title, baseNote; string note; bool waiting;
        readonly Func<string> get; public readonly PillButton Change, Reset;
        public ShortcutRow(float scale, string t, string n, Func<string> getter) : base(scale)
        {
            title = t; baseNote = note = n; get = getter;
            Change = new PillButton("Change", scale, false); Reset = new PillButton("Reset", scale, false);
            Controls.Add(Change); Controls.Add(Reset);
        }
        public override void Fit(int w)
        {
            Width = w;
            int nh = TextRenderer.MeasureText(baseNote, Theme.FSub, new Size(w, 10000), Theme.Wrap).Height;
            Height = S(48) + nh + S(12);
            Reset.Location = new Point(w - Reset.Width, S(9)); Change.Location = new Point(Reset.Left - Change.Width - S(6), S(9));
        }
        public void Say(string text, bool listening) { note = text ?? baseNote; waiting = listening; Change.Enabled = !listening; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Begin(e);
            int right = Change.Left - S(14), cy = S(9) + Change.Height / 2, left;
            if (waiting)
            {
                int w = Theme.W("Press the keys…", Theme.FBold);
                left = right - w; TextRenderer.DrawText(g, "Press the keys…", Theme.FBold, new Rectangle(left, 0, w + 2, S(48)), Theme.Teal, Theme.One);
            }
            else left = Theme.Keys(g, get(), right, cy, sc, true);
            TextRenderer.DrawText(g, title, Theme.FText, new Rectangle(0, 0, left - S(10), S(48)), Theme.Text, Theme.One);
            TextRenderer.DrawText(g, note, Theme.FSub, new Rectangle(0, S(46), Width, Height - S(50)), waiting ? Theme.Teal : Theme.Muted, Theme.Wrap | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>A title, a line under it and one button on the right.</summary>
    class ActionRow : Row
    {
        readonly string title; string sub; public readonly PillButton Button;
        public ActionRow(float scale, string t, string s, string button, bool primary) : base(scale)
        {
            title = t; sub = s; Height = S(58); Button = new PillButton(button, scale, primary); Controls.Add(Button);
        }
        public override void Fit(int w) { Width = w; Button.Location = new Point(w - Button.Width, (Height - Button.Height) / 2); }
        public void SetSub(string s) { sub = s; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e) { Graphics g = Begin(e); Titles(g, title, sub, Button.Left - S(14), Height); }
    }

    class NoteRow : Row
    {
        readonly string text; readonly bool shield;
        public NoteRow(float scale, string t, bool privacy) : base(scale) { text = t; shield = privacy; }
        public override void Fit(int w)
        {
            Width = w; int inner = shield ? w - S(44) : w;
            Height = TextRenderer.MeasureText(text, Theme.FSub, new Size(inner, 10000), Theme.Wrap).Height + S(shield ? 30 : 22);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Begin(e);
            if (!shield) { TextRenderer.DrawText(g, text, Theme.FSub, new Rectangle(0, S(11), Width, Height - S(14)), Theme.Muted, Theme.Wrap); return; }
            var box = new Rectangle(0, S(8), Width - 1, Height - S(16));
            Theme.Fill(g, box, S(9), Theme.Soft);
            using (var b = new SolidBrush(Theme.Teal)) g.FillEllipse(b, box.X + S(12), box.Y + (box.Height - S(8)) / 2, S(8), S(8));
            TextRenderer.DrawText(g, text, Theme.FSub, new Rectangle(S(32), box.Y + S(7), Width - S(44), box.Height - S(12)), Theme.Dark ? Theme.TealDark : Theme.Mix(Theme.TealDark, Color.Black, 0.3), Theme.Wrap);
        }
    }

    /// <summary>The Gemini key: typed or pasted by the user, stored encrypted, never shown again.</summary>
    class KeyBoxRow : Row
    {
        readonly string title, none; readonly Func<string> get; readonly TextBox box = new TextBox(); readonly PillButton save, remove; Rectangle field;
        public KeyBoxRow(float scale, string t, string noKey, Func<string> getter, Action<string> set) : base(scale)
        {
            title = t; none = noKey; get = getter; Height = S(112);
            box.UseSystemPasswordChar = true; box.BorderStyle = BorderStyle.None; box.Font = Theme.FText; box.BackColor = Theme.Field; box.ForeColor = Theme.Text;
            save = new PillButton("Save", scale, true); remove = new PillButton("Remove", scale, false);
            save.Click += delegate { string k = box.Text.Trim(); if (k.Length == 0) return; set(Secret.Protect(k)); box.Text = ""; Invalidate(); };
            remove.Click += delegate { set(""); box.Text = ""; Invalidate(); };
            box.GotFocus += delegate { Invalidate(); }; box.LostFocus += delegate { Invalidate(); };
            Controls.Add(box); Controls.Add(save); Controls.Add(remove);
        }
        public override void Fit(int w)
        {
            Width = w;
            remove.Location = new Point(w - remove.Width, S(42)); save.Location = new Point(remove.Left - save.Width - S(6), S(42));
            field = new Rectangle(0, S(42), save.Left - S(10), save.Height - 1);
            box.Location = new Point(S(12), field.Y + (field.Height - box.Height) / 2 + 1); box.Width = field.Width - S(24);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Begin(e);
            TextRenderer.DrawText(g, title, Theme.FText, new Rectangle(0, 0, Width, S(42)), Theme.Text, Theme.One);
            Theme.Fill(g, field, S(8), box.BackColor); Theme.Stroke(g, field, S(8), box.Focused ? Theme.Teal : Theme.Line);
            bool has = get().Length > 0;
            if (has) using (var b = new SolidBrush(Theme.Teal)) g.FillEllipse(b, 1, S(88), S(8), S(8));
            TextRenderer.DrawText(g, has ? "A key is saved, encrypted on this PC. It is never shown again." : none, Theme.FSub,
                new Rectangle(has ? S(16) : 0, S(80), Width - S(16), S(24)), has ? Theme.Teal : Theme.Muted, Theme.One);
        }
    }

    /// <summary>Dark banner with a box to try the keyboard in.</summary>
    class TryBox : Control
    {
        readonly float sc; public readonly TextBox Box = new TextBox(); static readonly Font fTry = new Font("Segoe UI Semibold", 11.5f);
        public TryBox(float scale)
        {
            sc = scale; Height = (int)(122 * sc);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Box.BorderStyle = BorderStyle.None; Box.Font = Theme.Bn(13f); Box.BackColor = Theme.Dark ? Theme.Field : Theme.KeyBg; Box.ForeColor = Theme.Text; Controls.Add(Box);
        }
        Rectangle Field { get { return new Rectangle((int)(18 * sc), (int)(64 * sc), Width - (int)(36 * sc), (int)(42 * sc)); } }
        protected override void OnResize(EventArgs e)
        {
            Rectangle f = Field; Box.Width = f.Width - (int)(24 * sc); Box.Location = new Point(f.X + (int)(12 * sc), f.Y + (f.Height - Box.Height) / 2);
            base.OnResize(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Mist);
            var all = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, all, (int)(12 * sc), Theme.Soft);
            TextRenderer.DrawText(g, "Try it here", fTry, new Rectangle((int)(18 * sc), (int)(12 * sc), Width, (int)(24 * sc)), Theme.Text, Theme.One);
            TextRenderer.DrawText(g, "ami banglay gan gai  →  আমি বাংলায় গান গাই", Theme.FSub, new Rectangle((int)(18 * sc), (int)(36 * sc), Width - (int)(36 * sc), (int)(20 * sc)), Theme.Muted, Theme.One);
            Theme.Fill(g, Field, (int)(9 * sc), Box.BackColor);
        }
    }

    /// <summary>Shows the suggestion bar at the chosen size.</summary>
    class BarPreview : Control
    {
        readonly float sc; int level; readonly Font fR = new Font("Segoe UI", 9f);
        static readonly string[] Words = { "আছে", "আসে", "আশে" };
        public BarPreview(float scale, int size)
        {
            sc = scale; level = size; Height = (int)(128 * sc);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        public void SetLevel(int l) { level = l; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Mist);
            var all = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, all, (int)(12 * sc), Theme.Card); if (!Theme.Dark) Theme.Stroke(g, all, (int)(12 * sc), Theme.Line);
            using (var fT = Theme.Bn(13f))
            using (var fB = Theme.Bn(BarLook.Sizes[Math.Max(0, Math.Min(2, level))]))
            {
                string line = "সে কেমন আছে"; int x = (int)(24 * sc), y = (int)(16 * sc);
                var ts = new Size(Theme.W(line, fT), fT.Height);
                TextRenderer.DrawText(g, line, fT, new Rectangle(x, y, ts.Width + 4, ts.Height), Theme.Text, Theme.One);
                using (var pen = new Pen(Theme.Teal, 2f)) g.DrawLine(pen, x + ts.Width + 2, y + 3, x + ts.Width + 2, y + ts.Height - 3);
                BarLook.Lay l = BarLook.Measure("ase", Words, fB, fR, sc, true);
                using (Bitmap bm = BarLook.Compose(l, "ase", Words, null, 0, fB, fR, sc, true))
                    g.DrawImageUnscaled(bm, Math.Min(x + ts.Width - (int)(46 * sc), Width - l.Size.Width - (int)(16 * sc)), y + ts.Height - l.Pad + (int)(6 * sc));
            }
        }
    }

    /// <summary>Every bar style as a small live picture.</summary>
    class SkinGrid : Control
    {
        readonly float sc; readonly Action<string> picked; readonly Func<string> chosen; int hover = -1; readonly Font fW = Theme.Bn(11f), fR = new Font("Segoe UI", 8f);
        static readonly string[] Words = { "আছে", "আসে" };
        const int Cols = 5;
        // Plain comes twice, light and dark; the rest once each
        readonly List<string> ids = new List<string>(), names = new List<string>(), bn = new List<string>();
        readonly Dictionary<int, Bitmap> thumbs = new Dictionary<int, Bitmap>(); int thumbW;
        public SkinGrid(float scale, Func<string> current, Action<string> pick)
        {
            sc = scale; picked = pick; chosen = current;
            ids.Add("plain:light"); names.Add("Plain light"); bn.Add("সাদামাটা আলো");
            ids.Add("plain:dark"); names.Add("Plain dark"); bn.Add("সাদামাটা রাত");
            for (int i = 0; i < BarLook.Skins.Length; i++) if (BarLook.Skins[i] != "plain") { ids.Add(BarLook.Skins[i]); names.Add(BarLook.SkinNames[i]); bn.Add(BarLook.SkinBn[i]); }
            Height = (int)((14 + ((ids.Count + Cols - 1) / Cols) * 104) * sc);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        int S(int v) { return (int)Math.Round(v * sc); }
        Rectangle Tile(int i)
        {
            int gap = S(10), w = (Width - gap * (Cols - 1)) / Cols, h = S(94);
            return new Rectangle((i % Cols) * (w + gap), S(8) + (i / Cols) * (h + gap), w, h);
        }
        int Hit(Point p) { for (int i = 0; i < ids.Count; i++) if (Tile(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; if (h != hover) { hover = h; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { if (hover != -1) { hover = -1; Invalidate(); } }
        protected override void OnMouseDown(MouseEventArgs e) { int h = Hit(e.Location); if (h >= 0 && !(ids[h] == "gold" && BarLook.GoldLocked)) { picked(ids[h]); Invalidate(); } }
        protected override void Dispose(bool disposing) { if (disposing) { foreach (Bitmap b in thumbs.Values) b.Dispose(); thumbs.Clear(); } base.Dispose(disposing); }
        /// <summary>The little picture of one style. Drawn once and kept: drawing all of them on every mouse move made the page lag.</summary>
        Bitmap Thumb(int i)
        {
            Bitmap bm;
            if (thumbs.TryGetValue(i, out bm)) return bm;
            string was = BarLook.Skin; float kick = BarLook.Kick; BarLook.Kick = 0;
            Color b0 = Theme.BarBg, b1 = Theme.BarEdge, b2 = Theme.BarText, b3 = Theme.BarDim, b4 = Theme.BarPickBg, b5 = Theme.BarPickText; bool dk = Theme.Dark;
            try
            {
                string id = ids[i];
                if (id == "plain:light")
                {
                    Theme.Dark = false; Theme.BarBg = Color.FromArgb(253, 251, 246); Theme.BarEdge = Color.FromArgb(214, 206, 190); Theme.BarText = Color.FromArgb(42, 38, 34); Theme.BarDim = Color.FromArgb(154, 147, 136);
                    Theme.BarPickBg = Theme.Teal; Theme.BarPickText = Theme.IsLight(Theme.Teal) ? Theme.BarText : Color.White;
                }
                else if (id == "plain:dark")
                {
                    Theme.Dark = true; Theme.BarBg = Color.FromArgb(24, 27, 31); Theme.BarEdge = Color.FromArgb(46, 51, 56); Theme.BarText = Color.FromArgb(221, 225, 228); Theme.BarDim = Color.FromArgb(124, 132, 139);
                    Theme.BarPickBg = Theme.Mix(Theme.BarBg, Theme.Mint, 0.20); Theme.BarPickText = Theme.IsLight(Theme.Mint) ? Theme.Mint : Color.White;
                }
                BarLook.Skin = id.StartsWith("plain") ? "plain" : id;
                BarLook.Lay l = BarLook.Measure("", Words, fW, fR, sc, false);
                bm = BarLook.Compose(l, "", Words, null, 0, fW, fR, sc, false);
            }
            finally { BarLook.Skin = was; BarLook.Kick = kick; Theme.BarBg = b0; Theme.BarEdge = b1; Theme.BarText = b2; Theme.BarDim = b3; Theme.BarPickBg = b4; Theme.BarPickText = b5; Theme.Dark = dk; }
            thumbs[i] = bm; return bm;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.Clear(Theme.Mist);
            string mine = chosen();
            for (int i = 0; i < ids.Count; i++)
            {
                Rectangle t = Tile(i); bool on = ids[i] == mine; var pic = new Rectangle(t.X, t.Y, t.Width, S(54));
                if (!e.ClipRectangle.IntersectsWith(t)) continue;
                Theme.Fill(g, pic, S(8), i == hover && !on ? Theme.Mix(Theme.Field, Theme.Mist, 0.35) : ids[i] == "plain:dark" ? Color.FromArgb(58, 62, 68) : ids[i] == "plain:light" ? Color.FromArgb(226, 221, 210) : Theme.Field);
                Bitmap bm = Thumb(i);
                float k = Math.Min(1f, Math.Min((pic.Width - S(4)) / (float)bm.Width, (pic.Height - S(2)) / (float)bm.Height)), w = bm.Width * k, h = bm.Height * k;
                g.DrawImage(bm, pic.X + (pic.Width - w) / 2, pic.Y + (pic.Height - h) / 2, w, h);
                if (on) { Theme.Stroke(g, pic, S(8), Theme.Teal); Theme.Stroke(g, Rectangle.Inflate(pic, -1, -1), S(7), Theme.Teal); }
                TextRenderer.DrawText(g, names[i], Theme.FBold, new Rectangle(t.X + S(2), pic.Bottom + S(5), t.Width, S(18)), on ? Theme.TealDark : Theme.Text, Theme.One);
                bool locked = ids[i] == "gold" && BarLook.GoldLocked;
                if (locked) { Theme.Fill(g, pic, S(8), Color.FromArgb(190, Theme.Mist)); TextRenderer.DrawText(g, "\uD83D\uDD12", Theme.FText, pic, Theme.Text, Theme.Mid); }
                TextRenderer.DrawText(g, locked ? "Write 1,000 words" : bn[i], Theme.FSub, new Rectangle(t.X + S(2), pic.Bottom + S(21), t.Width, S(18)), Theme.Muted, Theme.One);
            }
        }
    }

    /// <summary>The ready-made themes as small pictures, plus one tile for your own colours.</summary>
    class ThemeGrid : Control
    {
        readonly float sc; readonly Action<string> picked; int hover = -1;
        readonly Color cd, ca, ch;
        public ThemeGrid(float scale, Color customDark, Color customAccent, Color customHigh, Action<string> pick)
        {
            sc = scale; picked = pick; cd = customDark; ca = customAccent; ch = customHigh; Height = (int)(248 * sc);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        int S(int v) { return (int)Math.Round(v * sc); }
        int Count { get { return Theme.Presets.Length + 1; } }
        Rectangle Tile(int i)
        {
            int cols = 4, pad = S(16), gap = S(10), w = (Width - pad * 2 - gap * (cols - 1)) / cols, h = S(102);
            return new Rectangle(pad + (i % cols) * (w + gap), S(14) + (i / cols) * (h + gap), w, h);
        }
        int Hit(Point p) { for (int i = 0; i < Count; i++) if (Tile(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; if (h != hover) { hover = h; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { if (hover != -1) { hover = -1; Invalidate(); } }
        protected override void OnMouseDown(MouseEventArgs e) { int h = Hit(e.Location); if (h >= 0) picked(h < Theme.Presets.Length ? Theme.Presets[h][0] : "custom"); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Mist);
            var all = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, all, S(12), Theme.Card); if (!Theme.Dark) Theme.Stroke(g, all, S(12), Theme.Line);
            for (int i = 0; i < Count; i++)
            {
                bool custom = i == Theme.Presets.Length; Rectangle t = Tile(i);
                Color d = custom ? cd : Theme.Parse(Theme.Presets[i][3], Color.Black), a = custom ? ca : Theme.Parse(Theme.Presets[i][4], Color.Black), h = custom ? ch : Theme.Parse(Theme.Presets[i][5], Color.Black);
                bool on = custom ? Theme.Name == "custom" : Theme.Name == Theme.Presets[i][0];
                // a tiny picture of the suggestion bar in that theme
                var pic = new Rectangle(t.X, t.Y, t.Width, S(58));
                using (GraphicsPath p = FloatForm.Round(pic, S(10))) using (var b = new SolidBrush(Theme.Mix(d, Theme.Mix(d, a, 0.42), 0.16))) g.FillPath(b, p);
                Theme.Fill(g, new Rectangle(pic.X + S(12), pic.Y + S(19), pic.Width * 38 / 100, S(20)), S(10), h);
                Theme.Fill(g, new Rectangle(pic.X + S(18) + pic.Width * 38 / 100, pic.Y + S(26), pic.Width * 22 / 100, S(6)), S(3), Theme.Mix(d, Color.White, 0.55));
                using (var b = new SolidBrush(a)) g.FillEllipse(b, pic.Right - S(30), pic.Y + S(19), S(20), S(20));
                if (on) { Theme.Stroke(g, Rectangle.Inflate(pic, S(3), S(3)), S(12), Theme.Teal); Theme.Stroke(g, Rectangle.Inflate(pic, S(3) - 1, S(3) - 1), S(11), Theme.Teal); }
                else if (i == hover) Theme.Stroke(g, Rectangle.Inflate(pic, S(3), S(3)), S(12), Theme.Line);
                string name = custom ? "Custom" : Theme.Presets[i][1], bn = custom ? "নিজের রং" : Theme.Presets[i][2];
                TextRenderer.DrawText(g, name, Theme.FBold, new Rectangle(t.X + S(2), pic.Bottom + S(8), t.Width, S(18)), on ? Theme.TealDark : Theme.Text, Theme.One);
                TextRenderer.DrawText(g, bn, Theme.FSub, new Rectangle(t.X + S(2), pic.Bottom + S(25), t.Width, S(18)), Theme.Muted, Theme.One);
            }
        }
    }

    /// <summary>One colour of the custom theme: click the swatch to open the colour picker.</summary>
    /// <summary>Pick the Bangla font for the bar and pop-ups: step through the ones on this PC.</summary>
    /// <summary>A setting with a handful of named choices, stepped through with two arrows.</summary>
    class StepRow : Row
    {
        readonly string title, sub; readonly string[] options; int at; readonly Action<int> changed; readonly PillButton prev, next;
        public StepRow(float scale, string t, string s, string[] opts, int index, Action<int> set) : base(scale)
        {
            title = t; sub = s; options = opts; at = Math.Max(0, Math.Min(opts.Length - 1, index)); changed = set; Height = S(58);
            prev = new PillButton("\u2039", scale, false); next = new PillButton("\u203A", scale, false);
            prev.Click += delegate { Step(-1); }; next.Click += delegate { Step(1); };
            Controls.Add(prev); Controls.Add(next);
        }
        void Step(int by) { at = (at + by + options.Length) % options.Length; Invalidate(); changed(at); }
        public override void Fit(int w)
        {
            Width = w; next.Location = new Point(w - next.Width, (Height - next.Height) / 2); prev.Location = new Point(next.Left - prev.Width - S(6), next.Top);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Begin(e);
            int nw = Theme.W(options[at], Theme.FBold), right = prev.Left - S(14);
            TextRenderer.DrawText(g, options[at], Theme.FBold, new Rectangle(right - nw, 0, nw + 2, Height), Theme.TealDark, Theme.One);
            TextRenderer.DrawText(g, title, Theme.FText, new Rectangle(0, S(9), right - nw - S(12), S(22)), Theme.Text, Theme.One);
            TextRenderer.DrawText(g, sub, Theme.FSmall, new Rectangle(0, S(30), right - nw - S(12), S(20)), Theme.Muted, Theme.One);
        }
    }

    class FontRow : Row
    {
        readonly string title; string name; readonly Action<string> changed; readonly PillButton prev, next, all; Font sample;
        public FontRow(float scale, string t, string value, Action<string> set) : base(scale)
        {
            title = t; name = value; changed = set; Height = S(64); sample = Theme.Bn(12.5f);
            prev = new PillButton("\u2039", scale, false); next = new PillButton("\u203A", scale, false);
            prev.Click += delegate { Step(-1); }; next.Click += delegate { Step(1); };
            all = new PillButton("All fonts", scale, false);
            all.Click += delegate { string v = FontPicker.Pick(FindForm(), name); if (v != null && v != name) { name = v; changed(name); } };
            Controls.Add(prev); Controls.Add(next); Controls.Add(all);
        }
        void Step(int by)
        {
            List<string> fonts = Theme.BnFonts(); if (fonts.Count == 0) return;
            int i = fonts.IndexOf(name); i = i < 0 ? 0 : (i + by + fonts.Count) % fonts.Count;
            if (fonts[i] == name) return;
            name = fonts[i]; changed(name);
        }
        public override void Fit(int w)
        {
            Width = w; next.Location = new Point(w - next.Width, (Height - next.Height) / 2); prev.Location = new Point(next.Left - prev.Width - S(6), next.Top);
            all.Location = new Point(prev.Left - all.Width - S(6), next.Top);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Begin(e);
            int nw = Theme.W(name, Theme.FBold), right = all.Left - S(14);
            TextRenderer.DrawText(g, name, Theme.FBold, new Rectangle(right - nw, 0, nw + 2, Height), Theme.TealDark, Theme.One);
            TextRenderer.DrawText(g, title, Theme.FText, new Rectangle(0, S(8), right - nw - S(12), S(22)), Theme.Text, Theme.One);
            TextRenderer.DrawText(g, "আমি বাংলায় গান গাই, কৃষ্ণচূড়ার ছায়ায়", sample, new Rectangle(0, S(30), right - nw - S(12), S(28)), Theme.Muted, Theme.One);
        }
    }

    class ColorRow : Row
    {
        readonly string title, sub; Color color; readonly Action<Color> changed;
        public ColorRow(float scale, string t, string s, Color value, Action<Color> set) : base(scale)
        {
            title = t; sub = s; color = value; changed = set; Height = S(58); Cursor = Cursors.Hand;
            SetStyle(ControlStyles.Selectable, true); TabStop = true;
        }
        void Pick()
        {
            using (var dlg = new ColorDialog())
            {
                dlg.FullOpen = true; dlg.AnyColor = true; dlg.Color = color;
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                color = Color.FromArgb(dlg.Color.R, dlg.Color.G, dlg.Color.B); Invalidate(); changed(color);
            }
        }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); Pick(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) Pick(); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Begin(e);
            var sw = new Rectangle(Width - S(64) - 1, (Height - S(30)) / 2, S(64), S(30));
            string hex = "#" + Theme.Hex(color); int hw = Theme.W(hex, Theme.FKey);
            Titles(g, title, sub, sw.X - hw - S(28), Height);
            TextRenderer.DrawText(g, hex, Theme.FKey, new Rectangle(sw.X - hw - S(12), 0, hw + 2, Height), Theme.Muted, Theme.One);
            Theme.Fill(g, sw, S(8), color); Theme.Stroke(g, sw, S(8), Focused ? Theme.Teal : Theme.Line);
        }
    }

    /// <summary>A white rounded card that stacks rows.</summary>
    class Card : Panel
    {
        readonly float sc; int y; int rows;
        public Card(float scale, int width)
        {
            sc = scale; Width = width; BackColor = Theme.Card; y = (int)(4 * sc); Height = y * 2; DoubleBuffered = true;
        }
        public void Add(Row r)
        {
            int pad = (int)((Theme.Dark ? 18 : 2) * sc);
            r.First = rows == 0; r.Fit(Width - pad * 2); r.Location = new Point(pad, y);
            Controls.Add(r); y += r.Height; rows++; Height = y + (int)(4 * sc);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Mist);
            var all = new Rectangle(0, 0, Width - 1, Height - 1);
            if (Theme.Dark) Theme.Fill(g, all, (int)(12 * sc), Theme.Card);
            else using (var pen = new Pen(Theme.Line, Theme.Bold ? 2f : 1f)) { g.SmoothingMode = SmoothingMode.None; g.DrawLine(pen, 0, Theme.Bold ? 1 : 0, Width, Theme.Bold ? 1 : 0); }
        }
    }

    /// <summary>The misty side panel: the mark, the sections, the maker.</summary>
    class SideNav : Control
    {
        readonly float sc; readonly string[][] items; int sel, hover = -1; public Action<int> Picked;
        readonly Font fName = Theme.Title(14.5f, 13f), fBn = new Font("Nirmala UI", 9f), fItem = new Font("Segoe UI Semibold", 10f), fItemN = new Font("Segoe UI", 10f), fMono = new Font("Nirmala UI", 10.5f);
        // line icons from the icon font Windows ships (Fluent on 11, MDL2 on 10)
        static readonly string[] Icons = { "\uE774", "\uE765", "\uE8FD", "\uE945", "\uE8F1", "\uE790" };
        static readonly Font fIcon = new Font(HasFont("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets", 11.5f);
        static bool HasFont(string name) { using (var f = new Font(name, 10f)) return f.Name == name; }
        public SideNav(float scale, string[][] entries)
        {
            sc = scale; items = entries;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        int S(int v) { return (int)Math.Round(v * sc); }
        Rectangle Item(int i) { return new Rectangle(S(14), S(98) + i * S(42), Width - S(28), S(38)); }
        public void Select(int i) { if (i >= 0 && i < items.Length) { sel = i; Invalidate(); } }
        int Hit(Point p) { for (int i = 0; i < items.Length; i++) if (Item(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; if (h != hover) { hover = h; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { if (hover != -1) { hover = -1; Invalidate(); } }
        protected override void OnMouseDown(MouseEventArgs e) { int h = Hit(e.Location); if (h >= 0 && h != sel) { sel = h; Invalidate(); if (Picked != null) Picked(h); } }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            // quiet and light: the page colour, a hairline, and one soft pill for where you are
            g.Clear(Theme.Mist);
            Theme.Logo(g, new Rectangle(S(22), S(26), S(34), S(34)));
            TextRenderer.DrawText(g, "Kuasha", fName, new Rectangle(S(68), S(20), Width - S(70), S(26)), Theme.Text, Theme.One);
            TextRenderer.DrawText(g, "কুয়াশা  ·  বাংলা কিবোর্ড", fBn, new Rectangle(S(69), S(44), Width - S(70), S(20)), Theme.Muted, Theme.One);
            for (int i = 0; i < items.Length; i++)
            {
                Rectangle r = Item(i);
                if (i == sel) { if (Theme.Dark) Theme.Fill(g, r, S(9), Theme.Card); Theme.Fill(g, new Rectangle(r.X, r.Y + S(11), S(3), r.Height - S(22)), 1, Theme.Teal); }
                else if (i == hover) Theme.Fill(g, r, S(Theme.Dark ? 9 : 5), Theme.Dark ? Theme.Mix(Theme.Mist, Theme.Card, 0.6) : Theme.Mix(Theme.Mist, Theme.Field, 0.6));
                var dot = new Rectangle(r.X + S(12), r.Y + 1, S(26), r.Height);
                TextRenderer.DrawText(g, i < Icons.Length ? Icons[i] : items[i][1], i < Icons.Length ? fIcon : fMono, dot, i == sel ? Theme.Teal : Theme.Muted, Theme.Mid);
                TextRenderer.DrawText(g, items[i][0], i == sel ? fItem : fItemN, new Rectangle(dot.Right + S(8), r.Y, r.Right - dot.Right - S(10), r.Height), i == sel ? Theme.TealDark : Theme.Mix(Theme.Text, Theme.Muted, 0.45), Theme.One);
            }
            TextRenderer.DrawText(g, "Developer", Theme.FSmall, new Rectangle(S(24), Height - S(58), Width, S(18)), Theme.Muted, Theme.One);
            TextRenderer.DrawText(g, "Razib Jahan Ferdous", Theme.FBold, new Rectangle(S(24), Height - S(40), Width, S(22)), Theme.Text, Theme.One);
        }
    }
}
