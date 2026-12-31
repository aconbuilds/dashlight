// The Customize window. Every setting is on one screen, and every change is applied to the real dials straight away.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

class SettingsWindow : Form
{
    const int ColumnWidth = 324, Seam = 2; // design units

    readonly Monitor monitor;
    readonly float s;
    readonly Settings opened;                          // for "Undo changes"
    readonly PreviewBox preview;
    readonly Panel body;
    readonly List<Section>[] columns = { new List<Section>(), new List<Section>(), new List<Section>() };
    readonly List<Action> loaders = new List<Action>(); // copies each setting back into its control
    readonly Timer save = new Timer { Interval = 400 };
    readonly Dictionary<string, Panel> dialRows = new Dictionary<string, Panel>();
    int firstDial;
    bool loading;

    Settings St { get { return monitor.Settings; } }
    int P(float v) { return (int)Math.Round(v * s); }

    public SettingsWindow(Monitor m, float scale)
    {
        monitor = m; s = scale; opened = m.Settings.Copy();
        Ui.Setup(s);
        Text = "Dashlight"; Font = Ui.Font; BackColor = Ui.Darkest; ForeColor = Ui.TextSecondary;
        AutoScaleMode = AutoScaleMode.None; StartPosition = FormStartPosition.CenterScreen; MaximizeBox = false; FormBorderStyle = FormBorderStyle.FixedSingle;
        using (Bitmap b = Painter.Logo(32)) Icon = Icon.FromHandle(b.GetHicon());
        int width = P(ColumnWidth) * 3 + P(Seam) * 2;

        preview = new PreviewBox(m, s) { Bounds = new Rectangle(0, 0, width, P(72)) };
        Controls.Add(preview);
        body = new Panel { AutoScroll = true, BackColor = Ui.Darkest };
        Ui.DarkScrollbars(body);
        Controls.Add(body);

        BuildDials(NewSection(0, "Dials")); BuildText(NewSection(0, "Text"));
        BuildRing(NewSection(1, "Ring")); BuildAlerts(NewSection(1, "Alerts")); BuildGeneral(NewSection(1, "General"));
        BuildTaskbar(NewSection(2, "Taskbar")); BuildScreen(NewSection(2, "Screen")); BuildHover(NewSection(2, "Hover panel"));

        int tall = Arrange(), foot = P(44), room = Screen.PrimaryScreen.WorkingArea.Height - P(40) - preview.Height - foot;
        bool scroll = tall > room;
        body.Bounds = new Rectangle(0, preview.Bottom + P(Seam), width + (scroll ? SystemInformation.VerticalScrollBarWidth : 0), Math.Min(tall, room));
        ClientSize = new Size(body.Width, body.Bottom + P(Seam) + foot);
        preview.Width = ClientSize.Width;
        BuildFooter(ClientSize.Height - foot, foot);

        save.Tick += delegate { save.Stop(); monitor.Save(); };
        FormClosing += delegate { ActiveControl = null; save.Stop(); monitor.Save(); };
        Reload();
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Ui.DarkTitle(this); }
    protected override bool ProcessCmdKey(ref Message m, Keys k) { if (k == Keys.Escape) { Close(); return true; } return base.ProcessCmdKey(ref m, k); }
    public void RefreshPreview() { preview.Invalidate(); }

    // Copies the current settings into every control
    public void Reload()
    {
        loading = true;
        foreach (Action a in loaders) a();
        loading = false;
        preview.Invalidate();
    }

    void Changed()
    {
        if (loading) return;
        monitor.Apply(St);
        preview.Invalidate();
        save.Stop(); save.Start();
    }

    void Use(Settings next) { monitor.Apply(next); Reload(); save.Stop(); save.Start(); }

    // ---- building blocks ----
    Section NewSection(int column, string title)
    {
        Section c = new Section(s, title, P(ColumnWidth));
        c.Resized += delegate { Arrange(); };
        columns[column].Add(c); body.Controls.Add(c);
        return c;
    }

    // Stacks the sections of each column. Returns the height of the tallest.
    int Arrange()
    {
        int tall = 0, top = body.AutoScrollPosition.Y;
        for (int i = 0; i < 3; i++)
        {
            int y = 0;
            foreach (Section c in columns[i]) { c.Location = new Point((P(ColumnWidth) + P(Seam)) * i, y + top); y += c.Height + P(Seam); }
            tall = Math.Max(tall, y - P(Seam));
        }
        return tall;
    }

