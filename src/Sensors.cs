// Everything that is measured: memory, graphics memory, processor, and which programs use them.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

// One dial's current reading
class Reading
{
    public string Key, Title;
    public double Used, Total;   // GB, or % when Percent is set
    public double Shown;         // what the ring is drawn at while it glides to the new value (0..1)
    public bool Ok, Percent;
    public List<User> Top = new List<User>();
    public double Fraction { get { return Ok && Total > 0 ? Math.Min(1, Used / Total) : 0; } }
}

// One program in a hover panel; Value is GB or %
class User { public string Name; public double Value; }

class Proc { public string Exe; public int Pid; public long Cpu, Memory; }

class Sensors
{
    const double GB = 1073741824.0;
    public readonly Reading Ram = new Reading { Key = "ram", Title = "Memory" };
    public readonly Reading Vram = new Reading { Key = "vram", Title = "Graphics memory" };
    public readonly Reading Cpu = new Reading { Key = "cpu", Title = "Processor", Percent = true, Total = 100 };

    IntPtr nvidia, cpuQuery, cpuCounter, userQuery, userCounter, userLimit, cardQuery, cardCounter;
    string luid = "";      // Windows' id for the graphics card being measured
    double cardTotal;      // its memory in GB, when NVIDIA's own library is not available
    Dictionary<string, Proc> procs = new Dictionary<string, Proc>();
    readonly Dictionary<string, double> cpuByExe = new Dictionary<string, double>();
    readonly Stopwatch sinceProcs = new Stopwatch();

    public Reading[] All { get { return new[] { Ram, Vram, Cpu }; } }
    public Reading ByKey(string key) { foreach (Reading r in All) if (r.Key == key) return r; return null; }

    // Made-up readings for documentation pictures, so they never show what is on anyone's PC
    readonly bool demo;
    Sensors() { demo = true; }
    public static Sensors Demo()
    {
        Sensors s = new Sensors();
        s.Ram.Ok = s.Vram.Ok = s.Cpu.Ok = true;
        s.Ram.Used = 14.2; s.Ram.Total = 32; s.Vram.Used = 6.8; s.Vram.Total = 16; s.Cpu.Used = 37;
        s.Ram.Top = Users("Google Chrome", 4.1, "Visual Studio Code", 1.8, "Discord", 0.62, "Spotify", 0.41, "Windows Explorer", 0.23, "Microsoft Defender", 0.21);
        s.Vram.Top = Users("Blender", 4.2, "Google Chrome", 1.1, "Windows desktop display", 0.74, "Discord", 0.18, "Windows Explorer", 0.06, "Spotify", 0.04);
        s.Cpu.Top = Users("Blender", 24.6, "Google Chrome", 6.3, "Windows system", 2.1, "Discord", 1.4, "Microsoft Defender", 0.8, "Spotify", 0.4);
        foreach (Reading r in s.All) r.Shown = r.Fraction;
        return s;
    }
    static List<User> Users(params object[] v)
    {
        List<User> l = new List<User>();
        for (int i = 0; i < v.Length; i += 2) l.Add(new User { Name = (string)v[i], Value = Convert.ToDouble(v[i + 1]) });
        return l;
    }

    // useNvidia: false forces the path used for AMD and Intel cards, for testing
    public Sensors(bool useNvidia)
    {
        try
        {
            if (!useNvidia || Native.nvmlInit_v2() != 0 || Native.nvmlDeviceGetHandleByIndex_v2(0, out nvidia) != 0) nvidia = IntPtr.Zero;
        }
        catch (DllNotFoundException) { nvidia = IntPtr.Zero; }
        catch (EntryPointNotFoundException) { nvidia = IntPtr.Zero; }
        FindCard();
        Open(@"\Processor Information(_Total)\% Processor Utility", out cpuQuery, out cpuCounter);
        Read();
    }

