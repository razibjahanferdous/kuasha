// KuashaSetup.exe: installs Kuasha for the current user. No administrator rights are needed.
//   KuashaSetup.exe                       the install window
//   KuashaSetup.exe /silent [/dir=PATH]   install without a window
//   ... /noreg                            copy the files only: no shortcuts, no registry, no launch (used to test)
//   Uninstall.exe (the same program, copied into the install folder) removes it again.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Kuasha Setup")]
[assembly: AssemblyProduct("Kuasha")]
[assembly: AssemblyCompany("Razib Jahan Ferdous")]
[assembly: AssemblyVersion("2.0.0.0")]

namespace KuashaSetup
{
    static class Installer
    {
        public const string Version = "2.0.0";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Kuasha";
        /// <summary>What you made while typing. An update or a repair never touches these; an uninstall asks.</summary>
        static readonly string[] Yours = { "settings.ini", "user-words.txt", "user-pairs.txt", "stats.ini", "apps.ini" };

        public static string DefaultDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Kuasha"); } }

        static bool Inside(string file, string dir)
        {
            try { return Path.GetFullPath(file).StartsWith(Path.GetFullPath(dir).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); } catch { return false; }
        }

        /// <summary>Closes the Kuasha that runs from this folder, so its files can be replaced. Any other copy is left alone.</summary>
        static void StopRunning(string dir)
        {
            foreach (Process p in Process.GetProcessesByName("Kuasha"))
            {
                try { if (Inside(p.MainModule.FileName, dir)) { p.Kill(); p.WaitForExit(4000); } } catch { }
            }
        }

        public static void Install(string dir, bool autoStart, bool desktop, bool noReg, Action<int> progress)
        {
            Directory.CreateDirectory(dir);
            if (!noReg) StopRunning(dir);
            long size = 0;
            using (Stream s = typeof(Installer).Assembly.GetManifestResourceStream("payload.zip"))
            using (var zip = new ZipArchive(s, ZipArchiveMode.Read))
            {
                int n = 0, total = zip.Entries.Count;
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    n++;
                    if (e.FullName.EndsWith("/") || e.FullName.EndsWith("\\")) continue;
                    string to = Path.GetFullPath(Path.Combine(dir, e.FullName.Replace('/', '\\')));
                    if (!Inside(to, dir)) continue;                                   // never write outside the install folder
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    for (int attempt = 0; ; attempt++)
                    {
                        try { e.ExtractToFile(to, true); break; }
                        catch (IOException) { if (attempt >= 5) throw; Thread.Sleep(400); }
                    }
                    size += e.Length;
                    if (progress != null) progress(n * 100 / total);
                }
            }
            // the font list is rebuilt for the fonts that are really here
            try { File.Delete(Path.Combine(dir, "fonts", "fontlist.txt")); } catch { }
            string self = Assembly.GetExecutingAssembly().Location, un = Path.Combine(dir, "Uninstall.exe");
            if (!string.Equals(self, un, StringComparison.OrdinalIgnoreCase)) File.Copy(self, un, true);
            if (noReg) return;