    void AddSlider(Section to, string text, int min, int max, string unit, Func<int> get, Action<int> set)
    {
        Slider c = to.Add(new Slider(s, text, min, max, unit));
        loaders.Add(delegate { c.Value = get(); });
        c.Changed += delegate { if (!loading) { set(c.Value); Changed(); } };
    }

    Switch AddSwitch(Section to, string text, Func<bool> get, Action<bool> set)
    {
        Switch c = to.Add(new Switch(s, text, false, true));
        loaders.Add(delegate { c.On = get(); });
        c.Changed += delegate { if (!loading) { set(c.On); Changed(); } };
        return c;
    }

    Swatch Wire(Swatch c, Func<Color> get, Action<Color> set)
    {
        loaders.Add(delegate { c.Value = get(); });
        c.Changed += delegate { if (!loading) { set(c.Value); Changed(); } };
        return c;
    }
    void AddColor(Section to, string text, Func<Color> get, Action<Color> set) { Wire(to.Add(new Swatch(s, text, true)), get, set); }

    void AddChoice(Section to, string text, string[] items, Func<string> get, Action<string> set)
    {
        Choice c = to.Add(new Choice(s, text, items));
        loaders.Add(delegate { c.Value = get(); });
        c.Changed += delegate { if (!loading) { set(c.Value); Changed(); } };
    }

    // ---- sections ----
    void BuildDials(Section to)
    {
        Choice theme = to.Add(new Choice(s, "Theme", Settings.Themes));
        loaders.Add(delegate { theme.Value = ThemeName(); });
        theme.Changed += delegate { if (!loading) { St.ApplyTheme(theme.Value); Changed(); Reload(); } };
        foreach (string k in St.AllKeys()) { Panel row = to.Add(new Panel { BackColor = Ui.Primary }); if (firstDial == 0) firstDial = row.Top; dialRows[k] = row; BuildDial(row, k); }
        loaders.Add(delegate { List<string> order = St.AllKeys(); for (int i = 0; i < order.Count; i++) dialRows[order[i]].Top = firstDial + (P(Ui.Row) + P(Ui.Margin)) * i; });
    }

    // The theme that matches the current look, or "Custom"
    string ThemeName()
    {
        foreach (string t in Settings.Themes) { Settings c = St.Copy(); c.ApplyTheme(t); if (c.ToText() == St.ToText()) return t; }
        return "Custom";
    }

    // Tick box, name, two colors, and arrows to change the order
    void BuildDial(Panel row, string k)
    {
        string known = new Settings().Style(k).Label;
        Switch show = new Switch(s, "Show " + known, true, false) { Bounds = new Rectangle(0, 0, P(20), P(24)) };
        loaders.Add(delegate { show.On = St.Style(k).Show; });
        show.Changed += delegate { if (!loading) { St.Style(k).Show = show.On; Changed(); } };
        TextField name = new TextField(s, known + " name", "") { Bounds = new Rectangle(P(24), 0, P(116), P(24)) };
        name.Input.MaxLength = 12;
        loaders.Add(delegate { if (name.Input.Text.Trim() != St.Style(k).Label) name.Input.Text = St.Style(k).Label; });
        name.Input.TextChanged += delegate { if (!loading) { St.Style(k).Label = name.Input.Text; Changed(); } };
        Swatch start = Wire(new Swatch(s, known + " start color", false) { Bounds = new Rectangle(P(148), 0, P(44), P(24)) }, delegate { return St.Style(k).Start; }, delegate(Color c) { St.Style(k).Start = c; });
        Swatch end = Wire(new Swatch(s, known + " end color", false) { Bounds = new Rectangle(P(196), 0, P(44), P(24)) }, delegate { return St.Style(k).End; }, delegate(Color c) { St.Style(k).End = c; });
        ArrowButton up = new ArrowButton(s, "Move " + known + " up", true) { Bounds = new Rectangle(P(252), 0, P(24), P(24)) }, down = new ArrowButton(s, "Move " + known + " down", false) { Bounds = new Rectangle(P(278), 0, P(24), P(24)) };
        up.Click += delegate { St.Move(k, -1); Changed(); Reload(); };
        down.Click += delegate { St.Move(k, 1); Changed(); Reload(); };
        row.Controls.AddRange(new Control[] { show, name, start, end, up, down });
    }