    static bool Open(string path, out IntPtr query, out IntPtr counter)
    {
        counter = IntPtr.Zero;
        if (Native.PdhOpenQuery(null, IntPtr.Zero, out query) == 0 && Native.PdhAddEnglishCounter(query, path, IntPtr.Zero, out counter) == 0) return true;
        counter = IntPtr.Zero;
        return false;
    }

    // Picks the NVIDIA card when its library loaded, otherwise the card with the most memory of its own
    void FindCard()
    {
        using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\DirectX"))
        {
            if (k == null) return;
            double best = 0; long seen = -1;
            foreach (string n in k.GetSubKeyNames())
                using (RegistryKey a = k.OpenSubKey(n))
                {
                    if (a == null || !(a.GetValue("AdapterLuid") is long) || !(a.GetValue("DedicatedVideoMemory") is long)) continue;
                    if (nvidia != IntPtr.Zero && Convert.ToInt64(a.GetValue("VendorId", 0)) != 0x10DE) continue;
                    double size = (long)a.GetValue("DedicatedVideoMemory") / GB;
                    long last = Convert.ToInt64(a.GetValue("LastSeen", 0L));
                    // Old entries stay behind after driver updates, so prefer the one seen most recently
                    if (size <= 0 || size < best - 0.01 || (Math.Abs(size - best) <= 0.01 && last <= seen)) continue;
                    best = size; seen = last; cardTotal = size;
                    luid = "0x" + ((long)a.GetValue("AdapterLuid") & 0xFFFFFFFF).ToString("X8");
                }
        }
    }

    public void Read()
    {
        if (demo) return;
        Native.MemStatus m = new Native.MemStatus();
        m.Length = (uint)Marshal.SizeOf(typeof(Native.MemStatus));
        Ram.Ok = Native.GlobalMemoryStatusEx(ref m);
        if (Ram.Ok) { Ram.Total = m.TotalPhys / GB; Ram.Used = (m.TotalPhys - m.AvailPhys) / GB; }
        ReadVram();
        // Average since the last reading, from the counter Task Manager uses.
        // The first reading has nothing to compare with, so it is skipped.
        Native.PdhValue u;
        Cpu.Ok = false;
        if (cpuCounter != IntPtr.Zero && Native.PdhCollectQueryData(cpuQuery) == 0
            && Native.PdhGetFormattedCounterValue(cpuCounter, 0x200, IntPtr.Zero, out u) == 0)
        {
            Cpu.Ok = true; Cpu.Used = Math.Max(0, Math.Min(100, u.Value));
        }
        ReadProcesses();
    }

    void ReadVram()
    {
        Vram.Ok = false;
        if (nvidia != IntPtr.Zero)
        {
            // v2 leaves out driver-reserved memory, so this matches nvidia-smi
            Native.NvmlMemory v = new Native.NvmlMemory();
            v.Version = (uint)Marshal.SizeOf(typeof(Native.NvmlMemory)) | (2u << 24);
            if (Native.nvmlDeviceGetMemoryInfo_v2(nvidia, ref v) == 0) { Vram.Ok = true; Vram.Total = v.Total / GB; Vram.Used = v.Used / GB; }
            return;
        }
        if (luid == "") return;
        if (cardCounter == IntPtr.Zero && !Open(@"\GPU Adapter Memory(*)\Dedicated Usage", out cardQuery, out cardCounter)) return;
        foreach (KeyValuePair<string, long> k in ReadMany(cardQuery, cardCounter)) // luid_0x..._0x..._phys_0
        {
            string[] part = k.Key.Split('_');
            if (part.Length < 3 || !string.Equals(part[2], luid, StringComparison.OrdinalIgnoreCase)) continue;
            Vram.Ok = true; Vram.Total = cardTotal; Vram.Used = k.Value / GB;
        }
    }

