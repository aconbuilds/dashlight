// A see-through window that lets every click pass through and never takes focus.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

class Overlay : Form
{
    // Sent by a second copy of the program: "open the settings instead of starting twice"
    public static readonly int OpenSettings = Native.RegisterWindowMessage("Dashlight.OpenSettings");
    public event Action SettingsAsked;
    bool keepOnTop = true;

    public Overlay(string title)
    {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None; Text = title;
    }

    public bool KeepOnTop { get { return keepOnTop; } set { if (keepOnTop != value) { keepOnTop = value; UpdateStyles(); } } }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            // layered | click-through | not in alt-tab | never activates | on top
            p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000 | (keepOnTop ? 0x8 : 0);
            return p;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == OpenSettings && SettingsAsked != null) SettingsAsked();
        base.WndProc(ref m);
    }

    public void MoveTo(int x, int y)
    {
        Native.SetWindowPos(Handle, keepOnTop ? new IntPtr(-1) : new IntPtr(1), x, y, Width, Height, 0x0010);
    }

    // Hands a finished picture to Windows with full per-pixel transparency
    public void Draw(Action<Graphics> paint, int opacity)
    {
        using (Bitmap bmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp)) paint(g);
            IntPtr screen = Native.GetDC(IntPtr.Zero), dc = Native.CreateCompatibleDC(screen);
            IntPtr hb = bmp.GetHbitmap(Color.FromArgb(0)), old = Native.SelectObject(dc, hb);
            Native.Pt size = new Native.Pt { X = Width, Y = Height }, zero = new Native.Pt();
            Native.Blend blend = new Native.Blend { SourceAlpha = (byte)(255 * opacity / 100), Format = 1 };
            Native.UpdateLayeredWindow(Handle, screen, IntPtr.Zero, ref size, dc, ref zero, 0, ref blend, 2);
            Native.SelectObject(dc, old); Native.DeleteObject(hb); Native.DeleteDC(dc); Native.ReleaseDC(IntPtr.Zero, screen);
        }
    }
}
