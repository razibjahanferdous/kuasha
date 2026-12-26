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
            new[] { "Appearance", "র", "One style for the bar, the pop-ups, this window and the tray icon." },
        };

        int S(int v) { return (int)Math.Round(v * sc); }
        void Apply() { cfg.Save(); if (app != null) app.ApplySettings(); }

        void NewPage(int i)
        {
            page = new Panel(); page.BackColor = Theme.Mist; page.AutoScroll = true; page.Visible = false;
            page.Location = new Point(nav.Width, 0); page.Size = new Size(ClientSize.Width - nav.Width, ClientSize.Height);
            var h = new Label(); h.Text = Sections[i][0]; h.Font = Theme.Title(20f, 17f); h.ForeColor = Theme.Text; h.AutoSize = true; h.Location = new Point(S(28), S(22));
            var s = new Label(); s.Text = Sections[i][2]; s.Font = Theme.FText; s.ForeColor = Theme.Muted; s.AutoSize = true; s.Location = new Point(S(30), S(58));
            page.Controls.Add(h); page.Controls.Add(s);
            y = S(94); pages.Add(page); Controls.Add(page);
        }
        void Heading(string t)
        {
            var h = new Label(); h.Text = t; h.Font = Theme.FBold; h.ForeColor = Theme.Text; h.BackColor = Theme.Mist; h.AutoSize = true; h.Location = new Point(S(28), y + S(6)); page.Controls.Add(h); y += S(32);
        }
        static bool Hex6(string v) { int n; return v.Length == 6 && int.TryParse(v, System.Globalization.NumberStyles.HexNumber, null, out n); }
        void ExportStyle()
        {
            try
            {
                using (var dlg = new SaveFileDialog())
                {
                    dlg.Title = "Save this look"; dlg.Filter = "Kuasha style|*.kuasha"; dlg.FileName = BarLook.SkinNames[Math.Max(0, Array.IndexOf(BarLook.Skins, cfg.BarSkin))] + ".kuasha";
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    var sb = new System.Text.StringBuilder("kuasha-style=1\r\n");
                    sb.Append("barskin=" + cfg.BarSkin + "\r\nnightskin=" + cfg.NightSkin + "\r\ntheme=" + cfg.Theme + "\r\ncdark=" + cfg.CDark + "\r\ncaccent=" + cfg.CAccent + "\r\nchigh=" + cfg.CHigh +
                        "\r\nmode=" + cfg.Mode + "\r\nbnfont=" + cfg.BnFont + "\r\nstylefont=" + (cfg.StyleFont ? "1" : "0") + "\r\n");
                    if (cfg.BarSkin == "custom" && System.IO.File.Exists(cfg.BarImage) && new System.IO.FileInfo(cfg.BarImage).Length <= MaxPicture)
                        sb.Append("image=" + System.IO.Path.GetExtension(cfg.BarImage).TrimStart('.').ToLowerInvariant() + ":" + Convert.ToBase64String(System.IO.File.ReadAllBytes(cfg.BarImage)) + "\r\n");
                    System.IO.File.WriteAllText(dlg.FileName, sb.ToString(), System.Text.Encoding.UTF8);
                }
            }
            catch (Exception ex) { MessageBox.Show(this, "Could not save the file.\r\n" + ex.Message, "Kuasha"); }
        }
        const int MaxPicture = 6 * 1024 * 1024;
        /// <summary>Reads a look from a file. The file is someone else's, so only known settings with sane values are taken.</summary>
        void ImportStyle()
        {
            try
            {
                string path;
                using (var dlg = new OpenFileDialog()) { dlg.Title = "Open a look"; dlg.Filter = "Kuasha style|*.kuasha"; if (dlg.ShowDialog(this) != DialogResult.OK) return; path = dlg.FileName; }
                if (new System.IO.FileInfo(path).Length > MaxPicture * 2) { MessageBox.Show(this, "That file is too big to be a Kuasha style.", "Kuasha"); return; }
                string[] lines = System.IO.File.ReadAllLines(path, System.Text.Encoding.UTF8);
                if (lines.Length == 0 || lines[0].Trim() != "kuasha-style=1") { MessageBox.Show(this, "That is not a Kuasha style file.", "Kuasha"); return; }
                foreach (string line in lines)
                {
                    int eq = line.IndexOf('='); if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                    switch (k)
                    {
                        case "barskin": if (Array.IndexOf(BarLook.Skins, v) >= 0) cfg.BarSkin = v; break;
                        case "nightskin": if (v.Length == 0 || Array.IndexOf(BarLook.Skins, v) >= 0) cfg.NightSkin = v; break;
                        case "theme": if (v == "custom") cfg.Theme = v; else foreach (string[] q in Theme.Presets) if (q[0] == v) cfg.Theme = v; break;
                        case "cdark": if (Hex6(v)) cfg.CDark = v; break;
                        case "caccent": if (Hex6(v)) cfg.CAccent = v; break;
                        case "chigh": if (Hex6(v)) cfg.CHigh = v; break;
                        case "mode": if (v == "auto" || v == "light" || v == "dark") cfg.Mode = v; break;
                        case "bnfont": if (v.Length > 0 && v.Length <= 60 && v.IndexOfAny(new[] { '\\', '/', ':', '=' }) < 0 && Theme.Has(v)) cfg.BnFont = v; break;
                        case "stylefont": cfg.StyleFont = v == "1"; break;
                        case "image":
                            int colon = v.IndexOf(':'); if (colon <= 0) break;
                            string ext = v.Substring(0, colon);
                            if (Array.IndexOf(new[] { "jpg", "jpeg", "png", "bmp", "gif" }, ext) < 0 || v.Length > MaxPicture * 2) break;
                            byte[] data = Convert.FromBase64String(v.Substring(colon + 1));
                            if (data.Length > MaxPicture) break;
                            using (var ms = new System.IO.MemoryStream(data)) using (Image check = Image.FromStream(ms)) { }   // throws unless it really is a picture
                            string dest = System.IO.Path.Combine(cfg.Dir, "bar-image." + ext);
                            System.IO.File.WriteAllBytes(dest, data); cfg.BarImage = dest; BarLook.Forget();
                            break;
                    }
                }
                Retheme();
            }
            catch (Exception ex) { MessageBox.Show(this, "Could not open that style.\r\n" + ex.Message, "Kuasha"); }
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
                    if (combo != get() && (combo == cfg.Hotkey || combo == cfg.ActKey || combo == cfg.DictKey || combo == cfg.StyleKey))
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
            Text = "Kuasha"; Font = Theme.FText; BackColor = Theme.Mist;
            FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true; StartPosition = FormStartPosition.CenterScreen;
            using (Graphics g = CreateGraphics()) sc = g.DpiX / 96f;
            ClientSize = new Size(S(880), S(640)); MinimumSize = Size;
            Build(first);
            loading = false; built = ClientSize;
            // the pages are laid out for one window size, so a new size lays them out again
            ResizeEnd += delegate { Refit(); };
            SizeChanged += delegate { if (WindowState != lastState) { lastState = WindowState; if (WindowState != FormWindowState.Minimized) Refit(); } };
            FormClosed += delegate { if (app != null) app.Capture = null; };
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        }

        /// <summary>Lets the title bar melt into the page: same colour, same text colour, a hairline border (Windows 11; older versions ignore it).</summary>
        void Chrome()
        {
            if (!IsHandleCreated) return;
            try
            {
                int dark = Theme.Dark ? 1 : 0, cap = ColorTranslator.ToWin32(Theme.Mist), txt = ColorTranslator.ToWin32(Theme.Text), edge = ColorTranslator.ToWin32(Theme.Line);
                Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4);
                Native.DwmSetWindowAttribute(Handle, 35, ref cap, 4);
                Native.DwmSetWindowAttribute(Handle, 36, ref txt, 4);
                Native.DwmSetWindowAttribute(Handle, 34, ref edge, 4);
            }
            catch { }
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Chrome(); }

        /// <summary>A theme was picked: save it, recolour everything, and draw this window again in the new colours.</summary>
        Size built; FormWindowState lastState = FormWindowState.Normal; int shown;
        void Refit()
        {
            if (loading || IsDisposed || ClientSize == built || ClientSize.Width < 50) return;
            built = ClientSize; Rebuild(shown);
        }
        void Rebuild(int show)
        {
            BeginInvoke((MethodInvoker)delegate
            {
                if (IsDisposed) return;
                loading = true; SuspendLayout();
                var old = new List<Control>(); foreach (Control c in Controls) old.Add(c);
                Controls.Clear(); foreach (Control c in old) c.Dispose();
                pages.Clear(); BackColor = Theme.Mist; Chrome();
                Build(show);
                ResumeLayout(); loading = false; built = ClientSize; Invalidate(true);
            });
        }
        /// <summary>The style was changed from outside (the shortcut): draw this window again in it.</summary>
        public void Restyle() { Rebuild(shown); }
        void Retheme(int show = 5)
        {
            cfg.Save(); BarLook.Dress(cfg.BarSkin, cfg.NightSkin, cfg.Festive, cfg.StyleFont, cfg.BnFont, cfg.BarImage); Theme.Mode = cfg.Mode; Theme.Use(cfg.Theme, cfg.CDark, cfg.CAccent, cfg.CHigh);
            if (app != null) app.ApplySettings();
            Rebuild(show);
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
            cardW = Math.Min(S(900), ClientSize.Width - nav.Width - S(56));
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
            if (Kuasha.Place.Packaged) Toggle(c, "Start Kuasha when Windows starts", "Windows keeps this switch for Store apps. Flipping it here opens Windows' Startup apps list.", true, delegate(bool v) { try { System.Diagnostics.Process.Start("ms-settings:startupapps"); } catch { } });
            else Toggle(c, "Start Kuasha when Windows starts", null, KuashaApp.IsAutoStart(), delegate(bool v) { KuashaApp.SetAutoStart(v); });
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
            c.Add(new FontRow(sc, "Bangla font", cfg.BnFont, delegate(string v) { cfg.BnFont = v; Retheme(1); }));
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
            Toggle(c, "Offer English words in English too", "example \u2192 এক্সাম্পল | example", cfg.Latin, delegate(bool v) { cfg.Latin = v; });
            Toggle(c, "Offer an emoji with the word", "bhalobasha  \u2192  ভালোবাসা \U0001F496     brishti  \u2192  বৃষ্টি \U0001F327", cfg.Emoji, delegate(bool v) { cfg.Emoji = v; });
            Toggle(c, "Keep the bar at the bottom of the screen", "Instead of following the cursor", cfg.BarBottom, delegate(bool v) { cfg.BarBottom = v; });
            Done(c);
            c = NewCard();
            Toggle(c, "Tab picks the next suggestion", null, cfg.TabCycle, delegate(bool v) { cfg.TabCycle = v; });
            Toggle(c, "Arrow keys move along the suggestions", "→ ↓ next     ← ↑ back", cfg.Arrows, delegate(bool v) { cfg.Arrows = v; });
            Done(c);
            EndPage();

            // ----- Smart tools -----
            NewPage(3);
            c = NewCard();
            var conv = new ActionRow(sc, "Unicode \u2194 Bijoy converter", "Paste text, convert it either way, copy the result. Works offline, needs no key", "Open", false);
            conv.Button.Click += delegate { using (var f = new ConverterForm()) f.ShowDialog(this); };
            c.Add(conv);
            Done(c);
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
            Stats st = app == null ? null : app.Stats;
            string tally = st == null ? "Today 0 words" : "Today " + st.TodayNow.ToString("N0") + " words   \u00B7   " + st.StreakNow + (st.StreakNow == 1 ? " day" : " days") + " in a row   \u00B7   " + st.Total.ToString("N0") + " words in all   \u00B7   best day " + st.Best.ToString("N0");
            var badges = new List<string>(); if (st != null) for (int bi = 0; bi < Stats.Marks.Length; bi++) if (st.Total >= Stats.Marks[bi]) badges.Add(Stats.MarkNames[bi]);
            int nextMark = 0; if (st != null) foreach (int mk in Stats.Marks) if (st.Total < mk) { nextMark = mk; break; }
            Toggle(c, "Learn which words I write together", "The word before then picks the right next word. Kept on this PC only", cfg.LearnPairs, delegate(bool v) { cfg.LearnPairs = v; });
            Toggle(c, "Count the words I write", cfg.Stats ? tally : "Only the numbers are kept, never the words", cfg.Stats, delegate(bool v) { cfg.Stats = v; });
            if (cfg.Stats) c.Add(new NoteRow(sc, (badges.Count == 0 ? "No badges yet." : "Badges: " + string.Join(",  ", badges.ToArray()) + ".") + (nextMark > 0 ? "  Next at " + nextMark.ToString("N0") + " words" + (nextMark == Stats.GoldAt ? ", which also opens the Gold style." : ".") : ""), false));
            string[] dw = app == null ? null : DailyWord.Today(app.Home);
            Toggle(c, "Word of the day", dw == null ? "A lovely Bangla word and its meaning, once a day" : dw[0] + "  \u00B7  " + dw[1], cfg.DailyWord, delegate(bool v) { cfg.DailyWord = v; });
            Done(c);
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
            c = NewCard();
            Shortcut(c, "Switch to the next style", delegate { return cfg.StyleKey; }, delegate(string v) { cfg.StyleKey = v; }, "Ctrl+Alt+T",
                "Press it anywhere to step through the styles. The tray menu has it too.");
            Done(c);
            Heading("Style");
            Place(new SkinGrid(sc, delegate { return cfg.BarSkin == "plain" ? (Theme.Dark ? "plain:dark" : "plain:light") : cfg.BarSkin; }, delegate(string name)
            {
                if (name.StartsWith("plain:")) { string m = name == "plain:dark" ? "dark" : "light"; if (cfg.BarSkin == "plain" && cfg.Mode == m) return; cfg.Mode = m; cfg.BarSkin = "plain"; Retheme(); return; }
                if (name == "custom" && (cfg.BarImage.Length == 0 || cfg.BarSkin == "custom"))
                    using (var dlg = new OpenFileDialog())
                    {
                        dlg.Title = "Pick a picture for the bar"; dlg.Filter = "Pictures|*.jpg;*.jpeg;*.png;*.bmp;*.gif";
                        if (dlg.ShowDialog(this) != DialogResult.OK) return;
                        cfg.BarImage = dlg.FileName;
                    }
                else if (name == cfg.BarSkin) return;
                cfg.BarSkin = name; Retheme();
            }));
            bool own = cfg.BarSkin == "plain" || cfg.BarSkin == "custom";
            c = NewCard();
            string showing = BarLook.Skin != cfg.BarSkin ? "Showing " + BarLook.SkinNames[Math.Max(0, Array.IndexOf(BarLook.Skins, BarLook.Skin))] + " right now.  " : "";
            c.Add(new NoteRow(sc, showing + (own ? "A style dresses the suggestion bar, the pop-ups, this window and the tray icon. Plain and Your picture take their colours from below."
                : "This style brings its own colours for the bar, the pop-ups, this window and the tray icon. Pick Plain to choose colours yourself."), false));
            Toggle(c, "Use the font that suits the style", "Paper writes in Tiro Bangla, Comic book in bold Hind Siliguri. Off keeps the font from Typing", cfg.StyleFont, delegate(bool v) { cfg.StyleFont = v; Retheme(); });
            var nights = new List<string> { "Same as the day" }; nights.AddRange(BarLook.SkinNames);
            c.Add(new StepRow(sc, "After dark", "A second style from 6 in the evening to 6 in the morning", nights.ToArray(), Array.IndexOf(BarLook.Skins, cfg.NightSkin) + 1,
                delegate(int i) { cfg.NightSkin = i == 0 ? "" : BarLook.Skins[i - 1]; cfg.Save(); if (BarLook.Effective(cfg.BarSkin, cfg.NightSkin, cfg.Festive, DateTime.Now) != BarLook.Skin) Retheme(); }));
            Toggle(c, "Dress up on festival days", "Alpona on Pohela Boishakh and Ekushey, Cloud when the rains begin", cfg.Festive, delegate(bool v) { cfg.Festive = v; });
            Toggle(c, "React when I move between suggestions", "A little pop, a comic burst, a leaf that sways", cfg.BarAnim, delegate(bool v) { cfg.BarAnim = v; });
            Toggle(c, "Real materials", "Photographed paper, cloth, leaf, clay and chalkboard under the drawn styles", cfg.Textures, delegate(bool v) { cfg.Textures = v; BarLook.Real = v; Retheme(5); });
            Toggle(c, "Throw sparks while I type", "Sparks in Neon, falling leaves in Jungle, rain under Cloud", cfg.Particles, delegate(bool v) { cfg.Particles = v; });
            Toggle(c, "Play a sound when I move between suggestions", "Paper rustles, chalk taps, the rickshaw rings its bell", cfg.Sounds, delegate(bool v) { cfg.Sounds = v; if (v) Sound.Play(BarLook.Skin); });
            Done(c);
            if (own)
            {
                Heading("Colours");
                Color cd = Theme.Parse(cfg.CDark, Theme.Ink), ca = Theme.Parse(cfg.CAccent, Theme.Teal), ch = Theme.Parse(cfg.CHigh, Theme.Mint);
                Place(new ThemeGrid(sc, cd, ca, ch, delegate(string name)
                {
                    if (name == "custom" && cfg.CDark.Length == 0) { cfg.CDark = Theme.Hex(Theme.Ink); cfg.CAccent = Theme.Hex(Theme.Teal); cfg.CHigh = Theme.Hex(Theme.Mint); }
                    if (name == cfg.Theme) return;
                    cfg.Theme = name; Retheme();
                }));
                c = NewCard();
                c.Add(new SegRow(sc, "Window", new[] { "Follow Windows", "Light", "Dark" }, cfg.Mode == "light" ? 1 : cfg.Mode == "dark" ? 2 : 0,
                    delegate(int i) { cfg.Mode = i == 1 ? "light" : i == 2 ? "dark" : "auto"; Retheme(); }));
                c.Add(new ColorRow(sc, "Dark colour", "The deep tone of the theme", Theme.Ink, delegate(Color v) { PickColour(0, v); }));
                c.Add(new ColorRow(sc, "Accent colour", "Switches, buttons and the tray icon", Theme.Teal, delegate(Color v) { PickColour(1, v); }));
                c.Add(new ColorRow(sc, "Highlight colour", "The chosen word and the small marks", Theme.Mint, delegate(Color v) { PickColour(2, v); }));
                Done(c);
            }
            Heading("Share");
            c = NewCard();
            var exp = new ActionRow(sc, "Save this look as a file", "Style, colours, font and your picture, to keep or to give to a friend", "Export", false);
            exp.Button.Click += delegate { ExportStyle(); }; c.Add(exp);
            var imp = new ActionRow(sc, "Open a look someone gave you", "A .kuasha file", "Import", false);
            imp.Button.Click += delegate { ImportStyle(); }; c.Add(imp);
            Done(c);
            EndPage();

            Show(first);
        }

        static string Count(int n, string what) { return n == 0 ? "Nothing yet" : n + " " + what + (n == 1 ? "" : "s") + " remembered"; }

        void Show(int i)
        {
            if (i < 0 || i >= pages.Count) i = 0;
            shown = i;
            for (int k = 0; k < pages.Count; k++) pages[k].Visible = k == i;
            nav.Select(i);
        }

        /// <summary>Old tab numbers: 0 = the first page, 1 = Smart tools.</summary>
        public void SelectTab(int i) { if (i == 1) Show(3); else if (i == 0) Show(0); }
    }
}
