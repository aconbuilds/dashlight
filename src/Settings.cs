// Every choice a user can make, and the plain text file it is kept in.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

class DialStyle
{
    public bool Show = true;
    public string Label;
    public Color Start, End;
    public DialStyle(string label, Color start, Color end) { Label = label; Start = start; End = end; }
}

class Settings
{
    // Dials
    public DialStyle Ram = new DialStyle("RAM", Color.FromArgb(230, 235, 236), Color.FromArgb(230, 235, 236));
    public DialStyle Vram = new DialStyle("VRAM", Color.FromArgb(230, 235, 236), Color.FromArgb(230, 235, 236));
    public DialStyle Cpu = new DialStyle("CPU", Color.FromArgb(230, 235, 236), Color.FromArgb(230, 235, 236));
    public string Order = "ram,vram,cpu";

    // Colors
    public Color NumberColor = Color.White;
    public Color MaxColor = Color.FromArgb(155, 161, 163);
    public bool TintLabels = false;
    public Color LabelColor = Color.FromArgb(177, 184, 186);
    public bool Alerts = true;
    public int WarnAt = 82, DangerAt = 93;
    public Color WarnColor = Color.FromArgb(255, 153, 0), DangerColor = Color.FromArgb(251, 34, 47);

    // Look (percentages are relative to the default look)
    public int Size = 100, Spacing = 5, LabelGap = 4;
    public int NumberSize = 100, LabelSize = 100;
    public int Thickness = 95, Segments = 24, SegmentFill = 100;
    public int Glow = 0, Shadow = 60, Opacity = 100;
    public bool ShowLabels = true, ShowMax = true;
    public string Font = "Bahnschrift";

    // Position
    public bool OnTaskbar = true;
    public string TaskbarSide = "Right";
    public int TaskbarOffset = 10;
    public bool OnScreen = false;
    public string Corner = "Top right";
    public int CornerX = 4, CornerY = 3, CornerSize = 100;
    public bool KeepOnTop = true, OverFullScreen = false;

    // Behavior
    public int RefreshSeconds = 2;
    public bool HoverPanel = true;
    public int HoverDelay = 200, PanelRows = 6, PanelOpacity = 100;

    public DialStyle Style(string key) { return key == "ram" ? Ram : key == "vram" ? Vram : Cpu; }

    // Every dial in the chosen order. Repairs a hand-edited file that misses or repeats one.
    public List<string> AllKeys()
    {
        List<string> keys = new List<string>(), known = new List<string> { "ram", "vram", "cpu" };
        foreach (string p in Order.ToLowerInvariant().Split(',')) { string k = p.Trim(); if (known.Contains(k) && !keys.Contains(k)) keys.Add(k); }
        foreach (string k in known) if (!keys.Contains(k)) keys.Add(k);
        return keys;
    }

    public List<string> VisibleKeys() { return AllKeys().FindAll(delegate(string k) { return Style(k).Show; }); }

    public void Move(string key, int by)
    {
        List<string> keys = AllKeys();
        int i = keys.IndexOf(key), to = i + by;
        if (i < 0 || to < 0 || to >= keys.Count) return;
        keys.RemoveAt(i); keys.Insert(to, key);
        Order = string.Join(",", keys.ToArray());
    }

    // Keeps numbers sensible, whatever was typed into the file
    public void Clamp()
    {
        Size = In(Size, 60, 133); Spacing = In(Spacing, 0, 60); LabelGap = In(LabelGap, 0, 20);
        NumberSize = In(NumberSize, 60, 130); LabelSize = In(LabelSize, 60, 150);
        Thickness = In(Thickness, 30, 220); Segments = In(Segments, 6, 60); SegmentFill = In(SegmentFill, 20, 100);
        Glow = In(Glow, 0, 250); Shadow = In(Shadow, 0, 170); Opacity = In(Opacity, 20, 100);
        WarnAt = In(WarnAt, 10, 99); DangerAt = In(DangerAt, WarnAt, 100);
        TaskbarOffset = In(TaskbarOffset, 0, 3000); CornerX = In(CornerX, 0, 2000); CornerY = In(CornerY, 0, 2000); CornerSize = In(CornerSize, 50, 300);
        RefreshSeconds = In(RefreshSeconds, 1, 10); HoverDelay = In(HoverDelay, 0, 2000); PanelRows = In(PanelRows, 3, 12); PanelOpacity = In(PanelOpacity, 40, 100);
        if (TaskbarSide != "Left") TaskbarSide = "Right";
        if (Array.IndexOf(Corners, Corner) < 0) Corner = Corners[0];
        if (string.IsNullOrEmpty(Font)) Font = "Bahnschrift";
        foreach (string k in new[] { "ram", "vram", "cpu" })
        {
            DialStyle d = Style(k);
            d.Label = (d.Label ?? "").Replace("\r", "").Replace("\n", "").Trim();
            if (d.Label.Length > 12) d.Label = d.Label.Substring(0, 12);
        }
    }
    static int In(int v, int min, int max) { return Math.Max(min, Math.Min(max, v)); }
    public static readonly string[] Corners = { "Top right", "Top left", "Bottom right", "Bottom left" };

