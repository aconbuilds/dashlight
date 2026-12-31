// Controls for the Customize window.
//
// Their design is ported from PCUI, the user interface library of the PlayCanvas Editor:
//   https://github.com/playcanvas/pcui   Copyright (c) 2011-2026 PlayCanvas Ltd.   MIT License
// The colors, sizes and control shapes follow PCUI's stylesheets. The code is written for Windows Forms.
// See THIRD_PARTY_NOTICES.md for the license.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Ui
{
    // PCUI's default ("green") theme
    public static readonly Color Darkest = Color.FromArgb(0x20, 0x29, 0x2b), Darker = Color.FromArgb(0x29, 0x35, 0x38), Dark = Color.FromArgb(0x2c, 0x39, 0x3c), Primary = Color.FromArgb(0x36, 0x43, 0x46),
        TextDarkest = Color.FromArgb(0x5b, 0x70, 0x73), TextDark = Color.FromArgb(0x9b, 0xa1, 0xa3), TextSecondary = Color.FromArgb(0xb1, 0xb8, 0xba), TextPrimary = Color.White,
        Active = Color.FromArgb(0xff, 0x66, 0x00), On = Color.FromArgb(0x77, 0xff, 0x77);
    public const int Row = 24, Margin = 6, Header = 32, LabelWidth = 112; // design units
    public static Font Font, Bold, Mono, Small;

    public static void Setup(float s)
    {
        if (Font != null) return;
        Font = new Font("Arial", 12 * s, GraphicsUnit.Pixel);
        Bold = new Font("Arial", 12 * s, FontStyle.Bold, GraphicsUnit.Pixel);
        Mono = new Font("Consolas", 12 * s, GraphicsUnit.Pixel);
        Small = new Font("Arial", 10 * s, FontStyle.Bold, GraphicsUnit.Pixel);
    }

    public static void Text(Graphics g, string t, Font f, Rectangle r, Color c, TextFormatFlags where)
    {
        TextRenderer.DrawText(g, t, f, r, c, where | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string ids);
    public static void DarkScrollbars(Control c) { c.HandleCreated += delegate { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); }; }
    public static void DarkTitle(Form f) { int on = 1; Native.DwmSetWindowAttribute(f.Handle, 20, ref on, 4); }
}