    // Reads a counter that has one value per program or card. No query: use what was collected a moment ago.
    static List<KeyValuePair<string, long>> ReadMany(IntPtr query, IntPtr counter)
    {
        List<KeyValuePair<string, long>> all = new List<KeyValuePair<string, long>>();
        uint size = 0, count;
        if (query != IntPtr.Zero && Native.PdhCollectQueryData(query) != 0) return all;
        Native.PdhGetFormattedCounterArray(counter, 0x400, ref size, out count, IntPtr.Zero);
        if (size == 0) return all;
        IntPtr buf = Marshal.AllocHGlobal((int)size);
        try
        {
            if (Native.PdhGetFormattedCounterArray(counter, 0x400, ref size, out count, buf) != 0) return all;
            for (int i = 0; i < count; i++)
            {
                IntPtr item = new IntPtr(buf.ToInt64() + i * 24);
                all.Add(new KeyValuePair<string, long>(Marshal.PtrToStringUni(Marshal.ReadIntPtr(item)), Marshal.ReadInt64(item, 16)));
            }
        }
        finally { Marshal.FreeHGlobal(buf); }
        return all;
    }

    void ReadProcesses()
    {
        Dictionary<string, Proc> now = Processes.Read();
        double span = sinceProcs.Elapsed.TotalSeconds * 1e7 * Environment.ProcessorCount;
        sinceProcs.Reset(); sinceProcs.Start();
        cpuByExe.Clear();
        double busy = 0;
        if (procs.Count > 0 && span > 0)
            foreach (KeyValuePair<string, Proc> k in now)
            {
                Proc old;
                double c = 100.0 * (k.Value.Cpu - (procs.TryGetValue(k.Key, out old) ? old.Cpu : 0)) / span;
                if (c <= 0) continue;
                Add(cpuByExe, k.Value.Exe, c); busy += c;
            }
        // The dial counts turbo speed, plain process time does not; scale so the list adds up to the dial
        if (Cpu.Ok && busy > 0.5)
        {
            double fit = Math.Max(0.7, Math.Min(1.5, Cpu.Used / busy));
            foreach (string e in new List<string>(cpuByExe.Keys)) cpuByExe[e] *= fit;
        }
        procs = now;
    }

    static void Add(Dictionary<string, double> to, string key, double value)
    {
        double had; to.TryGetValue(key, out had); to[key] = had + value;
    }

    // Works out the top programs for one dial. Only runs while its panel is open.
    public void FillTop(Reading r, int rows)
    {
        if (demo) return;
        Dictionary<string, double> by = new Dictionary<string, double>();
        Dictionary<string, int> pidOf = new Dictionary<string, int>();
        foreach (Proc p in procs.Values)
        {
            pidOf[p.Exe] = p.Pid;
            if (r == Ram) Add(by, p.Exe, p.Memory / GB);
        }
        if (r == Cpu) by = new Dictionary<string, double>(cpuByExe);
        if (r == Vram) VramUsers(by);
        List<KeyValuePair<string, double>> list = new List<KeyValuePair<string, double>>(by);
        list.Sort(delegate(KeyValuePair<string, double> a, KeyValuePair<string, double> b) { return b.Value.CompareTo(a.Value); });
        r.Top.Clear();
        foreach (KeyValuePair<string, double> k in list)
        {
            if (r.Top.Count == rows || k.Value < (r.Percent ? 0.1 : 0.001)) break;
            int pid; pidOf.TryGetValue(k.Key, out pid);
            r.Top.Add(new User { Name = Processes.Friendly(k.Key, pid), Value = k.Value });
        }
    }

