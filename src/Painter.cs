// Draws the dials and the hover panel from the current settings.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

class Painter
{
    const float StartAngle = 135f, SweepAngle = 270f;
    const float BarScale = 0.75f;               // default taskbar size, relative to the on-screen set
    const float PanelWidth = 270, PanelRow = 27;
    readonly Settings st;
    readonly float dpi;                         // 1.0 at 100% display scaling
    readonly bool light;                        // drawing on a light background
    readonly FontFamily numbers, labels;
    readonly FontStyle numberStyle, labelStyle;
    readonly float textWidth;                   // widest name or maximum beside a ring

    public Painter(Settings settings, float dpiScale) : this(settings, dpiScale, false) { }
    public Painter(Settings settings, float dpiScale, bool lightBackground)
    {
        st = settings; dpi = dpiScale; light = lightBackground;
        labels = Family(st.Font) ?? Family("Segoe UI") ?? FontFamily.GenericSansSerif;
        labelStyle = StyleOf(labels, FontStyle.Regular);
        numbers = Family(labels.Name + " SemiBold");
        numberStyle = numbers != null ? StyleOf(numbers, FontStyle.Regular) : StyleOf(labels, FontStyle.Bold);
        if (numbers == null) numbers = labels;
        float widest = 0;
        if (st.ShowLabels) foreach (string k in st.VisibleKeys()) widest = Math.Max(widest, Measure(st.Style(k).Label, labels, labelStyle, 12f * st.LabelSize / 100));
        if (st.ShowMax) widest = Math.Max(widest, Measure("000", labels, labelStyle, 10.7f * st.LabelSize / 100));
        textWidth = widest;
    }

    // ---- sizes, in screen pixels ----
    float BarUnit { get { return dpi * BarScale * st.Size / 100; } }
    float CornerUnit { get { return dpi * st.CornerSize / 100; } }
    float BarCell { get { return 24 + (textWidth > 0 ? 19 + st.LabelGap + textWidth : 22) + st.Spacing; } }
    float CornerCellW { get { return Math.Max(66, (st.ShowLabels ? textWidth : 0) + 12); } }
    float CornerTop { get { return st.ShowLabels ? 22 + 13 * st.LabelSize / 100f : 23; } }
    float CornerCellH { get { return CornerTop + 24 + st.Spacing; } }

    public Size BarSize(int dials) { return Pixels(BarCell * dials * BarUnit, 48 * BarUnit, dials); }
    public Size CornerSize(int dials) { return Pixels(CornerCellW * CornerUnit, CornerCellH * dials * CornerUnit, dials); }
    public Size PanelSize { get { return Pixels(PanelWidth * dpi, PanelHeight * dpi, 1); } }
    float PanelHeight { get { return 32 + 10 + PanelRow * st.PanelRows; } }
    static Size Pixels(float w, float h, int dials) { return dials == 0 ? new Size(1, 1) : new Size((int)Math.Ceiling(w), (int)Math.Ceiling(h)); }

    // ---- the two layouts ----
    public void DrawBar(Graphics g, Sensors sensors)
    {
        Smooth(g);
        List<string> keys = st.VisibleKeys();
        for (int i = 0; i < keys.Count; i++) Dial(g, sensors.ByKey(keys[i]), BarUnit, BarCell * i + 24, 24, true);
    }

    public void DrawCorner(Graphics g, Sensors sensors)
    {
        Smooth(g);
        List<string> keys = st.VisibleKeys();
        for (int i = 0; i < keys.Count; i++) Dial(g, sensors.ByKey(keys[i]), CornerUnit, CornerCellW / 2, CornerCellH * i + CornerTop, false);
    }

