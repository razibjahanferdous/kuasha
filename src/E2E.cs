using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// End-to-end check: opens its own text box, presses real keys while Kuasha is running in Bangla mode,
// and records what actually landed in the box. Never types unless its own window has the focus.
class E2E : Form
{
    [StructLayout(LayoutKind.Sequential)] struct KI { public ushort vk, scan; public uint flags, time; public IntPtr extra; public uint pad1, pad2; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public int type; public KI ki; }
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] a, int size);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    public static int ToggleVk = 0x7B; public static bool StartsEnglish;
    readonly TextBox tb = new TextBox();
    readonly string outDir;
    readonly StringBuilder log = new StringBuilder();

    E2E(string dir)
    {
        outDir = dir; Text = "Kuasha end-to-end test"; TopMost = true; StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(760, 150);
        tb.Font = new Font("Nirmala UI", 16f); tb.Dock = DockStyle.Top; tb.Multiline = true; tb.Height = 90; tb.AcceptsTab = true;
        Controls.Add(tb);
        Shown += delegate { BeginInvoke(new Action(Run)); };
    }

    void Pump(int ms) { DateTime end = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < end) { Application.DoEvents(); Thread.Sleep(2); } }

    static INPUT K(int vk, bool up) { var i = new INPUT(); i.type = 1; i.ki.vk = (ushort)vk; i.ki.flags = up ? 2u : 0u; return i; }

    bool Press(int vk, bool shift)
    {
        if (GetForegroundWindow() != Handle) return false;
        var a = shift ? new[] { K(0x10, false), K(vk, false), K(vk, true), K(0x10, true) } : new[] { K(vk, false), K(vk, true) };
        SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT)));
        Pump(25);
        return true;
    }

    bool Type(string s)
    {
        foreach (char c in s)
        {
            bool ok;
            if (c >= 'a' && c <= 'z') ok = Press(c - 32, false);
            else if (c >= 'A' && c <= 'Z') ok = Press(c, true);
            else if (c >= '0' && c <= '9') ok = Press(c, false);
            else if (c == ' ') ok = Press(0x20, false);
            else if (c == '.') ok = Press(0xBE, false);
            else if (c == ',') ok = Press(0xBC, false);
            else if (c == '?') ok = Press(0xBF, true);
            else if (c == '\t') ok = Press(0x09, false);
            else if (c == '\b') ok = Press(0x08, false);
            else if (c == '\x1b') ok = Press(0x1B, false);
            else if (c == '\x7b') ok = Press(ToggleVk, false);   // the switch key (F12 unless told otherwise)
            else ok = true;
            if (!ok) return false;
        }
        Pump(150);
        return true;
    }

    void Step(string name, string keys)
    {
        tb.Clear(); Pump(60);
        bool ok = Type(keys);
        log.AppendLine(name + (ok ? "" : " (LOST FOCUS)") + ": [" + tb.Text + "]");
    }

    void Shot(string file)
    {
        Rectangle r = Bounds; r.Inflate(10, 10); r.Height += 70;
        using (var bmp = new Bitmap(r.Width, r.Height))
        {
            using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
            bmp.Save(Path.Combine(outDir, file), System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    void Run()
    {
        try
        {
            keybd_event(0x12, 0, 0, UIntPtr.Zero); SetForegroundWindow(Handle); keybd_event(0x12, 0, 2, UIntPtr.Zero);
            Activate(); tb.Focus(); Pump(400);
            if (GetForegroundWindow() != Handle) { log.AppendLine("could not take focus - nothing typed"); return; }
            if (StartsEnglish) { Press(ToggleVk, false); Pump(200); }
            Step("sentence", "ami tomake onek bhalobasi. amra banglay kotha boli ");
            Step("digits and punctuation", "amar 3 Ta boi ache, tomar? ");
            Step("backspace", "amix\b\b\bpni kemon achen ");
            Step("escape to english", "hello\x1b ami ");
            Step("tab picks next", "kono\t ");
            Step("english words and acronyms", "ekhon AI er jug, social media te status dao. API add koro ");
            Step("particles and habits", "shobdo ta songroho koro, agey o bolechi. emonki aro shohoj houa uchit ");
            tb.Clear(); Pump(60);
            Type("ami bangladesh"); Pump(500); Shot("e2e-bar.png");
            Type(" ");
            Step("switch to english and back", "ami \u007Bhello \u007Bami ");
        }
        catch (Exception ex) { log.AppendLine("ERROR " + ex); }
        finally
        {
            if (StartsEnglish) { try { Press(ToggleVk, false); Pump(200); } catch { } }
            File.WriteAllText(Path.Combine(outDir, "e2e-results.txt"), log.ToString(), Encoding.UTF8);
            Close();
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        // optional: the switch key as F1..F12, then "english" when Kuasha is in English as the test starts
        if (args.Length > 1 && args[1].Length >= 2 && (args[1][0] == 'F' || args[1][0] == 'f')) { int n; if (int.TryParse(args[1].Substring(1), out n) && n >= 1 && n <= 12) ToggleVk = 0x6F + n; }
        if (args.Length > 2 && args[2] == "english") StartsEnglish = true;
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.Run(new E2E(args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory));
    }
}
