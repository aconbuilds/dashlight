// Runs everything: places the dials, refreshes them, opens hover panels, and owns the tray icon.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

class Monitor : ApplicationContext
{
    public Settings Settings { get; private set; }
    public readonly Sensors Sensors;
    public readonly string SettingsPath;
    public const string BarTitle = "Dashlight taskbar gauges";
    public readonly Overlay Bar = new Overlay(BarTitle), Corner = new Overlay("Dashlight (screen)"), Panel = new Overlay("Dashlight (details)");
    public Func<Point> Pointer = delegate { return Cursor.Position; }; // replaced by the self-test
    public Reading PanelFor { get; private set; }

    readonly float dpi;
    readonly Timer clock = new Timer { Interval = 1000 }, glide = new Timer { Interval = 45 }, hover = new Timer { Interval = 100 };
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Stopwatch hoverFor = new Stopwatch();
    readonly Native.WinEvent onForeground; // kept in a field so it is not garbage collected
    Painter painter, barPainter;           // the taskbar can be light while the rest is not
    bool lightTaskbar;
    Reading hoverOver;
    SettingsWindow window;
    Icon trayIcon;
    int seconds;

    public Monitor(Settings settings, string settingsPath, Sensors sensors)
    {
        Sensors = sensors; SettingsPath = settingsPath;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;
        Bar.SettingsAsked += OpenSettings;
        IntPtr ready = Bar.Handle; // creates the window now, so it can be asked for settings even while hidden
        BuildTray();
        Apply(settings);
        clock.Tick += delegate { OnSecond(); };
        glide.Tick += delegate { Glide(); };
        hover.Tick += delegate { OnHover(); };
        clock.Start(); glide.Start(); hover.Start();
        // Clicking the taskbar raises it, so go straight back on top of it
        onForeground = delegate { if (Bar.Visible) PlaceBar(); };
        Native.SetWinEventHook(3, 3, IntPtr.Zero, onForeground, 0, 0, 0);
    }

    // Uses new settings straight away. The settings window calls this on every change.
    public void Apply(Settings s)
    {
        s.Clamp();
        Settings = s;
        painter = new Painter(s, dpi);
        lightTaskbar = LightTaskbar();
        barPainter = new Painter(s, dpi, lightTaskbar);
        int dials = s.VisibleKeys().Count;
        Bar.Size = painter.BarSize(dials);
        Corner.Size = painter.CornerSize(dials);
        Panel.Size = painter.PanelSize;
        Corner.KeepOnTop = s.KeepOnTop;
        ClosePanel();
        UpdateTrayIcon();
        ShowOrHide();
        Redraw();
    }

    public void Save() { Settings.Save(SettingsPath); }

    static bool LightTaskbar()
    {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            return k != null && k.GetValue("SystemUsesLightTheme") is int && (int)k.GetValue("SystemUsesLightTheme") == 1;
    }

    // ---- showing, hiding and placing ----
    void OnSecond()
    {
        if (LightTaskbar() != lightTaskbar) Apply(Settings); // Windows switched between light and dark
        ShowOrHide();
        bool settingsOpen = window != null && window.Visible;
        if (!Bar.Visible && !Corner.Visible && !settingsOpen) return; // nothing to see, so nothing to measure
        if (++seconds % Settings.RefreshSeconds != 0) return;
        Sensors.Read();
        if (PanelFor != null) { Sensors.FillTop(PanelFor, Settings.PanelRows); DrawPanel(); }
        glide.Start();
    }

    void ShowOrHide()
    {
        bool full = FullScreenInFront(), any = Settings.VisibleKeys().Count > 0;
        Show(Bar, any && Settings.OnTaskbar && !full && PlaceBar());
        bool corner = any && Settings.OnScreen && (Settings.OverFullScreen || !full);
        if (corner) PlaceCorner();
        Show(Corner, corner);
    }

    void Show(Overlay o, bool on)
    {
        if (o.Visible == on) return;
        o.Visible = on;
        if (on) Redraw();
    }