    // u: pixels per design unit. cx, cy: ring center in design units. beside: name and maximum go to the right of the ring.
    void Dial(Graphics g, Reading r, float u, float cx, float cy, bool beside)
    {
        DialStyle style = st.Style(r.Key);
        double p = r.Shown;
        Color from = Ink(style.Start), to = Ink(style.End);
        bool alert = st.Alerts && p * 100 >= st.WarnAt;
        if (alert) from = to = Ink(p * 100 >= st.DangerAt ? st.DangerColor : st.WarnColor);
        cx *= u; cy *= u;
        float rad = 17 * u;
        RectangleF ring = new RectangleF(cx - rad, cy - rad, rad * 2, rad * 2);

        // Soft shadow that fades to nothing, so the dial reads on bright backgrounds too
        if (st.Shadow > 0)
            using (GraphicsPath disc = new GraphicsPath())
            {
                float dr = 22 * u;
                disc.AddEllipse(cx - dr, cy - dr, dr * 2, dr * 2);
                using (PathGradientBrush b = new PathGradientBrush(disc))
                {
                    ColorBlend cb = new ColorBlend();
                    cb.Positions = new float[] { 0f, 0.22f, 0.5f, 1f };
                    cb.Colors = new Color[] { Dark(0), Dark(120 * st.Shadow / 100), Dark(135 * st.Shadow / 100), Dark(150 * st.Shadow / 100) };
                    b.InterpolationColors = cb;
                    g.FillPath(b, disc);
                }
            }

        // Glow under the lit part
        float lit = (float)(SweepAngle * p), thick = st.Thickness / 100f;
        if (lit > 1 && st.Glow > 0)
        {
            float[] widths = { 8, 6, 4.4f };
            int[] alphas = { 20, 34, 52 };
            for (int i = 0; i < widths.Length; i++)
                using (Pen glow = new Pen(Color.FromArgb(Math.Min(255, alphas[i] * st.Glow / 100), Mix(from, to, 0.5)), widths[i] * thick * u))
                { glow.StartCap = glow.EndCap = LineCap.Round; g.DrawArc(glow, ring, StartAngle, lit); }
        }

        // The ring: one solid arc, or segments when they are shorter than full length or blend between two colors
        Color empty = light ? Color.FromArgb(60, 40, 54, 58) : Color.FromArgb(76, 177, 190, 194);
        if (st.SegmentFill == 100)
            using (Pen off = new Pen(empty, 2.8f * thick * u)) g.DrawArc(off, ring, StartAngle, SweepAngle);
        if (st.SegmentFill == 100 && from.ToArgb() == to.ToArgb())
        {
            if (lit > 0.5f) using (Pen pen = new Pen(from, 3.1f * thick * u)) g.DrawArc(pen, ring, StartAngle, lit);
        }
        else
        {
            int n = st.Segments;
            float step = SweepAngle / n, len = step * st.SegmentFill / 100f;
            double head = p * n;
            for (int i = 0; i < n; i++)
            {
                double on = Math.Max(0, Math.Min(1, head - i));
                Color c = Mix(from, to, i / (double)(n - 1));
                if (st.Glow > 0 && on > 0 && head - i <= 1.0) c = Mix(c, Color.White, 0.65); // bright leading edge
                if (st.SegmentFill < 100) using (Pen off = new Pen(empty, 2.8f * thick * u)) g.DrawArc(off, ring, StartAngle + step * i, len);
                // Full-length segments overlap a little so no seams show
                if (on > 0) using (Pen pen = new Pen(Color.FromArgb((int)(255 * Math.Max(0.35, on)), c), 3.1f * thick * u)) g.DrawArc(pen, ring, StartAngle + step * i, st.SegmentFill == 100 ? (float)Math.Min(lit - step * i, len + 0.6) : len);
            }
        }

        // Amount in the middle, shrunk if needed so it never touches the ring
        string used = r.Ok ? r.Used.ToString(r.Percent || r.Used >= 99.95 ? "0" : "0.0") : "--";
        float size = 13 * u * st.NumberSize / 100, room = 25 * u, wide = Measure(used, numbers, numberStyle, size);
        if (wide > room) size *= room / wide;
        Text(g, used, numbers, numberStyle, size, cx - Measure(used, numbers, numberStyle, size) / 2, cy, Ink(st.NumberColor));

        Color tint = alert ? from : st.TintLabels ? Mix(from, light ? Color.Black : Color.White, light ? 0.25 : 0.45) : Ink(st.LabelColor);
        float k = st.LabelSize / 100f * u;
        bool max = st.ShowMax && r.Ok;
        string total = r.Percent ? "%" : r.Total.ToString("0");
        if (beside)
        {
            float x = cx + (19 + st.LabelGap) * u;
            // A line on its own is centered beside the ring
            if (st.ShowLabels) Text(g, style.Label, labels, labelStyle, 12f * k, x, cy - (max ? 7 * k : 0), tint);
            if (max) Text(g, total, labels, labelStyle, 10.7f * k, x, cy + (st.ShowLabels ? 8 * k : 0), Ink(st.MaxColor));
        }
        else
        {
            if (st.ShowLabels) Text(g, style.Label, labels, labelStyle, 10.5f * k, cx - Measure(style.Label, labels, labelStyle, 10.5f * k) / 2, cy - 22 * u - 5 * k, tint);
            if (max) Text(g, total, labels, labelStyle, 9f * k, cx + 14 * u, cy + 19 * u, Ink(st.MaxColor));
        }
    }

