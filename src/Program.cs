using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// "Start with Windows", for the current user only
static class Startup
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "Dashlight";
    public static bool Enabled
    {
        get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key)) return k != null && k.GetValue(Name) != null; }
        set
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Key))
                if (value) k.SetValue(Name, "\"" + Application.ExecutablePath + "\""); else k.DeleteValue(Name, false);
        }
    }
}

static class Program
{
    public const string Version = "1.0.0";

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length > 0 && args[0].StartsWith("--")) return DevTools.Run(args);

        bool first;
        using (Mutex mutex = new Mutex(true, "Dashlight_SingleInstance", out first))
        {
            if (!first)
            {
                // Already running: ask that copy to open its settings, and let it come to the front.
                // The window is looked up by name because Windows does not broadcast messages to owned windows.
                IntPtr other = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, null, Monitor.BarTitle);
                Native.AllowSetForegroundWindow(-1);
                Native.PostMessage(other, Overlay.OpenSettings, IntPtr.Zero, IntPtr.Zero);
                return 0;
            }
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
            Monitor monitor = new Monitor(Settings.Load(Settings.DefaultPath), Settings.DefaultPath, new Sensors(true));
            monitor.ShowTray();
            Application.Run(monitor);
        }
        return 0;
    }
}
