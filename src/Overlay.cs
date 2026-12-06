using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

static class Program
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    static string LogPath()
    {
        try { return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "err.log"); }
        catch { return "err.log"; }
    }

    static void Log(Exception ex)
    {
        try
        {
            System.IO.File.AppendAllText(LogPath(), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + ex + "\r\n");
        }
        catch { }
    }

    internal static void Log(string msg)
    {
        try
        {
            System.IO.File.AppendAllText(LogPath(), DateTime.Now.ToString("HH:mm:ss") + " " + msg + "\r\n");
        }
        catch { }
    }

    internal static void AppendOps(string line)
    {
        try
        {
            string p = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ops.log");
            System.IO.FileInfo fi = new System.IO.FileInfo(p);
            if (fi.Exists && fi.Length > 512 * 1024)
            {
                string old = p + ".1";
                try { if (System.IO.File.Exists(old)) System.IO.File.Delete(old); } catch { }
                try { System.IO.File.Move(p, old); } catch { }
            }
            System.IO.File.AppendAllText(p, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + "\r\n");
        }
        catch { }
    }

    [STAThread]
    static void Main()
    {
        SetProcessDPIAware();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Log(e.Exception); };
        AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Log(e.ExceptionObject as Exception); };
        try
        {
            Application.EnableVisualStyles();
            Application.Run(new OverlayForm());
        }
        catch (Exception ex)
        {
            Log(ex);
        }
    }
}

class KeyDef
{
    public string Label;
    public int VK;
    public float Units;
    public KeyDef(string label, int vk, float units) { this.Label = label; this.VK = vk; this.Units = units; }
}

class TrailDot
{
    public float X;
    public float Y;
    public double Age;
    public float Size;
}

static class HandPainter
{
    public static readonly Color Ink = Color.FromArgb(226, 74, 58);
    public static readonly Color Celadon = Color.FromArgb(79, 209, 197);

    public static readonly float KeyW = 38;
    public static readonly float KeyGap = 5;
    public static readonly float RowH = 32;
    public static readonly float Pad = 14;

    public static List<List<KeyDef>> BuildKeyboard()
    {
        List<List<KeyDef>> rows = new List<List<KeyDef>>();

        List<KeyDef> r1 = new List<KeyDef>();
        r1.Add(new KeyDef("1", 0x31, 1)); r1.Add(new KeyDef("2", 0x32, 1)); r1.Add(new KeyDef("3", 0x33, 1)); r1.Add(new KeyDef("4", 0x34, 1));
        r1.Add(new KeyDef("5", 0x35, 1)); r1.Add(new KeyDef("6", 0x36, 1)); r1.Add(new KeyDef("7", 0x37, 1)); r1.Add(new KeyDef("8", 0x38, 1));
        r1.Add(new KeyDef("9", 0x39, 1)); r1.Add(new KeyDef("0", 0x30, 1)); r1.Add(new KeyDef("-", 0xBD, 1)); r1.Add(new KeyDef("=", 0xBB, 1));
        rows.Add(r1);

        List<KeyDef> r2 = new List<KeyDef>();
        r2.Add(new KeyDef("Q", 0x51, 1)); r2.Add(new KeyDef("W", 0x57, 1)); r2.Add(new KeyDef("E", 0x45, 1)); r2.Add(new KeyDef("R", 0x52, 1));
        r2.Add(new KeyDef("T", 0x54, 1)); r2.Add(new KeyDef("Y", 0x59, 1)); r2.Add(new KeyDef("U", 0x55, 1)); r2.Add(new KeyDef("I", 0x49, 1));
        r2.Add(new KeyDef("O", 0x4F, 1)); r2.Add(new KeyDef("P", 0x50, 1));
        rows.Add(r2);

        List<KeyDef> r3 = new List<KeyDef>();
        r3.Add(new KeyDef("A", 0x41, 1)); r3.Add(new KeyDef("S", 0x53, 1)); r3.Add(new KeyDef("D", 0x44, 1)); r3.Add(new KeyDef("F", 0x46, 1));
        r3.Add(new KeyDef("G", 0x47, 1)); r3.Add(new KeyDef("H", 0x48, 1)); r3.Add(new KeyDef("J", 0x4A, 1)); r3.Add(new KeyDef("K", 0x4B, 1));
        r3.Add(new KeyDef("L", 0x4C, 1));
        rows.Add(r3);

        List<KeyDef> r4 = new List<KeyDef>();
        r4.Add(new KeyDef("Z", 0x5A, 1)); r4.Add(new KeyDef("X", 0x58, 1)); r4.Add(new KeyDef("C", 0x43, 1)); r4.Add(new KeyDef("V", 0x56, 1));
        r4.Add(new KeyDef("B", 0x42, 1)); r4.Add(new KeyDef("N", 0x4E, 1)); r4.Add(new KeyDef("M", 0x4D, 1));
        r4.Add(new KeyDef(",", 0xBC, 1)); r4.Add(new KeyDef(".", 0xBE, 1)); r4.Add(new KeyDef("/", 0xBF, 1));
        rows.Add(r4);

        List<KeyDef> r5 = new List<KeyDef>();
        r5.Add(new KeyDef("Ctrl", 0xA2, 1.6f)); r5.Add(new KeyDef("Alt", 0xA4, 1.4f)); r5.Add(new KeyDef("Space", 0x20, 5));
        r5.Add(new KeyDef("Shift", 0xA0, 1.9f)); r5.Add(new KeyDef("Enter", 0x0D, 1.9f));
        rows.Add(r5);

        return rows;
    }