// Shared behavior: a label on the left, smooth painting, keyboard focus, and PCUI's orange halo on hover and focus
abstract class Field : Control
{
    protected readonly float S;
    protected readonly int Label;     // width kept for the label, in pixels
    protected bool Over;
    protected Field(float scale, string text, bool label)
    {
        S = scale; Text = text; AccessibleName = text; Font = Ui.Font; BackColor = Ui.Primary; ForeColor = Ui.TextSecondary; TabStop = true;
        Label = label ? P(Ui.LabelWidth + Ui.Margin) : 0;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
    }
    protected int P(float v) { return (int)Math.Round(v * S); }
    protected virtual bool Lit { get { return Over || ContainsFocus; } }
    void Refresh(object o, EventArgs e) { Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { Over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { Over = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnter(EventArgs e) { Invalidate(); base.OnEnter(e); }
    protected override void OnLeave(EventArgs e) { Invalidate(); base.OnLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (CanSelect) Focus(); base.OnMouseDown(e); }

    protected void Box(Graphics g, Rectangle r, Color fill, Color edge, bool halo)
    {
        using (Brush b = new SolidBrush(edge)) g.FillRectangle(b, r);
        int t = Math.Max(1, P(1));
        using (Brush b = new SolidBrush(fill)) g.FillRectangle(b, Rectangle.Inflate(r, -t, -t));
        if (halo) using (Pen p = new Pen(Painter.Mix(edge, Ui.Active, 0.6), t) { Alignment = PenAlignment.Inset }) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
    }
    protected abstract void Draw(Graphics g);
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Label > 0) Ui.Text(e.Graphics, Text, Font, new Rectangle(0, 0, Label - P(Ui.Margin), Height), Ui.TextSecondary, TextFormatFlags.Left);
        Draw(e.Graphics);
    }
}

// A text box with PCUI's flat frame
class TextField : Field
{
    public readonly TextBox Input = new TextBox { BorderStyle = BorderStyle.None };
    readonly string hint;          // small text at the right end, such as a unit
    public TextField(float s, string name, string hint) : base(s, "", false)
    {
        AccessibleName = name; this.hint = hint; TabStop = false; SetStyle(ControlStyles.Selectable, false);
        Input.Font = Ui.Mono; Input.AccessibleName = name;
        Input.GotFocus += delegate { Tone(); }; Input.LostFocus += delegate { Tone(); };
        Input.MouseEnter += delegate { Over = true; Tone(); }; Input.MouseLeave += delegate { Over = false; Tone(); };
        Controls.Add(Input); Tone();
    }
    void Tone()
    {
        Input.BackColor = Input.Focused ? Ui.Darkest : Over ? Ui.Darker : Ui.Dark;
        Input.ForeColor = Input.Focused || Over ? Ui.TextPrimary : Ui.TextSecondary;
        Invalidate();
    }
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int right = hint == "" ? P(6) : P(6) + TextRenderer.MeasureText(hint, Ui.Small, Size.Empty, TextFormatFlags.NoPadding).Width + P(3);
        Input.SetBounds(P(6), (Height - Input.Height) / 2, Math.Max(4, Width - P(6) - right), Input.Height);
    }
    protected override void OnClick(EventArgs e) { Input.Focus(); base.OnClick(e); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Tone(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Tone(); }
    protected override void Draw(Graphics g)
    {
        Box(g, ClientRectangle, Input.BackColor, Ui.Darker, Input.Focused || Over);
        if (hint != "") Ui.Text(g, hint, Ui.Small, new Rectangle(0, 0, Width - P(6), Height), Ui.TextDark, TextFormatFlags.Right);
    }
}

// Bar with a square handle, and the number beside it. Drag, type, or use the arrow keys in the number.
class Slider : Field
{
    public readonly int Min, Max;
    readonly TextField number;
    int value; bool drag, showing;
    public event Action Changed;

    public Slider(float s, string text, int min, int max, string unit) : base(s, text, true)
    {
        Min = min; Max = max; value = min; AccessibleRole = AccessibleRole.Slider; TabStop = false; SetStyle(ControlStyles.Selectable, false);
        number = new TextField(s, text, unit);
        number.Input.LostFocus += delegate { Commit(); };
        number.Input.KeyDown += delegate(object o, KeyEventArgs e)
        {
            int big = Math.Max(1, (Max - Min) / 10), by = e.KeyCode == Keys.Up ? 1 : e.KeyCode == Keys.Down ? -1 : e.KeyCode == Keys.PageUp ? big : e.KeyCode == Keys.PageDown ? -big : 0;
            if (by != 0) { Commit(); Value += by; e.Handled = true; }
            if (e.KeyCode == Keys.Enter) { Commit(); number.Input.SelectAll(); e.Handled = e.SuppressKeyPress = true; }
        };
        Controls.Add(number); ShowNumber();
    }

    public int Value
    {
        get { return value; }
        set { int v = Math.Max(Min, Math.Min(Max, value)); if (v == this.value) return; this.value = v; ShowNumber(); Invalidate(); if (Changed != null) Changed(); }
    }
    void ShowNumber() { showing = true; number.Input.Text = value.ToString(CultureInfo.InvariantCulture); showing = false; }
    // Anything that is not a number is put back
    public void Commit() { int v; if (!showing && int.TryParse(number.Input.Text.Trim(), out v)) Value = v; ShowNumber(); }
    public string Typed { get { return number.Input.Text; } set { number.Input.Text = value; } }