    // Next to the tray icons, or from the left edge. False when there is no taskbar showing.
    bool PlaceBar()
    {
        IntPtr t = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
        Native.Rect r, n;
        if (t == IntPtr.Zero || !Native.IsWindowVisible(t) || !Native.GetWindowRect(t, out r)) return false;
        if (r.T >= Screen.PrimaryScreen.Bounds.Bottom - 8) return false; // auto-hidden
        int off = (int)(Settings.TaskbarOffset * dpi), x;
        if (Settings.TaskbarSide == "Left") x = r.L + off;
        else
        {
            IntPtr icons = Native.FindWindowEx(t, IntPtr.Zero, "TrayNotifyWnd", null);
            x = (icons != IntPtr.Zero && Native.GetWindowRect(icons, out n) ? n.L : r.R - (int)(300 * dpi)) - Bar.Width - off;
        }
        Bar.MoveTo(Math.Max(r.L, Math.Min(x, r.R - Bar.Width)), r.T + (r.B - r.T - Bar.Height) / 2);
        return true;
    }

    void PlaceCorner()
    {
        Rectangle a = Screen.PrimaryScreen.WorkingArea;
        int dx = (int)(Settings.CornerX * dpi), dy = (int)(Settings.CornerY * dpi);
        int x = Settings.Corner.EndsWith("left") ? a.Left + dx : a.Right - Corner.Width - dx;
        int y = Settings.Corner.StartsWith("Bottom") ? a.Bottom - Corner.Height - dy : a.Top + dy;
        Corner.MoveTo(x, y);
    }

    static bool FullScreenInFront()
    {
        IntPtr h = Native.GetForegroundWindow();
        if (h == IntPtr.Zero) return false;
        StringBuilder c = new StringBuilder(128);
        Native.GetClassName(h, c, 128);
        string n = c.ToString();
        if (n == "Progman" || n == "WorkerW" || n == "Shell_TrayWnd" || n == "XamlExplorerHostIslandWindow"
            || n == "Windows.UI.Core.CoreWindow" || n == "ForegroundStaging") return false; // parts of Windows itself
        Native.Rect r;
        if (!Native.GetWindowRect(h, out r)) return false;
        Rectangle b = Screen.PrimaryScreen.Bounds;
        return r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom;
    }

    // ---- drawing ----
    void Redraw()
    {
        if (Bar.Visible) Bar.Draw(delegate(Graphics g) { barPainter.DrawBar(g, Sensors); }, Settings.Opacity);
        if (Corner.Visible) Corner.Draw(delegate(Graphics g) { painter.DrawCorner(g, Sensors); }, Settings.Opacity);
        if (window != null && window.Visible) window.RefreshPreview();
    }

    void DrawPanel() { Reading r = PanelFor; if (r != null) Panel.Draw(delegate(Graphics g) { painter.DrawPanel(g, r); }, Settings.PanelOpacity); }

    // Glides the rings to new values, then stops so an idle PC costs nothing
    void Glide()
    {
        bool moving = false;
        foreach (Reading r in Sensors.All)
        {
            double d = r.Fraction - r.Shown;
            if (Math.Abs(d) > 0.006) { r.Shown += d * 0.35; moving = true; } else r.Shown = r.Fraction;
        }
        Redraw();
        if (!moving) glide.Stop();
    }

    // ---- hover panel ----
    // The dials let clicks through, so they get no mouse events; look at the pointer instead
    void OnHover()
    {
        Rectangle dial;
        Reading over = Settings.HoverPanel ? DialAt(Pointer(), out dial) : DialAt(new Point(int.MinValue, 0), out dial);
        if (over != hoverOver) { hoverOver = over; hoverFor.Reset(); hoverFor.Start(); }
        if (over == null) { ClosePanel(); return; }
        // Short pause before the first panel, so passing over the taskbar does not flash it
        if (over == PanelFor || (PanelFor == null && hoverFor.ElapsedMilliseconds < Settings.HoverDelay)) return;
        PanelFor = over;
        Sensors.FillTop(over, Settings.PanelRows);
        Rectangle b = Screen.PrimaryScreen.Bounds;
        int gap = (int)(8 * dpi), x, y;
        if (Bar.Visible && dial.Top >= Bar.Top - gap && dial.Bottom <= Bar.Bottom + gap && dial.Width <= Bar.Width && Bar.Bounds.IntersectsWith(dial))
        {
            x = dial.Left + dial.Width / 2 - Panel.Width / 2;
            y = Bar.Top > b.Height / 2 ? dial.Top - Panel.Height - gap : dial.Bottom + gap;
        }
        else
        {
            x = Corner.Left > b.Width / 2 ? dial.Left - Panel.Width - gap : dial.Right + gap;
            y = dial.Top;
        }
        Panel.MoveTo(Math.Max(b.Left + gap, Math.Min(x, b.Right - Panel.Width - gap)), Math.Max(b.Top + gap, Math.Min(y, b.Bottom - Panel.Height - gap)));
        DrawPanel();
        Panel.Visible = true;
        DrawPanel();
    }