    public static SizeF KeyboardSize(List<List<KeyDef>> rows)
    {
        int maxUnits = 0;
        foreach (List<KeyDef> row in rows)
        {
            float u = 0;
            foreach (KeyDef k in row) u += k.Units;
            if ((int)u > maxUnits) maxUnits = (int)u;
        }
        float totalW = maxUnits * (KeyW + KeyGap) - KeyGap + Pad * 2;
        float totalH = rows.Count * (RowH + KeyGap) - KeyGap + Pad * 2;
        return new SizeF(totalW, totalH);
    }

    public static void DrawPointer(Graphics g, float x, float y, double a, double speed)
    {
        using (GraphicsPath path = ArrowPath())
        {
            using (Matrix m = new Matrix())
            {
                m.Translate(x, y);
                path.Transform(m);
            }
            using (SolidBrush fill = new SolidBrush(Color.FromArgb((int)(205 * a), Color.White)))
                g.FillPath(fill, path);
            using (Pen pen = new Pen(Color.FromArgb((int)(150 * a), Ink), 1.1f))
                g.DrawPath(pen, path);
        }
    }

    public static void DrawTrail(Graphics g, List<TrailDot> trail, double a)
    {
        foreach (TrailDot d in trail)
        {
            double k = 1 - d.Age / 0.6;
            if (k <= 0) continue;
            float r = d.Size * (float)(0.4 + 0.6 * k);
            int al = (int)(130 * k * a);
            if (al < 3) continue;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(al, Ink)))
                g.FillEllipse(b, d.X - r, d.Y - r, r * 2, r * 2);
        }
    }

    public static void DrawRipple(Graphics g, float cx, float cy, double age, double a)
    {
        if (age < 0 || age > 0.45) return;
        float r = 10 + (float)age * 130;
        int al = (int)((1 - age / 0.45) * 180 * a);
        if (al < 0) al = 0;
        using (Pen pen = new Pen(Color.FromArgb(al, Ink), 2.5f))
            g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
    }

    public static void DrawKeyboard(Graphics g, float left, float top, List<List<KeyDef>> rows, Dictionary<int, double> flash, double a)
    {
        SizeF size = KeyboardSize(rows);
        float kx = left;
        float ky = top;

        GraphicsPath bg = Rounded(new RectangleF(kx, ky, size.Width, size.Height), 14);
        using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(18 * a), Celadon)))
            g.FillPath(b, bg);
        using (Pen pen = new Pen(Color.FromArgb((int)(75 * a), Celadon), 1.2f))
            g.DrawPath(pen, bg);
        bg.Dispose();

        Font font = new Font("Segoe UI", 9f);
        Font small = new Font("Segoe UI", 7.5f);
        Color textColor = Color.FromArgb((int)(185 * a), 210, 248, 244);
        Color hotColor = Color.FromArgb((int)(255 * a), 255, 255, 255);

        float y = ky + Pad;
        foreach (List<KeyDef> row in rows)
        {
            float units = 0;
            foreach (KeyDef k in row) units += k.Units;
            float rowW = units * (KeyW + KeyGap) - KeyGap;
            float x = kx + (size.Width - rowW) / 2;

            foreach (KeyDef k in row)
            {
                float w = k.Units * (KeyW + KeyGap) - KeyGap;
                RectangleF r = new RectangleF(x, y, w, RowH);

                double f = 0;
                if (flash != null) flash.TryGetValue(k.VK, out f);
                if (f < 0) f = 0;
                int fillA = (int)((26 + 120 * f) * a);
                int edgeA = (int)((65 + 150 * f) * a);
                GraphicsPath path = Rounded(r, 5);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(fillA, Celadon)))
                    g.FillPath(b, path);
                using (Pen pen = new Pen(Color.FromArgb(edgeA, Celadon), 1f))
                    g.DrawPath(pen, path);
                path.Dispose();

                Font fnt = k.Label.Length > 2 ? small : font;
                using (SolidBrush tb = new SolidBrush(f > 0.15 ? hotColor : textColor))
                {
                    SizeF sz = g.MeasureString(k.Label, fnt);
                    g.DrawString(k.Label, fnt, tb, x + (w - sz.Width) / 2, y + (RowH - sz.Height) / 2);
                }

                x += w + KeyGap;
            }
            y += RowH + KeyGap;
        }

        font.Dispose();
        small.Dispose();
    }

    public static GraphicsPath ArrowPath()
    {
        GraphicsPath p = new GraphicsPath();
        p.AddPolygon(new PointF[]
        {
            new PointF(0, 0),
            new PointF(0, 17),
            new PointF(4.4f, 12.6f),
            new PointF(7.2f, 19),
            new PointF(10.6f, 17.4f),
            new PointF(7.9f, 11.2f),
            new PointF(12.5f, 11.2f)
        });
        p.CloseFigure();
        return p;
    }

    public static GraphicsPath Rounded(RectangleF r, float rad)
    {
        GraphicsPath p = new GraphicsPath();
        float d = rad * 2;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

class OverlayForm : Form
{
    const int WS_EX_LAYERED = 0x00080000;
    const int WS_EX_TRANSPARENT = 0x00000020;
    const int WS_EX_TOOLWINDOW = 0x00000080;
    const int WS_EX_NOACTIVATE = 0x08000000;

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int X; public int Y; }
    [StructLayout(LayoutKind.Sequential)]
    struct SIZE { public int cx; public int cy; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BLENDFUNCTION { public byte BlendOp; public byte BlendFlags; public byte SourceConstantAlpha; public byte AlphaFormat; }
    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(int uiAction, int uiParam, ref RECT pvParam, int fWinIni);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")] static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr hWnd, ref POINT p);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

    Bitmap canvas;
    Graphics gfx;
    System.Windows.Forms.Timer timer;
    NotifyIcon tray;
    Rectangle workArea;
    public List<List<KeyDef>> rows;
    public Dictionary<int, double> flash = new Dictionary<int, double>();
    List<TrailDot> trail = new List<TrailDot>();
    Random rnd = new Random(7);

    public double VX = 0;
    public double VY = 0;
    public double Alpha = 0.0;
    public string FocusText = null;
    public long LastCmd { get { return lastCmd; } }
    public double RippleAge = 99;
    public float RippleX = 0;
    public float RippleY = 0;
    public IntPtr LastWindow = IntPtr.Zero;

    long t0 = Environment.TickCount;
    long lastCmd = -99999;
    bool lastVisible = true;
    VisionForm vision;
    int visionTick = 0;

    public OverlayForm()
    {
        Rectangle b = Screen.PrimaryScreen.Bounds;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = b;
        TopMost = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;

        canvas = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb);
        gfx = Graphics.FromImage(canvas);
        gfx.SmoothingMode = SmoothingMode.AntiAlias;
        gfx.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        RECT wa;
        wa.Left = 0; wa.Top = 0; wa.Right = b.Width; wa.Bottom = b.Height;
        SystemParametersInfo(0x0030, 0, ref wa, 0);
        workArea = new Rectangle(wa.Left, wa.Top, wa.Right - wa.Left, wa.Bottom - wa.Top);

        rows = HandPainter.BuildKeyboard();
        VX = b.Width / 2.0;
        VY = b.Height / 2.0;

        timer = new System.Windows.Forms.Timer();
        timer.Interval = 25;
        timer.Tick += Timer_Tick;
        timer.Start();

        Thread pipeThread = new Thread(PipeLoop);
        pipeThread.IsBackground = true;
        pipeThread.Start();

        vision = new VisionForm(this);

        tray = new NotifyIcon();
        tray.Icon = MakeIcon();
        tray.Text = "yanhand · 虚拟键鼠";
        tray.Visible = true;
        try { tray.ShowBalloonTip(3000, "yanhand", "虚拟键鼠已就绪。所有操作会记录在 ops.log；视界面板可从托盘打开。", ToolTipIcon.Info); } catch { }
        ContextMenuStrip trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("显示/隐藏 视界", null, delegate(object s, EventArgs e) { ToggleVision(); });
        trayMenu.Items.Add("退出", null, delegate(object s, EventArgs e) { tray.Visible = false; Application.Exit(); });
        tray.ContextMenuStrip = trayMenu;
        tray.DoubleClick += delegate(object s, EventArgs e) { ToggleVision(); };
    }

    void ToggleVision()
    {
        if (vision.Visible) vision.Hide();
        else { vision.Show(); vision.Visible = true; }
    }

    Icon MakeIcon()
    {
        Bitmap bmp = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (GraphicsPath path = HandPainter.ArrowPath())
            {
                using (Matrix m = new Matrix())
                {
                    m.Scale(1.35f, 1.35f);
                    m.Translate(5, 3);
                    path.Transform(m);
                }
                using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 226, 74, 58)))
                    g.FillPath(b, path);
                using (Pen p = new Pen(Color.White, 1.4f))
                    g.DrawPath(p, path);
            }
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Program.Log("overlay shown");
        CommitEmpty();
        vision.Show();
        vision.Visible = true;
        Program.Log("vision vis=" + vision.Visible + " hwnd=" + vision.Handle + " state=" + vision.WindowState);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
        base.OnFormClosing(e);
    }

    void Timer_Tick(object sender, EventArgs e)
    {
        long now = Environment.TickCount;
        bool active = (now - lastCmd) < 8000;
        Alpha += ((active ? 1.0 : 0.0) - Alpha) * 0.08;

        for (int i = trail.Count - 1; i >= 0; i--)
        {
            trail[i].Age += 0.025;
            if (trail[i].Age > 0.6) trail.RemoveAt(i);
        }
        if (trail.Count > 160) trail.RemoveRange(0, trail.Count - 160);

        List<int> keys = new List<int>(flash.Keys);
        foreach (int k in keys)
        {
            flash[k] -= 0.02;
            if (flash[k] <= 0) flash.Remove(k);
        }

        RippleAge += 0.025;

        visionTick++;
        if (visionTick >= 4)
        {
            visionTick = 0;
            if (vision != null && vision.Visible) vision.Invalidate();
        }

        bool visible = Alpha > 0.01;
        if (!visible && !lastVisible) return;

        gfx.Clear(Color.Transparent);
        if (visible)
        {
            HandPainter.DrawTrail(gfx, trail, Alpha);
            SizeF kb = HandPainter.KeyboardSize(rows);
            HandPainter.DrawKeyboard(gfx, workArea.Right - kb.Width - 16, workArea.Bottom - kb.Height - 12, rows, flash, Alpha);
            HandPainter.DrawRipple(gfx, RippleX, RippleY, RippleAge, Alpha);
            HandPainter.DrawPointer(gfx, (float)VX, (float)VY, Alpha, 0);
        }
        Commit();
        lastVisible = visible;
    }

    void PipeLoop()
    {
        while (true)
        {
            try
            {
                using (NamedPipeServerStream server = new NamedPipeServerStream("yanhand", PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None))
                {
                    server.WaitForConnection();
                    using (StreamReader reader = new StreamReader(server, new UTF8Encoding(false)))
                    using (StreamWriter writer = new StreamWriter(server, new UTF8Encoding(false)))
                    {
                        string line = reader.ReadLine();
                        string reply = "ok";
                        try
                        {
                            reply = HandleCommand(line);
                        }
                        catch (Exception ex)
                        {
                            reply = "err " + ex.Message;
                        }
                        writer.WriteLine(reply);
                        writer.Flush();
                    }
                }
            }
            catch
            {
                Thread.Sleep(200);
            }
        }
    }

    public List<string> logLines = new List<string>();
    long rateWindowStart = 0;
    int rateCount = 0;

    string HandleCommand(string line)
    {
        string reply;
        try { reply = ExecCommand(line); }
        catch (Exception ex) { reply = "err " + ex.Message; }
        lock (logLines)
        {
            string entry = DateTime.Now.ToString("HH:mm:ss") + "  " + (line == null ? "" : line) + "  ->  " + reply;
            logLines.Add(entry);
            if (logLines.Count > 7) logLines.RemoveAt(0);
            Program.AppendOps((line == null ? "" : line) + "  ->  " + reply);
        }
        return reply;
    }

    string ExecCommand(string line)
    {
        if (line == null) return "ok";
        line = line.Trim();
        if (line.Length == 0) return "ok";

        long nowTick = Environment.TickCount;
        if (nowTick - rateWindowStart > 1000)
        {
            rateWindowStart = nowTick;
            rateCount = 0;
        }
        rateCount++;
        if (rateCount > 30) return "err rate-limit（每秒最多 30 条）";

        string[] parts = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        string op = parts[0].ToLowerInvariant();
        lastCmd = Environment.TickCount;

        switch (op)
        {
            case "move":
                if (parts.Length >= 3)
                {
                    double nx = double.Parse(parts[1]);
                    double ny = double.Parse(parts[2]);
                    AddTrail(VX, VY, nx, ny);
                    VX = nx;
                    VY = ny;
                }
                return "ok";
            case "click":
                {
                    if (parts.Length >= 3)
                    {
                        double nx = double.Parse(parts[1]);
                        double ny = double.Parse(parts[2]);
                        AddTrail(VX, VY, nx, ny);
                        VX = nx;
                        VY = ny;
                    }
                    int btn = parts.Length >= 4 ? int.Parse(parts[3]) : 1;
                    string mode = parts.Length >= 5 ? parts[4] : "msg";
                    string r = DoClick((int)VX, (int)VY, btn, mode);
                    RippleX = (float)VX;
                    RippleY = (float)VY;
                    RippleAge = 0;
                    return r;
                }
            case "key":
                {
                    int vk = int.Parse(parts[1]);
                    bool up = parts.Length >= 3 && parts[2] == "up";
                    flash[vk] = 1.0;
                    return PostKey(LastWindow, vk, up);
                }
            case "type":
                {
                    int sp = line.IndexOf(' ');
                    string text = sp < 0 ? "" : line.Substring(sp + 1);
                    foreach (char c in text) flash[char.ToUpperInvariant(c)] = 1.0;
                    return PostText(LastWindow, text);
                }
            case "scroll":
                {
                    int dy = int.Parse(parts[1]);
                    return DoScroll((int)VX, (int)VY, dy);
                }
            case "show":
                return "ok";
            case "read":
                if (FocusText == null) return "err no-content";
                return FocusText;
            case "hide":
                lastCmd = Environment.TickCount - 20000;
                return "ok";
            case "vision":
                if (parts.Length >= 2 && parts[1] == "off") vision.Hide();
                else vision.Show();
                return "ok";
        }
        return "err unknown op";
    }

    void AddTrail(double x1, double y1, double x2, double y2)
    {
        double dx = x2 - x1;
        double dy = y2 - y1;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        int n = (int)(dist / 12.0);
        if (n < 2) n = 2;
        if (n > 40) n = 40;
        for (int i = 1; i <= n; i++)
        {
            double t = (double)i / (n + 1);
            TrailDot d = new TrailDot();
            d.X = (float)(x1 + dx * t + (rnd.NextDouble() - 0.5) * 6);
            d.Y = (float)(y1 + dy * t + (rnd.NextDouble() - 0.5) * 6);
            d.Age = 0.45 * (1 - t) * 0.5;
            d.Size = 2.0f + (float)rnd.NextDouble() * 1.8f;
            trail.Add(d);
        }
    }

    IntPtr FindWindowAt(int x, int y)
    {
        POINT p;
        p.X = x;
        p.Y = y;
        IntPtr h = WindowFromPoint(p);
        if (h != IntPtr.Zero)
        {
            IntPtr root = GetAncestor(h, 2);
            if (root != IntPtr.Zero) h = root;
        }
        return h;
    }

    string DoClick(int x, int y, int btn, string mode)
    {
        IntPtr h = FindWindowAt(x, y);
        if (mode == "real")
        {
            POINT old;
            GetCursorPos(out old);
            SetCursorPos(x, y);
            uint down = 0x0002u;
            uint up = 0x0004u;
            if (btn == 2) { down = 0x0008u; up = 0x0010u; }
            else if (btn == 3) { down = 0x0020u; up = 0x0040u; }
            mouse_event(down, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(25);
            mouse_event(up, 0, 0, 0, UIntPtr.Zero);
            SetCursorPos(old.X, old.Y);
            return "ok";
        }
        if (h == IntPtr.Zero) return "err no-window @" + x + "," + y;
        POINT p;
        p.X = x;
        p.Y = y;
        ScreenToClient(h, ref p);
        IntPtr lp = (IntPtr)((p.Y << 16) | (p.X & 0xFFFF));
        uint downMsg = 0x0201u;
        uint upMsg = 0x0202u;
        if (btn == 2) { downMsg = 0x0207u; upMsg = 0x0208u; }
        else if (btn == 3) { downMsg = 0x0204u; upMsg = 0x0205u; }
        PostMessage(h, 0x0200u, IntPtr.Zero, lp);
        PostMessage(h, downMsg, (IntPtr)1, lp);
        PostMessage(h, upMsg, IntPtr.Zero, lp);
        LastWindow = h;
        return "ok";
    }

    string DoScroll(int x, int y, int dy)
    {
        IntPtr h = FindWindowAt(x, y);
        if (h == IntPtr.Zero) return "err no-window @" + x + "," + y;
        POINT p;
        p.X = x;
        p.Y = y;
        ScreenToClient(h, ref p);
        IntPtr lParam = (IntPtr)((p.Y << 16) | (p.X & 0xFFFF));
        IntPtr wParam = (IntPtr)((dy << 16) & 0xFFFF0000);
        PostMessage(h, 0x020Au, wParam, lParam);
        LastWindow = h;
        return "ok";
    }

    string PostKey(IntPtr hwnd, int vk, bool up)
    {
        if (hwnd == IntPtr.Zero) hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return "err no-target";
        uint msg = up ? 0x0101u : 0x0100u;
        IntPtr lParam = up ? (IntPtr)unchecked((long)0xC0000001) : (IntPtr)1;
        PostMessage(hwnd, msg, (IntPtr)vk, lParam);
        return "ok";
    }

    string PostText(IntPtr hwnd, string text)
    {
        if (hwnd == IntPtr.Zero) hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return "err no-target";
        foreach (char c in text)
        {
            if (c == '\n')
            {
                PostMessage(hwnd, 0x0100u, (IntPtr)0x0D, (IntPtr)1);
                PostMessage(hwnd, 0x0101u, (IntPtr)0x0D, (IntPtr)unchecked((long)0xC0000001));
                continue;
            }
            PostMessage(hwnd, 0x0102u, (IntPtr)c, IntPtr.Zero);
        }
        return "ok";
    }

    void CommitEmpty()
    {
        gfx.Clear(Color.Transparent);
        Commit();
        lastVisible = false;
    }

    void Commit()
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);
        IntPtr hBitmap = IntPtr.Zero;
        IntPtr oldBitmap = IntPtr.Zero;
        try
        {
            hBitmap = canvas.GetHbitmap(Color.FromArgb(0));
            oldBitmap = SelectObject(memDc, hBitmap);

            SIZE size;
            size.cx = canvas.Width;
            size.cy = canvas.Height;
            POINT src;
            src.X = 0;
            src.Y = 0;
            POINT dst;
            dst.X = this.Left;
            dst.Y = this.Top;

            BLENDFUNCTION blend;
            blend.BlendOp = 0;
            blend.BlendFlags = 0;
            blend.SourceConstantAlpha = 255;
            blend.AlphaFormat = 1;

            UpdateLayeredWindow(this.Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, 2);
        }
        finally
        {
            if (oldBitmap != IntPtr.Zero) SelectObject(memDc, oldBitmap);
            if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
            if (memDc != IntPtr.Zero) DeleteDC(memDc);
            if (screenDc != IntPtr.Zero) ReleaseDC(IntPtr.Zero, screenDc);
        }
    }
}