    void BuildText(Section to)
    {
        List<string> fonts = new List<string>();
        using (InstalledFontCollection all = new InstalledFontCollection()) foreach (FontFamily f in all.Families) if (f.Name != "") fonts.Add(f.Name);
        AddChoice(to, "Font", fonts.ToArray(), delegate { return St.Font; }, delegate(string v) { St.Font = v; });
        AddSlider(to, "Number size", 60, 130, "%", delegate { return St.NumberSize; }, delegate(int v) { St.NumberSize = v; });
        AddSlider(to, "Name size", 60, 150, "%", delegate { return St.LabelSize; }, delegate(int v) { St.LabelSize = v; });
        AddSwitch(to, "Show names", delegate { return St.ShowLabels; }, delegate(bool v) { St.ShowLabels = v; });
        AddSwitch(to, "Show maximums", delegate { return St.ShowMax; }, delegate(bool v) { St.ShowMax = v; });
        AddColor(to, "Number color", delegate { return St.NumberColor; }, delegate(Color c) { St.NumberColor = c; });
        AddColor(to, "Maximum color", delegate { return St.MaxColor; }, delegate(Color c) { St.MaxColor = c; });
        AddColor(to, "Name color", delegate { return St.LabelColor; }, delegate(Color c) { St.LabelColor = c; if (St.TintLabels) { St.TintLabels = false; Reload(); } });
        AddSwitch(to, "Match ring color", delegate { return St.TintLabels; }, delegate(bool v) { St.TintLabels = v; });
    }

    void BuildRing(Section to)
    {
        AddSlider(to, "Size", 60, 133, "%", delegate { return St.Size; }, delegate(int v) { St.Size = v; });
        AddSlider(to, "Space between", 0, 60, "", delegate { return St.Spacing; }, delegate(int v) { St.Spacing = v; });
        AddSlider(to, "Space to name", 0, 20, "", delegate { return St.LabelGap; }, delegate(int v) { St.LabelGap = v; });
        AddSlider(to, "Thickness", 30, 220, "%", delegate { return St.Thickness; }, delegate(int v) { St.Thickness = v; });
        AddSlider(to, "Segments", 6, 60, "", delegate { return St.Segments; }, delegate(int v) { St.Segments = v; });
        AddSlider(to, "Segment length", 20, 100, "%", delegate { return St.SegmentFill; }, delegate(int v) { St.SegmentFill = v; });
        AddSlider(to, "Glow", 0, 250, "%", delegate { return St.Glow; }, delegate(int v) { St.Glow = v; });
        AddSlider(to, "Shadow", 0, 170, "%", delegate { return St.Shadow; }, delegate(int v) { St.Shadow = v; });
        AddSlider(to, "Opacity", 20, 100, "%", delegate { return St.Opacity; }, delegate(int v) { St.Opacity = v; });
    }

    void BuildAlerts(Section to)
    {
        AddSwitch(to, "Use alerts", delegate { return St.Alerts; }, delegate(bool v) { St.Alerts = v; });
        AddSlider(to, "Warning above", 10, 99, "%", delegate { return St.WarnAt; }, delegate(int v) { St.WarnAt = v; if (St.DangerAt < v) { St.DangerAt = v; Reload(); } });
        AddColor(to, "Warning color", delegate { return St.WarnColor; }, delegate(Color c) { St.WarnColor = c; });
        AddSlider(to, "Critical above", 10, 100, "%", delegate { return St.DangerAt; }, delegate(int v) { St.DangerAt = v; if (St.WarnAt > v) { St.WarnAt = v; Reload(); } });
        AddColor(to, "Critical color", delegate { return St.DangerColor; }, delegate(Color c) { St.DangerColor = c; });
    }

    void BuildGeneral(Section to)
    {
        AddSlider(to, "Refresh every", 1, 10, "s", delegate { return St.RefreshSeconds; }, delegate(int v) { St.RefreshSeconds = v; });
        AddSwitch(to, "Start with Windows", delegate { return Startup.Enabled; }, delegate(bool v) { Startup.Enabled = v; }).Tag = "system";
    }

    void BuildTaskbar(Section to)
    {
        int across = Math.Min(3000, (int)(Screen.PrimaryScreen.Bounds.Width / s));
        AddSwitch(to, "Show dials", delegate { return St.OnTaskbar; }, delegate(bool v) { St.OnTaskbar = v; }).Tag = "system";
        AddChoice(to, "Measure from", new[] { "Right", "Left" }, delegate { return St.TaskbarSide; }, delegate(string v) { St.TaskbarSide = v; });
        AddSlider(to, "Distance", 0, across, "", delegate { return St.TaskbarOffset; }, delegate(int v) { St.TaskbarOffset = v; });
    }

