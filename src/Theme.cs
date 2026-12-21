using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Kuasha
{
    /// <summary>The Kuasha look: morning mist over deep teal. Colours, shapes and the small hand-drawn controls.</summary>
    static class Theme
    {
        // Every colour comes from three choices: a dark one (side panel, bar, pop-ups), an accent (switches, buttons) and a highlight (the chosen word).
        public static Color Ink, Ink2, Teal, TealDark, Mint, Mist, Card = Color.White, Text, Muted, Line, Soft;
        /// <summary>Colours for things drawn on the dark colour or on the two bright ones.</summary>
        public static Color OnDark, SoftOnDark, DimOnDark, Tint, Edge, OnMint, OnTeal;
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
            Mist = Mix(Color.White, a, 0.075); Soft = Mix(Color.White, a, 0.15); Line = Mix(Color.White, Mix(a, Color.Gray, 0.5), 0.24);
            Text = Mix(Color.Black, d, 0.35); Muted = Mix(Color.FromArgb(108, 114, 116), a, 0.14);
            bool lightDark = IsLight(Mix(Ink, Ink2, 0.5));
            OnDark = lightDark ? Mix(Color.Black, d, 0.25) : Mix(Color.White, h, 0.08);
            Tint = lightDark ? Mix(a, Color.Black, 0.25) : Mix(h, Color.White, 0.3);
            SoftOnDark = Mix(OnDark, Ink2, 0.2); DimOnDark = Mix(OnDark, Ink2, 0.48); Edge = Mix(Ink2, lightDark ? Color.Black : h, 0.24);
            OnMint = IsLight(h) ? Mix(Color.Black, d, 0.5) : Color.White; OnTeal = IsLight(a) ? Mix(Color.Black, d, 0.5) : Color.White;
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

        public static void Fill(Graphics g, Rectangle r, int rad, Color c)
        {
            using (GraphicsPath p = FloatForm.Round(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
        }
        public static void Stroke(Graphics g, Rectangle r, int rad, Color c)
        {
            using (GraphicsPath p = FloatForm.Round(r, rad)) using (var pen = new Pen(c)) g.DrawPath(pen, p);
        }

        /// <summary>Deep teal with soft drifting light: the mist the app is named after.</summary>
        public static void Fog(Graphics g, Rectangle r)
        {
            if (r.Width < 2 || r.Height < 2) return;
            using (var b = new LinearGradientBrush(r, Ink, Ink2, 55f)) g.FillRectangle(b, r);
            float w = Math.Max(r.Width, r.Height);
            Blob(g, r.X + r.Width * 0.10f, r.Y + r.Height * 0.12f, w * 0.55f, Color.FromArgb(46, Mint));
            Blob(g, r.X + r.Width * 0.95f, r.Y + r.Height * 0.48f, w * 0.50f, Color.FromArgb(30, OnDark));
            Blob(g, r.X + r.Width * 0.25f, r.Y + r.Height * 0.98f, w * 0.60f, Color.FromArgb(34, Mint));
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
        public static void Logo(Graphics g, Rectangle r)
        {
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
                    Fill(g, new Rectangle(r.X, r.Y + (int)(2 * sc), r.Width, r.Height), (int)(6 * sc), Color.FromArgb(196, 210, 207));
                    Fill(g, r, (int)(6 * sc), Color.FromArgb(247, 250, 250));
                    Stroke(g, r, (int)(6 * sc), Color.FromArgb(196, 210, 207));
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
        public class Lay { public Rectangle[] Rects; public int RomanW, HintX, HintW; public Size Size; }

        public static Lay Measure(string roman, IList<string> items, Font fB, Font fR, float sc, bool hint)
        {
            var l = new Lay(); int x = (int)(14 * sc);
            l.RomanW = TextRenderer.MeasureText(roman, fR, Size.Empty, TF).Width;
            x += l.RomanW + (int)(20 * sc);
            int h = fB.Height + (int)(18 * sc);
            l.Rects = new Rectangle[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                int w = TextRenderer.MeasureText(items[i], fB, Size.Empty, TF).Width + (int)(22 * sc);
                l.Rects[i] = new Rectangle(x, (int)(5 * sc), w, h - (int)(10 * sc));
                x += w + (int)(2 * sc);
            }
            if (hint)
            {
                l.HintW = TextRenderer.MeasureText("Tab", fR, Size.Empty, TF).Width + (int)(12 * sc);
                l.HintX = x + (int)(6 * sc); x = l.HintX + l.HintW + (int)(4 * sc);
            }
            l.Size = new Size(x + (int)(8 * sc), h);
            return l;
        }

        public static void Paint(Graphics g, Point o, Lay l, string roman, IList<string> items, IList<bool> comp, int sel, Font fB, Font fR, float sc, bool hint)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var all = new Rectangle(o.X, o.Y, l.Size.Width - 1, l.Size.Height - 1); int rad = (int)(11 * sc);
            using (GraphicsPath p = FloatForm.Round(all, rad))
            using (var b = new LinearGradientBrush(new Rectangle(o.X - 1, o.Y - 1, l.Size.Width + 2, l.Size.Height + 2), Theme.Ink, Theme.Ink2, 0f))
            { g.FillPath(b, p); using (var pen = new Pen(Theme.Edge)) g.DrawPath(pen, p); }
            int rx = o.X + (int)(14 * sc);
            TextRenderer.DrawText(g, roman, fR, new Rectangle(rx, o.Y, l.RomanW + 2, l.Size.Height), Theme.Tint, TF);
            int dx = rx + l.RomanW + (int)(10 * sc);
            using (var pen = new Pen(Theme.Edge)) g.DrawLine(pen, dx, o.Y + (int)(9 * sc), dx, o.Y + l.Size.Height - (int)(10 * sc));
            for (int i = 0; i < l.Rects.Length; i++)
            {
                Rectangle r = l.Rects[i]; r.Offset(o);
                Color fg = comp != null && i < comp.Count && comp[i] ? Theme.DimOnDark : Theme.OnDark;
                if (i == sel) { Theme.Fill(g, r, r.Height / 2, Theme.Mint); fg = Theme.OnMint; }
                TextRenderer.DrawText(g, items[i], fB, r, fg, TF | TextFormatFlags.HorizontalCenter);
            }
            if (hint && l.Rects.Length > 0)
            {
                int kh = fR.Height + (int)(5 * sc);
                var k = new Rectangle(o.X + l.HintX, o.Y + (l.Size.Height - kh) / 2, l.HintW, kh);
                Theme.Stroke(g, k, (int)(4 * sc), Theme.Edge);
                TextRenderer.DrawText(g, "Tab", fR, k, Theme.DimOnDark, TF | TextFormatFlags.HorizontalCenter);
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
            Color bg = !Enabled ? Theme.Mist : Primary ? (down || hover ? Theme.TealDark : Theme.Teal) : (down || hover ? Theme.Soft : Color.White);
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
            Theme.Fill(g, t, sh / 2, on ? Theme.Teal : Color.FromArgb(198, 210, 208));
            int d = sh - S(6); var knob = new Rectangle(on ? t.Right - d - S(3) : t.X + S(3), t.Y + S(3), d, d);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, knob);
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
            Theme.Fill(g, box, S(9), Theme.Mist);
            for (int i = 0; i < rects.Length; i++)
            {
                if (i == sel) Theme.Fill(g, rects[i], S(7), Theme.Teal);
                TextRenderer.DrawText(g, options[i], Theme.FBold, rects[i], i == sel ? Theme.OnTeal : Theme.Muted, Theme.Mid);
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
            TextRenderer.DrawText(g, text, Theme.FSub, new Rectangle(S(32), box.Y + S(7), Width - S(44), box.Height - S(12)), Theme.Mix(Theme.TealDark, Color.Black, 0.3), Theme.Wrap);
        }
    }

    /// <summary>The Gemini key: typed or pasted by the user, stored encrypted, never shown again.</summary>
    class KeyBoxRow : Row
    {
        readonly string title, none; readonly Func<string> get; readonly TextBox box = new TextBox(); readonly PillButton save, remove; Rectangle field;
        public KeyBoxRow(float scale, string t, string noKey, Func<string> getter, Action<string> set) : base(scale)
        {
            title = t; none = noKey; get = getter; Height = S(112);
            box.UseSystemPasswordChar = true; box.BorderStyle = BorderStyle.None; box.Font = Theme.FText; box.BackColor = Color.FromArgb(246, 250, 249);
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
        readonly float sc; public readonly TextBox Box = new TextBox();
        public TryBox(float scale)
        {
            sc = scale; Height = (int)(122 * sc);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Box.BorderStyle = BorderStyle.None; Box.Font = new Font("Nirmala UI", 13f); Box.BackColor = Color.White; Controls.Add(Box);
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
            using (GraphicsPath p = FloatForm.Round(all, (int)(14 * sc))) { g.SetClip(p); Theme.Fog(g, all); g.ResetClip(); }
            TextRenderer.DrawText(g, "Try it here", new Font("Segoe UI Semibold", 11.5f), new Rectangle((int)(18 * sc), (int)(12 * sc), Width, (int)(24 * sc)), Theme.OnDark, Theme.One);
            TextRenderer.DrawText(g, "ami banglay gan gai  →  আমি বাংলায় গান গাই", Theme.FSub, new Rectangle((int)(18 * sc), (int)(36 * sc), Width - (int)(36 * sc), (int)(20 * sc)), Theme.Tint, Theme.One);
            Theme.Fill(g, Field, (int)(9 * sc), Color.White);
        }
    }

    /// <summary>Shows the suggestion bar at the chosen size.</summary>
    class BarPreview : Control
    {
        readonly float sc; int level; readonly Font fR = new Font("Segoe UI", 9f);
        static readonly string[] Words = { "আছে", "আসে", "আশে" };
        public BarPreview(float scale, int size)
        {
            sc = scale; level = size; Height = (int)(118 * sc);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        public void SetLevel(int l) { level = l; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Mist);
            var all = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, all, (int)(14 * sc), Color.White); Theme.Stroke(g, all, (int)(14 * sc), Theme.Line);
            using (var fT = new Font("Nirmala UI", 13f))
            using (var fB = new Font("Nirmala UI", BarLook.Sizes[Math.Max(0, Math.Min(2, level))]))
            {
                string line = "সে কেমন আছে"; int x = (int)(24 * sc), y = (int)(16 * sc);
                var ts = new Size(Theme.W(line, fT), fT.Height);
                TextRenderer.DrawText(g, line, fT, new Rectangle(x, y, ts.Width + 4, ts.Height), Theme.Text, Theme.One);
                using (var pen = new Pen(Theme.Teal, 2f)) g.DrawLine(pen, x + ts.Width + 2, y + 3, x + ts.Width + 2, y + ts.Height - 3);
                BarLook.Lay l = BarLook.Measure("ase", Words, fB, fR, sc, true);
                BarLook.Paint(g, new Point(Math.Min(x + ts.Width - (int)(46 * sc), Width - l.Size.Width - (int)(16 * sc)), y + ts.Height + (int)(8 * sc)), l, "ase", Words, null, 0, fB, fR, sc, true);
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
            Theme.Fill(g, all, S(14), Color.White); Theme.Stroke(g, all, S(14), Theme.Line);
            for (int i = 0; i < Count; i++)
            {
                bool custom = i == Theme.Presets.Length; Rectangle t = Tile(i);
                Color d = custom ? cd : Theme.Parse(Theme.Presets[i][3], Color.Black), a = custom ? ca : Theme.Parse(Theme.Presets[i][4], Color.Black), h = custom ? ch : Theme.Parse(Theme.Presets[i][5], Color.Black);
                bool on = custom ? Theme.Name == "custom" : Theme.Name == Theme.Presets[i][0];
                // a tiny picture of the suggestion bar in that theme
                var pic = new Rectangle(t.X, t.Y, t.Width, S(58));
                using (GraphicsPath p = FloatForm.Round(pic, S(10))) using (var b = new LinearGradientBrush(Rectangle.Inflate(pic, 1, 1), d, Theme.Mix(d, a, 0.55), 20f)) g.FillPath(b, p);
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
            int pad = (int)(18 * sc);
            r.First = rows == 0; r.Fit(Width - pad * 2); r.Location = new Point(pad, y);
            Controls.Add(r); y += r.Height; rows++; Height = y + (int)(4 * sc);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Mist);
            var all = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, all, (int)(14 * sc), Color.White); Theme.Stroke(g, all, (int)(14 * sc), Theme.Line);
        }
    }

    /// <summary>The misty side panel: the mark, the sections, the maker.</summary>
    class SideNav : Control
    {
        readonly float sc; readonly string[][] items; int sel, hover = -1; public Action<int> Picked;
        readonly Font fName = new Font("Segoe UI Semibold", 15f), fBn = new Font("Nirmala UI", 9.5f), fItem = new Font("Segoe UI Semibold", 10f), fMono = new Font("Nirmala UI", 10.5f, FontStyle.Bold);
        public SideNav(float scale, string[][] entries)
        {
            sc = scale; items = entries;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        int S(int v) { return (int)Math.Round(v * sc); }
        Rectangle Item(int i) { return new Rectangle(S(12), S(112) + i * S(50), Width - S(24), S(44)); }
        public void Select(int i) { if (i >= 0 && i < items.Length) { sel = i; Invalidate(); } }
        int Hit(Point p) { for (int i = 0; i < items.Length; i++) if (Item(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; if (h != hover) { hover = h; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { if (hover != -1) { hover = -1; Invalidate(); } }
        protected override void OnMouseDown(MouseEventArgs e) { int h = Hit(e.Location); if (h >= 0 && h != sel) { sel = h; Invalidate(); if (Picked != null) Picked(h); } }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.Fog(g, new Rectangle(0, 0, Width, Height));
            // a huge faint ক rising out of the mist
            Theme.Ka(g, new Rectangle(Width - S(196), Height - S(300), S(250), S(250)), Color.FromArgb(13, Theme.OnDark), 1f);
            Theme.Logo(g, new Rectangle(S(20), S(24), S(46), S(46)));
            TextRenderer.DrawText(g, "Kuasha", fName, new Rectangle(S(78), S(20), Width - S(80), S(30)), Theme.OnDark, Theme.One);
            TextRenderer.DrawText(g, "কুয়াশা  ·  বাংলা কিবোর্ড", fBn, new Rectangle(S(79), S(49), Width - S(80), S(22)), Theme.Tint, Theme.One);
            for (int i = 0; i < items.Length; i++)
            {
                Rectangle r = Item(i);
                if (i == sel) { Theme.Fill(g, r, S(11), Color.FromArgb(36, Theme.OnDark)); Theme.Fill(g, new Rectangle(r.X, r.Y + S(11), S(3), r.Height - S(22)), 1, Theme.Mint); }
                else if (i == hover) Theme.Fill(g, r, S(11), Color.FromArgb(18, Theme.OnDark));
                var dot = new Rectangle(r.X + S(14), r.Y + (r.Height - S(28)) / 2, S(28), S(28));
                using (var b = new SolidBrush(i == sel ? Theme.Mint : Color.FromArgb(34, Theme.OnDark))) g.FillEllipse(b, dot);
                TextRenderer.DrawText(g, items[i][1], fMono, dot, i == sel ? Theme.OnMint : Theme.SoftOnDark, Theme.Mid);
                TextRenderer.DrawText(g, items[i][0], fItem, new Rectangle(dot.Right + S(12), r.Y, r.Right - dot.Right - S(14), r.Height), i == sel ? Theme.OnDark : Theme.SoftOnDark, Theme.One);
            }
            TextRenderer.DrawText(g, "Developer", Theme.FSmall, new Rectangle(S(22), Height - S(60), Width, S(18)), Theme.DimOnDark, Theme.One);
            TextRenderer.DrawText(g, "Razib Jahan Ferdous", Theme.FBold, new Rectangle(S(22), Height - S(42), Width, S(22)), Theme.OnDark, Theme.One);
        }
    }
}