    // ---- hover panel ----
    static string Amount(Reading r, double v)
    {
        return r.Percent ? v.ToString("0.0") + "%" : v >= 1 ? v.ToString("0.0") + " GB" : (v * 1024).ToString("0") + " MB";
    }

    // Styled after a PCUI panel: a dark header, tight rows and flat progress bars
    public void DrawPanel(Graphics g, Reading r)
    {
        float s = dpi, w = PanelWidth * s, h = PanelHeight * s, pad = 10 * s, head = 32 * s;
        g.SmoothingMode = SmoothingMode.None;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (Brush edge = new SolidBrush(Ui.Darkest)) g.FillRectangle(edge, 0, 0, w, h);
        float e = Math.Max(1, (float)Math.Round(s));
        using (Brush back = new SolidBrush(Ui.Primary)) g.FillRectangle(back, e, e, w - 2 * e, h - 2 * e);
        using (Brush top = new SolidBrush(Ui.Darker)) g.FillRectangle(top, e, e, w - 2 * e, head - e);
        bool alert = st.Alerts && r.Fraction * 100 >= st.WarnAt;
        Color bar = alert ? (r.Fraction * 100 >= st.DangerAt ? st.DangerColor : st.WarnColor) : Ui.Active;
        using (Font bold = new Font("Arial", 12 * s, FontStyle.Bold, GraphicsUnit.Pixel))
        using (Font plain = new Font("Arial", 12 * s, GraphicsUnit.Pixel))
        using (Font mono = new Font("Consolas", 12 * s, GraphicsUnit.Pixel))
        using (Brush white = new SolidBrush(Ui.TextPrimary))
        using (Brush quiet = new SolidBrush(Ui.TextSecondary))
        using (StringFormat left = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
        using (StringFormat right = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Far })
        {
            string use = !r.Ok ? "no reading" : r.Percent ? r.Used.ToString("0") + "%"
                : r.Used.ToString("0.0") + " / " + r.Total.ToString("0") + " GB  " + (100 * r.Fraction).ToString("0") + "%";
            g.DrawString(r.Title, bold, white, new RectangleF(pad, 0, w - 2 * pad, head), left);
            using (Brush lit = new SolidBrush(alert ? bar : Ui.TextPrimary)) g.DrawString(use, mono, lit, new RectangleF(pad, 0, w - 2 * pad, head), right);
            if (r.Top.Count == 0) { g.DrawString(r.Percent ? "Nothing is using it right now" : "No program details available", plain, quiet, new RectangleF(pad, head, w - 2 * pad, 32 * s), left); return; }
            double most = r.Top[0].Value;
            for (int i = 0; i < r.Top.Count && i < st.PanelRows; i++)
            {
                User who = r.Top[i];
                float y = head + (6 + PanelRow * i) * s, vw = 66 * s;
                g.DrawString(who.Name, plain, quiet, new RectangleF(pad, y, w - 2 * pad - vw, 18 * s), left);
                g.DrawString(Amount(r, who.Value), mono, white, new RectangleF(w - pad - vw, y, vw, 18 * s), right);
                float by = (float)Math.Round(y + 19 * s), bh = (float)Math.Round(3 * s), full = w - 2 * pad;
                using (Brush track = new SolidBrush(Ui.Darkest)) g.FillRectangle(track, pad, by, full, bh);
                using (Brush fill = new SolidBrush(bar)) g.FillRectangle(fill, pad, by, Math.Max(2 * s, (float)(who.Value / most) * full), bh);
            }
        }
    }

