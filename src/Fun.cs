using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Kuasha
{
    /// <summary>A short sound for each style, made here from sine waves and noise: no sound files to ship.</summary>
    static class Sound
    {
        const int R = 22050;
        static readonly Dictionary<string, System.Media.SoundPlayer> made = new Dictionary<string, System.Media.SoundPlayer>();
        public static void Play(string skin)
        {
            try
            {
                System.Media.SoundPlayer p;
                if (!made.TryGetValue(skin, out p)) { p = new System.Media.SoundPlayer(new MemoryStream(Wav(Make(skin)))); p.Load(); made[skin] = p; }
                p.Play();
            }
            catch { }
        }
        /// <summary>ms of sound; f gives the pitch in Hz at time t, env the loudness, noise how much hiss to mix in.</summary>
        static float[] Voice(int ms, Func<double, double> f, Func<double, double> env, double noise, bool square)
        {
            int n = R * ms / 1000; var a = new float[n]; var rnd = new Random(5); double ph = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)R; ph += 2 * Math.PI * f(t) / R;
                double s = square ? (Math.Sin(ph) >= 0 ? 0.6 : -0.6) : Math.Sin(ph);
                lp += 0.35 * ((rnd.NextDouble() * 2 - 1) - lp);
                a[i] = (float)((s * (1 - noise) + lp * 2.2 * noise) * env(t));
            }
            return a;
        }
        static float[] Mix(float[] a, float[] b, int atMs)
        {
            int at = R * atMs / 1000; var o = new float[Math.Max(a.Length, at + b.Length)];
            Array.Copy(a, o, a.Length); for (int i = 0; i < b.Length; i++) o[at + i] += b[i];
            return o;
        }
        static float[] Make(string skin)
        {
            switch (skin)
            {
                case "paper": case "sticky": return Voice(110, t => 400, t => Math.Exp(-t * 34) * (0.6 + 0.4 * Math.Sin(t * 420)), 1, false);
                case "chalk": return Mix(Voice(28, t => 2600, t => Math.Exp(-t * 120), 0.5, false), Voice(70, t => 3400, t => 0.5 * Math.Exp(-t * 40), 0.95, false), 22);
                case "rickshaw":
                {
                    float[] ding = Mix(Voice(330, t => 2100, t => 0.55 * Math.Exp(-t * 13), 0, false), Voice(330, t => 3160, t => 0.35 * Math.Exp(-t * 16), 0, false), 0);
                    return Mix(ding, ding, 115);
                }
                case "pixel": return Mix(Voice(55, t => 880, t => 0.7, 0, true), Voice(80, t => 1320, t => 0.7 * Math.Exp(-t * 14), 0, true), 55);
                case "neon": return Voice(140, t => 500 + 7500 * t, t => Math.Exp(-t * 16) * (0.7 + 0.3 * Math.Sign(Math.Sin(t * 380))), 0.08, false);
                case "cartoon": return Voice(190, t => 620 - 1700 * t + 30 * Math.Sin(t * 90), t => Math.Exp(-t * 11), 0, false);
                case "hero": return Mix(Voice(170, t => 150 - 520 * t, t => Math.Exp(-t * 17), 0, false), Voice(60, t => 900, t => 0.6 * Math.Exp(-t * 55), 1, false), 0);
                case "jungle": return Mix(Voice(60, t => 2300 + 15000 * t, t => 0.6 * Math.Sin(Math.PI * t / 0.06), 0, false), Voice(70, t => 2700 + 12000 * t, t => 0.6 * Math.Sin(Math.PI * t / 0.07), 0, false), 95);
                case "cloud": return Voice(90, t => 900 + 8000 * t, t => 0.7 * Math.Exp(-t * 38), 0, false);
                case "stamp": return Mix(Voice(120, t => 115, t => Math.Exp(-t * 30), 0, false), Voice(18, t => 800, t => 0.5, 1, false), 0);
                case "alpona": return Mix(Voice(300, t => 1320, t => 0.5 * Math.Exp(-t * 11), 0, false), Voice(300, t => 1980, t => 0.25 * Math.Exp(-t * 14), 0, false), 0);
                case "gold": return Mix(Voice(380, t => 1760, t => 0.5 * Math.Exp(-t * 9), 0, false), Voice(380, t => 2640, t => 0.3 * Math.Exp(-t * 11), 0, false), 30);
                case "kantha": return Voice(26, t => 1500, t => 0.6 * Math.Exp(-t * 90), 0.3, false);
            }
            return Voice(30, t => 1000, t => 0.6 * Math.Exp(-t * 90), 0.1, false);
        }
        static byte[] Wav(float[] a)
        {
            var ms = new MemoryStream(); var w = new BinaryWriter(ms);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + a.Length * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(R); w.Write(R * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(a.Length * 2);
            foreach (float v in a) w.Write((short)(Math.Max(-1, Math.Min(1, v * 0.32f)) * 32000));   // kept quiet on purpose
            w.Flush(); return ms.ToArray();
        }
    }

    /// <summary>Little things that fly off the bar while you type: sparks, leaves, rain. Clicks pass straight through.</summary>
    class SparkForm : FloatForm
    {
        class P { public float X, Y, VX, VY, Life, Max, Size, Rot, Spin; public Color C; }
        readonly List<P> ps = new List<P>(); readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer(); readonly Random rnd = new Random();
        Rectangle area; string kind = ""; long last;
        public SparkForm() { tick.Interval = 16; tick.Tick += delegate { Step(); }; }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x20; cp.ClassStyle &= ~0x20000; return cp; }
        }
        static Color[] Colours(string skin, out string shape, out float gravity)
        {
            shape = "dot"; gravity = 260;
            switch (skin)
            {
                case "neon": shape = "spark"; gravity = 90; return new[] { Color.FromArgb(255, 45, 149), Color.FromArgb(0, 229, 255), Color.White };
                case "jungle": shape = "leaf"; gravity = 70; return new[] { Color.FromArgb(76, 175, 80), Color.FromArgb(124, 198, 106), Color.FromArgb(46, 125, 50) };
                case "cloud": shape = "drop"; gravity = 620; return new[] { Color.FromArgb(120, 180, 235), Color.FromArgb(160, 205, 245) };
                case "rickshaw": shape = "petal"; gravity = 110; return new[] { Color.FromArgb(255, 235, 59), Color.FromArgb(64, 196, 255), Color.FromArgb(255, 128, 171) };
                case "paper": shape = "bit"; gravity = 150; return new[] { Color.FromArgb(240, 232, 210), Color.FromArgb(222, 210, 180) };
                case "hero": case "cartoon": shape = "star"; gravity = 200; return new[] { Color.FromArgb(255, 212, 0), Color.FromArgb(225, 29, 46), Color.White };
                case "pixel": shape = "bit"; gravity = 320; return new[] { Color.FromArgb(255, 236, 39), Color.FromArgb(255, 0, 77), Color.FromArgb(41, 173, 255) };
                case "chalk": shape = "dot"; gravity = 120; return new[] { Color.FromArgb(245, 245, 240), Color.FromArgb(255, 245, 157) };
                case "alpona": shape = "dot"; gravity = 60; return new[] { Color.White };
                case "gold": shape = "spark"; gravity = 60; return new[] { Color.FromArgb(255, 233, 160), Color.FromArgb(227, 179, 65) };
            }
            return null;
        }
        /// <summary>Throws a few more from the bar, which sits at the given place on screen.</summary>
        public void Emit(Rectangle bar)
        {
            string shape; float gravity; Color[] cols = Colours(BarLook.Skin, out shape, out gravity);
            if (cols == null || bar.Width <= 0) return;
            if (kind != BarLook.Skin) { kind = BarLook.Skin; ps.Clear(); }
            var want = new Rectangle(bar.Left - S(24), bar.Top - S(46), bar.Width + S(48), bar.Height + S(150));
            if (want != area) { foreach (P p in ps) { p.X += area.Left - want.Left; p.Y += area.Top - want.Top; } area = want; }
            int pad = BarLook.Pad(sc); bool up = shape == "spark" || shape == "star";
            int n = shape == "drop" ? 4 : shape == "leaf" || shape == "petal" ? 2 : 4;
            for (int i = 0; i < n && ps.Count < 90; i++)
            {
                var p = new P(); p.C = cols[rnd.Next(cols.Length)];
                p.X = S(24) + pad + (float)rnd.NextDouble() * Math.Max(1, bar.Width - 2 * pad);
                p.Y = S(46) + (up && rnd.Next(2) == 0 ? pad : bar.Height - pad);
                p.VX = ((float)rnd.NextDouble() - 0.5f) * (up ? 220 : 50) * sc; p.VY = (up ? -(60 + (float)rnd.NextDouble() * 120) : (float)rnd.NextDouble() * 40) * sc;
                if (shape == "drop") { p.VX = 0; p.VY = 220 * sc; }
                p.Max = p.Life = shape == "leaf" || shape == "petal" ? 1.25f : shape == "drop" ? 0.45f : 0.6f;
                p.Size = (shape == "leaf" ? 7 : shape == "petal" ? 4.5f : shape == "star" ? 5.5f : shape == "bit" ? 3.5f : 2.6f) * sc * (0.75f + (float)rnd.NextDouble() * 0.6f);
                p.Rot = (float)rnd.NextDouble() * 360; p.Spin = ((float)rnd.NextDouble() - 0.5f) * 300;
                ps.Add(p);
            }
            if (!tick.Enabled) { last = Environment.TickCount; tick.Start(); }
        }
        void Step()
        {
            long now = Environment.TickCount; float dt = Math.Min(0.05f, Math.Max(0.001f, (now - last) / 1000f)); last = now;
            string shape; float gravity; Color[] cols = Colours(kind, out shape, out gravity);
            for (int i = ps.Count - 1; i >= 0; i--)
            {
                P p = ps[i]; p.Life -= dt; if (p.Life <= 0) { ps.RemoveAt(i); continue; }
                p.VY += gravity * sc * dt; p.X += p.VX * dt; p.Y += p.VY * dt; p.Rot += p.Spin * dt;
                if (shape == "leaf" || shape == "petal") p.X += (float)Math.Sin(p.Life * 7 + p.Rot) * 22 * sc * dt;
            }
            if (ps.Count == 0 || cols == null || area.Width <= 0) { tick.Stop(); ps.Clear(); HideNow(); return; }
            try
            {
                using (var bmp = new Bitmap(area.Width, area.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = shape == "bit" ? SmoothingMode.None : SmoothingMode.AntiAlias; g.Clear(Color.Transparent);
                        foreach (P p in ps)
                        {
                            int al = (int)(255 * Math.Min(1f, p.Life / (p.Max * 0.5f)));
                            using (var b = new SolidBrush(Color.FromArgb(al, p.C)))
                            {
                                if (shape == "drop") { using (var pen = new Pen(Color.FromArgb(al, p.C), 1.6f * sc)) { pen.StartCap = pen.EndCap = LineCap.Round; g.DrawLine(pen, p.X, p.Y, p.X, p.Y + 7 * sc); } continue; }
                                GraphicsState st = g.Save(); g.TranslateTransform(p.X, p.Y); g.RotateTransform(p.Rot);
                                if (shape == "leaf") g.FillEllipse(b, -p.Size, -p.Size * 0.42f, p.Size * 2, p.Size * 0.84f);
                                else if (shape == "petal") g.FillEllipse(b, -p.Size, -p.Size * 0.7f, p.Size * 2, p.Size * 1.4f);
                                else if (shape == "bit") g.FillRectangle(b, -p.Size / 2, -p.Size / 2, p.Size, p.Size);
                                else if (shape == "star")
                                {
                                    var pts = new PointF[8];
                                    for (int k = 0; k < 8; k++) { double an = k * Math.PI / 4; float r = k % 2 == 0 ? p.Size : p.Size * 0.4f; pts[k] = new PointF((float)Math.Cos(an) * r, (float)Math.Sin(an) * r); }
                                    g.FillPolygon(b, pts);
                                }
                                else
                                {
                                    if (shape == "spark") using (var glow = new SolidBrush(Color.FromArgb(al / 4, p.C))) g.FillEllipse(glow, -p.Size * 2.2f, -p.Size * 2.2f, p.Size * 4.4f, p.Size * 4.4f);
                                    g.FillEllipse(b, -p.Size / 2, -p.Size / 2, p.Size, p.Size);
                                }
                                g.Restore(st);
                            }
                        }
                    }
                    if (Size != area.Size) Size = area.Size;
                    BarForm.Push(Handle, bmp);
                    ShowAt(area.Left, area.Top, area.Width, area.Height);
                }
            }
            catch (Exception ex) { Program.LogError(ex); tick.Stop(); ps.Clear(); HideNow(); }
        }
        protected override void OnPaint(PaintEventArgs e) { }
    }

    /// <summary>How much you have written: today, in a row, in all. Only counts; it never keeps the words.</summary>
    class Stats
    {
        public int Total, Today, Streak, Best; public string Day = "", WordDay = ""; readonly string file; bool dirty;
        public Stats(string dir)
        {
            file = Path.Combine(dir, "stats.ini");
            try
            {
                if (File.Exists(file))
                    foreach (string line in File.ReadAllLines(file))
                    {
                        int eq = line.IndexOf('='); if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim(); int n; int.TryParse(v, out n); n = Math.Max(0, n);
                        switch (k) { case "total": Total = n; break; case "today": Today = n; break; case "streak": Streak = n; break; case "best": Best = n; break; case "day": Day = v; break; case "wordday": WordDay = v; break; }
                    }
            }
            catch { }
        }
        public static string Now { get { return DateTime.Now.ToString("yyyy-MM-dd"); } }
        /// <summary>One more word written.</summary>
        public void Count()
        {
            string d = Now;
            if (d != Day)
            {
                DateTime prev; bool yesterday = DateTime.TryParseExact(Day, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out prev) && (DateTime.Today - prev.Date).Days == 1;
                Streak = yesterday ? Streak + 1 : 1; Day = d; Today = 0;
            }
            Today++; Total++; if (Today > Best) Best = Today; dirty = true;
        }
        public int TodayNow { get { return Day == Now ? Today : 0; } }
        public int StreakNow
        {
            get { DateTime prev; if (!DateTime.TryParseExact(Day, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out prev)) return 0; return (DateTime.Today - prev.Date).Days <= 1 ? Streak : 0; }
        }
        public void Touch() { dirty = true; }
        public void Save()
        {
            if (!dirty) return; dirty = false;
            try { File.WriteAllText(file, "total=" + Total + "\r\ntoday=" + Today + "\r\nstreak=" + Streak + "\r\nbest=" + Best + "\r\nday=" + Day + "\r\nwordday=" + WordDay + "\r\n"); } catch { }
        }
        public static readonly int[] Marks = { 100, 1000, 5000, 10000, 50000, 100000 };
        public static readonly string[] MarkNames = { "First hundred", "Gold (1,000)", "Five thousand", "Ten thousand", "Fifty thousand", "One lakh" };
        public const int GoldAt = 1000;
    }

    /// <summary>A lovely Bangla word and what it means, a different one each day.</summary>
    static class DailyWord
    {
        static List<string[]> all;
        public static string[] Today(string dir)
        {
            if (all == null)
            {
                all = new List<string[]>();
                try
                {
                    string f = Path.Combine(dir, "daily.txt");
                    if (File.Exists(f))
                        foreach (string line in File.ReadAllLines(f, Encoding.UTF8))
                        {
                            int bar = line.IndexOf('|'); if (bar <= 0 || line.StartsWith("#")) continue;
                            string w = line.Substring(0, bar).Trim(), m = line.Substring(bar + 1).Trim();
                            if (w.Length > 0 && m.Length > 0) all.Add(new[] { w, m });
                        }
                }
                catch { }
            }
            if (all.Count == 0) return null;
            DateTime d = DateTime.Today; return all[(d.Year * 366 + d.DayOfYear) % all.Count];
        }
    }

    /// <summary>Every Bangla font in one list, each name written in its own letters.</summary>
    class FontPicker : Form
    {
        readonly ListBox list = new ListBox(); readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>(); readonly Font fName = new Font("Segoe UI", 8.5f);
        public string Chosen;
        FontPicker(string current)
        {
            Text = "Bangla font"; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.SizableToolWindow; ShowInTaskbar = false;
            float sc; using (Graphics g = CreateGraphics()) sc = g.DpiX / 96f;
            ClientSize = new Size((int)(460 * sc), (int)(560 * sc)); BackColor = Theme.Mist;
            list.Dock = DockStyle.Fill; list.BorderStyle = BorderStyle.None; list.DrawMode = DrawMode.OwnerDrawFixed; list.ItemHeight = (int)(40 * sc); list.BackColor = Theme.Mist; list.IntegralHeight = false;
            foreach (string n in Theme.BnFonts()) list.Items.Add(n);
            list.SelectedItem = current;
            list.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                string n = (string)list.Items[e.Index]; bool on = (e.State & DrawItemState.Selected) != 0;
                using (var b = new SolidBrush(on ? Theme.Soft : Theme.Mist)) e.Graphics.FillRectangle(b, e.Bounds);
                Font f; if (!fonts.TryGetValue(n, out f)) { try { f = Theme.Face(n, 13f); } catch { f = fName; } fonts[n] = f; }
                int nw = Theme.W(n, fName) + (int)(14 * sc);
                TextRenderer.DrawText(e.Graphics, "আমার সোনার বাংলা", f, new Rectangle(e.Bounds.X + (int)(14 * sc), e.Bounds.Y, e.Bounds.Width - nw - (int)(20 * sc), e.Bounds.Height), on ? Theme.TealDark : Theme.Text, Theme.One);
                TextRenderer.DrawText(e.Graphics, n, fName, new Rectangle(e.Bounds.Right - nw, e.Bounds.Y, nw, e.Bounds.Height), Theme.Muted, Theme.One);
            };
            list.DoubleClick += delegate { Take(); };
            list.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) Take(); else if (e.KeyCode == Keys.Escape) Close(); };
            Controls.Add(list);
        }
        void Take() { if (list.SelectedItem != null) { Chosen = (string)list.SelectedItem; DialogResult = DialogResult.OK; } }
        protected override void Dispose(bool disposing) { if (disposing) { foreach (Font f in fonts.Values) if (f != fName) f.Dispose(); } base.Dispose(disposing); }
        /// <summary>Opens the list; gives back the font picked with a double click or Enter, or null.</summary>
        public static string Pick(IWin32Window owner, string current)
        {
            using (var p = new FontPicker(current)) return p.ShowDialog(owner) == DialogResult.OK ? p.Chosen : null;
        }
    }
    /// <summary>Paste text, press a button, copy the result: Unicode to Bijoy and back.</summary>
    class ConverterForm : Form
    {
        readonly TextBox input = new TextBox(), output = new TextBox();
        public ConverterForm()
        {
            Text = "Kuasha  \u00B7  Unicode \u2194 Bijoy"; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; BackColor = Theme.Mist; Font = Theme.FText;
            float sc; using (Graphics g = CreateGraphics()) sc = g.DpiX / 96f;
            ClientSize = new Size((int)(620 * sc), (int)(520 * sc)); MinimumSize = Size;
            int pad = (int)(16 * sc), bh = (int)(38 * sc);
            var l1 = new Label(); l1.Text = "Paste your text here"; l1.ForeColor = Theme.Muted; l1.AutoSize = true; l1.Location = new Point(pad, pad);
            var l2 = new Label(); l2.Text = "Result"; l2.ForeColor = Theme.Muted; l2.AutoSize = true;
            foreach (TextBox t in new[] { input, output }) { t.Multiline = true; t.ScrollBars = ScrollBars.Vertical; t.BorderStyle = BorderStyle.FixedSingle; t.BackColor = Theme.Field; t.ForeColor = Theme.Text; t.Font = Theme.Bn(12f); t.AcceptsReturn = true; }
            var toBijoy = new PillButton("Unicode \u2192 Bijoy", sc, true); var toUni = new PillButton("Bijoy \u2192 Unicode", sc, false);
            var copy = new PillButton("Copy result", sc, false); var paste = new PillButton("Paste", sc, false);
            var note = new Label(); note.ForeColor = Theme.Muted; note.AutoSize = false; note.Text = "Bijoy text only reads as Bangla in a Bijoy font such as SutonnyMJ. Copy it and set that font in Word or Photoshop.";
            toBijoy.Click += delegate { output.Font = BijoyFace(); output.Text = Bijoy.ToBijoy(input.Text); };
            toUni.Click += delegate { output.Font = Theme.Bn(12f); output.Text = Bijoy.ToUnicode(input.Text); };
            copy.Click += delegate { try { if (output.Text.Length > 0) Clipboard.SetText(output.Text); } catch { } };
            paste.Click += delegate { try { if (Clipboard.ContainsText()) input.Text = Clipboard.GetText(); } catch { } };
            Controls.AddRange(new Control[] { l1, input, toBijoy, toUni, paste, l2, output, copy, note });
            Layout += delegate
            {
                int w = ClientSize.Width - 2 * pad, noteH = (int)(40 * sc), boxH = (ClientSize.Height - 5 * pad - 2 * l1.Height - 2 * bh - noteH) / 2, y = pad + l1.Height + (int)(4 * sc);
                input.SetBounds(pad, y, w, boxH); y += boxH + pad / 2;
                toBijoy.Location = new Point(pad, y); toUni.Location = new Point(toBijoy.Right + (int)(8 * sc), y); paste.Location = new Point(pad + w - paste.Width, y); y += bh + pad / 2;
                l2.Location = new Point(pad, y); y += l2.Height + (int)(4 * sc);
                output.SetBounds(pad, y, w, boxH); y += boxH + pad / 2;
                copy.Location = new Point(pad, y); note.SetBounds(copy.Right + pad, y, w - copy.Width - pad, noteH);
            };
        }
        /// <summary>A Bijoy font if the PC has one, so the result reads as Bangla; otherwise a plain font.</summary>
        static Font BijoyFace()
        {
            foreach (string n in new[] { "SutonnyMJ", "SutonnyOMJ", "Sutonny MJ" })
                try { using (var f = new FontFamily(n)) return new Font(n, 13f); } catch { }
            return new Font("Segoe UI", 11f);
        }
    }
}