    Reading DialAt(Point p, out Rectangle dial)
    {
        dial = Rectangle.Empty;
        List<string> keys = Settings.VisibleKeys();
        for (int i = 0; i < keys.Count; i++)
        {
            if (Bar.Visible)
            {
                float w = Bar.Width / (float)keys.Count; int more = (int)(6 * dpi);
                dial = new Rectangle((int)(Bar.Left + w * i), Bar.Top - more, (int)w, Bar.Height + 2 * more);
                if (dial.Contains(p)) return Sensors.ByKey(keys[i]);
            }
            if (Corner.Visible)
            {
                float h = Corner.Height / (float)keys.Count;
                dial = new Rectangle(Corner.Left, (int)(Corner.Top + h * i), Corner.Width, (int)h);
                if (dial.Contains(p)) return Sensors.ByKey(keys[i]);
            }
        }
        return null;
    }

    void ClosePanel() { if (PanelFor == null) return; PanelFor = null; Panel.Visible = false; }

    // ---- tray icon ----
    void BuildTray()
    {
        ContextMenuStrip m = new ContextMenuStrip();
        ToolStripMenuItem customize = new ToolStripMenuItem("Customize\u2026", null, delegate { OpenSettings(); });
        customize.Font = new Font(customize.Font, FontStyle.Bold);
        ToolStripMenuItem bar = new ToolStripMenuItem("Show on taskbar"), screen = new ToolStripMenuItem("Show on screen"), auto = new ToolStripMenuItem("Start with Windows");
        bar.Click += delegate { Settings.OnTaskbar = !Settings.OnTaskbar; Changed(); };
        screen.Click += delegate { Settings.OnScreen = !Settings.OnScreen; Changed(); };
        auto.Click += delegate { Startup.Enabled = !Startup.Enabled; Changed(); };
        m.Opening += delegate { bar.Checked = Settings.OnTaskbar; screen.Checked = Settings.OnScreen; auto.Checked = Startup.Enabled; };
        m.Items.AddRange(new ToolStripItem[] { customize, new ToolStripSeparator(), bar, screen, auto, new ToolStripSeparator(), new ToolStripMenuItem("Exit", null, delegate { Quit(); }) });
        tray.Text = "Dashlight"; tray.ContextMenuStrip = m;
        tray.DoubleClick += delegate { OpenSettings(); };
    }

    void Changed() { Apply(Settings); Save(); if (window != null) window.Reload(); }

    void UpdateTrayIcon()
    {
        IntPtr handle;
        using (Bitmap b = Painter.Logo((int)(16 * dpi))) handle = b.GetHicon();
        Icon old = trayIcon;
        trayIcon = Icon.FromHandle(handle);
        tray.Icon = trayIcon;
        if (old != null) { IntPtr h = old.Handle; old.Dispose(); Native.DestroyIcon(h); }
    }

    public void ShowTray() { tray.Visible = true; }

    public void OpenSettings()
    {
        if (window == null || window.IsDisposed) window = new SettingsWindow(this, dpi);
        window.Show();
        if (window.WindowState == FormWindowState.Minimized) window.WindowState = FormWindowState.Normal;
        window.Activate();
    }

    public void Quit()
    {
        clock.Stop(); glide.Stop(); hover.Stop();
        tray.Visible = false; tray.Dispose();
        if (window != null) window.Close();
        Bar.Close(); Corner.Close(); Panel.Close();
        ExitThread();
    }
}
