using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Kuasha
{
    /// <summary>A keyboard shortcut such as Ctrl+Alt+Space.</summary>
    struct Hot
    {
        public int Vk; public bool Ctrl, Shift, Alt;
        public static Hot Parse(string s, string fallback)
        {
            for (int round = 0; round < 2; round++)
            {
                var h = new Hot();
                try
                {
                    foreach (string part in (round == 0 ? s : fallback).Split('+'))
                    {
                        string p = part.Trim();
                        if (p == "Ctrl") h.Ctrl = true; else if (p == "Shift") h.Shift = true; else if (p == "Alt") h.Alt = true;
                        else h.Vk = (int)(Keys)Enum.Parse(typeof(Keys), p, true);
                    }
                    if (h.Vk > 0 && h.Vk < 256) return h;
                }
                catch { }
            }
            return new Hot();
        }
        public bool Is(int vk, bool ctrl, bool shift, bool alt) { return Vk != 0 && vk == Vk && ctrl == Ctrl && shift == Shift && alt == Alt; }
    }

    /// <summary>Reads the selected text of the focused app through the clipboard, and pastes text back, restoring the clipboard afterwards.</summary>
    class Grab
    {
        readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer(), restore = new System.Windows.Forms.Timer();
        int phase, waited; bool tryLine, usedLine; Action<string, bool> done; DataObject saved, savedForPaste;
        public bool Busy;

        public Grab()
        {
            poll.Interval = 20; poll.Tick += delegate { Step(); };
            restore.Interval = 700; restore.Tick += delegate { restore.Stop(); Put(savedForPaste); savedForPaste = null; };
        }

        static Native.INPUT Key(int vk, bool up)
        {
            var i = new Native.INPUT(); i.type = 1; i.u.ki.vk = (ushort)vk; i.u.ki.flags = up ? 2u : 0u; i.u.ki.extra = Native.Magic; return i;
        }
        public static void Combo(bool ctrl, bool shift, int vk)
        {
            var l = new List<Native.INPUT>(6);
            if (ctrl) l.Add(Key(0x11, false)); if (shift) l.Add(Key(0x10, false));
            l.Add(Key(vk, false)); l.Add(Key(vk, true));
            if (shift) l.Add(Key(0x10, true)); if (ctrl) l.Add(Key(0x11, true));
            Native.SendInput((uint)l.Count, l.ToArray(), Marshal.SizeOf(typeof(Native.INPUT)));
        }
        static bool ModsDown()
        {
            foreach (int vk in new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }) if ((Native.GetAsyncKeyState(vk) & 0x8000) != 0) return true;
            return false;
        }

        static DataObject Snapshot()
        {
            try
            {
                IDataObject src = Clipboard.GetDataObject();
                if (src == null) return null;
                var d = new DataObject(); int n = 0;
                foreach (string f in src.GetFormats(false))
                {
                    if (n >= 12) break;
                    try { object v = src.GetData(f, false); if (v != null) { d.SetData(f, false, v); n++; } } catch { }
                }
                return n > 0 ? d : null;
            }
            catch { return null; }
        }
        static void Put(DataObject d)
        {
            try { if (d != null) Clipboard.SetDataObject(d, true, 4, 40); else Clipboard.Clear(); } catch { }
        }
        /// <summary>Puts text on the clipboard without adding it to the Windows clipboard history.</summary>
        public static void SetText(string text, bool keepOutOfHistory)
        {
            try
            {
                var d = new DataObject();
                d.SetData(DataFormats.UnicodeText, text);
                if (keepOutOfHistory)
                {
                    d.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]));
                    d.SetData("CanIncludeInClipboardHistory", new MemoryStream(new byte[4]));
                }
                Clipboard.SetDataObject(d, true, 4, 40);
            }
            catch { }
        }

        /// <summary>Asks the app for its selection. If nothing is selected and tryLine is set, selects back to the start of the line first.</summary>
        public void Capture(bool line, Action<string, bool> callback)
        {
            if (Busy) return;
            Busy = true; tryLine = line; usedLine = false; done = callback; phase = 0; waited = 0;
            poll.Start();
        }

        void Step()
        {
            try
            {
                if (phase == 0)
                {
                    if (ModsDown() && ++waited < 100) return;      // wait for the shortcut keys to be let go
                    if (restore.Enabled) { restore.Stop(); Put(savedForPaste); savedForPaste = null; }
                    saved = Snapshot();
                    try { Clipboard.Clear(); } catch { }
                    Combo(true, false, 0x43);
                    phase = 1; waited = 0; return;
                }
                string text = null;
                try { if (Clipboard.ContainsText()) text = Clipboard.GetText(TextDataFormat.UnicodeText); } catch { }
                if (string.IsNullOrEmpty(text) && ++waited < 22) return;
                if (string.IsNullOrEmpty(text) && tryLine && !usedLine)
                {
                    usedLine = true; waited = 0;
                    Combo(false, true, 0x24);                      // Shift+Home
                    Combo(true, false, 0x43);
                    return;
                }
                Finish(text);
            }
            catch { Finish(null); }
        }

        void Finish(string text)
        {
            poll.Stop(); Put(saved); saved = null; Busy = false;
            Action<string, bool> cb = done; done = null;
            if (cb != null) cb(text, usedLine);
        }

        /// <summary>Types text over the current selection (paste), then gives the clipboard back.</summary>
        public void Paste(string text)
        {
            if (restore.Enabled) { restore.Stop(); Put(savedForPaste); }
            savedForPaste = Snapshot();
            SetText(text, true);
            Combo(true, false, 0x56);
            restore.Start();
        }
    }

    /// <summary>The small pop-up with actions for the selected text. It never takes focus; the hook feeds it number keys.</summary>
    class ActionMenu : FloatForm
    {
        string title = "", body = "", foot = "";
        List<string> rows = new List<string>();
        Rectangle[] rects = new Rectangle[0]; Rectangle bodyRect, titleRect, footRect;
        int hover = -1;
        Action<int> onPick;
        readonly Font fT = new Font("Segoe UI", 9f), fB = Theme.Bn(11.5f), fR = Theme.Bn(10.5f), fK = new Font("Segoe UI Semibold", 9f);
        Rectangle anchor; bool known;
        const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

        public ActionMenu() { BackColor = Theme.Card; }
        public bool Busy { get { return rows.Count == 0 && IsUp; } }
        public int RowCount { get { return rows.Count; } }

        public void SetAnchor(Rectangle r, bool caretKnown) { anchor = r; known = caretKnown; if (IsUp) Place(); }

        public void Display(string heading, string text, List<string> items, string footer, Action<int> pick)
        {
            title = heading ?? ""; body = text ?? ""; rows = items ?? new List<string>(); foot = footer ?? ""; onPick = pick; hover = -1;
            if (body.Length > 600) body = body.Substring(0, 600) + " …";
            int W = S(440), pad = S(12), inner = W - pad * 2, y = S(11);
            titleRect = new Rectangle(pad, y, inner, fT.Height); y += fT.Height + S(18);
            if (body.Length > 0)
            {
                int bh = Math.Min(S(190), TextRenderer.MeasureText(body, fB, new Size(inner - S(16), 10000), Wrap).Height) + S(12);
                bodyRect = new Rectangle(pad, y, inner, bh); y += bh + S(8);
            }
            else bodyRect = Rectangle.Empty;
            rects = new Rectangle[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                int rh = Math.Min(S(96), TextRenderer.MeasureText(rows[i], fR, new Size(inner - S(40), 10000), Wrap).Height) + S(10);
                rects[i] = new Rectangle(pad - S(4), y, inner + S(8), rh); y += rh + S(1);
            }
            if (foot.Length > 0) { y += S(5); footRect = new Rectangle(pad, y, inner, fT.Height); y += fT.Height; } else footRect = Rectangle.Empty;
            Size = new Size(W, y + S(11)); RoundWindow(S(12));
            Invalidate();
            Place();
        }

        void Place()
        {
            Rectangle a = anchor.IsEmpty ? new Rectangle(Cursor.Position, new Size(1, 1)) : anchor;
            Rectangle wa = Screen.FromRectangle(a).WorkingArea;
            int x, y;
            if (known || anchor.IsEmpty) { x = a.Left; y = a.Bottom + S(8); if (y + Height > wa.Bottom) y = a.Top - Height - S(8); }
            else { x = a.Left + (a.Width - Width) / 2; y = a.Top + (a.Height - Height) / 2; }
            x = Math.Max(wa.Left + 4, Math.Min(x, wa.Right - Width - 4));
            y = Math.Max(wa.Top + 4, Math.Min(y, wa.Bottom - Height - 4));
            ShowAt(x, y, Width, Height);
        }

        public void Pick(int i)
        {
            if (i < 0 || i >= rows.Count || onPick == null) return;
            onPick(i);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; BackColor = Theme.Card; g.Clear(Theme.Card);
            // a misty header with the mark, then the choices on white
            var head = new Rectangle(0, 0, Width, titleRect.Bottom + S(9));
            g.SetClip(head); Theme.Fog(g, new Rectangle(0, 0, Width, S(120))); g.ResetClip();
            var mark = new Rectangle(S(12), (head.Height - S(20)) / 2, S(20), S(20));
            using (var b = new SolidBrush(Theme.Mint)) g.FillEllipse(b, mark);
            Theme.Ka(g, mark, Theme.OnMint, 0.52f);
            Theme.Stroke(g, new Rectangle(0, 0, Width - 1, Height - 1), S(12), Theme.Dark ? Theme.Line : Color.FromArgb(190, 204, 201));
            TextRenderer.DrawText(g, title, fT, new Rectangle(mark.Right + S(9), 0, Width - mark.Right - S(20), head.Height), Theme.OnDark, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            if (!bodyRect.IsEmpty)
            {
                Theme.Fill(g, bodyRect, S(9), Theme.Mist);
                TextRenderer.DrawText(g, body, fB, Rectangle.Inflate(bodyRect, -S(8), -S(6)), Theme.Text, Wrap);
            }
            for (int i = 0; i < rects.Length; i++)
            {
                Rectangle r = rects[i];
                if (i == hover) Theme.Fill(g, r, S(8), Theme.Dark ? Theme.Soft : Color.FromArgb(240, 248, 246));
                var chip = new Rectangle(r.X + S(6), r.Y + S(5), S(20), S(20));
                Theme.Fill(g, chip, S(6), i == hover ? Theme.Teal : Theme.Soft);
                TextRenderer.DrawText(g, (i + 1).ToString(), fK, chip, i == hover ? Theme.OnTeal : Theme.TealDark, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, rows[i], fR, new Rectangle(r.X + S(34), r.Y + S(5), r.Width - S(40), r.Height - S(8)), Theme.Text, Wrap);
            }
            if (!footRect.IsEmpty)
                TextRenderer.DrawText(g, foot, fT, footRect, Theme.Muted, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = -1;
            for (int i = 0; i < rects.Length; i++) if (rects[i].Contains(e.Location)) h = i;
            if (h != hover) { hover = h; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) { if (hover != -1) { hover = -1; Invalidate(); } }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            for (int i = 0; i < rects.Length; i++) if (rects[i].Contains(e.Location)) { Pick(i); return; }
        }
    }

    // ---------- the smart tools of the keyboard: actions menu, dictation, per-app language ----------
    partial class KuashaApp
    {
        readonly Grab grab = new Grab();
        readonly ActionMenu menu = new ActionMenu();
        readonly Recorder rec = new Recorder();
        readonly System.Windows.Forms.Timer recLimit = new System.Windows.Forms.Timer();
        readonly Dictionary<string, bool> apps = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        Native.WinEventProc winProc; IntPtr winHook;
        string curApp, selText; int aiGen;
        Hot hkAct, hkDict, hkStyle;
        bool ctrlHold, ctrlDown;
        readonly System.Windows.Forms.Timer holdTimer = new System.Windows.Forms.Timer();

        void InitTools()
        {
            IntPtr force = menu.Handle;
            LoadApps();
            winProc = OnForeground;
            winHook = Native.SetWinEventHook(3, 3, IntPtr.Zero, winProc, 0, 0, 0);       // EVENT_SYSTEM_FOREGROUND, out of context
            Application.ApplicationExit += delegate { if (winHook != IntPtr.Zero) Native.UnhookWinEvent(winHook); if (rec.Recording) rec.Stop(); };
            holdTimer.Interval = 450;
            holdTimer.Tick += delegate { holdTimer.Stop(); if (ctrlDown && (Native.GetAsyncKeyState(0x11) & 0x8000) != 0) StartDictation(); };
            recLimit.Interval = 60000; recLimit.Tick += delegate { StopDictation(); };
            curApp = AppOf(Native.GetForegroundWindow());
            MoveOldAutoStart();
        }

        void Ui(Action a) { try { bar.BeginInvoke(a); } catch { } }

        // ---------- per-app language ----------
        string AppsFile { get { return Path.Combine(data, "apps.ini"); } }
        void LoadApps()
        {
            try
            {
                if (!File.Exists(AppsFile)) return;
                foreach (string line in File.ReadAllLines(AppsFile))
                {
                    int i = line.LastIndexOf('=');
                    if (i > 0) apps[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim() == "bangla";
                }
            }
            catch { }
        }
        void SaveApps()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (KeyValuePair<string, bool> kv in apps) sb.Append(kv.Key).Append('=').Append(kv.Value ? "bangla" : "english").Append("\r\n");
                File.WriteAllText(AppsFile, sb.ToString());
            }
            catch { }
        }
        public int AppCount { get { return apps.Count; } }
        public void ForgetApps() { apps.Clear(); try { if (File.Exists(AppsFile)) File.Delete(AppsFile); } catch { } }

        static string AppOf(IntPtr hwnd)
        {
            try
            {
                if (hwnd == IntPtr.Zero) return null;
                uint pid; Native.GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0 || pid == (uint)Process.GetCurrentProcess().Id) return null;
                using (Process p = Process.GetProcessById((int)pid)) return p.ProcessName;
            }
            catch { return null; }
        }

        void OnForeground(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            try
            {
                string app = AppOf(hwnd);
                if (app == null) return;
                curApp = app;
                if (menu.IsUp) CloseMenu();
                bool want;
                if (cfg.PerApp && apps.TryGetValue(app, out want) && want != cfg.Bangla)
                {
                    composer.Commit();
                    cfg.Bangla = want; cfg.Save(); UpdateTray();
                    if (cfg.Toast) toast.Flash(want ? "বাংলা" : "English", "as you last used in " + app, want);
                }
            }
            catch { }
        }

        /// <summary>Called when the user switches language by hand: remember it for the app in front.</summary>
        void RememberApp(bool bangla)
        {
            if (!cfg.PerApp || string.IsNullOrEmpty(curApp)) return;
            bool old;
            if (apps.TryGetValue(curApp, out old) && old == bangla) return;
            apps[curApp] = bangla; SaveApps();
        }

        // ---------- actions on the selected text ----------
        string SpeechKey() { return Secret.Reveal(cfg.SpeechKey).Trim(); }

        void CloseMenu() { aiGen++; menu.HideNow(); }

        void OpenActions()
        {
            if (menu.IsUp) { CloseMenu(); return; }
            if (grab.Busy) return;
            composer.Commit();
            IntPtr fg = Native.GetForegroundWindow();
            grab.Capture(true, delegate(string text, bool line)
            {
                text = (text ?? "").Trim('\r', '\n', ' ', '\t');
                if (text.Length == 0) { toast.Flash("Nothing to work on", "Select some text, then press " + cfg.ActKey, false); return; }
                if (text.Length > 12000) { toast.Flash("That is a lot of text", "Select a shorter part (about two pages at most)", false); return; }
                selText = text;
                menu.SetAnchor(Rectangle.Empty, false);
                ShowMainMenu();
                ThreadPool.QueueUserWorkItem(delegate
                {
                    Rectangle r; bool ok = CaretFinder.Find(fg, out r);
                    Ui(delegate { if (menu.IsUp && !r.IsEmpty) menu.SetAnchor(r, ok); });
                });
            });
        }

        static string Snip(string s)
        {
            s = s.Replace("\r", " ").Replace("\n", " ");
            return s.Length > 46 ? s.Substring(0, 46) + "…" : s;
        }

        void ShowMainMenu()
        {
            bool uni = Bijoy.LooksUnicode(selText);
            var rows = new List<string> {
                "Fix spelling and word choice", "Make it formal", "Make it polite", "Make it shorter", "Write it as an office letter",
                "Suggest replies to this message", uni ? "Convert to Bijoy (SutonnyMJ)" : "Convert Bijoy text to Unicode" };
            string[] act = { "fix", "formal", "polite", "shorter", "letter", "replies" };
            menu.Display("Kuasha  ·  " + Snip(selText), "", rows, "Press a number or click.  Esc closes.", delegate(int i)
            {
                if (i < act.Length) RunAi(act[i]);
                else { CloseMenu(); grab.Paste(uni ? Bijoy.ToBijoy(selText) : Bijoy.ToUnicode(selText)); }
            });
        }

        void Message(string heading, string text, bool offerSettings)
        {
            var rows = new List<string>();
            if (offerSettings) rows.Add("Open Kuasha settings");
            rows.Add("Back");
            menu.Display(heading, text, rows, "Esc closes.", delegate(int i)
            {
                if (offerSettings && i == 0) { CloseMenu(); ShowSettings(1); } else ShowMainMenu();
            });
        }

        void RunAi(string action)
        {
            string key = SpeechKey();
            if (key.Length == 0)
            {
                Message("This one needs a Gemini key", "Add your free Gemini API key in Kuasha settings, Smart tools tab. The text you select is sent to Gemini only when you pick one of the AI actions.", true);
                return;
            }
            int g = ++aiGen; string source = selText;
            menu.Display("Kuasha  ·  working…", "Asking Gemini. This takes a few seconds.", new List<string>(), "Esc cancels.", null);
            Action<AiResult> done = delegate(AiResult r)
            {
                Ui(delegate
                {
                    if (g != aiGen || !menu.IsUp) return;
                    if (!r.Ok) { Message("That did not work", r.Error ?? "No answer.", r.Error != null && r.Error.Contains("key")); return; }
                    if (action == "replies") ShowReplies(Prompts.SplitReplies(r.Text));
                    else if (action == "fix" && Phonetic.Norm(r.Text) == Phonetic.Norm(source)) Message("Looks right", "No mistakes found in this text.", false);
                    else ShowResult(r.Text);
                });
            };
            Speech.AskText(key, cfg.SpeechModel, Prompts.SystemFor(action), Prompts.Wrap(source), done);
        }

        void ShowResult(string text)
        {
            menu.Display("Kuasha  ·  suggestion", text, new List<string> { "Replace my text with this", "Copy it instead", "Back" }, "Enter replaces.  Esc keeps your text.", delegate(int i)
            {
                if (i == 0) { CloseMenu(); grab.Paste(text); }
                else if (i == 1) { CloseMenu(); Grab.SetText(text, false); if (cfg.Toast) toast.Flash("Copied", "Press Ctrl+V to paste it", true); }
                else ShowMainMenu();
            });
        }

        void ShowReplies(List<string> replies)
        {
            if (replies.Count == 0) { Message("That did not work", "The AI did not send any replies.", false); return; }
            menu.Display("Kuasha  ·  pick a reply to copy", "", replies, "The reply is copied. Paste it in the reply box with Ctrl+V.", delegate(int i)
            {
                CloseMenu(); Grab.SetText(replies[i], false);
                toast.Flash("Reply copied", "Click the reply box and press Ctrl+V", true);
            });
        }

        /// <summary>Keys while the menu is open. Returns true when the key was used.</summary>
        bool MenuKey(int vk, bool mods)
        {
            if (vk == 0x1B) { Ui(CloseMenu); return true; }
            int n = -1;
            if (!mods && vk >= 0x31 && vk <= 0x39) n = vk - 0x31;
            else if (!mods && vk >= 0x61 && vk <= 0x69) n = vk - 0x61;
            else if (!mods && vk == 0x0D) n = 0;
            if (n >= 0)
            {
                if (n < menu.RowCount) Ui(delegate { menu.Pick(n); });
                return true;
            }
            if (menu.Busy) return false;
            Ui(CloseMenu);
            return false;
        }

        // ---------- hold-to-talk dictation ----------
        public bool DictationReady { get { return SpeechKey().Length > 0; } }

        void ArmDictation() { holdTimer.Stop(); if (!rec.Recording) holdTimer.Start(); }
        void ReleaseDictation() { holdTimer.Stop(); if (rec.Recording) StopDictation(); }
        /// <summary>Ctrl turned out to be part of a shortcut or a Ctrl+click: throw the recording away.</summary>
        void CancelDictation()
        {
            holdTimer.Stop();
            if (!ctrlHold || !rec.Recording) return;
            recLimit.Stop(); rec.Stop(); toast.HideNow();
        }

        void StartDictation()
        {
            if (rec.Recording) return;
            composer.Commit();
            if (!rec.Start()) { toast.Flash("No microphone", "Windows could not start recording", false); return; }
            recLimit.Stop(); recLimit.Start();
            toast.Hold("শুনছি…", "Speak now. Let go of " + cfg.DictKey + " when you finish", true);
        }

        void StopDictation()
        {
            recLimit.Stop();
            if (!rec.Recording) return;
            byte[] wav = rec.Stop();
            if (wav == null && rec.Silent) { toast.Flash("The microphone gave no sound", "Check that it is on and not muted in Windows sound settings", false); return; }
            if (wav == null) { toast.Flash("Too short", "Hold " + cfg.DictKey + " while you speak", false); return; }
            toast.Hold("লিখছি…", "Turning your speech into text", true);
            Speech.Transcribe(SpeechKey(), cfg.SpeechModel, wav, delegate(AiResult r)
            {
                Ui(delegate
                {
                    if (!r.Ok) { toast.Flash("Dictation did not work", r.Error ?? "", false); return; }
                    toast.HideNow();
                    new SendOut().Replace(0, r.Text.Replace("\r", "").Replace("\n", " ") + " ");
                });
            });
        }
    }
}