class WinInfo
{
    public IntPtr Hwnd;
    public string Title;
    public string Proc;
    public Rectangle Rect;
    public bool Active;
    public bool TopMost;
    public Color Color;
}

class VisionForm : Form
{
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll")] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(int uiAction, int uiParam, StringBuilder pvParam, int fWinIni);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    OverlayForm host;
    System.Windows.Forms.Timer timer;
    List<WinInfo> windows = new List<WinInfo>();
    Dictionary<uint, string> procCache = new Dictionary<uint, string>();
    Rectangle screenBounds;
    int myPid;
    Bitmap wallpaper;
    Bitmap focusBitmap;
    string focusText;
    IntPtr focusHwnd = IntPtr.Zero;
    List<string> icons = new List<string>();
    Point dragCursor;
    Point dragForm;
    bool dragging;
    bool resizing;
    int resizeMode;
    Point resizeCursor;
    Rectangle resizeRect;

    public VisionForm(OverlayForm h)
    {
        host = h;
        Text = "视界";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Rectangle sb = Screen.PrimaryScreen.Bounds;
        screenBounds = sb;
        Width = (int)(sb.Width * 0.4);
        Height = (int)(sb.Height * 0.4);
        Left = sb.Right - Width;
        Top = sb.Top;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(16, 18, 24);
        TopMost = true;
        myPid = System.Diagnostics.Process.GetCurrentProcess().Id;
        LoadWallpaper();
        LoadDesktopIcons();

        timer = new System.Windows.Forms.Timer();
        timer.Interval = 1200;
        timer.Tick += delegate(object s, EventArgs e)
        {
            if (dragging || resizing) return;
            Scan();
            Invalidate();
        };
        timer.Start();
        Scan();

        MouseDown += delegate(object s, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            resizeMode = HitTest(e.Location);
            if (resizeMode != 0)
            {
                resizing = true;
                resizeCursor = Cursor.Position;
                resizeRect = Bounds;
                return;
            }
            dragging = true;
            dragCursor = Cursor.Position;
            dragForm = Location;
        };
        MouseMove += delegate(object s, MouseEventArgs e)
        {
            if (resizing)
            {
                Point p = Cursor.Position;
                int dx = p.X - resizeCursor.X;
                int dy = p.Y - resizeCursor.Y;
                Rectangle r = resizeRect;
                if ((resizeMode & 1) != 0) { r.X += dx; r.Width -= dx; }
                if ((resizeMode & 2) != 0) { r.Width += dx; }
                if ((resizeMode & 4) != 0) { r.Y += dy; r.Height -= dy; }
                if ((resizeMode & 8) != 0) { r.Height += dy; }
                if (r.Width < 240) r.Width = 240;
                if (r.Height < 160) r.Height = 160;
                Bounds = r;
                Invalidate();
                return;
            }
            if (dragging)
            {
                Point p = Cursor.Position;
                Location = new Point(dragForm.X + p.X - dragCursor.X, dragForm.Y + p.Y - dragCursor.Y);
                return;
            }
            switch (HitTest(e.Location))
            {
                case 1: case 2: Cursor = Cursors.SizeWE; break;
                case 3: case 4: Cursor = Cursors.SizeNS; break;
                case 5: case 8: Cursor = Cursors.SizeNWSE; break;
                case 6: case 7: Cursor = Cursors.SizeNESW; break;
                default: Cursor = Cursors.Default; break;
            }
        };
        MouseUp += delegate(object s, MouseEventArgs e) { dragging = false; resizing = false; Invalidate(); };

        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add("收起", null, delegate(object s, EventArgs e) { Hide(); });
        menu.Items.Add("回右上角", null, delegate(object s, EventArgs e) { Left = screenBounds.Right - Width; Top = screenBounds.Top; });
        ContextMenuStrip = menu;
    }

