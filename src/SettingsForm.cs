using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Kuasha
{
    /// <summary>The Settings window. Every change is applied and saved straight away.</summary>
    class SettingsForm : Form
    {
        readonly KuashaApp app; readonly Settings cfg; readonly float sc;
        readonly List<Panel> pages = new List<Panel>(); SideNav nav;
        Panel page; int y, cardW;
        bool loading = true;

        static readonly string[][] Sections = {
            new[] { "Language", "ভ", "Switch between Bangla and English your way." },
            new[] { "Typing", "ল", "How Kuasha turns what you type into Bangla." },
            new[] { "Suggestions", "প", "The little bar that follows your cursor." },
            new[] { "Smart tools", "স", "Fix, rewrite, reply and dictate. These are the only parts that go online." },
            new[] { "Your words", "শ", "What Kuasha has learned from you, and where it is kept." },
            new[] { "Appearance", "র", "Pick a mood, or mix your own colours." },
        };

        int S(int v) { return (int)Math.Round(v * sc); }
        void Apply() { cfg.Save(); if (app != null) app.ApplySettings(); }

        void NewPage(int i)
        {
            page = new Panel(); page.BackColor = Theme.Mist; page.AutoScroll = true; page.Visible = false;
            page.Location = new Point(nav.Width, 0); page.Size = new Size(ClientSize.Width - nav.Width, ClientSize.Height);
            var h = new Label(); h.Text = Sections[i][0]; h.Font = new Font("Segoe UI Semibold", 17f); h.ForeColor = Theme.Text; h.AutoSize = true; h.Location = new Point(S(28), S(22));
            var s = new Label(); s.Text = Sections[i][2]; s.Font = Theme.FText; s.ForeColor = Theme.Muted; s.AutoSize = true; s.Location = new Point(S(30), S(58));
            page.Controls.Add(h); page.Controls.Add(s);
            y = S(94); pages.Add(page); Controls.Add(page);
        }
        void Place(Control c) { c.Location = new Point(S(28), y); c.Width = cardW; page.Controls.Add(c); y += c.Height + S(14); }
        Card NewCard() { return new Card(sc, cardW); }
        void Done(Card c) { c.Location = new Point(S(28), y); page.Controls.Add(c); y += c.Height + S(14); }
        void EndPage() { var pad = new Panel(); pad.Size = new Size(1, S(10)); pad.Location = new Point(0, y - S(4)); pad.BackColor = Theme.Mist; page.Controls.Add(pad); }

        ToggleRow Toggle(Card c, string t, string sub, bool value, Action<bool> set)
        {
            var r = new ToggleRow(sc, t, sub, value, delegate(bool v) { if (loading) return; set(v); Apply(); });
            c.Add(r); return r;
        }

        ShortcutRow Shortcut(Card c, string label, Func<string> get, Action<string> set, string fallback, string note)
        {
            var row = new ShortcutRow(sc, label, note, get);
            row.Change.Click += delegate
            {
                if (app == null) return;
                row.Say("Press the new shortcut now. Esc cancels.", true);
                Action<string> cb = null;
                cb = delegate(string combo)
                {
                    if (IsDisposed) return;
                    if (combo == null) { row.Say(null, false); return; }
                    if (combo.Length == 0) { row.Say("Use Ctrl or Alt with another key, or a function key such as F9. Esc cancels.", true); return; }
                    if (combo != get() && (combo == cfg.Hotkey || combo == cfg.ActKey || combo == cfg.DictKey))
                    { row.Say(combo + " is already used by another Kuasha shortcut. Press a different one. Esc cancels.", true); app.Capture = cb; return; }
                    set(combo); Apply(); row.Say("Shortcut changed.", false);
                };
                app.Capture = cb;
            };
            row.Reset.Click += delegate { if (app != null) app.Capture = null; set(fallback); Apply(); row.Say(null, false); };
            c.Add(row); return row;
        }

        public SettingsForm(KuashaApp owner, Settings settings) : this(owner, settings, 0) { }

        public SettingsForm(KuashaApp owner, Settings settings, int first)
        {
            app = owner; cfg = settings;
            Text = "Kuasha settings"; Font = Theme.FText; BackColor = Theme.Mist;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            using (Graphics g = CreateGraphics()) sc = g.DpiX / 96f;
            ClientSize = new Size(S(880), S(640));
            Build(first);
            loading = false;
            FormClosed += delegate { if (app != null) app.Capture = null; };
        }

        /// <summary>A theme was picked: save it, recolour everything, and draw this window again in the new colours.</summary>
        void Retheme()
        {
            cfg.Save(); Theme.Use(cfg.Theme, cfg.CDark, cfg.CAccent, cfg.CHigh);
            if (app != null) app.ApplySettings();
            BeginInvoke((MethodInvoker)delegate
            {
                if (IsDisposed) return;
                loading = true; SuspendLayout();
                var old = new List<Control>(); foreach (Control c in Controls) old.Add(c);
                Controls.Clear(); foreach (Control c in old) c.Dispose();
                pages.Clear(); BackColor = Theme.Mist;
                Build(5);
                ResumeLayout(); loading = false; Invalidate(true);
            });
        }
        void PickColour(int which, Color c)
        {
            // start from the colours on screen, then change the one that was picked
            cfg.CDark = Theme.Hex(Theme.Ink); cfg.CAccent = Theme.Hex(Theme.Teal); cfg.CHigh = Theme.Hex(Theme.Mint);
            if (which == 0) cfg.CDark = Theme.Hex(c); else if (which == 1) cfg.CAccent = Theme.Hex(c); else cfg.CHigh = Theme.Hex(c);
            cfg.Theme = "custom"; Retheme();
        }

        void Build(int first)
        {
            nav = new SideNav(sc, Sections); nav.Location = new Point(0, 0); nav.Size = new Size(S(226), ClientSize.Height);
            nav.Picked = delegate(int i) { Show(i); };
            Controls.Add(nav);
            cardW = ClientSize.Width - nav.Width - S(56);
            Card c;

            // ----- Language -----
            NewPage(0);
            c = NewCard();
            Shortcut(c, "Switch Bangla / English", delegate { return cfg.Hotkey; }, delegate(string v) { cfg.Hotkey = v; }, "F12",
                "Press it anywhere to switch. A click on the tray icon does the same.");
            c.Add(new SegRow(sc, "When Kuasha starts, type in", new[] { "Last used", "Bangla", "English" }, cfg.StartMode == "bangla" ? 1 : cfg.StartMode == "english" ? 2 : 0,
                delegate(int i) { cfg.StartMode = i == 1 ? "bangla" : i == 2 ? "english" : "last"; Apply(); }));
            Done(c);
            c = NewCard();
            Toggle(c, "Remember the language for each app", "Word in Bangla, your code editor in English", cfg.PerApp, delegate(bool v) { cfg.PerApp = v; });
            Toggle(c, "Show a pop-up when the language changes", null, cfg.Toast, delegate(bool v) { cfg.Toast = v; });
            Toggle(c, "Start Kuasha when Windows starts", null, KuashaApp.IsAutoStart(), delegate(bool v) { KuashaApp.SetAutoStart(v); });
            Done(c);
            EndPage();

            // ----- Typing -----
            NewPage(1);
            Place(new TryBox(sc));
            c = NewCard();
            Toggle(c, "Work out the word I meant", "amra → আমরা     kabbik → কাব্যিক     ridoy → হৃদয়", cfg.Smart, delegate(bool v) { cfg.Smart = v; });
            Toggle(c, "Let the word before decide", "কেমন + ase → আছে     ফিরে + ase → আসে     বই + pore → পড়ে", cfg.Context, delegate(bool v) { cfg.Context = v; });
            Toggle(c, "Full stop types a dari (।)", "Two full stops type a real one", cfg.Dari, delegate(bool v) { cfg.Dari = v; });
            Toggle(c, "Number keys type Bangla digits", "১২৩ instead of 123", cfg.Digits, delegate(bool v) { cfg.Digits = v; });
            var guide = new ActionRow(sc, "Typing guide", "Every letter and sign, and the keys that type them", "Open", false);
            guide.Button.Click += delegate { if (app != null) app.ShowGuide(); };
            c.Add(guide);
            Done(c);
            EndPage();

            // ----- Suggestions -----
            NewPage(2);
            var preview = new BarPreview(sc, cfg.BarSize);
            Place(preview);
            c = NewCard();
            Toggle(c, "Show the suggestion bar under the cursor", null, cfg.ShowBar, delegate(bool v) { cfg.ShowBar = v; });
            c.Add(new SegRow(sc, "Text size", new[] { "Small", "Medium", "Large" }, cfg.BarSize, delegate(int i) { cfg.BarSize = i; preview.SetLevel(i); Apply(); }));
            Toggle(c, "Suggest longer words while I type", null, cfg.Completions, delegate(bool v) { cfg.Completions = v; });
            Done(c);
            c = NewCard();
            Toggle(c, "Tab picks the next suggestion", null, cfg.TabCycle, delegate(bool v) { cfg.TabCycle = v; });
            Toggle(c, "Arrow keys move along the suggestions", "→ ↓ next     ← ↑ back", cfg.Arrows, delegate(bool v) { cfg.Arrows = v; });
            Done(c);
            EndPage();

            // ----- Smart tools -----
            NewPage(3);
            c = NewCard();
            Shortcut(c, "Open the actions menu", delegate { return cfg.ActKey; }, delegate(string v) { cfg.ActKey = v; }, "Ctrl+Alt+Space",
                "Select text in any app and press it: fix spelling, make it formal, polite or shorter, write an office letter, suggest replies, or convert Unicode ↔ Bijoy. The Bijoy converter needs no key.");
            Done(c);
            c = NewCard();
            c.Add(new KeyBoxRow(sc, "Gemini API key  (free)", "No key yet. Google gives a free one at aistudio.google.com. Paste it here and press Save.",
                delegate { return cfg.SpeechKey; }, delegate(string v) { cfg.SpeechKey = v; Apply(); }));
            Shortcut(c, "Hold to dictate", delegate { return cfg.DictKey; }, delegate(string v) { cfg.DictKey = v; }, "Ctrl",
                "Hold it alone for half a second, speak Bangla, let go. Shortcuts like Ctrl+C still work as usual.");
            c.Add(new NoteRow(sc, "Nothing you type is sent anywhere. Only the text you select, or your voice while you hold the dictation key, goes to Google's Gemini, and only when you ask.", true));
            Done(c);
            EndPage();

            // ----- Your words -----
            NewPage(4);
            c = NewCard();
            var learned = new ActionRow(sc, "Word choices Kuasha learned", Count(app == null ? 0 : app.LearnedCount, "choice"), "Forget", false);
            learned.Button.Click += delegate
            {
                if (app == null) return;
                if (MessageBox.Show(this, "Kuasha will forget the " + app.LearnedCount + " word choices it learned from you. This cannot be undone.", "Forget learned words",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) == DialogResult.OK) { app.ForgetLearned(); learned.SetSub(Count(app.LearnedCount, "choice")); }
            };
            c.Add(learned);
            var apps = new ActionRow(sc, "Language remembered per app", Count(app == null ? 0 : app.AppCount, "app"), "Forget", false);
            apps.Button.Click += delegate
            {
                if (app == null) return;
                if (MessageBox.Show(this, "Kuasha will forget which language you use in " + app.AppCount + " apps.", "Forget apps",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) == DialogResult.OK) { app.ForgetApps(); apps.SetSub(Count(app.AppCount, "app")); }
            };
            c.Add(apps);
            var folder = new ActionRow(sc, "Word list folder", "Add your own words, or copy the lists to another PC", "Open", false);
            folder.Button.Click += delegate { if (app != null) app.OpenFolder(); };
            c.Add(folder);
            Done(c);
            c = NewCard();
            c.Add(new NoteRow(sc, "Kuasha  ·  কুয়াশা.  Typing works fully offline. Changes on these pages are saved straight away.\r\nDeveloper: Razib Jahan Ferdous", false));
            Done(c);
            EndPage();

            // ----- Appearance -----
            NewPage(5);
            Color cd = Theme.Parse(cfg.CDark, Theme.Ink), ca = Theme.Parse(cfg.CAccent, Theme.Teal), ch = Theme.Parse(cfg.CHigh, Theme.Mint);
            Place(new ThemeGrid(sc, cd, ca, ch, delegate(string name)
            {
                if (name == "custom" && cfg.CDark.Length == 0) { cfg.CDark = Theme.Hex(Theme.Ink); cfg.CAccent = Theme.Hex(Theme.Teal); cfg.CHigh = Theme.Hex(Theme.Mint); }
                if (name == cfg.Theme) return;
                cfg.Theme = name; Retheme();
            }));
            c = NewCard();
            c.Add(new ColorRow(sc, "Dark colour", "Side panel, suggestion bar and pop-ups", Theme.Ink, delegate(Color v) { PickColour(0, v); }));
            c.Add(new ColorRow(sc, "Accent colour", "Switches, buttons and the tray icon", Theme.Teal, delegate(Color v) { PickColour(1, v); }));
            c.Add(new ColorRow(sc, "Highlight colour", "The chosen word and the small marks", Theme.Mint, delegate(Color v) { PickColour(2, v); }));
            Done(c);
            EndPage();

            Show(first);
        }

        static string Count(int n, string what) { return n == 0 ? "Nothing yet" : n + " " + what + (n == 1 ? "" : "s") + " remembered"; }

        void Show(int i)
        {
            if (i < 0 || i >= pages.Count) i = 0;
            for (int k = 0; k < pages.Count; k++) pages[k].Visible = k == i;
            nav.Select(i);
        }

        /// <summary>Old tab numbers: 0 = the first page, 1 = Smart tools.</summary>
        public void SelectTab(int i) { if (i == 1) Show(3); else if (i == 0) Show(0); }
    }
}