    // ---- icon: a small gauge ----
    public static Bitmap Logo(int size)
    {
        Bitmap b = new Bitmap(size, size);
        using (Graphics g = Graphics.FromImage(b))
        {
            Smooth(g);
            using (GraphicsPath p = Rounded(new RectangleF(0, 0, size, size), size * 0.14f)) using (Brush back = new SolidBrush(Ui.Darker)) g.FillPath(back, p);
            float thick = size * 0.14f, inset = size * 0.24f;
            RectangleF ring = new RectangleF(inset, inset + size * 0.03f, size - 2 * inset, size - 2 * inset);
            using (Pen white = new Pen(Color.FromArgb(230, 235, 236), thick)) g.DrawArc(white, ring, StartAngle, 178);
            using (Pen lamp = new Pen(Ui.Active, thick)) g.DrawArc(lamp, ring, StartAngle + 196, 74);
        }
        return b;
    }

    // ---- helpers ----
    static void Smooth(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; }
    // What sits behind the dials to keep them readable: dark normally, white on a light taskbar
    Color Dark(int alpha) { return light ? Color.FromArgb(Math.Min(255, alpha), 255, 255, 255) : Color.FromArgb(Math.Min(255, alpha), 4, 8, 18); }

    // On a light taskbar, white and gray swap places and colors get a little deeper
    Color Ink(Color c)
    {
        if (!light) return c;
        int spread = Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B));
        return spread < 40 ? Mix(Color.FromArgb(255 - c.R, 255 - c.G, 255 - c.B), Color.FromArgb(24, 32, 34), 0.35) : Mix(c, Color.Black, 0.28);
    }

    public static Color Mix(Color a, Color b, double t)
    {
        t = Math.Max(0, Math.Min(1, t));
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        float d = Math.Max(0.1f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static FontFamily Family(string name) { try { return new FontFamily(name); } catch (ArgumentException) { return null; } }
    static FontStyle StyleOf(FontFamily f, FontStyle want)
    {
        if (f.IsStyleAvailable(want)) return want;
        foreach (FontStyle s in new[] { FontStyle.Regular, FontStyle.Bold, FontStyle.Italic }) if (f.IsStyleAvailable(s)) return s;
        return want;
    }

    static GraphicsPath TextPath(string t, FontFamily f, FontStyle style, float size)
    {
        GraphicsPath p = new GraphicsPath(FillMode.Winding);
        p.AddString(t, f, (int)style, size, PointF.Empty, StringFormat.GenericTypographic);
        return p;
    }

    static float Measure(string t, FontFamily f, FontStyle style, float size)
    {
        if (string.IsNullOrEmpty(t)) return 0;
        using (GraphicsPath p = TextPath(t, f, style, size)) return p.GetBounds().Width;
    }

    // Text with a soft dark outline, vertically centered on cy
    void Text(Graphics g, string t, FontFamily f, FontStyle style, float size, float x, float cy, Color c)
    {
        if (string.IsNullOrEmpty(t)) return;
        using (GraphicsPath p = TextPath(t, f, style, size))
        using (GraphicsPath digits = TextPath("0", f, style, size))
        using (Matrix m = new Matrix())
        {
            RectangleF b = p.GetBounds(), d = digits.GetBounds();
            m.Translate(x - b.X, cy - (d.Y + d.Height / 2));
            p.Transform(m);
            int shadow = Math.Min(100, st.Shadow + 25); // always a little, or white text vanishes on white
            float[] widths = { 0.50f, 0.34f, 0.20f };
            int[] alphas = { 40, 70, 130 };
            for (int i = 0; i < widths.Length; i++)
                using (Pen o = new Pen(Dark(alphas[i] * shadow / 100), size * widths[i])) { o.LineJoin = LineJoin.Round; g.DrawPath(o, p); }
            using (Brush fill = new SolidBrush(c)) g.FillPath(fill, p);
        }
    }
}