    // ---- ready-made themes: ring colors and ring style together ----
    public static readonly string[] Themes = { "Dash", "Amber", "Night", "Trio", "Ice", "Neon" };
    public void ApplyTheme(string name)
    {
        if (Array.IndexOf(Themes, name) < 0) return;
        Settings plain = new Settings();
        Thickness = plain.Thickness; Segments = plain.Segments; SegmentFill = plain.SegmentFill; Glow = plain.Glow; Shadow = plain.Shadow;
        NumberColor = plain.NumberColor; MaxColor = plain.MaxColor; LabelColor = plain.LabelColor; TintLabels = false; WarnColor = plain.WarnColor; DangerColor = plain.DangerColor;
        switch (name)
        {
            case "Dash": Paint("E6EBEC E6EBEC E6EBEC E6EBEC E6EBEC E6EBEC"); break;
            case "Amber": Paint("FF6600 FF6600 FF6600 FF6600 FF6600 FF6600"); WarnColor = Hex("FFD23F"); break;
            case "Night": Paint("77FF77 77FF77 77FF77 77FF77 77FF77 77FF77"); break;
            case "Trio": Paint("5AA9E6 5AA9E6 C58BE0 C58BE0 6CC08B 6CC08B"); break;
            case "Ice": Paint("8FD3FF 8FD3FF 8FD3FF 8FD3FF 8FD3FF 8FD3FF"); SegmentFill = 62; Segments = 32; break;
            case "Neon":
                Paint("00A0FF 3CF5FF 9650FF FF5FD7 00CD96 AAFF6E");
                Thickness = 100; Segments = 24; SegmentFill = 62; Glow = 100; Shadow = 100; TintLabels = true; MaxColor = Hex("D7E1F0"); break;
        }
    }
    void Paint(string six)
    {
        string[] c = six.Split(' ');
        Ram.Start = Hex(c[0]); Ram.End = Hex(c[1]); Vram.Start = Hex(c[2]); Vram.End = Hex(c[3]); Cpu.Start = Hex(c[4]); Cpu.End = Hex(c[5]);
    }

    // ---- file: one "name = value" per line, so it can be read, shared and edited by hand ----
    public static string DefaultPath { get { return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Dashlight"), "settings.ini"); } }

    public string ToText()
    {
        StringBuilder b = new StringBuilder("; Dashlight settings. Delete this file to go back to the defaults.\r\n");
        Each(delegate(string name, object owner, FieldInfo f)
        {
            object v = f.GetValue(owner);
            b.Append(name).Append(" = ").Append(v is Color ? "#" + Hex((Color)v) : Convert.ToString(v, CultureInfo.InvariantCulture)).Append("\r\n");
        });
        return b.ToString();
    }

    // Unknown names and bad values are skipped, so an old or damaged file still loads
    public static Settings FromText(string text)
    {
        Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string line in text.Split('\n'))
        {
            int eq = line.IndexOf('=');
            if (eq > 0 && !line.TrimStart().StartsWith(";")) values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
        }
        Settings s = new Settings();
        s.Each(delegate(string name, object owner, FieldInfo f)
        {
            string v; int n; bool on;
            if (!values.TryGetValue(name, out v)) return;
            if (f.FieldType == typeof(string)) f.SetValue(owner, v);
            else if (f.FieldType == typeof(int)) { if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) f.SetValue(owner, n); }
            else if (f.FieldType == typeof(bool)) { if (bool.TryParse(v, out on)) f.SetValue(owner, on); }
            else if (f.FieldType == typeof(Color)) { if (int.TryParse(v.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n) && v.TrimStart('#').Length == 6) f.SetValue(owner, Hex(v.TrimStart('#'))); }
        });
        s.Clamp();
        return s;
    }

    public static Settings Load(string path)
    {
        try { return File.Exists(path) ? FromText(File.ReadAllText(path)) : new Settings(); }
        catch (IOException) { return new Settings(); }
        catch (UnauthorizedAccessException) { return new Settings(); }
    }

    public bool Save(string path)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, ToText(), Encoding.UTF8); return true; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    public Settings Copy() { return FromText(ToText()); }

    delegate void Visit(string name, object owner, FieldInfo field);
    void Each(Visit visit)
    {
        foreach (FieldInfo f in typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (f.FieldType != typeof(DialStyle)) { visit(f.Name, this, f); continue; }
            object dial = f.GetValue(this);
            foreach (FieldInfo d in typeof(DialStyle).GetFields(BindingFlags.Public | BindingFlags.Instance)) visit(f.Name + "." + d.Name, dial, d);
        }
    }

    public static string Hex(Color c) { return (c.ToArgb() & 0xFFFFFF).ToString("X6"); }
    public static Color Hex(string s) { return Color.FromArgb(255, Color.FromArgb(int.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture))); }
}
