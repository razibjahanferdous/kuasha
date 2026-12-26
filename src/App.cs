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
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Kuasha Bangla Keyboard")]
[assembly: System.Reflection.AssemblyProduct("Kuasha")]
[assembly: System.Reflection.AssemblyCompany("Razib Jahan Ferdous")]
[assembly: System.Reflection.AssemblyCopyright("Developer: Razib Jahan Ferdous")]
[assembly: System.Reflection.AssemblyVersion("2.0.0.0")]

namespace Kuasha
{
    static class Native
    {
        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
        public static readonly IntPtr Magic = (IntPtr)0x4B4F4C4D;

        [StructLayout(LayoutKind.Sequential)] public struct KBDLL { public uint vk, scan, flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLL { public POINT pt; public uint data, flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int l, t, r, b; }
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Explicit)] public struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public int type; public InputUnion u; }
        [StructLayout(LayoutKind.Sequential)]
        public struct GUITHREADINFO
        {
            public int cbSize, flags; public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret; public RECT rcCaret;
        }

        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern short GetKeyState(int vk);
        [DllImport("user32.dll")] public static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint thread, ref GUITHREADINFO info);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hwnd, ref POINT p);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int cmd);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint evMin, uint evMax, IntPtr mod, WinEventProc fn, uint pid, uint thread, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);
        [DllImport("oleacc.dll")] public static extern int AccessibleObjectFromWindow(IntPtr hwnd, uint id, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object acc);
    }

    /// <summary>Types into the focused app: backspaces, then Unicode text, as one batch.</summary>
    class SendOut : IOutput
    {
        static Native.INPUT Key(ushort vk, ushort scan, uint flags)
        {
            var i = new Native.INPUT(); i.type = 1;
            i.u.ki.vk = vk; i.u.ki.scan = scan; i.u.ki.flags = flags; i.u.ki.extra = Native.Magic;
            return i;
        }
        public void Replace(int bs, string text)
        {
            var a = new Native.INPUT[bs * 2 + text.Length * 2];
            int k = 0;
            for (int i = 0; i < bs; i++) { a[k++] = Key(0x08, 0x0E, 0); a[k++] = Key(0x08, 0x0E, 2); }
            foreach (char c in text) { a[k++] = Key(0, c, 4); a[k++] = Key(0, c, 4 | 2); }
            if (k > 0) Native.SendInput((uint)k, a, Marshal.SizeOf(typeof(Native.INPUT)));
        }
    }

    static class CaretFinder
    {
        static Guid IID_IAccessible = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71");

        public static bool Find(IntPtr fg, out Rectangle r)
        {
            r = Rectangle.Empty;
            try
            {
                uint pid; uint tid = Native.GetWindowThreadProcessId(fg, out pid);
                var gi = new Native.GUITHREADINFO(); gi.cbSize = Marshal.SizeOf(typeof(Native.GUITHREADINFO));
                IntPtr focus = fg;
                if (Native.GetGUIThreadInfo(tid, ref gi))
                {
                    if (gi.hwndFocus != IntPtr.Zero) focus = gi.hwndFocus;
                    if (gi.hwndCaret != IntPtr.Zero && gi.rcCaret.b > gi.rcCaret.t)
                    {
                        var p = new Native.POINT(); p.x = gi.rcCaret.l; p.y = gi.rcCaret.t;
                        Native.ClientToScreen(gi.hwndCaret, ref p);
                        r = new Rectangle(p.x, p.y, Math.Max(1, gi.rcCaret.r - gi.rcCaret.l), gi.rcCaret.b - gi.rcCaret.t);
                        return true;
                    }
                }
                object o;
                if (Native.AccessibleObjectFromWindow(focus, 0xFFFFFFF8, ref IID_IAccessible, out o) == 0 && o != null)
                {
                    var acc = (Accessibility.IAccessible)o;
                    int x, y, w, h;
                    acc.accLocation(out x, out y, out w, out h, 0);
                    Marshal.ReleaseComObject(acc);
                    if (h > 0 && (x != 0 || y != 0)) { r = new Rectangle(x, y, Math.Max(1, w), h); return true; }
                }
            }
            catch { }
            Native.RECT wr;
            if (Native.GetWindowRect(fg, out wr)) r = Rectangle.FromLTRB(wr.l, wr.t, wr.r, wr.b);
            return false;
        }
    }

    class Settings
    {
        public bool Bangla = true, ShowBar = true, Smart = true, TabCycle = true, FirstRun = true, Arrows = true;
        public bool Completions = true, Dari = true, Digits = true, Toast = true, Context = true;
        public string Theme = "kuasha", CDark = "", CAccent = "", CHigh = "", Mode = "auto", BnFont = "Nirmala UI", BarSkin = "plain", BarImage = "";
        public bool BarAnim = true, Festive = true, StyleFont = true, Emoji = true, BarBottom = false, Sounds = false, Particles = true, Stats = true, DailyWord = true, Textures = true, Latin = true, LearnPairs = true;
        public string NightSkin = "";
        public string Dir { get { return Path.GetDirectoryName(file); } }
        public string Hotkey = "F12", StartMode = "last";
        public bool PerApp = true;
        public string StyleKey = "Ctrl+Alt+T", ActKey = "Ctrl+Alt+Space", DictKey = "Ctrl", SpeechKey = "", SpeechModel = "gemini-helium";
        public int BarSize = 1;
        readonly string file;
        public Settings(string dir)
        {
            file = Path.Combine(dir, "settings.ini");
            try
            {
                if (!File.Exists(file)) return;
                foreach (string line in File.ReadAllLines(file))
                {
                    int i = line.IndexOf('='); if (i < 1) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    bool b = v == "1"; int n;
                    switch (k)
                    {
                        case "bangla": Bangla = b; break;
                        case "bar": ShowBar = b; break;
                        case "smart": Smart = b; break;
                        case "tab": TabCycle = b; break;
                        case "arrows": Arrows = b; break;
                        case "firstrun": FirstRun = b; break;
                        case "completions": Completions = b; break;
                        case "dari": Dari = b; break;
                        case "digits": Digits = b; break;
                        case "toast": Toast = b; break;
                        case "context": Context = b; break;
                        case "theme": if (v.Length > 0) Theme = v; break;
                        case "cdark": CDark = v; break;
                        case "barimage": BarImage = v; break;
                        case "baranim": BarAnim = b; break;
                        case "festive": Festive = b; break;
                        case "stylefont": StyleFont = b; break;
                        case "emoji": Emoji = b; break;
                        case "sounds": Sounds = b; break;
                        case "particles": Particles = b; break;
                        case "stats": Stats = b; break;
                        case "dailyword": DailyWord = b; break;
                        case "textures": Textures = b; break;
                        case "latin": Latin = b; break;
                        case "learnpairs": LearnPairs = b; break;
                        case "barbottom": BarBottom = b; break;
                        case "nightskin": NightSkin = v; break;
                        case "barskin": if (Array.IndexOf(Kuasha.BarLook.Skins, v) >= 0) BarSkin = v; break;
                        case "bnfont": if (v.Length > 0) BnFont = v; break;
                        case "mode": if (v == "light" || v == "dark" || v == "auto") Mode = v; break;
                        case "caccent": CAccent = v; break;
                        case "chigh": CHigh = v; break;
                        case "hotkey": Hotkey = v; break;
                        case "start": StartMode = v; break;
                        case "perapp": PerApp = b; break;
                        case "actkey": ActKey = v; break;
                        case "stylekey": StyleKey = v; break;
                        case "dictkey": DictKey = v; break;
                        case "speechkey": SpeechKey = v; break;
                        case "speechmodel": if (v.Length > 0) SpeechModel = v; break;
                        case "barsize": if (int.TryParse(v, out n)) BarSize = Math.Max(0, Math.Min(2, n)); break;
                    }
                }
            }
            catch { }
        }
        static string B(bool v) { return v ? "1" : "0"; }
        public void Save()
        {
            try
            {
                File.WriteAllText(file, "bangla=" + B(Bangla) + "\r\nbar=" + B(ShowBar) + "\r\nsmart=" + B(Smart) + "\r\ntab=" + B(TabCycle) +
                    "\r\nfirstrun=" + B(FirstRun) + "\r\ncompletions=" + B(Completions) + "\r\ndari=" + B(Dari) + "\r\ndigits=" + B(Digits) +
                    "\r\ntoast=" + B(Toast) + "\r\nhotkey=" + Hotkey + "\r\nstart=" + StartMode + "\r\nbarsize=" + BarSize +
                    "\r\nperapp=" + B(PerApp) + "\r\narrows=" + B(Arrows) + "\r\nactkey=" + ActKey + "\r\nstylekey=" + StyleKey + "\r\ndictkey=" + DictKey + "\r\nspeechmodel=" + SpeechModel +
                    "\r\ncontext=" + B(Context) + "\r\nmode=" + Mode + "\r\nbarskin=" + BarSkin + "\r\nbarimage=" + BarImage + "\r\nbaranim=" + B(BarAnim) + "\r\nfestive=" + B(Festive) + "\r\nstylefont=" + B(StyleFont) + "\r\nemoji=" + B(Emoji) + "\r\nsounds=" + B(Sounds) + "\r\nparticles=" + B(Particles) + "\r\nstats=" + B(Stats) + "\r\ndailyword=" + B(DailyWord) + "\r\ntextures=" + B(Textures) + "\r\nlatin=" + B(Latin) + "\r\nlearnpairs=" + B(LearnPairs) + "\r\nbarbottom=" + B(BarBottom) + "\r\nnightskin=" + NightSkin + "\r\nbnfont=" + BnFont + "\r\ntheme=" + Theme + "\r\ncdark=" + CDark + "\r\ncaccent=" + CAccent + "\r\nchigh=" + CHigh + "\r\nspeechkey=" + SpeechKey + "\r\n");
            }
            catch { }
        }
    }

    /// <summary>Base for small floating windows that never take keyboard focus.</summary>
    class FloatForm : Form
    {
        protected float sc = 1f;
        public bool IsUp;
        public FloatForm()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            using (Graphics g = CreateGraphics()) sc = g.DpiX / 96f;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x80 | 0x8; cp.ClassStyle |= 0x20000; return cp; }
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }   // WM_MOUSEACTIVATE -> MA_NOACTIVATE
            base.WndProc(ref m);
        }
        protected int S(int v) { return (int)Math.Round(v * sc); }
        public void ShowAt(int x, int y, int w, int h)
        {
            IsUp = true;
            Native.SetWindowPos(Handle, (IntPtr)(-1), x, y, w, h, 0x10 | 0x40);   // NOACTIVATE | SHOWWINDOW
        }
        public void HideNow() { if (IsUp) { IsUp = false; Native.ShowWindow(Handle, 0); } }
        /// <summary>Cuts the window to a rounded shape.</summary>
        protected void RoundWindow(int rad)
        {
            using (GraphicsPath p = Round(new Rectangle(0, 0, Width, Height), rad)) Region = new Region(p);
        }
        public static GraphicsPath Round(Rectangle r, int rad)
        {
            var p = new GraphicsPath(); int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
    }

    /// <summary>The suggestion bar shown under the caret.</summary>
    class BarForm : FloatForm
    {
        string roman = ""; List<string> items = new List<string>(); List<bool> isComp = new List<bool>(); int sel;
        BarLook.Lay lay = new BarLook.Lay { Rects = new Rectangle[0] }; bool hint;
        Font fB; readonly Font fR;
        public Action<int> Picked;
        public void SetTextSize(int level) { fB = Theme.Bn(BarLook.Sizes[Math.Max(0, Math.Min(2, level))], BarLook.Heavy ? FontStyle.Bold : FontStyle.Regular); }
        /// <summary>Stay at the bottom of the screen and do not follow the cursor.</summary>
        public static bool Docked;
        /// <summary>Told when the chosen suggestion changes.</summary>
        public Action Moved;
        public static Color Accent { get { return Theme.TealDark; } }

        public BarForm()
        {
            BackColor = Theme.BarBg;
            fB = Theme.Bn(13f); fR = new Font("Segoe UI", 9f);
        }

        /// <summary>How many suggestions show at once; the arrows bring the rest into view.</summary>
        public static int Page = 6;
        int top, absSel = -1, total, before;
        public void SetContent(string r, List<string> list, List<bool> comp, int selected, bool showHint)
        {
            bool moved = IsUp && r == roman && list.Count == total && selected != absSel;
            if (r != roman || list.Count != total) top = 0;
            absSel = selected; total = list.Count;
            if (list.Count > Page)
            {
                // a window on a longer list: it slides so the chosen word stays in view, with a small arrow where more words wait
                if (selected < top) top = selected;
                if (selected >= top + Page) top = selected - Page + 1;
                top = Math.Max(0, Math.Min(top, list.Count - Page));
                var vis = new List<string>(Page + 2); var vc = new List<bool>(Page + 2);
                before = top > 0 ? 1 : 0;
                if (before == 1) { vis.Add("\u2039"); vc.Add(true); }
                for (int i = top; i < top + Page; i++) { vis.Add(list[i]); vc.Add(comp[i]); }
                if (top + Page < list.Count) { vis.Add("+" + (list.Count - top - Page) + " \u203A"); vc.Add(true); }
                list = vis; comp = vc; selected = selected - top + before;
            }
            else { top = 0; before = 0; }
            roman = r; items = list; isComp = comp; sel = selected; hint = showHint && list.Count > 1;
            if (moved) { if (Animate) StartKick(); if (Moved != null) Moved(); }
            lay = BarLook.Measure(roman, items, fB, fR, sc, hint);
            Redraw();
        }

        protected override CreateParams CreateParams
        {
            // a layered window: every pixel carries its own see-through value, so the bar can have any shape and a real shadow
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80000; cp.ClassStyle &= ~0x20000; return cp; }
        }
        [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dst, IntPtr pos, ref PT size, IntPtr src, ref PT srcPos, int key, ref BLEND blend, int flags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr h);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);

        /// <summary>Moving to another suggestion makes the bar react for a moment.</summary>
        public static bool Animate = true;
        System.Windows.Forms.Timer anim; Stopwatch clock;
        void StartKick()
        {
            if (anim == null)
            {
                anim = new System.Windows.Forms.Timer(); anim.Interval = 16; clock = new Stopwatch();
                anim.Tick += delegate
                {
                    float t = clock.ElapsedMilliseconds / 220f;
                    if (t >= 1 || !IsUp) { BarLook.Kick = 0; anim.Stop(); } else BarLook.Kick = (1 - t) * (1 - t);
                    if (IsUp) Redraw();
                };
            }
            BarLook.Kick = 1; clock.Restart(); anim.Start();
        }

        public Bitmap Snapshot() { return BarLook.Compose(lay, roman, items, isComp, sel, fB, fR, sc, hint); }

        /// <summary>Draws the bar again and hands the picture to Windows.</summary>
        public void Redraw()
        {
            if (lay.Size.Width <= 0 || lay.Size.Height <= 0) return;
            if (Size != lay.Size) Size = lay.Size;
            try { using (Bitmap bmp = Snapshot()) Push(Handle, bmp); } catch (Exception ex) { Program.LogError(ex); }
        }
        /// <summary>Gives a layered window its picture, see-through parts and all.</summary>
        public static void Push(IntPtr handle, Bitmap bmp)
        {
            IntPtr screen = IntPtr.Zero, mem = IntPtr.Zero, hb = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                screen = GetDC(IntPtr.Zero); mem = CreateCompatibleDC(screen);
                hb = bmp.GetHbitmap(Color.FromArgb(0)); old = SelectObject(mem, hb);
                var size = new PT { X = bmp.Width, Y = bmp.Height }; var zero = new PT();
                var blend = new BLEND { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
                UpdateLayeredWindow(handle, screen, IntPtr.Zero, ref size, mem, ref zero, 0, ref blend, 2);
            }
            finally
            {
                if (old != IntPtr.Zero) SelectObject(mem, old);
                if (hb != IntPtr.Zero) DeleteObject(hb);
                if (mem != IntPtr.Zero) DeleteDC(mem);
                if (screen != IntPtr.Zero) ReleaseDC(IntPtr.Zero, screen);
            }
        }

        static bool winStrip; static int winStripAt = -100000;
        /// <summary>True when Windows shows its own word suggestions while typing on a real keyboard. Asked again every half minute.</summary>
        static bool WinStrip()
        {
            int now = Environment.TickCount;
            if (now - winStripAt < 30000 && now >= winStripAt) return winStrip;
            winStripAt = now; winStrip = false;
            try { object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Input\Settings", "EnableHwkbTextPrediction", 0); winStrip = v is int && (int)v != 0; } catch { }
            return winStrip;
        }
        public void Place(Rectangle caret, bool known)
        {
            Rectangle wa = Screen.FromRectangle(caret).WorkingArea;
            int x, y;
            if (Docked) { x = wa.Left + (wa.Width - Width) / 2; y = wa.Bottom - Height - S(10) + lay.Pad; }
            else if (known)
            {
                x = caret.Left - lay.Pad; y = caret.Bottom + S(6) - lay.Pad;
                // no room below: go above the line, and above Windows' own suggestion strip when that is switched on (it sits right over the caret and always wins)
                if (y + Height - lay.Pad > wa.Bottom) y = caret.Top - Height + lay.Pad - S(6) - (WinStrip() ? S(56) : 0);
            }
            else { x = caret.Left + (caret.Width - Width) / 2; y = caret.Bottom - Height - S(56) - (WinStrip() ? S(56) : 0); }
            x = Math.Max(wa.Left + 2, Math.Min(x, wa.Right - Width - 2));
            y = Math.Max(wa.Top + 2, Math.Min(y, wa.Bottom - Height - 2));
            ShowAt(x, y, Width, Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // nothing: a layered window is drawn by Redraw
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            for (int i = 0; i < lay.Rects.Length; i++)
                if (lay.Rects[i].Contains(e.Location))
                {
                    // the little arrows at either end step to the next hidden word
                    int at = total > Page ? (i < before ? top - 1 : Math.Min(total - 1, top + i - before)) : i;
                    if (Picked != null) Picked(at); return;
                }
        }
    }

    /// <summary>Brief "বাংলা / English" notice when the mode changes.</summary>
    class ToastForm : FloatForm
    {
        string big = "", small = "", face; Font fB; readonly Font fS; readonly System.Windows.Forms.Timer timer; bool lit;
        public ToastForm()
        {
            fS = new Font("Segoe UI", 9f);
            timer = new System.Windows.Forms.Timer(); timer.Interval = 1100;
            timer.Tick += delegate { timer.Stop(); HideNow(); };
        }
        protected override CreateParams CreateParams
        {
            // layered, like the bar, so the pop-up can take the shape of the style
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80000; cp.ClassStyle &= ~0x20000; return cp; }
        }
        /// <summary>The pop-up as a picture, cut from the same cloth as the suggestion bar.</summary>
        public Bitmap Snapshot()
        {
            if (fB == null || face != Theme.BnFont) { face = Theme.BnFont; fB = Theme.Bn(15f, FontStyle.Bold); }
            int P = BarLook.Pad(sc), ex = BarLook.Inset(sc), dot = S(38), x0 = P + ex + S(13), tx = x0 + dot + S(13);
            int w = tx + Math.Max(Theme.W(big, fB), Theme.W(small, fS)) + S(24) + ex + P, h = S(64) + P * 2;
            Color ink, dim;
            Bitmap bmp = BarLook.Plate(w, h, sc, out ink, out dim);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // the mark: solid when Bangla is on, faint when it is off
                var d = new Rectangle(x0, (h - dot) / 2, dot, dot);
                using (var b = new SolidBrush(lit ? ink : Color.FromArgb(60, ink))) g.FillEllipse(b, d);
                Theme.Ka(g, d, lit ? (Theme.IsLight(ink) ? Color.FromArgb(24, 24, 24) : Color.White) : ink, 0.5f);
            }
            const TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            Color cInk = ink, cDim = dim;
            BarLook.Write(bmp, delegate(Graphics g)
            {
                TextRenderer.DrawText(g, big, fB, new Rectangle(tx, P + S(6), w, S(32)), cInk, f);
                TextRenderer.DrawText(g, small, fS, new Rectangle(tx + 1, P + S(37), w, S(20)), cDim, f);
            });
            return bmp;
        }
        public Bitmap Preview(string title, string sub, bool on) { big = title; small = sub; lit = on; return Snapshot(); }
        public void Flash(string title, string sub, bool on, int stay = 1100)
        {
            timer.Interval = stay;
            big = title; small = sub.Length > 110 ? sub.Substring(0, 110) + "\u2026" : sub; lit = on;
            try
            {
                using (Bitmap bmp = Snapshot())
                {
                    Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
                    if (Size != bmp.Size) Size = bmp.Size;
                    BarForm.Push(Handle, bmp);
                    ShowAt(wa.Left + (wa.Width - bmp.Width) / 2, wa.Bottom - bmp.Height - S(58), bmp.Width, bmp.Height);
                }
            }
            catch (Exception ex) { Program.LogError(ex); }
            timer.Stop(); timer.Start();
        }
        /// <summary>Like Flash, but stays until something else replaces or hides it.</summary>
        public void Hold(string title, string sub, bool on) { Flash(title, sub, on); timer.Stop(); }
        protected override void OnPaint(PaintEventArgs e) { }
    }

    class Chip : Control
    {
        readonly string bn, ro; static readonly Font fB = new Font("Nirmala UI", 15f), fR = new Font("Consolas", 9.5f);
        public Chip(string bangla, string roman, int w, int h) { bn = bangla; ro = roman; Size = new Size(w, h); Margin = new Padding(3); DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; e.Graphics.Clear(Theme.Mist);
            var all = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(e.Graphics, all, 9, Theme.Card); Theme.Stroke(e.Graphics, all, 9, Theme.Line);
            const TextFormatFlags f = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(e.Graphics, bn, fB, new Rectangle(0, 2, Width, Height * 3 / 5), Theme.Text, f);
            TextRenderer.DrawText(e.Graphics, ro, fR, new Rectangle(0, Height * 3 / 5, Width, Height * 2 / 5 - 2), BarForm.Accent, f);
        }
    }

    class GuideForm : Form
    {
        static readonly string[][] Sections = {
            new[]{"Vowels", "অ o", "আ a", "ই i", "ঈ I", "উ u", "ঊ U", "ঋ rri", "এ e", "ঐ OI", "ও O", "ঔ OU"},
            new[]{"Vowel signs (after a letter)", "কা ka", "কি ki", "কী kI", "কু ku", "কূ kU", "কৃ krri", "কে ke", "কৈ kOI", "কো kO", "কৌ kOU"},
            new[]{"Consonants", "ক k", "খ kh", "গ g", "ঘ gh", "ঙ Ng", "চ c", "ছ ch", "জ j", "ঝ jh", "ঞ NG", "ট T", "ঠ Th", "ড D", "ঢ Dh", "ণ N",
                "ত t", "থ th", "দ d", "ধ dh", "ন n", "প p", "ফ f", "ব b", "ভ v", "ম m", "য z", "র r", "ল l", "শ sh", "ষ Sh", "স s", "হ h",
                "ড় R", "ঢ় Rh", "য় y", "ৎ t``", "ং ng", "ঃ :", "ঁ ^"},
            new[]{"Joined letters and marks", "ক্ষ kkh", "জ্ঞ gg", "ঙ্গ ngg", "ঞ্চ nc", "ক্র kr", "র্ক rrk", "ক্য ky", "ক্ব kw", "ন্ত nt", "স্ট sT", "ষ্ট ShT", "ক্‌ k,,", "। .", ". ..", "৳ $", "১২৩ 123"},
        };

        public GuideForm(string hotkey)
        {
            Text = "Kuasha - typing guide"; Font = new Font("Segoe UI", 9.5f); BackColor = Theme.Mist;
            float sc; using (Graphics g = CreateGraphics()) sc = g.DpiX / 96f;
            ClientSize = new Size((int)(760 * sc), (int)(640 * sc)); StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size((int)(520 * sc), (int)(420 * sc));

            var top = new Label();
            top.Dock = DockStyle.Top; top.Height = (int)(64 * sc); top.Padding = new Padding((int)(14 * sc), (int)(10 * sc), 14, 0);
            top.Text = "Type Bangla the way it sounds, for example:  ami banglay gan gai\r\n" +
                       "Press " + hotkey + " to switch between Bangla and English.  Tab or the arrow keys = pick another suggestion.  Esc = turn the word back into English.";
            var tryBox = new TextBox();
            tryBox.Dock = DockStyle.Top; tryBox.Font = new Font("Nirmala UI", 15f); tryBox.Margin = new Padding(12);
            var hold = new Panel(); hold.Dock = DockStyle.Top; hold.Height = tryBox.PreferredHeight + (int)(16 * sc);
            hold.Padding = new Padding((int)(14 * sc), (int)(4 * sc), (int)(14 * sc), (int)(8 * sc)); hold.Controls.Add(tryBox);

            var flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill; flow.AutoScroll = true; flow.Padding = new Padding((int)(12 * sc), 0, (int)(12 * sc), (int)(12 * sc));
            foreach (string[] sec in Sections)
            {
                var h = new Label(); h.Text = sec[0]; h.AutoSize = false; h.Width = (int)(700 * sc); h.Height = (int)(30 * sc);
                h.Font = new Font("Segoe UI Semibold", 10.5f); h.TextAlign = ContentAlignment.BottomLeft; h.Margin = new Padding(3, 8, 3, 4);
                flow.Controls.Add(h); flow.SetFlowBreak(h, true);
                Control lastC = null;
                for (int i = 1; i < sec.Length; i++)
                {
                    int sp = sec[i].LastIndexOf(' ');
                    lastC = new Chip(sec[i].Substring(0, sp), sec[i].Substring(sp + 1), (int)(66 * sc), (int)(60 * sc));
                    flow.Controls.Add(lastC);
                }
                if (lastC != null) flow.SetFlowBreak(lastC, true);
            }
            var tip = new Label(); tip.AutoSize = false; tip.Width = (int)(700 * sc); tip.Height = (int)(70 * sc); tip.Margin = new Padding(3, 12, 3, 3);
            tip.Text = "You do not have to be exact. Kuasha knows common words, so  amra  gives আমরা,  kosto  gives কষ্ট  and  dhonnobad  gives ধন্যবাদ.\r\n" +
                       "If it picks the wrong word, press Tab or an arrow key to choose another one. Kuasha remembers your choice next time.";
            flow.Controls.Add(tip);

            Controls.Add(flow); Controls.Add(hold); Controls.Add(top);
            Shown += delegate { tryBox.Focus(); };
        }
    }

    partial class KuashaApp : ApplicationContext
    {
        readonly string dir, data;
        readonly Settings cfg;
        readonly WordDict dict = new WordDict();
        readonly Composer composer;
        readonly BarForm bar = new BarForm();
        readonly ToastForm toast = new ToastForm();
        readonly SparkForm sparks = new SparkForm();
        Stats stats; string home;
        public Stats Stats { get { return stats; } }
        public string Home { get { return home; } }
        /// <summary>A word was finished: count it, and greet the day or a milestone.</summary>
        void OnCommitted(string word)
        {
            try
            {
                string note = null, sub = null;
                if (cfg.Stats)
                {
                    stats.Count();
                    int at = Array.IndexOf(Stats.Marks, stats.Total);
                    if (at >= 0) { note = stats.Total.ToString("N0") + " \u09B6\u09AC\u09CD\u09A6!"; sub = stats.Total == Stats.GoldAt ? "The Gold style is yours now. Find it in Appearance" : "Badge earned: " + Stats.MarkNames[at]; }
                    if (stats.Total == Stats.GoldAt) Kuasha.BarLook.GoldLocked = false;
                }
                if (note == null && cfg.DailyWord && stats.WordDay != Stats.Now)
                {
                    stats.WordDay = Stats.Now; stats.Touch();
                    string[] w = DailyWord.Today(home);
                    if (w != null) { note = w[0]; sub = "\u0986\u099C\u0995\u09C7\u09B0 \u09B6\u09AC\u09CD\u09A6  \u00B7  " + w[1]; }
                }
                if (note != null) toast.Flash(note, sub, true, 6500);
            }
            catch (Exception ex) { Program.LogError(ex); }
        }
        readonly NotifyIcon tray = new NotifyIcon();
        Icon icoBn, icoEn; string iconTheme = "";
        readonly Native.HookProc kbProc, msProc;
        IntPtr kbHook, msHook;
        readonly bool[] swallowed = new bool[256];
        IntPtr lastFg;
        int gen; bool locating, haveAnchor, caretKnown; Rectangle anchor;
        GuideForm guide; SettingsForm settingsForm;
        ToolStripMenuItem miMode;
        int hkVk = 0x7B; bool hkCtrl, hkShift, hkAlt;
        /// <summary>When set, the next key combination is reported here instead of being typed (used by Settings).</summary>
        public Action<string> Capture;
        readonly System.Windows.Forms.Timer rehook = new System.Windows.Forms.Timer();
        public const string ShowEvent = "Kuasha.Keyboard.Show";
        EventWaitHandle showEvent;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public KuashaApp(string[] args)
        {
            dir = AppDomain.CurrentDomain.BaseDirectory; data = Kuasha.Place.Data;
            cfg = new Settings(data);
            foreach (string a in args) { if (a == "--bangla") cfg.Bangla = true; if (a == "--english") cfg.Bangla = false; if (a == "--quiet") cfg.FirstRun = false; if (a == "--trace") Trace = new StringBuilder(); }
            if (cfg.StartMode == "bangla") cfg.Bangla = true; else if (cfg.StartMode == "english") cfg.Bangla = false;
            bool openSettings = Array.IndexOf(args, "--settings") >= 0;
            dict.Load(dir, data);
            composer = new Composer(dict, new SendOut());
            composer.Changed = OnComposerChanged;
            home = dir; stats = new Stats(data); composer.Committed = OnCommitted;
            Kuasha.BarLook.GoldLocked = cfg.Stats && stats.Total < Stats.GoldAt;
            bar.Moved = delegate { if (cfg.Sounds) Sound.Play(Kuasha.BarLook.Skin); };
            IntPtr force = bar.Handle; force = toast.Handle; force = sparks.Handle;
            bar.Picked = delegate(int i) { composer.Pick(i); };

            Kuasha.BarLook.Real = cfg.Textures; Kuasha.BarLook.Dress(cfg.BarSkin, cfg.NightSkin, cfg.Festive, cfg.StyleFont, cfg.BnFont, cfg.BarImage); BarForm.Animate = cfg.BarAnim; BarForm.Docked = cfg.BarBottom; Kuasha.Theme.Mode = cfg.Mode; Kuasha.Theme.Use(cfg.Theme, cfg.CDark, cfg.CAccent, cfg.CHigh); iconTheme = Kuasha.BarLook.Skin + Kuasha.Theme.Hex(Kuasha.Theme.Teal); dict.Emoji = cfg.Emoji;
            Color ib, ig; Kuasha.BarLook.IconColors(out ib, out ig);
            icoBn = MakeIcon("ক", ib, ig, "Nirmala UI");
            icoEn = MakeIcon("A", Color.FromArgb(96, 102, 110), Color.White, "Segoe UI");
            // night and festival styles arrive on their own
            var dresser = new System.Windows.Forms.Timer(); dresser.Interval = 60000;
            dresser.Tick += delegate { stats.Save(); dict.SaveMine(false); if (Kuasha.BarLook.Effective(cfg.BarSkin, cfg.NightSkin, cfg.Festive, DateTime.Now) != Kuasha.BarLook.Skin) ApplySettings(); };
            dresser.Start();
            BuildMenu();
            ApplySettings();
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) SetMode(!cfg.Bangla, true, false); };
            InitTools();
            tray.Visible = true;

            kbProc = KeyboardProc; msProc = MouseProc;
            Hook();
            rehook.Interval = 120000;
            rehook.Tick += delegate { if (!composer.Active) { Unhook(); Hook(); } };
            rehook.Start();
            SystemEvents.SessionSwitch += delegate { Unhook(); Hook(); };
            SystemEvents.PowerModeChanged += delegate { Unhook(); Hook(); };
            Application.ApplicationExit += delegate { Unhook(); tray.Visible = false; };
            if (Trace != null)
            {
                var tt = new System.Windows.Forms.Timer(); tt.Interval = 1000;
                tt.Tick += delegate { try { File.WriteAllText(Path.Combine(data, "trace.txt"), Trace.ToString()); } catch { } };
                tt.Start();
            }

            if (cfg.FirstRun)
            {
                cfg.FirstRun = false; cfg.Save();
                SetAutoStart(true);          // a keyboard should be there after a restart; Settings can turn this off
                ShowGuide();
            }
            else if (cfg.Toast) toast.Flash(cfg.Bangla ? "বাংলা" : "English", "Kuasha is running  -  " + cfg.Hotkey + " to switch", cfg.Bangla);
            if (openSettings) ShowSettings();
            if (Array.IndexOf(args, "--install") >= 0) SetAutoStart(true);
            EnsureShortcut();
            try
            {
                showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEvent);
                ThreadPool.RegisterWaitForSingleObject(showEvent, delegate { Ui(delegate { ShowSettings(); }); }, null, -1, false);
            }
            catch { }
        }

        // ---------- tray ----------
        static Icon MakeIcon(string text, Color bg, Color fg, string font)
        {
            using (var bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    using (GraphicsPath p = FloatForm.Round(new Rectangle(0, 0, 31, 31), 7)) using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                    using (var f = new Font(font, 20f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    using (var ink = new SolidBrush(fg))
                        g.DrawString(text, f, ink, new RectangleF(0, 1, 32, 32), sf);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        ToolStripMenuItem Item(string text, EventHandler h) { var m = new ToolStripMenuItem(text); m.Click += h; return m; }

        void BuildMenu()
        {
            var menu = new ContextMenuStrip();
            miMode = Item("", delegate { SetMode(!cfg.Bangla, true, false); });
            miMode.Font = new Font(miMode.Font, FontStyle.Bold);
            menu.Items.Add(miMode);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item("Next style    " + cfg.StyleKey, delegate { NextStyle(); }));
            menu.Items.Add(Item("Settings...", delegate { ShowSettings(); }));
            menu.Items.Add(Item("Smart tools (AI, dictation, Bijoy)...", delegate { ShowSettings(1); }));
            menu.Items.Add(Item("Typing guide...", delegate { ShowGuide(); }));
            menu.Items.Add(new ToolStripSeparator());
            var dev = new ToolStripMenuItem("Developer: Razib Jahan Ferdous"); dev.Enabled = false; menu.Items.Add(dev);
            menu.Items.Add(Item("Exit Kuasha", delegate { composer.Commit(); stats.Save(); dict.SaveMine(true); Application.Exit(); }));
            tray.ContextMenuStrip = menu;
        }

        /// <summary>Push the current settings into the running keyboard.</summary>
        /// <summary>Moves on to the next style, the way the style grid lists them.</summary>
        public void NextStyle()
        {
            var ids = new List<string> { "plain:light", "plain:dark" };
            foreach (string s in Kuasha.BarLook.Skins)
            {
                if (s == "plain" || (s == "custom" && cfg.BarImage.Length == 0) || (s == "gold" && Kuasha.BarLook.GoldLocked)) continue;
                ids.Add(s);
            }
            string cur = cfg.BarSkin == "plain" ? (Kuasha.Theme.Dark ? "plain:dark" : "plain:light") : cfg.BarSkin;
            string next = ids[(ids.IndexOf(cur) + 1) % ids.Count];
            if (next.StartsWith("plain:")) { cfg.BarSkin = "plain"; cfg.Mode = next == "plain:dark" ? "dark" : "light"; } else cfg.BarSkin = next;
            cfg.Save(); ApplySettings();
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Restyle();
            int i = Math.Max(0, Array.IndexOf(Kuasha.BarLook.Skins, cfg.BarSkin));
            string bn = next == "plain:light" ? "সাদামাটা আলো" : next == "plain:dark" ? "সাদামাটা রাত" : Kuasha.BarLook.SkinBn[i];
            string en = next == "plain:light" ? "Plain light" : next == "plain:dark" ? "Plain dark" : Kuasha.BarLook.SkinNames[i];
            toast.Flash(bn, en + "  -  " + cfg.StyleKey + " for the next style", true, 1500);
        }

        public void ApplySettings()
        {
            composer.Smart = cfg.Smart;
            dict.Completions = cfg.Completions; dict.UseContext = cfg.Context;
            dict.Emoji = cfg.Emoji; dict.Latin = cfg.Latin; dict.LearnPairs = cfg.LearnPairs; Kuasha.BarLook.GoldLocked = cfg.Stats && stats.Total < Stats.GoldAt;
            Kuasha.BarLook.Real = cfg.Textures; Kuasha.BarLook.Dress(cfg.BarSkin, cfg.NightSkin, cfg.Festive, cfg.StyleFont, cfg.BnFont, cfg.BarImage); BarForm.Animate = cfg.BarAnim; BarForm.Docked = cfg.BarBottom;
            Kuasha.Theme.Mode = cfg.Mode; Kuasha.Theme.Use(cfg.Theme, cfg.CDark, cfg.CAccent, cfg.CHigh);
            if (iconTheme != Kuasha.BarLook.Skin + Kuasha.Theme.Hex(Kuasha.Theme.Teal))
            {
                Color ib, ig; Kuasha.BarLook.IconColors(out ib, out ig);
                iconTheme = Kuasha.BarLook.Skin + Kuasha.Theme.Hex(Kuasha.Theme.Teal); icoBn = MakeIcon("ক", ib, ig, "Nirmala UI");
                if (tray != null) tray.Icon = cfg.Bangla ? icoBn : icoEn;
                if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Icon = icoBn;
            }
            Phonetic.DariOnDot = cfg.Dari; Phonetic.BanglaDigits = cfg.Digits;
            bar.SetTextSize(cfg.BarSize);
            hkCtrl = hkShift = hkAlt = false; hkVk = 0x7B;
            try
            {
                foreach (string part in cfg.Hotkey.Split('+'))
                {
                    string p = part.Trim();
                    if (p == "Ctrl") hkCtrl = true; else if (p == "Shift") hkShift = true; else if (p == "Alt") hkAlt = true;
                    else hkVk = (int)(Keys)Enum.Parse(typeof(Keys), p, true);
                }
            }
            catch { cfg.Hotkey = "F12"; hkCtrl = hkShift = hkAlt = false; hkVk = 0x7B; }
            hkStyle = Hot.Parse(cfg.StyleKey, "Ctrl+Alt+T");
            hkAct = Hot.Parse(cfg.ActKey, "Ctrl+Alt+Space"); ctrlHold = cfg.DictKey == "Ctrl"; hkDict = ctrlHold ? new Hot() : Hot.Parse(cfg.DictKey, "F8");
            if (!cfg.ShowBar) bar.HideNow();
            UpdateTray();
        }

        void UpdateTray()
        {
            tray.Icon = cfg.Bangla ? icoBn : icoEn;
            tray.Text = "Kuasha - " + (cfg.Bangla ? "Bangla" : "English") + " (" + cfg.Hotkey + " to switch)";
            miMode.Text = (cfg.Bangla ? "Switch to English" : "Switch to Bangla") + "    " + cfg.Hotkey;
        }

        public int LearnedCount { get { return dict.LearnedCount; } }
        public void ForgetLearned() { dict.ForgetLearned(); }
        public void OpenFolder() { try { Process.Start("explorer.exe", "\"" + dir.TrimEnd('\\') + "\""); } catch { } }

        public void ShowSettings() { ShowSettings(-1); }
        public void ShowSettings(int tab)
        {
            if (settingsForm == null || settingsForm.IsDisposed) { settingsForm = new SettingsForm(this, cfg); settingsForm.Icon = icoBn; }
            settingsForm.SelectTab(tab);
            settingsForm.Show(); settingsForm.Activate();
        }

        public static bool IsAutoStart()
        {
            if (Kuasha.Place.Packaged) return true;      // a Store install starts through Windows' own Startup apps list
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("Kuasha") != null; }
            catch { return false; }
        }
        /// <summary>The app used to be called Kolom: carry its "start with Windows" entry over to the new name.</summary>
        static void MoveOldAutoStart()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null || k.GetValue("Kolom") == null) return;
                    k.DeleteValue("Kolom", false);
                    k.SetValue("Kuasha", "\"" + Application.ExecutablePath + "\" --quiet");
                }
            }
            catch { }
        }
        /// <summary>Puts Kuasha in the Start menu (so it can be found and searched for), and keeps "start with Windows" pointing at this exe if the folder was moved.</summary>
        static void EnsureShortcut()
        {
            if (Kuasha.Place.Packaged) return;           // the Store puts Kuasha in the Start menu itself
            string exe = Application.ExecutablePath;
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    string v = k == null ? null : k.GetValue("Kuasha") as string;
                    if (v != null && v.IndexOf(exe, StringComparison.OrdinalIgnoreCase) < 0) k.SetValue("Kuasha", "\"" + exe + "\" --quiet");
                }
            }
            catch { }
            try
            {
                string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Kuasha.lnk");
                Type t = Type.GetTypeFromProgID("WScript.Shell"); if (t == null) return;
                const System.Reflection.BindingFlags Call = System.Reflection.BindingFlags.InvokeMethod, Get = System.Reflection.BindingFlags.GetProperty, Set = System.Reflection.BindingFlags.SetProperty;
                object sh = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", Call, null, sh, new object[] { lnk });
                Type st = sc.GetType();
                string cur = st.InvokeMember("TargetPath", Get, null, sc, null) as string;
                if (File.Exists(lnk) && string.Equals(cur, exe, StringComparison.OrdinalIgnoreCase)) return;
                st.InvokeMember("TargetPath", Set, null, sc, new object[] { exe });
                st.InvokeMember("WorkingDirectory", Set, null, sc, new object[] { Path.GetDirectoryName(exe) });
                st.InvokeMember("Description", Set, null, sc, new object[] { "Kuasha - Bangla keyboard" });
                st.InvokeMember("IconLocation", Set, null, sc, new object[] { exe + ",0" });
                st.InvokeMember("Save", Call, null, sc, null);
            }
            catch { }
        }
        public static void SetAutoStart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (Kuasha.Place.Packaged) return;
                    if (on) k.SetValue("Kuasha", "\"" + Application.ExecutablePath + "\" --quiet"); else k.DeleteValue("Kuasha", false);
                }
            }
            catch { }
        }

        public void ShowGuide()
        {
            if (guide == null || guide.IsDisposed) { guide = new GuideForm(cfg.Hotkey); guide.Icon = icoBn; }
            guide.Show(); guide.Activate();
        }

        void SetMode(bool bangla, bool flash, bool byKey)
        {
            composer.Commit();
            cfg.Bangla = bangla; cfg.Save(); UpdateTray();
            if (byKey) RememberApp(bangla);
            if (flash && cfg.Toast) toast.Flash(bangla ? "বাংলা" : "English", cfg.Hotkey + " to switch", bangla);
        }

        // ---------- suggestion bar ----------
        void OnComposerChanged()
        {
            if (composer.Active && cfg.ShowBar)
            {
                CandSet s = composer.Set;
                bar.SetContent(composer.Roman, s.Full, s.IsCompletion, composer.Selected, cfg.TabCycle);
                if (haveAnchor) { bar.Place(anchor, caretKnown); if (cfg.Particles) sparks.Emit(bar.Bounds); }
                else if (!locating)
                {
                    locating = true;
                    int g = ++gen; IntPtr fg = Native.GetForegroundWindow();
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        Rectangle r; bool ok = CaretFinder.Find(fg, out r);
                        try
                        {
                            bar.BeginInvoke(new Action(delegate
                            {
                                if (g != gen) return;
                                locating = false;
                                if (!composer.Active || r.IsEmpty) return;
                                anchor = r; caretKnown = ok; haveAnchor = true;
                                bar.Place(anchor, caretKnown);
                            }));
                        }
                        catch { }
                    });
                }
            }
            else if (!composer.Active)
            {
                gen++; locating = false; haveAnchor = false;
                bar.HideNow();
            }
            else bar.HideNow();
        }

        // ---------- hooks ----------
        void Hook()
        {
            IntPtr mod = Native.GetModuleHandle(null);
            kbHook = Native.SetWindowsHookEx(13, kbProc, mod, 0);
            msHook = Native.SetWindowsHookEx(14, msProc, mod, 0);
        }
        void Unhook()
        {
            if (kbHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(kbHook); kbHook = IntPtr.Zero; }
            if (msHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(msHook); msHook = IntPtr.Zero; }
        }

        static bool Down(int vk) { return (Native.GetAsyncKeyState(vk) & 0x8000) != 0; }

        static char MapChar(int vk, bool shift, bool caps)
        {
            if (vk >= 0x41 && vk <= 0x5A) return (char)((shift ^ caps) ? vk : vk + 32);
            if (vk >= 0x30 && vk <= 0x39) return shift ? ")!@#$%^&*("[vk - 0x30] : (char)vk;
            switch (vk)
            {
                case 0xBA: return shift ? ':' : ';';
                case 0xBB: return shift ? '+' : '=';
                case 0xBC: return shift ? '<' : ',';
                case 0xBD: return shift ? '_' : '-';
                case 0xBE: return shift ? '>' : '.';
                case 0xBF: return shift ? '?' : '/';
                case 0xC0: return shift ? '~' : '`';
                case 0xDB: return shift ? '{' : '[';
                case 0xDC: return shift ? '|' : '\\';
                case 0xDD: return shift ? '}' : ']';
                case 0xDE: return shift ? '"' : '\'';
            }
            return '\0';
        }

        static bool IsLetterOrDigit(char c) { return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'); }

        bool IsToggle(int vk, bool ctrl, bool shift, bool alt)
        {
            return vk == hkVk && ctrl == hkCtrl && shift == hkShift && alt == hkAlt;
        }

        public static StringBuilder Trace;
        static readonly Stopwatch clock = Stopwatch.StartNew();
        int depth;

        IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            long t0 = clock.ElapsedTicks; bool used = false; depth++;
            try
            {
                if (nCode >= 0) used = HandleKey((int)wParam, lParam);
            }
            catch (Exception ex) { if (Trace != null) Trace.AppendLine("EXCEPTION " + ex); }
            depth--;
            if (Trace != null)
            {
                var k = (Native.KBDLL)Marshal.PtrToStructure(lParam, typeof(Native.KBDLL));
                Trace.AppendLine(clock.ElapsedMilliseconds + "ms vk=" + k.vk.ToString("X2") + " msg=" + ((int)wParam).ToString("X") + " inj=" + ((k.flags & 0x10) != 0 ? 1 : 0) +
                    " own=" + (k.extra == Native.Magic ? 1 : 0) + " used=" + (used ? 1 : 0) + " bangla=" + (cfg.Bangla ? 1 : 0) + " depth=" + depth +
                    " took=" + ((clock.ElapsedTicks - t0) * 1000.0 / Stopwatch.Frequency).ToString("0.00") + "ms roman=" + composer.Roman);
            }
            if (used) return (IntPtr)1;
            return Native.CallNextHookEx(kbHook, nCode, wParam, lParam);
        }

        /// <summary>Returns true when the key was used by Kuasha and must not reach the app.</summary>
        bool HandleKey(int msg, IntPtr lParam)
        {
            var k = (Native.KBDLL)Marshal.PtrToStructure(lParam, typeof(Native.KBDLL));
            if (k.extra == Native.Magic) return false;
            int vk = (int)k.vk;
            if (vk < 0 || vk > 255) return false;
            bool down = msg == 0x100 || msg == 0x104;
            if (ctrlHold)
            {
                // dictation: Ctrl held on its own. Any other key or click while it is down means an ordinary shortcut.
                if (vk == 0xA2 || vk == 0xA3 || vk == 0x11)
                {
                    if (!down) { ctrlDown = false; Ui(ReleaseDictation); }
                    else if (!ctrlDown) { ctrlDown = true; if (Capture == null && DictationReady) Ui(ArmDictation); }
                }
                else if (down && ctrlDown) Ui(CancelDictation);
            }
            if (!down)
            {
                if (rec.Recording && vk == hkDict.Vk) Ui(StopDictation);
                if (swallowed[vk]) { swallowed[vk] = false; return true; }
                return false;
            }
            // modifier keys never start or end a word
            if (vk == 0x10 || vk == 0x11 || vk == 0x12 || vk == 0x14 || (vk >= 0xA0 && vk <= 0xA5) || vk == 0x5B || vk == 0x5C) return false;

            bool ctrl = Down(0x11), alt = Down(0x12), shift = Down(0x10), win = Down(0x5B) || Down(0x5C);
            if (Capture != null)
            {
                Action<string> cb = Capture; string combo;
                bool fkey = vk >= 0x70 && vk <= 0x87;
                if (vk == 0x1B && !ctrl && !alt && !shift) { combo = null; Capture = null; }
                else if (win || !(ctrl || alt || fkey || (shift && vk == 0x20))) combo = "";
                else { combo = (ctrl ? "Ctrl+" : "") + (alt ? "Alt+" : "") + (shift ? "Shift+" : "") + ((Keys)vk).ToString(); Capture = null; }
                swallowed[vk] = true;
                bar.BeginInvoke(new Action(delegate { cb(combo); }));
                return true;
            }
            if (!win && IsToggle(vk, ctrl, shift, alt))
            {
                if (!swallowed[vk]) SetMode(!cfg.Bangla, true, true);   // ignore auto-repeat
                swallowed[vk] = true; return true;
            }
            if (!win && hkStyle.Is(vk, ctrl, shift, alt)) { if (!swallowed[vk]) Ui(NextStyle); swallowed[vk] = true; return true; }
            if (!win && hkAct.Is(vk, ctrl, shift, alt))
            {
                if (!swallowed[vk]) Ui(OpenActions);
                swallowed[vk] = true; return true;
            }
            if (menu.IsUp && MenuKey(vk, ctrl || alt || win)) { swallowed[vk] = true; return true; }
            if (!win && hkDict.Is(vk, ctrl, shift, alt) && DictationReady)
            {
                if (!swallowed[vk]) Ui(StartDictation);
                swallowed[vk] = true; return true;
            }
            if (!cfg.Bangla) return false;

            IntPtr fg = Native.GetForegroundWindow();
            if (fg != lastFg) { lastFg = fg; composer.Commit(); composer.ClearContext(); }

            if (ctrl || alt || win) { composer.Commit(); composer.ClearContext(); return false; }

            switch (vk)
            {
                case 0x08:
                    if (!composer.Active) { composer.ClearContext(); return false; }
                    composer.Backspace(); swallowed[vk] = true; return true;
                case 0x09:
                    if (composer.Active && cfg.TabCycle && composer.Count > 1) { composer.Cycle(shift ? -1 : 1); swallowed[vk] = true; return true; }
                    composer.Commit(); return false;
                case 0x25: case 0x26: case 0x27: case 0x28:      // arrows move along the suggestions while a word is being typed
                    if (composer.Active && cfg.Arrows && !shift && composer.Count > 1) { composer.Cycle(vk == 0x27 || vk == 0x28 ? 1 : -1); swallowed[vk] = true; return true; }
                    composer.Commit(); composer.ClearContext(); return false;
                case 0x1B:
                    if (!composer.Active) return false;
                    composer.Escape(); swallowed[vk] = true; return true;
            }

            char c = MapChar(vk, shift, (Native.GetKeyState(0x14) & 1) != 0);
            bool mine;
            if (c == '\0') mine = false;
            else if (composer.Active) mine = IsLetterOrDigit(c) || "`^:,.$".IndexOf(c) >= 0;
            else mine = ((c | 0x20) >= 'a' && (c | 0x20) <= 'z') || (c >= '0' && c <= '9' && Phonetic.BanglaDigits) || (c == '.' && Phonetic.DariOnDot) || c == '$';
            if (!mine) { composer.Commit(); if (vk != 0x20) composer.ClearContext(); return false; }
            composer.TypeChar(c);
            swallowed[vk] = true;
            return true;
        }

        IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                int msg = (int)wParam;
                if (nCode >= 0 && ctrlDown && (msg == 0x201 || msg == 0x204 || msg == 0x207 || msg == 0x20A)) Ui(CancelDictation);
                if (nCode >= 0 && menu.IsUp && (msg == 0x201 || msg == 0x204 || msg == 0x207))
                {
                    var m = (Native.MSLL)Marshal.PtrToStructure(lParam, typeof(Native.MSLL));
                    if (!menu.Bounds.Contains(m.pt.x, m.pt.y)) Ui(CloseMenu);
                }
                if (nCode >= 0 && composer.Active && (msg == 0x201 || msg == 0x204 || msg == 0x207))
                {
                    var m = (Native.MSLL)Marshal.PtrToStructure(lParam, typeof(Native.MSLL));
                    if (!(bar.IsUp && bar.Bounds.Contains(m.pt.x, m.pt.y))) { composer.Commit(); composer.ClearContext(); }
                }
            }
            catch { }
            return Native.CallNextHookEx(msHook, nCode, wParam, lParam);
        }
    }

    static class Program
    {
        public static void LogError(Exception ex)
        {
            try
            {
                string f = Path.Combine(Kuasha.Place.Data, "error.log");
                if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f);
                File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + "\r\n\r\n", Encoding.UTF8);
            }
            catch { }
        }

        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length >= 2 && args[0] == "--check-ai")
            {
                // one real request with the saved key and a fixed sample sentence; writes what came back to a file
                var c = new Settings(Kuasha.Place.Data);
                string k = Secret.Reveal(c.SpeechKey).Trim(), outFile = args[1];
                if (k.Length == 0) { File.WriteAllText(outFile, "NO KEY SAVED"); return; }
                if (args.Length > 2 && args[2] == "models")
                {
                    int st; string b = Http.Get("https://generativelanguage.googleapis.com/v1beta/models?pageSize=300", new[] { "x-goog-api-key", k }, out st);
                    var sbm = new StringBuilder("status " + st + "\r\n");
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(b, "\"name\"\\s*:\\s*\"models/([^\"]+)\"")) sbm.Append(m.Groups[1].Value).Append("\r\n");
                    if (st != 200) sbm.Append(b.Length > 400 ? b.Substring(0, 400) : b);
                    File.WriteAllText(outFile, sbm.ToString(), Encoding.UTF8); return;
                }
                if (args.Length > 3 && args[2] == "wav")
                {
                    // a real recording from a file, or (with "mic") three seconds from the microphone: shows what each step gives
                    byte[] w;
                    if (args[3] == "mic") { var rc = new Recorder(); bool ok = rc.Start(); Thread.Sleep(3000); w = rc.Stop(); File.WriteAllText(outFile, "start=" + ok + " silent=" + rc.Silent + " bytes=" + (w == null ? 0 : w.Length) + "  " + rc.Levels); return; }
                    else w = File.ReadAllBytes(args[3]);
                    using (var wait = new ManualResetEvent(false))
                    {
                        Speech.Transcribe(k, c.SpeechModel, w, delegate(AiResult r) { File.WriteAllText(outFile, "bytes " + w.Length + "\r\nmodel " + Speech.LastModel + "\r\n" + (r.Ok ? "OK\r\n" + r.Text : "ERROR\r\n" + r.Error) + "\r\n--- raw ---\r\n" + Speech.LastBody, Encoding.UTF8); wait.Set(); });
                        wait.WaitOne(120000);
                    }
                    return;
                }
                if (args.Length > 3 && args[2] == "try") c.SpeechModel = args[3];
                if (args.Length > 2 && (args[2] == "speech" || args[2] == "try"))
                {
                    // two seconds of silence as a 16 kHz mono WAV: only checks that the service takes our audio
                    int n = 64000; var wav = new byte[44 + n];
                    using (var bw = new BinaryWriter(new MemoryStream(wav)))
                    {
                        bw.Write(Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + n); bw.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); bw.Write(16);
                        bw.Write((short)1); bw.Write((short)1); bw.Write(16000); bw.Write(32000); bw.Write((short)2); bw.Write((short)16);
                        bw.Write(Encoding.ASCII.GetBytes("data")); bw.Write(n);
                    }
                    using (var wait = new ManualResetEvent(false))
                    {
                        Speech.Transcribe(k, c.SpeechModel, wav, delegate(AiResult r) { File.WriteAllText(outFile, "model " + Speech.LastModel + "\r\n" + (r.Ok ? "OK\r\n" + r.Text : "ERROR\r\n" + r.Error), Encoding.UTF8); wait.Set(); });
                        wait.WaitOne(120000);
                    }
                    return;
                }
                using (var wait = new ManualResetEvent(false))
                {
                    Speech.AskText(k, c.SpeechModel, Prompts.SystemFor(args.Length > 2 ? args[2] : "fix"), Prompts.Wrap("ami kal sokale ofise jabo na, karon amar shorir valo nei. আমি কাল সকালে অফিশে জাবো না কারন আমার শরির ভাল নেই"), delegate(AiResult r)
                    {
                        File.WriteAllText(outFile, "model " + Speech.LastModel + "\r\n" + (r.Ok ? "OK\r\n" + r.Text : "ERROR\r\n" + r.Error), Encoding.UTF8); wait.Set();
                    });
                    wait.WaitOne(120000);
                }
                return;
            }
            if (args.Length >= 2 && args[0] == "--render-menu")
            {
                Native.SetProcessDPIAware(); Application.EnableVisualStyles();
                using (var m = new ActionMenu())
                {
                    IntPtr h = m.Handle; m.SetAnchor(new Rectangle(-4000, -4000, 1, 20), true);
                    if (args.Length > 2 && args[2] == "result")
                        m.Display("Kuasha  ·  suggestion", "আমি আগামীকাল সকালে অফিসে আসতে পারব না, কারণ আমার শরীর ভালো নেই।", new System.Collections.Generic.List<string> { "Replace my text with this", "Copy it instead", "Back" }, "Enter replaces.  Esc keeps your text.", null);
                    else
                        m.Display("Kuasha  ·  ami agamikal sokale office e aste parbo na…", "", new System.Collections.Generic.List<string> { "Fix spelling and word choice", "Make it formal", "Make it polite", "Make it shorter", "Write it as an office letter", "Suggest replies to this message", "Convert to Bijoy (SutonnyMJ)" }, "Press a number or click.  Esc closes.", null);
                    Application.DoEvents();
                    using (var bmp = new Bitmap(m.Width, m.Height)) { m.DrawToBitmap(bmp, new Rectangle(0, 0, m.Width, m.Height)); bmp.Save(args[1], System.Drawing.Imaging.ImageFormat.Png); }
                }
                return;
            }
            if (args.Length >= 1 && args[0] == "--font-cache") { Kuasha.Theme.BnFonts(); return; }
            if (args.Length >= 3 && args[0] == "--render-scroll")
            {
                // the bar with a long list and the given word chosen: shows the sliding window
                Native.SetProcessDPIAware(); Application.EnableVisualStyles();
                Kuasha.BarLook.Dress("plain", "", false, true, "Nirmala UI", null); Kuasha.Theme.Use("kuasha", null, null, null);
                var ws = new List<string>("করবো করব কোরবো করবে করবেন করবি করবার করবই করবেনা করবোনা করবেই করবো😊".Split(' ')); var cs = new List<bool>();
                foreach (string w in ws) cs.Add(false);
                using (var b = new BarForm())
                {
                    IntPtr h = b.Handle; int to = int.Parse(args[2]);
                    for (int i = 0; i <= to; i++) b.SetContent("korbo", ws, cs, i, true);
                    using (Bitmap bmp = b.Snapshot()) bmp.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                }
                return;
            }
            if (args.Length >= 2 && args[0] == "--render-bar")
            {
                Native.SetProcessDPIAware(); Application.EnableVisualStyles();
                if (args.Length > 3) Kuasha.Theme.Mode = args[3];
                if (args.Length > 4) Kuasha.BarLook.Skin = args[4];
                if (args.Length > 5) Kuasha.BarLook.Kick = float.Parse(args[5], System.Globalization.CultureInfo.InvariantCulture);
                if (args.Length > 6) Kuasha.BarLook.CustomImage = args[6];
                { string sk = Kuasha.BarLook.Skin; Kuasha.BarLook.Dress(sk, "", false, true, "Nirmala UI", Kuasha.BarLook.CustomImage); }
                Kuasha.Theme.Use(args.Length > 2 ? args[2] : "kuasha", null, null, null);
                using (var b = new BarForm()) using (var t = new ToastForm()) using (var bmp = new Bitmap(860, 330)) using (Graphics g = Graphics.FromImage(bmp))
                using (var fT = new Font("Nirmala UI", 17f)) using (var fL = new Font("Segoe UI", 9f))
                {
                    IntPtr h = b.Handle; h = t.Handle; g.Clear(Kuasha.Theme.Mist); g.SmoothingMode = SmoothingMode.AntiAlias;
                    // each window is drawn through a rounded brush, the way Windows cuts the real one
                    Action<Control, int, int, int> stamp = delegate(Control c, int x, int y, int rad)
                    {
                        using (var one = new Bitmap(c.Width, c.Height))
                        {
                            c.DrawToBitmap(one, new Rectangle(0, 0, c.Width, c.Height));
                            using (var tb = new TextureBrush(one)) using (GraphicsPath path = FloatForm.Round(new Rectangle(x, y, c.Width - 1, c.Height - 1), rad))
                            { tb.TranslateTransform(x, y); g.FillPath(tb, path); }
                        }
                    };
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; var mb = new SolidBrush(Kuasha.Theme.Muted); var tbr = new SolidBrush(Kuasha.Theme.Text);
                    g.DrawString("WHILE YOU TYPE", fL, mb, 40, 26);
                    g.DrawString("সে কেমন আছে", fT, tbr, 36, 46);
                    string rw = Environment.GetEnvironmentVariable("KUASHA_WORDS");
                    if (rw != null) { var wl = new System.Collections.Generic.List<string>(rw.Split('|')); var cl = new System.Collections.Generic.List<bool>(); foreach (string w0 in wl) cl.Add(false); b.SetContent("x", wl, cl, 0, true); }
                    else b.SetContent("ase", new System.Collections.Generic.List<string> { "আছে", "আসে", "আশে", "আসেন" }, new System.Collections.Generic.List<bool> { false, false, false, true }, 0, true);
                    using (Bitmap snap = b.Snapshot()) g.DrawImageUnscaled(snap, 108, 82);
                    g.DrawString("WHEN YOU SWITCH LANGUAGE", fL, mb, 40, 186);
                    int tw;
                    using (Bitmap s1 = t.Preview("বাংলা", "F12 to switch", true)) { g.DrawImageUnscaled(s1, 30, 202); tw = s1.Width; }
                    using (Bitmap s2 = t.Preview("English", "F12 to switch", false)) g.DrawImageUnscaled(s2, 34 + tw, 202);
                    bmp.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                }
                return;
            }
            if (args.Length >= 2 && args[0] == "--render-settings")
            {
                Native.SetProcessDPIAware(); Application.EnableVisualStyles();
                var rs = new Settings(Path.GetTempPath());
                if (args.Length > 3) { rs.Theme = args[3]; if (args.Length > 6) { rs.CDark = args[4]; rs.CAccent = args[5]; rs.CHigh = args[6]; } }
                string rm = Environment.GetEnvironmentVariable("KUASHA_MODE"); if (rm != null) rs.Mode = rm;
                string rf = Environment.GetEnvironmentVariable("KUASHA_FONT"); if (rf != null) rs.BnFont = rf;
                string rk = Environment.GetEnvironmentVariable("KUASHA_SKIN"); if (rk != null) rs.BarSkin = rk;
                Kuasha.BarLook.Dress(rs.BarSkin, "", false, rs.StyleFont, rs.BnFont, rs.BarImage); Kuasha.Theme.Mode = rs.Mode; Kuasha.Theme.Use(rs.Theme, rs.CDark, rs.CAccent, rs.CHigh);
                using (var f = new SettingsForm(null, rs, args.Length > 2 ? int.Parse(args[2]) : 0))
                {
                    f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-4000, -4000); f.ShowInTaskbar = false; f.Show();
                    Application.DoEvents();
                    using (var bmp = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height)); bmp.Save(args[1], System.Drawing.Imaging.ImageFormat.Png); }
                }
                return;
            }
            bool created;
            using (var m = new Mutex(true, "Kuasha.Keyboard.SingleInstance", out created))
            {
                if (!created)
                {
                    // already running (it lives in the tray): opening it again from the Start menu shows its settings window
                    if (Array.IndexOf(args, "--quiet") < 0)
                        try { using (EventWaitHandle ev = EventWaitHandle.OpenExisting(KuashaApp.ShowEvent)) ev.Set(); } catch { }
                    return;
                }
                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // a fault in a timer, a menu or the settings window must not take the keyboard down or show a crash box
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object o, System.Threading.ThreadExceptionEventArgs e) { LogError(e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e) { LogError(e.ExceptionObject as Exception); };
                Application.Run(new KuashaApp(args));
            }
        }
    }
}