    protected override void OnLayout(LayoutEventArgs e) { base.OnLayout(e); if (number != null) number.SetBounds(Width - P(62), 0, P(62), Height); }
    int Start { get { return Label + P(4); } }
    int Track { get { return Math.Max(1, Width - P(62) - P(Ui.Margin) - Start - P(4)); } }
    void To(int x) { Value = Min + (int)Math.Round((x - Start) / (double)Track * (Max - Min)); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left && e.X >= Start - P(8) && e.X <= Start + Track + P(8)) { drag = true; To(e.X); Invalidate(); } }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Cursor = e.X >= Start - P(8) ? Cursors.SizeWE : Cursors.Default; if (drag) To(e.X); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); drag = false; Invalidate(); }

    protected override void Draw(Graphics g)
    {
        int bar = P(6), x = Start + (int)((value - Min) / (float)(Max - Min) * Track);
        Box(g, new Rectangle(Start - P(4), (Height - bar) / 2, Track + P(8), bar), drag ? Ui.Darkest : Ui.Dark, drag ? Ui.Darkest : Ui.Darker, false);
        Box(g, new Rectangle(x - P(4), (Height - P(16)) / 2, P(8), P(16)), drag || Over ? Ui.TextPrimary : Ui.TextDark, Ui.Darkest, false);
    }
}

// On/off. The toggle shape is for switching something on, the tick box for including something.
class Switch : Field
{
    readonly bool tick;
    bool on;
    public event Action Changed;
    public Switch(float s, string text, bool tick, bool label) : base(s, label ? text : "", label) { this.tick = tick; AccessibleName = text; AccessibleRole = AccessibleRole.CheckButton; Cursor = Cursors.Hand; }
    public bool On { get { return on; } set { if (on == value) return; on = value; AccessibleDescription = on ? "On" : "Off"; Invalidate(); if (Changed != null) Changed(); } }
    protected override void OnClick(EventArgs e) { On = !On; base.OnClick(e); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { On = !On; e.Handled = true; } base.OnKeyDown(e); }
    protected override void Draw(Graphics g)
    {
        if (tick)
        {
            Rectangle b = new Rectangle(Label, (Height - P(14)) / 2, P(14), P(14));
            Box(g, b, on ? Ui.TextSecondary : Ui.Dark, on ? Ui.TextSecondary : Ui.Darker, Lit);
            if (!on) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Ui.Darkest, 2 * S)) g.DrawLines(p, new[] { new PointF(b.X + 3 * S, b.Y + 7 * S), new PointF(b.X + 6 * S, b.Y + 10 * S), new PointF(b.X + 11 * S, b.Y + 4 * S) });
            return;
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF r = new RectangleF(Label + 0.5f, (Height - P(16)) / 2f, P(30), P(16));
        using (GraphicsPath p = Painter.Rounded(r, 8 * S)) using (Brush b = new SolidBrush(Lit ? Ui.Darkest : Ui.Dark)) using (Pen edge = new Pen(Lit ? Painter.Mix(Ui.Darkest, Ui.Active, 0.6) : Ui.Darker, S)) { g.FillPath(b, p); g.DrawPath(edge, p); }
        float d = 10 * S;
        using (Brush b = new SolidBrush(on ? Lit ? Ui.On : Painter.Mix(Ui.TextDarkest, Ui.On, 0.65) : Ui.TextDarkest)) g.FillEllipse(b, on ? r.Right - d - 3 * S : r.X + 3 * S, r.Y + 3 * S, d, d);
    }
}

class PushButton : Field
{
    public PushButton(float s, string text) : base(s, text, false) { Font = Ui.Bold; AccessibleRole = AccessibleRole.PushButton; Cursor = Cursors.Hand; }
    bool down;
    protected override void OnMouseDown(MouseEventArgs e) { down = true; base.OnMouseDown(e); Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; base.OnMouseUp(e); Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { e.Handled = true; OnClick(EventArgs.Empty); } base.OnKeyDown(e); }
    protected override void Draw(Graphics g)
    {
        Box(g, ClientRectangle, down ? Ui.Darkest : Ui.Dark, Ui.Darkest, Lit && !down);
        Ui.Text(g, Text, Font, ClientRectangle, Lit ? Ui.TextPrimary : Ui.TextSecondary, TextFormatFlags.HorizontalCenter);
    }
}