            string exe = Path.Combine(dir, "Kuasha.exe");
            Shortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Kuasha.lnk"), exe, dir);
            if (desktop) Shortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Kuasha.lnk"), exe, dir);
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (autoStart) k.SetValue("Kuasha", "\"" + exe + "\" --quiet"); else k.DeleteValue("Kuasha", false);
            }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstKey))
            {
                k.SetValue("DisplayName", "Kuasha (কুয়াশা) Bangla keyboard");
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", "Razib Jahan Ferdous");
                k.SetValue("DisplayIcon", exe + ",0");
                k.SetValue("InstallLocation", dir);
                k.SetValue("UninstallString", "\"" + un + "\" /uninstall");
                k.SetValue("URLInfoAbout", "https://github.com/razibjahanferdous/kuasha");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)(size / 1024), RegistryValueKind.DWord);
            }
        }

        static void Shortcut(string lnk, string exe, string dir)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell"); if (t == null) return;
                const BindingFlags Call = BindingFlags.InvokeMethod, Set = BindingFlags.SetProperty;
                object sh = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", Call, null, sh, new object[] { lnk });
                Type st = sc.GetType();
                st.InvokeMember("TargetPath", Set, null, sc, new object[] { exe });
                st.InvokeMember("WorkingDirectory", Set, null, sc, new object[] { dir });
                st.InvokeMember("Description", Set, null, sc, new object[] { "Kuasha - Bangla keyboard" });
                st.InvokeMember("IconLocation", Set, null, sc, new object[] { exe + ",0" });
                st.InvokeMember("Save", Call, null, sc, null);
            }
            catch { }
        }

        /// <summary>Removes the program. <paramref name="keepYours"/> leaves the settings and learned words in the folder.</summary>
        public static void Uninstall(string dir, bool keepYours, bool noReg)
        {
            if (!File.Exists(Path.Combine(dir, "Kuasha.exe"))) return;               // only ever empty a folder that holds Kuasha
            if (!noReg)
            {
                StopRunning(dir);
                try { File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Kuasha.lnk")); } catch { }
                try { File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Kuasha.lnk")); } catch { }
                try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null) k.DeleteValue("Kuasha", false); } catch { }
                try { Registry.CurrentUser.DeleteSubKeyTree(UninstKey, false); } catch { }
            }
            string self = Assembly.GetExecutingAssembly().Location;
            foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            {
                if (string.Equals(f, self, StringComparison.OrdinalIgnoreCase)) continue;
                if (keepYours && Path.GetDirectoryName(f).TrimEnd('\\').Equals(dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                    && (Array.IndexOf(Yours, Path.GetFileName(f).ToLowerInvariant()) >= 0 || Path.GetFileName(f).StartsWith("bar-image", StringComparison.OrdinalIgnoreCase))) continue;
                try { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); } catch { }
            }
            foreach (string d in Directory.GetDirectories(dir, "*", SearchOption.AllDirectories))
                try { if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); } catch { }
            foreach (string d in Directory.GetDirectories(dir)) try { if (Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); } catch { }
            try { if (Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir); } catch { }
        }

        public static string Arg(string[] args, string name)
        {
            foreach (string a in args) if (a.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase)) return a.Substring(name.Length + 1).Trim('"');
            return null;
        }
        public static bool Has(string[] args, string name) { foreach (string a in args) if (string.Equals(a, name, StringComparison.OrdinalIgnoreCase)) return true; return false; }

        [STAThread]
        static int Main(string[] args)
        {
            string self = Assembly.GetExecutingAssembly().Location;
            bool silent = Has(args, "/silent"), noReg = Has(args, "/noreg");
            try
            {
                // step two of an uninstall: this copy runs from the temp folder, so the install folder can be emptied
                string from = Arg(args, "/remove");
                if (from != null)
                {
                    Thread.Sleep(700);
                    Uninstall(from, Has(args, "/keep"), noReg);
                    try { File.Delete(Path.Combine(from, "Uninstall.exe")); } catch { }
                    try { if (Directory.Exists(from) && Directory.GetFileSystemEntries(from).Length == 0) Directory.Delete(from); } catch { }
                    if (!silent) MessageBox.Show("Kuasha has been removed." + (Has(args, "/keep") ? "\r\n\r\nYour settings and learned words were kept in\r\n" + from : ""), "Kuasha", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    // this temp copy removes itself a moment after it closes
                    try { Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del /q \"" + self + "\"") { CreateNoWindow = true, UseShellExecute = false }); } catch { }
                    return 0;
                }
                if (Has(args, "/uninstall") || Path.GetFileName(self).StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase))
                {
                    string dir = Arg(args, "/dir") ?? Path.GetDirectoryName(self);
                    bool keep = true;
                    if (!silent)
                    {
                        DialogResult r = MessageBox.Show("Remove Kuasha from this computer?\r\n\r\nYes: remove it, but keep my settings and learned words\r\nNo: remove everything\r\nCancel: keep Kuasha",
                            "Remove Kuasha", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                        if (r == DialogResult.Cancel) return 1;
                        keep = r == DialogResult.Yes;
                    }
                    else keep = !Has(args, "/all");
                    string tmp = Path.Combine(Path.GetTempPath(), "KuashaUninstall-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
                    File.Copy(self, tmp, true);
                    Process.Start(new ProcessStartInfo(tmp, "/remove=\"" + dir + "\"" + (keep ? " /keep" : "") + (silent ? " /silent" : "") + (noReg ? " /noreg" : "")) { UseShellExecute = false });
                    return 0;
                }
                if (silent)
                {
                    Install(Arg(args, "/dir") ?? DefaultDir, !Has(args, "/nostart"), Has(args, "/desktop"), noReg, null);
                    return 0;
                }
                Application.EnableVisualStyles();
                string shot = Arg(args, "/shot");
                if (shot != null)
                {
                    // a picture of the install window, for the README
                    using (var f = new SetupForm()) { f.Show(); Application.DoEvents(); using (var bmp = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height)); bmp.Save(shot, System.Drawing.Imaging.ImageFormat.Png); } }
                    return 0;
                }
                Application.Run(new SetupForm());
                return 0;
            }
            catch (Exception ex)
            {
                if (!silent) MessageBox.Show("Setup could not finish.\r\n\r\n" + ex.Message, "Kuasha", MessageBoxButtons.OK, MessageBoxIcon.Error);
                else try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "kuasha-setup-error.txt"), ex.ToString()); } catch { }
                return 2;
            }
        }
    }

    /// <summary>One window: the logo on top, three choices, one button.</summary>
    sealed class SetupForm : Form
    {
        static readonly Color Night = Color.FromArgb(27, 38, 58), Paper = Color.FromArgb(247, 248, 250), Ink = Color.FromArgb(28, 36, 50), Soft = Color.FromArgb(104, 114, 130), Gold = Color.FromArgb(236, 196, 120);
        readonly Image banner;
        readonly CheckBox start = new CheckBox(), desk = new CheckBox();
        readonly Button go = new Button(), close = new Button();
        readonly ProgressBar bar = new ProgressBar();
        readonly Label status = new Label(), where = new Label();
        readonly float sc;
        readonly string dir = Installer.DefaultDir;
        bool done, busy;
        int S(int v) { return (int)Math.Round(v * sc); }

        public SetupForm()
        {
            using (Graphics g = CreateGraphics()) sc = g.DpiX / 96f;
            using (Stream s = typeof(SetupForm).Assembly.GetManifestResourceStream("kuasha-banner.png")) banner = s == null ? null : new Bitmap(s);
            try { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch { }
            Text = "Kuasha Setup"; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Paper; ForeColor = Ink; Font = new Font("Segoe UI", 9.75f); DoubleBuffered = true;
            ClientSize = new Size(S(560), S(520));
            bool update = File.Exists(Path.Combine(dir, "Kuasha.exe"));

            int x = S(34), y = S(250) + S(64);
            start.Text = "Start Kuasha when Windows starts"; start.Checked = true;
            desk.Text = "Put a shortcut on the desktop"; desk.Checked = false;
            foreach (CheckBox c in new[] { start, desk }) { c.SetBounds(x, y, S(480), S(26)); c.FlatStyle = FlatStyle.System; Controls.Add(c); y += S(30); }
            where.Text = "Installs to " + dir + "\r\nNo administrator rights needed." + (update ? " Your settings and learned words stay." : "");
            where.ForeColor = Soft; where.Font = new Font("Segoe UI", 8.5f); where.SetBounds(x, y + S(6), S(492), S(36)); Controls.Add(where);
            bar.SetBounds(x, S(520) - S(74), S(492), S(6)); bar.Visible = false; bar.Style = ProgressBarStyle.Continuous; Controls.Add(bar);
            status.SetBounds(x, S(520) - S(58), S(300), S(40)); status.ForeColor = Soft; status.TextAlign = ContentAlignment.MiddleLeft; Controls.Add(status);
            go.Text = update ? "Update" : "Install"; go.SetBounds(S(560) - S(34) - S(132), S(520) - S(58), S(132), S(38));
            go.FlatStyle = FlatStyle.Flat; go.FlatAppearance.BorderSize = 0; go.BackColor = Night; go.ForeColor = Color.White; go.Font = new Font("Segoe UI Semibold", 10.5f); go.Cursor = Cursors.Hand;
            go.Click += delegate { if (done) { Launch(); Close(); } else Run(); };
            Controls.Add(go);
            close.Text = "Close"; close.SetBounds(go.Left - S(96), go.Top, S(86), S(38)); close.FlatStyle = FlatStyle.Flat; close.FlatAppearance.BorderColor = Color.FromArgb(205, 210, 218); close.BackColor = Paper; close.Visible = false;
            close.Click += delegate { Close(); }; Controls.Add(close);
            AcceptButton = go;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            var top = new Rectangle(0, 0, ClientSize.Width, S(250));
            using (var b = new SolidBrush(Night)) g.FillRectangle(b, top);
            if (banner != null)
            {
                // the logo fills the top edge to edge, cropped evenly if its shape differs
                float k = Math.Max(top.Width / (float)banner.Width, top.Height / (float)banner.Height);
                float w = top.Width / k, h = top.Height / k;
                g.DrawImage(banner, top, new RectangleF((banner.Width - w) / 2, (banner.Height - h) / 2, w, h), GraphicsUnit.Pixel);
            }
            using (var f = new Font("Segoe UI Semibold", 13.5f)) TextRenderer.DrawText(g, done ? "Kuasha is ready" : "Type Bangla the way it sounds", f, new Point(S(31), S(250) + S(16)), Ink);
            using (var f = new Font("Segoe UI", 9f)) TextRenderer.DrawText(g, "Version " + Installer.Version + "   ·   Developer: Razib Jahan Ferdous", f, new Point(S(33), S(250) + S(42)), Soft);
        }

        void Run()
        {
            if (busy) return;
            busy = true; go.Enabled = false; start.Enabled = desk.Enabled = false; bar.Visible = true; status.Text = "Copying files…";
            bool auto = start.Checked, dk = desk.Checked;
            var t = new Thread(delegate()
            {
                string err = null;
                try { Installer.Install(dir, auto, dk, false, delegate(int p) { try { BeginInvoke((MethodInvoker)delegate { bar.Value = Math.Min(100, p); }); } catch { } }); }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        busy = false; go.Enabled = true;
                        if (err != null) { status.Text = "Could not install: " + err; status.ForeColor = Color.FromArgb(176, 48, 48); bar.Visible = false; start.Enabled = desk.Enabled = true; return; }
                        done = true; bar.Value = 100; status.Text = "Installed. Find it in the Start menu\r\nor next to the clock."; go.Text = "Open Kuasha"; close.Visible = true; Invalidate();
                    });
                }
                catch { }
            });
            t.IsBackground = true; t.Start();
        }

        void Launch()
        {
            try { Process.Start(new ProcessStartInfo(Path.Combine(dir, "Kuasha.exe")) { WorkingDirectory = dir, UseShellExecute = true }); } catch { }
        }
        protected override void OnFormClosing(FormClosingEventArgs e) { if (busy) e.Cancel = true; base.OnFormClosing(e); }
    }
}
