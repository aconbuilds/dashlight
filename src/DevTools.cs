// Developer commands. Results go to a file because a windowed program has no console:
//   Dashlight.exe --selftest result.txt    checks everything that can be checked without clicking
//   Dashlight.exe --pictures folder        makes the documentation pictures from made-up readings
//   Dashlight.exe --icon app.ico           makes the program icon
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class DevTools
{
    public static int Run(string[] a)
    {
        if (a.Length == 2 && a[0] == "--selftest") return SelfTest(a[1]);
        if (a.Length == 2 && a[0] == "--pictures") { Pictures(a[1]); return 0; }
        if (a.Length == 2 && a[0] == "--icon") { MakeIcon(a[1]); return 0; }
        return 2;
    }

    // ---- self-test ----
    static StringBuilder log; static int failed;
    static void Check(string what, bool ok, string detail) { log.AppendLine((ok ? "PASS  " : "FAIL  ") + what + (detail == "" ? "" : "  [" + detail + "]")); if (!ok) failed++; }
    static void Skip(string what, string why) { log.AppendLine("SKIP  " + what + "  [" + why + "]"); }

    static int SelfTest(string path)
    {
        log = new StringBuilder(); failed = 0;
        string file = Path.Combine(Path.GetTempPath(), "Dashlight-selftest-" + Guid.NewGuid().ToString("N") + ".ini");
        try { TestSettings(file); TestColors(); TestSensors(); TestDrawing(); TestWindow(file); TestHover(file); }
        catch (Exception e) { Check("no crash", false, e.ToString()); }
        finally { File.Delete(file); }
        log.AppendLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        File.WriteAllText(path, log.ToString());
        return failed == 0 ? 0 : 1;
    }

    static void TestSettings(string file)
    {
        Settings s = new Settings { Order = "cpu,ram,vram", Spacing = 33, ShowMax = false, Corner = "Bottom left", Font = "Segoe UI", WarnColor = Color.FromArgb(1, 2, 3) };
        s.Vram.Label = "GPU = mem"; s.Cpu.End = Color.FromArgb(9, 8, 7);
        s.Save(file);
        Check("settings survive saving and loading", Settings.Load(file).ToText() == s.ToText(), "");
        Check("a missing file gives the defaults", Settings.Load(file + ".none").ToText() == new Settings().ToText(), "");
        Settings bad = Settings.FromText("Size = banana\nSpacing = 99999\nOrder = cpu,cpu,xyz\nRam.Start = #12\nGlow\n=\nRam.Label = " + new string('W', 80));
        Check("a damaged file still loads", bad.Size == 100 && bad.Spacing == 60 && bad.Ram.Start == new Settings().Ram.Start && bad.Ram.Label.Length == 12, "");
        Check("a damaged order is repaired", string.Join(",", bad.AllKeys().ToArray()) == "cpu,ram,vram", bad.Order);
        bad.Move("vram", -1); Check("dials can be moved", bad.Order == "cpu,vram,ram", bad.Order);
        bad.Move("cpu", -1); Check("the first dial cannot move further", bad.Order == "cpu,vram,ram", bad.Order);
    }

    static void TestColors()
    {
        int worst = 0; Random r = new Random(7);
        for (int i = 0; i < 2000; i++)
        {
            Color c = Color.FromArgb(r.Next(256), r.Next(256), r.Next(256)); double h, s, v; ColorPicker.ToHsv(c, out h, out s, out v); Color b = ColorPicker.FromHsv(h, s, v);
            worst = Math.Max(worst, Math.Max(Math.Abs(c.R - b.R), Math.Max(Math.Abs(c.G - b.G), Math.Abs(c.B - b.B))));
        }
        Check("the color picker keeps colors exact", worst <= 1, "largest error " + worst);
        string twice = "";
        foreach (string t in Settings.Themes) foreach (string from in Settings.Themes)
        { Settings a = new Settings(), b = new Settings(); a.ApplyTheme(t); b.ApplyTheme(from); b.ApplyTheme(t); if (a.ToText() != b.ToText()) twice += from + ">" + t + " "; }
        Check("a theme looks the same whatever came before it", twice == "", twice);
    }

    static void TestSensors()
    {
        Sensors a = new Sensors(true), b = new Sensors(false);
        Thread.Sleep(1200); a.Read(); b.Read();
        Check("memory is read", a.Ram.Ok && a.Ram.Used > 0.5 && a.Ram.Used < a.Ram.Total, a.Ram.Used.ToString("0.0") + " of " + a.Ram.Total.ToString("0.0"));
        Check("processor is read", a.Cpu.Ok && a.Cpu.Used >= 0 && a.Cpu.Used <= 100, a.Cpu.Used.ToString("0.0"));
        a.FillTop(a.Ram, 6); Check("memory list is filled, largest first", a.Ram.Top.Count == 6 && a.Ram.Top[0].Value >= a.Ram.Top[5].Value, "");
        if (!a.Vram.Ok) Skip("graphics memory", "no graphics card with its own memory");
        else
        {
            Check("graphics memory is read", a.Vram.Used >= 0 && a.Vram.Used <= a.Vram.Total, a.Vram.Used.ToString("0.0") + " of " + a.Vram.Total.ToString("0.0"));
            Check("the AMD/Intel method agrees", b.Vram.Ok && Math.Abs(a.Vram.Used - b.Vram.Used) < 0.6 && Math.Abs(a.Vram.Total - b.Vram.Total) < 0.6, b.Vram.Used.ToString("0.0") + " of " + b.Vram.Total.ToString("0.0"));
            a.FillTop(a.Vram, 12); double sum = 0; foreach (User u in a.Vram.Top) sum += u.Value;
            Check("graphics memory list adds up to the card's total", sum <= a.Vram.Used * 1.3 + 0.5 && sum >= a.Vram.Used * 0.7 - 0.5, sum.ToString("0.0") + " GB listed, " + a.Vram.Used.ToString("0.0") + " in use");
        }
    }

    static void TestDrawing()
    {
        Sensors demo = Sensors.Demo();
        Settings[] looks = { new Settings(), new Settings { Size = 60, Segments = 6, Glow = 0, Shadow = 0, ShowLabels = false, ShowMax = false, Spacing = 0 },
            new Settings { Size = 133, Segments = 60, Thickness = 220, Glow = 250, Shadow = 170, LabelSize = 150, NumberSize = 130, Spacing = 60, LabelGap = 20, SegmentFill = 100, PanelRows = 12 },
            new Settings { ShowLabels = false }, new Settings { ShowMax = false }, new Settings { Font = "No such font" }, new Settings { Font = "Consolas", WarnAt = 10, DangerAt = 20 } };
        looks[2].Vram.Label = "GRAPHICS MEM"; looks[4].Cpu.Label = "";
        int n = 0; string clipped = "";
        foreach (float dpi in new[] { 1f, 1.25f, 2f })
            for (int i = 0; i < looks.Length; i++)
            {
                looks[i].Clamp(); Painter p = new Painter(looks[i], dpi, i % 2 == 1); int look = i;
                foreach (bool bar in new[] { true, false })
                    using (Bitmap b = Paint(bar ? p.BarSize(3) : p.CornerSize(3), delegate(Graphics g) { if (bar) p.DrawBar(g, demo); else p.DrawCorner(g, demo); }))
                    {
                        n++;
                        // Bright pixels on the outer edge would mean something is cut off
                        for (int y = 0; y < b.Height; y++) if (Bright(b.GetPixel(b.Width - 1, y)) || Bright(b.GetPixel(0, y))) { clipped += (bar ? "bar" : "corner") + look + "@" + dpi + " "; break; }
                    }
                foreach (Reading r in demo.All) using (Bitmap b = Paint(p.PanelSize, delegate(Graphics g) { p.DrawPanel(g, r); })) n++;
            }
        Check("every look draws at 100%, 125% and 200% scaling", true, n + " pictures");
        Check("nothing is cut off at the sides", clipped == "", clipped);
        // The number must stand out from the taskbar: dark ink on light, light ink on dark
        foreach (bool light in new[] { false, true })
        {
            Painter p = new Painter(new Settings(), 2, light); float seen = 0, back = light ? 0.93f : 0.11f;
            using (Bitmap b = Paint(p.BarSize(3), delegate(Graphics g) { g.Clear(light ? Color.FromArgb(236, 238, 240) : Color.FromArgb(28, 28, 30)); p.DrawBar(g, demo); }))
                for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) seen = Math.Max(seen, Math.Abs(b.GetPixel(x, y).GetBrightness() - back));
            Check("readable on a " + (light ? "light" : "dark") + " taskbar", seen > 0.6f, seen.ToString("0.00"));
        }
        foreach (string t in Settings.Themes) { Settings s = new Settings(); s.ApplyTheme(t); new Painter(s, 1).BarSize(3); }
    }
    static bool Bright(Color c) { return c.A > 150 && c.GetBrightness() > 0.35f; }

    static Bitmap Paint(Size size, Action<Graphics> draw)
    {
        Bitmap b = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b)) draw(g);
        return b;
    }

    static List<Control> Everything(Control c) { List<Control> l = new List<Control> { c }; foreach (Control k in c.Controls) l.AddRange(Everything(k)); return l; }

    // Moves every slider to both ends and flips every switch, as a user could
    static void TestWindow(string file)
    {
        Monitor m = new Monitor(new Settings { OnTaskbar = false }, file, Sensors.Demo());
        using (SettingsWindow w = new SettingsWindow(m, 1.25f))
        {
            IntPtr made = w.Handle; int sliders = 0, switches = 0, choices = 0, stuck = 0; string silent = "";
            foreach (Control c in Everything(w))
            {
                Slider s = c as Slider; Switch t = c as Switch; Choice o = c as Choice;
                if (o != null && o.Text != "Theme") { choices++; string first = o.Value, before = m.Settings.ToText(); o.Step(1); if (o.Value == first) o.Step(-1); if (m.Settings.ToText() == before) silent += o.AccessibleName + "; "; o.Value = first; }
                if (s != null)
                {
                    sliders++; string before = m.Settings.ToText(); int was = s.Value;
                    s.Value = was == s.Max ? s.Min : s.Max; if (m.Settings.ToText() == before) silent += s.Text + "; ";
                    s.Value = s.Min; s.Value = was; if (s.Value != was) stuck++;
                }
                if (t != null && (string)t.Tag != "system")
                {
                    switches++; string before = m.Settings.ToText(); t.On = !t.On; if (m.Settings.ToText() == before) silent += t.AccessibleName + "; "; t.On = !t.On;
                }
            }
            Check("every slider, switch and list changes a setting", silent == "" && sliders > 20 && choices == 3 && switches >= 9, sliders + " sliders, " + switches + " switches, " + choices + " lists " + silent);
            Slider one = null; foreach (Control c in Everything(w)) if (one == null) one = c as Slider;
            int old = one.Value; one.Typed = "75"; one.Commit(); bool typed = one.Value == 75;
            one.Typed = "banana"; one.Commit(); typed &= one.Value == 75 && one.Typed == "75";
            one.Typed = "99999"; one.Commit(); typed &= one.Value == one.Max; one.Value = old;
            Check("numbers can be typed, and nonsense is put back", typed, "");
            Check("sliders go back to where they were", stuck == 0, "");
            // "Warning" and "Critical" push each other along on purpose, so those two may differ
            string[] now = m.Settings.ToText().Split('\n'), then = new Settings { OnTaskbar = false }.ToText().Split('\n'); string diff = "";
            for (int i = 0; i < now.Length; i++) if (now[i] != then[i] && !now[i].StartsWith("WarnAt") && !now[i].StartsWith("DangerAt")) diff += now[i].Trim() + "; ";
            Check("other settings are left alone", diff == "", diff);
        }
        m.Quit();
    }

    // Walks a pretend pointer over the dials, so the real mouse is never moved
    static void TestHover(string file)
    {
        Point at = new Point(-9999, -9999);
        Monitor m = new Monitor(new Settings(), file, Sensors.Demo()); m.Pointer = delegate { return at; };
        List<string> seen = new List<string>(); bool shown = true, closed = false, ran = false; int step = 0;
        System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 700 };
        t.Tick += delegate
        {
            if (step == 0 && !m.Bar.Visible) { t.Stop(); m.Quit(); return; }
            ran = true;
            if (step >= 1 && step <= 3) { seen.Add(m.PanelFor == null ? "-" : m.PanelFor.Key); shown &= m.Panel.Visible && Screen.PrimaryScreen.Bounds.Contains(m.Panel.Bounds) && !m.Panel.Bounds.IntersectsWith(m.Bar.Bounds); }
            if (step == 4) { closed = !m.Panel.Visible; t.Stop(); m.Quit(); return; }
            step++;
            at = step <= 3 ? new Point((int)(m.Bar.Left + m.Bar.Width / 3f * (step - 0.5f)), m.Bar.Top + m.Bar.Height / 2) : new Point(-9999, -9999);
        };
        t.Start(); Application.Run(m);
        if (!ran) { Skip("hover panels", "no taskbar showing, or something is full screen"); return; }
        Check("each dial opens its own panel", string.Join(",", seen.ToArray()) == "ram,vram,cpu", string.Join(",", seen.ToArray()));
        Check("panels are on screen and clear of the dials", shown, "");
        Check("the panel closes when the pointer leaves", closed, "");
    }

    // ---- documentation pictures ----
    static readonly Color Desk = Color.FromArgb(0x4a, 0x5a, 0x5e);

    static void Pictures(string folder)
    {
        Directory.CreateDirectory(folder);
        const float dpi = 2f; Sensors demo = Sensors.Demo(); Settings look = new Settings();
        Painter p = new Painter(look, dpi); Size bar = p.BarSize(3), panel = p.PanelSize;

        // A taskbar with one panel open
        using (Bitmap b = new Bitmap(1600, 600))
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Desk); Taskbar(g, b.Width, b.Height - 96, 96);
                int x = b.Width - 330 - bar.Width;
                At(g, x, b.Height - 48 - bar.Height / 2, delegate { p.DrawBar(g, demo); });
                At(g, x + bar.Width / 2 - panel.Width / 2, b.Height - 96 - panel.Height - 14, delegate { p.DrawPanel(g, demo.Vram); });
            }
            Keep(b, folder, "taskbar.png");
        }
        // The three states: normal, warning, critical
        Painter big = new Painter(look, 4f); Size bs = big.BarSize(3);
        double[][] states = { new[] { 14.2, 6.8, 37 }, new[] { 27.4, 6.8, 37 }, new[] { 27.4, 15.6, 71 } };
        using (Bitmap b = new Bitmap(bs.Width + 80, 3 * bs.Height + 120))
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(28, 28, 30));
                for (int i = 0; i < 3; i++) { Sensors now = Sensors.Demo(); for (int k = 0; k < 3; k++) { now.All[k].Used = states[i][k]; now.All[k].Shown = now.All[k].Fraction; } At(g, 40, 30 + (bs.Height + 30) * i, delegate { big.DrawBar(g, now); }); }
            }
            Keep(b, folder, "states.png");
        }
        // Hover panels
        using (Bitmap b = new Bitmap(panel.Width * 3 + 120, panel.Height + 60))
        {
            using (Graphics g = Graphics.FromImage(b)) { g.Clear(Desk); int i = 0; foreach (Reading r in demo.All) { Reading one = r; At(g, 30 + (panel.Width + 30) * i++, 30, delegate { p.DrawPanel(g, one); }); } }
            Keep(b, folder, "hover-panels.png");
        }
        // Themes
        using (Bitmap b = new Bitmap(1440, 330)) using (Font f = new Font("Arial", 22, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(28, 28, 30));
                for (int i = 0; i < Settings.Themes.Length; i++)
                {
                    Settings t = new Settings(); t.ApplyTheme(Settings.Themes[i]); Painter tp = new Painter(t, 2.3f); int x = 30 + 480 * (i % 3), y = 24 + 156 * (i / 3);
                    TextRenderer.DrawText(g, Settings.Themes[i], f, new Point(x, y), Ui.TextDark);
                    At(g, x, y + 36, delegate { tp.DrawBar(g, demo); });
                }
            }
            Keep(b, folder, "themes.png");
        }
        // The same dials on a dark and a light taskbar
        using (Bitmap b = new Bitmap(1200, 96))
        {
            using (Graphics g = Graphics.FromImage(b)) for (int i = 0; i < 2; i++)
            {
                using (Brush back = new SolidBrush(i == 0 ? Color.FromArgb(28, 28, 30) : Color.FromArgb(236, 238, 240))) g.FillRectangle(back, 600 * i, 0, 600, 96);
                Painter side = new Painter(look, dpi, i == 1); At(g, 600 * i + (600 - bar.Width) / 2, 48 - bar.Height / 2, delegate { side.DrawBar(g, demo); });
            }
            Keep(b, folder, "light-and-dark.png");
        }
        // On-screen set
        Size cs = p.CornerSize(3);
        using (Bitmap b = new Bitmap(900, cs.Height + 40)) { using (Graphics g = Graphics.FromImage(b)) { g.Clear(Desk); At(g, b.Width - cs.Width - 8, 6, delegate { p.DrawCorner(g, demo); }); } Keep(b, folder, "on-screen.png"); }

        // The Customize window and the color picker
        Monitor m = new Monitor(new Settings { OnTaskbar = false }, Path.Combine(Path.GetTempPath(), "Dashlight-pictures.ini"), demo);
        m.Settings.OnTaskbar = true; // shown as on in the picture without touching the real taskbar
        using (SettingsWindow w = new SettingsWindow(m, dpi) { StartPosition = FormStartPosition.Manual, Location = new Point(-20000, -20000), ShowInTaskbar = false })
        {
            w.Show(); w.ActiveControl = null; Application.DoEvents();
            using (Bitmap b = new Bitmap(w.ClientSize.Width, w.ClientSize.Height)) { using (Graphics g = Graphics.FromImage(b)) g.Clear(w.BackColor); foreach (Control c in w.Controls) c.DrawToBitmap(b, c.Bounds); Keep(b, folder, "customize.png"); }
            using (Form f = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Location = new Point(-20000, -20000), ShowInTaskbar = false })
            using (ColorPicker c = new ColorPicker(dpi, Ui.Active))
            {
                f.ClientSize = c.Size; f.Controls.Add(c); f.Show(); f.ActiveControl = null; Application.DoEvents();
                using (Bitmap b = new Bitmap(c.Width, c.Height)) { c.DrawToBitmap(b, new Rectangle(Point.Empty, c.Size)); Keep(b, folder, "color-picker.png"); }
            }
        }
        m.Quit();
        File.Delete(Path.Combine(Path.GetTempPath(), "Dashlight-pictures.ini"));
    }

    static void Keep(Bitmap b, string folder, string name) { b.Save(Path.Combine(folder, name), ImageFormat.Png); }
    static void At(Graphics g, int x, int y, Action draw) { GraphicsState s = g.Save(); g.TranslateTransform(x, y); draw(); g.Restore(s); }
    static void Taskbar(Graphics g, int w, int y, int h)
    {
        using (Brush b = new SolidBrush(Color.FromArgb(28, 28, 30))) g.FillRectangle(b, 0, y, w, h);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 0; i < 5; i++) using (GraphicsPath p = Painter.Rounded(new RectangleF(w / 2 - 330 + 74 * i, y + h / 2 - 22, 44, 44), 8)) using (Brush b = new SolidBrush(Color.FromArgb(i == 0 ? 80 : 44, 255, 255, 255))) g.FillPath(b, p);
        using (Font f = new Font("Segoe UI", 24, GraphicsUnit.Pixel)) using (Brush b = new SolidBrush(Color.White)) using (StringFormat right = new StringFormat { Alignment = StringAlignment.Far })
        { g.DrawString("10:30 AM", f, b, w - 30, y + 16, right); g.DrawString("1/1/2027", f, b, w - 30, y + 48, right); }
        using (Pen c = new Pen(Color.White, 3)) g.DrawLines(c, new[] { new PointF(w - 270, y + h / 2 + 5), new PointF(w - 260, y + h / 2 - 5), new PointF(w - 250, y + h / 2 + 5) });
    }

    static void MakeIcon(string path)
    {
        int[] sizes = { 16, 24, 32, 48, 64, 128, 256 }; List<byte[]> png = new List<byte[]>();
        foreach (int z in sizes) using (Bitmap b = Painter.Logo(z)) using (MemoryStream m = new MemoryStream()) { b.Save(m, ImageFormat.Png); png.Add(m.ToArray()); }
        using (BinaryWriter w = new BinaryWriter(File.Create(path)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length); int at = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++) { w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(png[i].Length); w.Write(at); at += png[i].Length; }
            foreach (byte[] p in png) w.Write(p);
        }
    }
}