// Moves a dial up or down
class ArrowButton : PushButton
{
    readonly bool up;
    public ArrowButton(float s, string name, bool up) : base(s, "") { this.up = up; AccessibleName = name; }
    protected override void Draw(Graphics g)
    {
        base.Draw(g);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float x = Width / 2f, y = Height / 2f, d = 3.5f * S, k = up ? 1 : -1;
        using (Brush b = new SolidBrush(Lit ? Ui.TextPrimary : Ui.TextSecondary)) g.FillPolygon(b, new[] { new PointF(x - d, y + d * 0.6f * k), new PointF(x + d, y + d * 0.6f * k), new PointF(x, y - d * 0.7f * k) });
    }
}

class Choice : Field
{
    readonly List<string> items;
    string value = ""; DateTime closed; bool open;
    public event Action Changed;
    public Choice(float s, string text, IEnumerable<string> list) : base(s, text, true) { items = new List<string>(list); AccessibleRole = AccessibleRole.ComboBox; Cursor = Cursors.Hand; }
    public string Value { get { return value; } set { if (this.value == value) return; this.value = value; AccessibleDescription = value; Invalidate(); if (Changed != null) Changed(); } }
    public void Step(int by) { if (items.Count > 0) Value = items[Math.Max(0, Math.Min(items.Count - 1, items.IndexOf(value) + by))]; }

    protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Up) Step(-1); else if (e.KeyCode == Keys.Down) Step(1);
        else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { e.Handled = true; Open(); }
        base.OnKeyDown(e);
    }
    protected override void OnClick(EventArgs e) { Open(); base.OnClick(e); }

    void Open()
    {
        if ((DateTime.Now - closed).TotalMilliseconds < 250) return; // this click just closed it
        int w = Width - Label;
        ListBox list = new ListBox { BorderStyle = BorderStyle.None, BackColor = Ui.Darker, ForeColor = Ui.TextSecondary, Font = Ui.Mono, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = P(22), IntegralHeight = false, Size = new Size(w, P(22) * Math.Min(12, items.Count)) };
        list.Items.AddRange(items.ToArray());
        list.DrawItem += delegate(object o, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool on = (e.State & DrawItemState.Selected) != 0;
            using (Brush b = new SolidBrush(on ? Ui.Darkest : Ui.Darker)) e.Graphics.FillRectangle(b, e.Bounds);
            Rectangle r = e.Bounds; r.X += P(8); r.Width -= P(8);
            Ui.Text(e.Graphics, items[e.Index], Ui.Mono, r, on || items[e.Index] == value ? Ui.TextPrimary : Ui.TextSecondary, TextFormatFlags.Left);
        };
        list.SelectedIndex = items.IndexOf(value);
        Ui.DarkScrollbars(list);
        ToolStripDropDown drop = Popup.Around(list);
        Action take = delegate { if (list.SelectedIndex >= 0) Value = items[list.SelectedIndex]; drop.Close(); };
        list.MouseMove += delegate(object o, MouseEventArgs e) { int i = list.IndexFromPoint(e.Location); if (i >= 0 && i != list.SelectedIndex) list.SelectedIndex = i; };
        list.MouseClick += delegate { take(); };
        list.KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { e.Handled = true; take(); } };
        drop.Closed += delegate { closed = DateTime.Now; open = false; Invalidate(); BeginInvoke((Action)drop.Dispose); };
        open = true; Invalidate();
        drop.Show(this, new Point(Label, Height));
        list.Focus();
    }

    protected override void Draw(Graphics g)
    {
        Rectangle r = new Rectangle(Label, 0, Width - Label, Height);
        Box(g, r, open || Lit ? Ui.Darkest : Ui.Dark, Ui.Darker, Lit || open);
        Ui.Text(g, value, Ui.Mono, new Rectangle(r.X + P(8), 0, r.Width - P(30), Height), Lit || open ? Ui.TextPrimary : Ui.TextSecondary, TextFormatFlags.Left);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float x = r.Right - P(13), y = Height / 2f, d = 3.5f * S;
        using (Brush b = new SolidBrush(Lit || open ? Ui.TextPrimary : Ui.TextDarkest)) g.FillPolygon(b, new[] { new PointF(x - d, y - d * 0.5f), new PointF(x + d, y - d * 0.5f), new PointF(x, y + d * 0.7f) });
    }
}