    // Windows has no single trustworthy number per program. "Dedicated Usage" can overstate the Windows desktop
    // by many GB, and "Local Usage" leaves out programs in the background. A program cannot hold more than it
    // has committed, so the smaller of "Dedicated Usage" and "Total Committed" is used. It adds up to the card's total.
    void VramUsers(Dictionary<string, double> by)
    {
        if (userCounter == IntPtr.Zero)
        {
            if (!Open(@"\GPU Process Memory(*)\Dedicated Usage", out userQuery, out userCounter)) return;
            if (Native.PdhAddEnglishCounter(userQuery, @"\GPU Process Memory(*)\Total Committed", IntPtr.Zero, out userLimit) != 0) userLimit = IntPtr.Zero;
        }
        Dictionary<int, string> exe = new Dictionary<int, string>();
        foreach (Proc p in procs.Values) exe[p.Pid] = p.Exe;
        List<KeyValuePair<string, long>> held = ReadMany(userQuery, userCounter); // pid_123_luid_0x..._0x..._phys_0
        Dictionary<string, long> limit = new Dictionary<string, long>();
        if (userLimit != IntPtr.Zero) foreach (KeyValuePair<string, long> k in ReadMany(IntPtr.Zero, userLimit)) limit[k.Key] = k.Value;
        foreach (KeyValuePair<string, long> k in held)
        {
            long most;
            if (!limit.TryGetValue(k.Key, out most)) most = k.Value;
            string[] part = k.Key.Split('_');
            int pid; string e;
            if (k.Value <= 0 || part.Length < 5 || !int.TryParse(part[1], out pid) || !exe.TryGetValue(pid, out e)) continue;
            if (luid != "" && !string.Equals(part[4], luid, StringComparison.OrdinalIgnoreCase)) continue;
            Add(by, e, Math.Min(k.Value, most) / GB);
        }
    }
}

// Reads every process in one call: no admin rights and no handles to other programs
static class Processes
{
    static int size = 1 << 20;
    static readonly Dictionary<string, string> names = new Dictionary<string, string>();

    public static Dictionary<string, Proc> Read()
    {
        Dictionary<string, Proc> all = new Dictionary<string, Proc>();
        IntPtr buf = Marshal.AllocHGlobal(size);
        try
        {
            int need;
            while (Native.NtQuerySystemInformation(5, buf, size, out need) != 0)
            {
                if (need <= size) return all;
                Marshal.FreeHGlobal(buf); buf = IntPtr.Zero;
                size = need + (1 << 18); buf = Marshal.AllocHGlobal(size);
            }
            for (IntPtr p = buf; ; )
            {
                int pid = (int)Marshal.ReadInt64(p, 80);
                IntPtr text = Marshal.ReadIntPtr(p, 64);
                Proc x = new Proc { Pid = pid, Memory = Marshal.ReadInt64(p, 8), Cpu = Marshal.ReadInt64(p, 40) + Marshal.ReadInt64(p, 48) };
                x.Exe = text == IntPtr.Zero ? "System" : Marshal.PtrToStringUni(text, (ushort)Marshal.ReadInt16(p, 56) / 2);
                if (pid != 0) all[pid + "_" + Marshal.ReadInt64(p, 32)] = x; // pid 0 is idle time
                int next = Marshal.ReadInt32(p);
                if (next == 0) return all;
                p = new IntPtr(p.ToInt64() + next);
            }
        }
        finally { if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf); }
    }

    // "chrome.exe" -> "Google Chrome". Looked up once, and only for programs a panel shows.
    public static string Friendly(string exe, int pid)
    {
        string n;
        if (names.TryGetValue(exe, out n)) return n;
        n = exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? exe.Substring(0, exe.Length - 4) : exe;
        if (n == "svchost") n = "Windows services";
        else if (n == "dwm") n = "Windows desktop display";
        else if (n == "MsMpEng") n = "Microsoft Defender";
        else if (n == "System") n = "Windows system";
        else if (n == "csrss") n = "Windows session";
        else if (n == "claude") n = "Claude";
        else if (n == "Dashlight") n = "Dashlight (this)";
        else
        {
            IntPtr h = Native.OpenProcess(0x1000, false, pid);
            if (h != IntPtr.Zero)
            {
                try
                {
                    StringBuilder path = new StringBuilder(1024); int len = 1024;
                    if (Native.QueryFullProcessImageName(h, 0, path, ref len))
                    {
                        string t = FileVersionInfo.GetVersionInfo(path.ToString()).FileDescription;
                        if (!string.IsNullOrEmpty(t) && t.Trim().Length > 1) n = t.Trim();
                    }
                }
                catch (IOException) { }
                finally { Native.CloseHandle(h); }
            }
        }
        names[exe] = n;
        return n;
    }
}