    void BuildScreen(Section to)
    {
        Rectangle area = Screen.PrimaryScreen.Bounds;
        AddSwitch(to, "Show dials", delegate { return St.OnScreen; }, delegate(bool v) { St.OnScreen = v; }).Tag = "system";
        AddChoice(to, "Corner", Settings.Corners, delegate { return St.Corner; }, delegate(string v) { St.Corner = v; });
        AddSlider(to, "Size", 50, 300, "%", delegate { return St.CornerSize; }, delegate(int v) { St.CornerSize = v; });
        AddSlider(to, "From the side", 0, Math.Min(2000, (int)(area.Width / s)), "", delegate { return St.CornerX; }, delegate(int v) { St.CornerX = v; });
        AddSlider(to, "From the edge", 0, Math.Min(2000, (int)(area.Height / s)), "", delegate { return St.CornerY; }, delegate(int v) { St.CornerY = v; });
        AddSwitch(to, "Stay on top", delegate { return St.KeepOnTop; }, delegate(bool v) { St.KeepOnTop = v; });
        AddSwitch(to, "Over full screen", delegate { return St.OverFullScreen; }, delegate(bool v) { St.OverFullScreen = v; });
    }

    void BuildHover(Section to)
    {
        AddSwitch(to, "Show on hover", delegate { return St.HoverPanel; }, delegate(bool v) { St.HoverPanel = v; });
        AddSlider(to, "Delay", 0, 2000, "ms", delegate { return St.HoverDelay; }, delegate(int v) { St.HoverDelay = v; });
        AddSlider(to, "Programs listed", 3, 12, "", delegate { return St.PanelRows; }, delegate(int v) { St.PanelRows = v; });
        AddSlider(to, "Opacity", 40, 100, "%", delegate { return St.PanelOpacity; }, delegate(int v) { St.PanelOpacity = v; });
    }

    PushButton AddButton(Panel to, string text, int x, int w) { PushButton b = new PushButton(s, text) { Bounds = new Rectangle(x, P(8), P(w), P(28)), BackColor = Ui.Darker }; to.Controls.Add(b); return b; }

    void BuildFooter(int y, int h)
    {
        Panel foot = new Panel { BackColor = Ui.Darker, Bounds = new Rectangle(0, y, ClientSize.Width, h) };
        Controls.Add(foot);
        PushButton import = AddButton(foot, "Import", P(10), 72), export = AddButton(foot, "Export", P(88), 72), reset = AddButton(foot, "Reset", P(166), 72);
        PushButton done = AddButton(foot, "Done", ClientSize.Width - P(82), 72), undo = AddButton(foot, "Undo changes", ClientSize.Width - P(198), 110);
        foot.Controls.Add(new Label { Text = "Dashlight " + Program.Version + "   |   Interface design: PCUI by PlayCanvas", ForeColor = Ui.TextDark, TextAlign = ContentAlignment.MiddleCenter, AutoSize = false, Bounds = new Rectangle(P(244), 0, ClientSize.Width - P(244 + 204), h) });
        done.Click += delegate { Close(); };
        undo.Click += delegate { Use(opened.Copy()); };
        reset.Click += delegate { if (MessageBox.Show(this, "Go back to the original look and position?\n\nUndo changes will still bring back what you had when you opened this window.", Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK) Use(new Settings()); };
        export.Click += delegate
        {
            using (SaveFileDialog d = new SaveFileDialog { Filter = "Dashlight settings (*.ini)|*.ini", FileName = "my-dashlight.ini" })
                if (d.ShowDialog(this) == DialogResult.OK && !St.Save(d.FileName)) MessageBox.Show(this, "That file could not be saved. Try another folder.", Text);
        };
        import.Click += delegate
        {
            using (OpenFileDialog d = new OpenFileDialog { Filter = "Dashlight settings (*.ini)|*.ini" })
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    try { Use(Settings.FromText(File.ReadAllText(d.FileName))); }
                    catch (IOException) { MessageBox.Show(this, "That file could not be opened.", Text); }
                    catch (UnauthorizedAccessException) { MessageBox.Show(this, "That file could not be opened.", Text); }
                }
        };
    }
}