static class Popup
{
    public static ToolStripDropDown Around(Control c)
    {
        ToolStripDropDown d = new ToolStripDropDown { Padding = new Padding(1), BackColor = Ui.Darkest, DropShadowEnabled = true };
        d.Items.Add(new ToolStripControlHost(c) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = c.Size });
        return d;
    }
}

// A block of color with a dark corner. Click it for the color picker.
class Swatch : Field
{
    Color color; DateTime closed;
    public event Action Changed;
    public Swatch(float s, string text, bool label) : base(s, label ? text : "", label) { AccessibleName = text; AccessibleRole = AccessibleRole.PushButton; Cursor = Cursors.Hand; }
    public Color Value { get { return color; } set { if (color.ToArgb() == value.ToArgb()) return; color = value; AccessibleDescription = "#" + Settings.Hex(value); Invalidate(); if (Changed != null) Changed(); } }
    protected override void OnClick(EventArgs e) { Pick(); base.OnClick(e); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { e.Handled = true; Pick(); } base.OnKeyDown(e); }
    void Pick()
    {
        if ((DateTime.Now - closed).TotalMilliseconds < 250) return;
        ColorPicker p = new ColorPicker(S, color);
        ToolStripDropDown drop = Popup.Around(p);
        p.Changed += delegate { Value = p.Value; };
        drop.Closed += delegate { closed = DateTime.Now; Invalidate(); BeginInvoke((Action)drop.Dispose); };
        drop.Show(this, new Point(Label, Height + P(2)));
        p.Focus();
    }
    protected override void Draw(Graphics g)
    {
        Rectangle r = new Rectangle(Label, 0, Math.Min(P(44), Width - Label), Height);
        Box(g, r, color, color, Lit);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float c = 11 * S;
        using (Brush b = new SolidBrush(Lit ? Ui.Darkest : Ui.Darker)) g.FillPolygon(b, new[] { new PointF(r.Right, r.Bottom - c), new PointF(r.Right, r.Bottom), new PointF(r.Right - c, r.Bottom) });
    }
}

// Square for shade, strip for hue, and boxes for exact values
class ColorPicker : Control
{
    readonly float s; readonly TextField[] boxes = new TextField[4];
    double hue, sat, val; Color color; int drag; bool filling;
    public event Action Changed;
    int P(float v) { return (int)Math.Round(v * s); }
    Rectangle Shade { get { return new Rectangle(P(8), P(8), P(146), P(146)); } }
    Rectangle Hue { get { return new Rectangle(P(162), P(8), P(14), P(146)); } }

    public ColorPicker(float scale, Color start)
    {
        s = scale; Size = new Size(P(290), P(162)); BackColor = Ui.Primary; DoubleBuffered = true; AccessibleName = "Color picker";
        string[] names = { "Red", "Green", "Blue", "Hex" }, hints = { "R", "G", "B", "HEX" };
        for (int i = 0; i < 4; i++)
        {
            TextField t = new TextField(s, names[i], hints[i]) { Bounds = new Rectangle(P(186), P(8 + 32 * i), P(96), P(24)) };
            t.Input.TextChanged += delegate { if (!filling) FromBoxes(t == boxes[3]); };
            boxes[i] = t; Controls.Add(t);
        }
        color = start; ToHsv(start, out hue, out sat, out val); Fill(null);
    }
    public Color Value { get { return color; } }