    int HitTest(Point p)
    {
        const int G = 5;
        int m = 0;
        if (p.X <= G) m |= 1;
        if (p.X >= ClientSize.Width - G) m |= 2;
        if (p.Y <= G) m |= 4;
        if (p.Y >= ClientSize.Height - G) m |= 8;
        return m;
    }

    void LoadWallpaper()
    {
        try
        {
            StringBuilder sb = new StringBuilder(520);
            SystemParametersInfo(0x0073, sb.Capacity, sb, 0);
            string path = sb.ToString();
            if (path.Length > 0 && File.Exists(path))
            {
                wallpaper = new Bitmap(path);
            }
        }
        catch { }
    }

    void LoadDesktopIcons()
    {
        try
        {
            List<string> list = new List<string>();
            HashSet<string> seen = new HashSet<string>();
            string[] dirs = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
            };
            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (string f in Directory.GetFileSystemEntries(dir))
                {
                    string n = Path.GetFileNameWithoutExtension(f);
                    if (n.Length > 0 && !n.StartsWith("~") && seen.Add(n)) list.Add(n);
                }
            }
            icons = list;
        }
        catch { }
    }

    void Scan()
    {
        List<WinInfo> list = new List<WinInfo>();
        IntPtr fg = GetForegroundWindow();
        EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            if (!IsWindowVisible(h)) return true;

            int len = GetWindowTextLength(h);
            string title = "";
            if (len > 0)
            {
                StringBuilder sb = new StringBuilder(len + 1);
                GetWindowText(h, sb, len + 1);
                title = sb.ToString();
            }

            StringBuilder cn = new StringBuilder(256);
            GetClassName(h, cn, 256);
            string cls = cn.ToString();
            if (cls == "Progman" || cls == "WorkerW") return true;

            if (title.IndexOf("text input application", StringComparison.OrdinalIgnoreCase) >= 0) return true;

            int exStyle = GetWindowLong(h, -20);
            if ((exStyle & 0x20) != 0) return true;
            if ((exStyle & 0x08000000) != 0 && cls != "Shell_TrayWnd") return true;

            RECT r;
            GetWindowRect(h, out r);
            if (r.Right - r.Left < 10 || r.Bottom - r.Top < 10) return true;
            if (r.Left <= -30000) return true;

            uint pid;
            GetWindowThreadProcessId(h, out pid);
            if ((int)pid == myPid) return true;

            string proc = ProcName(pid);
            if (cls == "Shell_TrayWnd")
            {
            }
            else if (title.Length == 0)
            {
                return true;
            }

            WinInfo w = new WinInfo();
            w.Hwnd = h;
            w.Title = title;
            w.Proc = proc;
            w.Rect = new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
            w.Active = h == fg;
            w.TopMost = (GetWindowLong(h, -20) & 0x8) != 0;
            w.Color = ColorFor(proc + "|" + cls);
            list.Add(w);
            return true;
        }, IntPtr.Zero);
        windows = list;

        IntPtr fh;
        if (Environment.TickCount - host.LastCmd < 5000)
        {
            POINT vp;
            vp.X = (int)host.VX;
            vp.Y = (int)host.VY;
            fh = WindowFromPoint(vp);
        }
        else
        {
            fh = windows.Count > 0 ? windows[0].Hwnd : IntPtr.Zero;
        }
        if (fh != IntPtr.Zero)
        {
            IntPtr root = GetAncestor(fh, 2);
            if (root != IntPtr.Zero) fh = root;
        }
        RefreshFocus(fh);
    }

    void RefreshFocus(IntPtr hwnd)
    {
        if (hwnd == focusHwnd && (focusText != null || focusBitmap != null)) return;
        if (focusBitmap != null) { focusBitmap.Dispose(); focusBitmap = null; }
        focusText = null;
        focusHwnd = hwnd;
        if (hwnd == IntPtr.Zero) { host.FocusText = null; return; }
        WinInfo w = null;
        foreach (WinInfo wi in windows) if (wi.Hwnd == hwnd) { w = wi; break; }
        if (w == null) { focusHwnd = IntPtr.Zero; host.FocusText = null; return; }
        focusBitmap = CaptureWindow(hwnd, w.Rect);
        IntPtr target = hwnd;
        Thread t = new Thread(delegate() { ReadUia(target); });
        t.IsBackground = true;
        t.Start();
    }

    void ReadUia(IntPtr hwnd)
    {
        string text = null;
        try
        {
            AutomationElement el = AutomationElement.FromHandle(hwnd);
            if (el != null)
            {
                List<string> lines = new List<string>();
                Walk(el, lines, 0, 120);
                if (lines.Count > 0) text = string.Join("\r\n", lines.ToArray());
            }
        }
        catch { }
        if (hwnd != focusHwnd) return;
        if (text != null)
        {
            int lines = 0;
            foreach (char c in text) if (c == '\n') lines++;
            if (lines < 4) text = null;
        }
        focusText = text;
        host.FocusText = text;
    }

    void Walk(AutomationElement el, List<string> lines, int depth, int max)
    {
        if (lines.Count >= max) return;
        try
        {
            AutomationElement.AutomationElementInformation ci = el.Current;
            string name = ci.Name;
            string ctype = ci.ControlType.ProgrammaticName;
            string val = null;
            try
            {
                object vp;
                if (el.TryGetCurrentPattern(ValuePattern.Pattern, out vp))
                {
                    val = ((ValuePattern)vp).Current.Value;
                }
            }
            catch { }
            if (!string.IsNullOrEmpty(name) || !string.IsNullOrEmpty(val))
            {
                string t = ctype.Replace("ControlType.", "");
                string s = new string(' ', Math.Min(depth * 2, 14)) + t + " <" + (name == null ? "" : name) + ">" + (string.IsNullOrEmpty(val) ? "" : " = " + val);
                if (s.Length > 110) s = s.Substring(0, 110);
                lines.Add(s);
            }
            AutomationElementCollection kids = el.FindAll(TreeScope.Children, Condition.TrueCondition);
            foreach (AutomationElement k in kids)
            {
                if (lines.Count >= max) break;
                Walk(k, lines, depth + 1, max);
            }
        }
        catch { }
    }

    Bitmap CaptureWindow(IntPtr hwnd, Rectangle rect)
    {
        if (rect.Width < 8 || rect.Height < 8 || rect.Width > 4096 || rect.Height > 4096) return null;
        try
        {
            Bitmap bmp = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                IntPtr hdc = g.GetHdc();
                bool ok = PrintWindow(hwnd, hdc, 2);
                g.ReleaseHdc(hdc);
                if (!ok) { bmp.Dispose(); return null; }
            }
            return bmp;
        }
        catch { return null; }
    }

    string ProcName(uint pid)
    {
        string n;
        if (procCache.TryGetValue(pid, out n)) return n;
        try
        {
            n = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName;
        }
        catch
        {
            n = "?";
        }
        procCache[pid] = n;
        return n;
    }

    static Color ColorFor(string key)
    {
        int h = 0;
        foreach (char c in key) h = h * 31 + c;
        h = h & 0x7FFFFFFF;
        return FromHsv(h % 360, 0.42, 0.92);
    }

    static Color FromHsv(double h, double s, double v)
    {
        double c = v * s;
        double x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
        double m = v - c;
        double r = 0, gg = 0, b = 0;
        if (h < 60) { r = c; gg = x; }
        else if (h < 120) { r = x; gg = c; }
        else if (h < 180) { gg = c; b = x; }
        else if (h < 240) { gg = x; b = c; }
        else if (h < 300) { r = x; b = c; }
        else { r = c; b = x; }
        return Color.FromArgb(255, (int)((r + m) * 255), (int)((gg + m) * 255), (int)((b + m) * 255));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Color.FromArgb(16, 18, 24));

        if (wallpaper != null)
        {
            float wscale = Math.Max((float)ClientSize.Width / wallpaper.Width, (float)ClientSize.Height / wallpaper.Height);
            int ww = (int)(wallpaper.Width * wscale);
            int wh = (int)(wallpaper.Height * wscale);
            g.DrawImage(wallpaper, (ClientSize.Width - ww) / 2, (ClientSize.Height - wh) / 2, ww, wh);
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(125, 0, 0, 0)))
                g.FillRectangle(dim, ClientRectangle);
        }

        if (icons.Count > 0)
        {
            Font fi = new Font("Microsoft YaHei UI", 7f);
            StringFormat sf2 = new StringFormat();
            sf2.Trimming = StringTrimming.EllipsisCharacter;
            sf2.FormatFlags = StringFormatFlags.NoWrap;
            int rowStep = 50;
            int rows = Math.Max(1, (ClientSize.Height - 16) / rowStep);
            int colW = 58;
            for (int i = 0; i < icons.Count; i++)
            {
                int col = i / rows;
                int row = i % rows;
                float ix = 10 + col * colW;
                float iy = 10 + row * rowStep;
                if (ix > ClientSize.Width - 46) break;
                using (SolidBrush ib = new SolidBrush(Color.FromArgb(170, ColorFor("icon|" + icons[i]))))
                    g.FillRectangle(ib, ix, iy, 20, 20);
                using (Pen ip = new Pen(Color.FromArgb(120, 255, 255, 255), 1f))
                    g.DrawRectangle(ip, ix, iy, 20, 20);
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(215, 235, 240, 248)))
                    g.DrawString(icons[i], fi, tb, new RectangleF(ix - 6, iy + 22, 52, 14), sf2);
            }
            fi.Dispose();
            sf2.Dispose();
        }

        float sx = (float)ClientSize.Width / screenBounds.Width;
        float sy = (float)ClientSize.Height / screenBounds.Height;

        Font f = new Font("Microsoft YaHei UI", 8f);
        StringFormat sf = new StringFormat();
        sf.Trimming = StringTrimming.EllipsisCharacter;
        sf.FormatFlags = StringFormatFlags.NoWrap;

        WinInfo focusWin = null;

        for (int i = windows.Count - 1; i >= 0; i--)
        {
            WinInfo w = windows[i];
            if (w.Hwnd == focusHwnd && (focusText != null || focusBitmap != null))
            {
                focusWin = w;
                continue;
            }
            Rectangle r = new Rectangle(
                (int)(w.Rect.X * sx), (int)(w.Rect.Y * sy),
                Math.Max(4, (int)(w.Rect.Width * sx)), Math.Max(4, (int)(w.Rect.Height * sy)));
            if (r.Right < 0 || r.Bottom < 0 || r.X > ClientSize.Width || r.Y > ClientSize.Height) continue;

            long winArea = (long)w.Rect.Width * w.Rect.Height;
            bool fullscreen = winArea > (long)screenBounds.Width * screenBounds.Height * 90 / 100;
            int alpha = fullscreen ? 34 : (w.Active ? 120 : 90);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, w.Color)))
                g.FillRectangle(fill, r);

            int barH = Math.Min(18, r.Height);
            if (barH >= 11)
            {
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(fullscreen ? 150 : 210, w.Color)))
                    g.FillRectangle(tb, r.X, r.Y, r.Width, barH);
                g.SetClip(r);
                string label = w.Proc + " · " + w.Title;
                using (SolidBrush tx = new SolidBrush(Color.FromArgb(245, 255, 255, 255)))
                    g.DrawString(label, f, tx, new RectangleF(r.X + 3, r.Y + 1, r.Width - 6, barH), sf);
                g.ResetClip();
            }

            using (Pen pen = new Pen(Color.FromArgb(w.Active ? 255 : 200, w.Color), w.Active ? 2f : 1f))
                g.DrawRectangle(pen, r);
        }

        if (focusWin != null)
        {
            Rectangle r = new Rectangle(
                (int)(focusWin.Rect.X * sx), (int)(focusWin.Rect.Y * sy),
                Math.Max(4, (int)(focusWin.Rect.Width * sx)), Math.Max(4, (int)(focusWin.Rect.Height * sy)));

            if (focusText != null)
            {
                using (SolidBrush fb = new SolidBrush(Color.FromArgb(225, 18, 22, 28)))
                    g.FillRectangle(fb, r);
                g.SetClip(r);
                string[] lns = focusText.Split(new string[] { "\r\n" }, StringSplitOptions.None);
                float ty = r.Y + 21;
                int maxLines = Math.Max(0, (r.Height - 26) / 15);
                Font ft = new Font("Consolas", 8f);
                using (SolidBrush tb2 = new SolidBrush(Color.FromArgb(230, 215, 232, 240)))
                {
                    for (int k = 0; k < lns.Length && k < maxLines; k++)
                    {
                        g.DrawString(lns[k], ft, tb2, r.X + 4, ty);
                        ty += 15;
                    }
                }
                ft.Dispose();
                g.ResetClip();
            }
            else if (focusBitmap != null)
            {
                g.DrawImage(focusBitmap, r, new Rectangle(0, 0, focusBitmap.Width, focusBitmap.Height), GraphicsUnit.Pixel);
            }

            int barH = Math.Min(18, r.Height);
            if (barH >= 11)
            {
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(235, focusWin.Color)))
                    g.FillRectangle(tb, r.X, r.Y, r.Width, barH);
                g.SetClip(r);
                string label = focusWin.Proc + " · " + focusWin.Title;
                using (SolidBrush tx = new SolidBrush(Color.FromArgb(255, 255, 255, 255)))
                    g.DrawString(label, f, tx, new RectangleF(r.X + 3, r.Y + 1, r.Width - 6, barH), sf);
                g.ResetClip();
            }

            using (Pen pen = new Pen(Color.FromArgb(255, 120, 220, 205), 2f))
                g.DrawRectangle(pen, r);
        }

        // 状态面板
        int panelH = 46;
        using (SolidBrush pb = new SolidBrush(Color.FromArgb(220, 10, 12, 16)))
            g.FillRectangle(pb, 0, 0, ClientSize.Width, panelH);
        string status = host.Alpha > 0.1 ? "操作中" : "待命";
        Font f2 = new Font("Microsoft YaHei UI", 9f);
        Font f3 = new Font("Microsoft YaHei UI", 7.5f);
        using (SolidBrush sb2 = new SolidBrush(Color.FromArgb(255, 120, 220, 205)))
            g.DrawString(status + " · 认出 " + windows.Count + " 个窗口", f2, sb2, 8, 3);
        List<string> logs;
        lock (host.logLines) { logs = new List<string>(host.logLines); }
        int ly = 22;
        int start2 = Math.Max(0, logs.Count - 2);
        for (int i = start2; i < logs.Count; i++)
        {
            using (SolidBrush lb = new SolidBrush(Color.FromArgb(225, 225, 232, 238)))
                g.DrawString(logs[i], f3, lb, 8, ly);
            ly += 12;
        }
        if (logs.Count == 0)
        {
            using (SolidBrush lb = new SolidBrush(Color.FromArgb(160, 200, 210, 220)))
                g.DrawString("还没有动作", f3, lb, 8, 22);
        }
        f2.Dispose();
        f3.Dispose();

        f.Dispose();
        sf.Dispose();
    }
}