    void Fill(TextField typing)
    {
        filling = true;
        string[] v = { color.R.ToString(), color.G.ToString(), color.B.ToString(), Settings.Hex(color) };
        for (int i = 0; i < 4; i++) if (boxes[i] != typing) boxes[i].Input.Text = v[i];
        filling = false;
    }
    void FromBoxes(bool hex)
    {
        Color c; int n; TextField typing = null;
        foreach (TextField t in boxes) if (t.Input.Focused) typing = t;
        if (hex)
        {
            string h = boxes[3].Input.Text.Trim().TrimStart('#');
            if (h.Length != 6 || !int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n)) return;
            c = Settings.Hex(h);
        }
        else
        {
            int[] v = new int[3];
            for (int i = 0; i < 3; i++) if (!int.TryParse(boxes[i].Input.Text, out v[i]) || v[i] < 0 || v[i] > 255) return;
            c = Color.FromArgb(v[0], v[1], v[2]);
        }
        color = c; double h2; ToHsv(c, out h2, out sat, out val); if (sat > 0) hue = h2;
        Fill(typing); Invalidate(); if (Changed != null) Changed();
    }

    protected override void OnMouseDown(MouseEventArgs e) { Focus(); drag = Shade.Contains(e.Location) ? 1 : Rectangle.Inflate(Hue, P(3), 0).Contains(e.Location) ? 2 : 0; Drag(e); base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { Drag(e); Cursor = drag > 0 || Shade.Contains(e.Location) || Hue.Contains(e.Location) ? Cursors.Cross : Cursors.Default; base.OnMouseMove(e); }
    protected override void OnMouseUp(MouseEventArgs e) { drag = 0; base.OnMouseUp(e); }
    void Drag(MouseEventArgs e)
    {
        if (drag == 0) return;
        if (drag == 1) { sat = In((e.X - Shade.X) / (double)Shade.Width); val = 1 - In((e.Y - Shade.Y) / (double)Shade.Height); }
        else hue = In((e.Y - Hue.Y) / (double)Hue.Height) * 359.99;
        color = FromHsv(hue, sat, val); Fill(null); Invalidate(); if (Changed != null) Changed();
    }
    static double In(double v) { return Math.Max(0, Math.Min(1, v)); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Rectangle a = Shade, h = Hue, big = Rectangle.Inflate(a, 1, 1);
        using (Brush b = new SolidBrush(FromHsv(hue, 1, 1))) g.FillRectangle(b, a);
        using (Brush b = new LinearGradientBrush(big, Color.White, Color.FromArgb(0, 255, 255, 255), 0f)) g.FillRectangle(b, a);
        using (Brush b = new LinearGradientBrush(big, Color.FromArgb(0, 0, 0, 0), Color.Black, 90f)) g.FillRectangle(b, a);
        for (int y = 0; y < h.Height; y++) using (Pen p = new Pen(FromHsv(y * 359.99 / h.Height, 1, 1))) g.DrawLine(p, h.X, h.Y + y, h.Right - 1, h.Y + y);
        g.DrawRectangle(Pens.Black, a.X, a.Y, a.Width - 1, a.Height - 1); g.DrawRectangle(Pens.Black, h.X, h.Y, h.Width - 1, h.Height - 1);
        Mark(g, new Rectangle(a.X + (int)(sat * a.Width) - P(6), a.Y + (int)((1 - val) * a.Height) - P(6), P(12), P(12)));
        Mark(g, new Rectangle(h.X - P(3), h.Y + (int)(hue / 360 * h.Height) - P(2), h.Width + P(6), P(5)));
    }
    static void Mark(Graphics g, Rectangle r) { g.DrawRectangle(Pens.White, r); r.Inflate(-1, -1); g.DrawRectangle(Pens.Black, r); }

    public static Color FromHsv(double h, double s, double v)
    {
        double c = v * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = v - c, r = 0, g = 0, b = 0;
        switch ((int)(h / 60)) { case 0: r = c; g = x; break; case 1: r = x; g = c; break; case 2: g = c; b = x; break; case 3: g = x; b = c; break; case 4: r = x; b = c; break; default: r = c; b = x; break; }
        return Color.FromArgb((int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
    }
    public static void ToHsv(Color c, out double h, out double s, out double v)
    {
        double max = Math.Max(c.R, Math.Max(c.G, c.B)), min = Math.Min(c.R, Math.Min(c.G, c.B));
        h = c.GetHue(); s = max == 0 ? 0 : (max - min) / max; v = max / 255;
    }
}

// A collapsible panel. Click its header to fold it away.
class Section : Control
{
    class Head : Field
    {
        readonly Section owner;
        public Head(float s, string text, Section o) : base(s, text, false) { owner = o; Font = Ui.Bold; BackColor = Ui.Darker; Cursor = Cursors.Hand; AccessibleRole = AccessibleRole.PushButton; }
        protected override void OnClick(EventArgs e) { owner.Toggle(); base.OnClick(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { e.Handled = true; owner.Toggle(); } base.OnKeyDown(e); }
        protected override void Draw(Graphics g)
        {
            g.Clear(Ui.Darker); g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = P(15), y = Height / 2f, d = 4 * S;
            PointF[] mark = owner.Folded ? new[] { new PointF(x - d * 0.6f, y - d), new PointF(x - d * 0.6f, y + d), new PointF(x + d * 0.8f, y) } : new[] { new PointF(x - d, y - d * 0.6f), new PointF(x + d, y - d * 0.6f), new PointF(x, y + d * 0.8f) };
            using (Brush b = new SolidBrush(Lit ? Ui.TextPrimary : Ui.Active)) g.FillPolygon(b, mark);
            Ui.Text(g, Text, Font, new Rectangle(P(28), 0, Width - P(30), Height), Ui.TextPrimary, TextFormatFlags.Left);
        }
    }

    readonly float s; readonly Head head; int next;
    public bool Folded { get; private set; }
    public event Action Resized;
    int P(float v) { return (int)Math.Round(v * s); }

    public Section(float scale, string title, int width)
    {
        s = scale; Text = title; AccessibleName = title; BackColor = Ui.Primary; TabStop = false; Width = width;
        head = new Head(s, title, this) { Bounds = new Rectangle(0, 0, width, P(Ui.Header)) };
        Controls.Add(head); next = P(Ui.Header) + P(8); Height = next;
    }
    // Adds one row under the last
    public T Add<T>(T row) where T : Control
    {
        row.SetBounds(P(10), next, Width - P(20), P(Ui.Row)); Controls.Add(row);
        next += P(Ui.Row + Ui.Margin); Height = next + P(4);
        return row;
    }
    public void Toggle() { Folded = !Folded; Height = Folded ? P(Ui.Header) : next + P(4); foreach (Control c in Controls) if (c != head) c.Visible = !Folded; head.Invalidate(); if (Resized != null) Resized(); }
}

// The dials as they look right now, over a dark and a light taskbar
class PreviewBox : Control
{
    readonly Monitor monitor; readonly float dpi;
    public PreviewBox(Monitor m, float dpiScale) { monitor = m; dpi = dpiScale; DoubleBuffered = true; ResizeRedraw = true; AccessibleName = "Live preview"; }
    protected override void OnPaint(PaintEventArgs e)
    {
        Settings st = monitor.Settings;
        int half = Width / 2, dials = st.VisibleKeys().Count;
        Size size = new Painter(st, dpi).BarSize(dials);
        for (int i = 0; i < 2; i++)
        {
            Painter painter = new Painter(st, dpi, i == 1);
            Rectangle r = new Rectangle(half * i, 0, i == 0 ? half : Width - half, Height);
            using (Brush b = new SolidBrush(i == 0 ? Color.FromArgb(28, 28, 30) : Color.FromArgb(236, 238, 240))) e.Graphics.FillRectangle(b, r);
            if (dials == 0) { Ui.Text(e.Graphics, "All dials are hidden", Ui.Font, r, i == 0 ? Ui.TextDark : Ui.TextDarkest, TextFormatFlags.HorizontalCenter); continue; }
            using (Bitmap bmp = new Bitmap(size.Width, size.Height))
            using (System.Drawing.Imaging.ImageAttributes fade = new System.Drawing.Imaging.ImageAttributes())
            {
                using (Graphics g = Graphics.FromImage(bmp)) painter.DrawBar(g, monitor.Sensors);
                fade.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = st.Opacity / 100f });
                float fit = Math.Min(1f, (half - 20 * dpi) / size.Width); // very wide spacing is scaled to fit
                int w = (int)(size.Width * fit), h = (int)(size.Height * fit);
                e.Graphics.DrawImage(bmp, new Rectangle(r.X + (r.Width - w) / 2, (Height - h) / 2, w, h), 0, 0, size.Width, size.Height, GraphicsUnit.Pixel, fade);
            }
        }
    }
}
