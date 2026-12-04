// eGPU Status (tray app) v1.2.2 (Stable): shows the NVIDIA eGPU's name, temperature, fan speed, load, power and VRAM,
// and can safely eject the eGPU (same Windows call as "Safely Remove Hardware").
// Build with build.bat (64-bit Windows, .NET Framework 4.x, NVIDIA driver installed).
//
// ===== NOTES FOR ANYONE (HUMAN OR AI) EDITING THIS FILE =====
// This is the STABLE line, version 1.2.2 (Stable). The owner keeps a separate EXPERIMENTAL build with other features.
//
// SUPPORTED SETUP (what this app is for): an EXTERNAL NVIDIA GPU (eGPU) on Windows, connected over USB4 or Thunderbolt 3/4/5
// (or OCuLink, when Windows treats the GPU as external). The host can be an Intel or an AMD laptop / handheld.
// - A NVIDIA GPU that is built into the PC (internal / laptop dGPU) is ignored on purpose. The check: Windows marks the
//   port or devices around an eGPU as removable (the same flag "Safely Remove Hardware" uses).
// - AMD and Intel eGPUs are NOT supported (the readings come from the NVIDIA driver).
// - config.ini: ExternalOnly=false switches the external check off (old behaviour: first NVIDIA GPU) if Windows does not
//   flag a genuine eGPU as external, e.g. some OCuLink setups.
// The goal of this file is a bug-free, predictable build, so please follow these rules:
//  1. Make the smallest change that does the job. Do not refactor, rename, reformat, reorder or "clean up" code that
//     is not part of the request. Working code stays exactly as it is.
//  2. Do NOT copy or merge code, features or UI from the experimental build or from older builds into this file
//     unless the owner explicitly asks for that specific feature.
//  3. Do not add new features, settings, dependencies or menu items that were not asked for.
//  4. Keep the build command compatible: this must still compile with build.bat (csc.exe, .NET Framework 4.x, C# 5-style
//     code, no newer language features) and the same /reference list. Do not add references without telling the owner.
//  5. The version appears in the log and as one dim, non-clickable line at the bottom of the right-click menu (never a
//     build date on the GUI). It lives in ONE place: class AppInfo below, plus the
//     matching [assembly: ...] attributes and the header line above. If you change behavior, say so and bump the
//     version there (1.1.1 for a fix, 1.2.0 for a feature) - and only when the owner agrees.
//  6. If you are unsure whether something is a bug, report it to the owner instead of changing it.
//  7. Keep the scope above: external NVIDIA eGPU only. Do not "fix" the internal-GPU check by removing it.
// =============================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Management;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

// Version info embedded in the .exe (Explorer > Properties > Details). Keep in step with AppInfo below.
[assembly: System.Reflection.AssemblyTitle("eGPU Status")]
[assembly: System.Reflection.AssemblyProduct("eGPU Status (Stable)")]
[assembly: System.Reflection.AssemblyVersion("1.2.2.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.2.2.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.2.2 (Stable)")]

// The ONE place to change the version. Shown in the log and as a dim line at the bottom of the right-click menu (no build date on the GUI).
static class AppInfo
{
    public const string Version = "1.2.2";
    public const string Channel = "Stable";                       // the experimental build uses "Experimental"
    public const string Full = "v" + Version + " (" + Channel + ")";     // e.g. "v1.2.2 (Stable)"
}

// ---- one reading of the GPU ----
class Reading
{
    public bool Present;
    public bool Held;            // eGPU was ejected: its driver is stopped and Windows waits for it to be unplugged
    public string Name = "";
    public string Error = "";
    public string Note = "";     // why the fan RPM is unavailable (for the log)
    public int TempC = -1, FanPct = -1, FanRpm = -1, LoadPct = -1;
    public double PowerW = -1, VramUsedGb = -1, VramTotalGb = -1, VramFreeGb = -1;
}

// ---- NVML: temperature, fan %, load, power, VRAM (ships with the NVIDIA driver) ----
static class Nvml
{
    [StructLayout(LayoutKind.Sequential)] struct Util { public uint gpu, memory; }
    [StructLayout(LayoutKind.Sequential)] struct Mem { public ulong total, free, used; }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string name);
    [DllImport("nvml.dll")] static extern int nvmlInit_v2();
    [DllImport("nvml.dll")] static extern int nvmlShutdown();
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetCount_v2(out uint count);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr dev);
    [DllImport("nvml.dll", CharSet = CharSet.Ansi)] static extern int nvmlDeviceGetName(IntPtr dev, StringBuilder name, uint len);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetTemperature(IntPtr dev, int sensor, out uint temp);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetFanSpeed(IntPtr dev, out uint percent);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetUtilizationRates(IntPtr dev, out Util u);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetPowerUsage(IntPtr dev, out uint milliwatts);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetMemoryInfo(IntPtr dev, out Mem m);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetPciInfo_v3(IntPtr dev, IntPtr pci);

    static readonly object Gate = new object();
    static bool ready;

    static Nvml()
    {
        // Normally in System32; older drivers keep it in the NVSMI folder.
        if (LoadLibrary("nvml.dll") == IntPtr.Zero)
            LoadLibrary(@"C:\Program Files\NVIDIA Corporation\NVSMI\nvml.dll");
    }

    public static Reading Read()
    {
        Reading r = new Reading();
        lock (Gate)
        {
            try
            {
                if (!ready)
                {
                    int rc = nvmlInit_v2();
                    // 9 = NVML_ERROR_DRIVER_NOT_LOADED, 4 = NVML_ERROR_NO_PERMISSION: what NVML says once the eGPU's driver has been
                    // stopped by an eject or the card was unplugged. That means "no eGPU", not a fault.
                    if (rc == 9 || rc == 4) return r;
                    if (rc != 0) { r.Error = "NVIDIA driver not responding (NVML code " + rc + ")"; return r; }
                    ready = true;
                }
                uint count;
                IntPtr dev;
                if (nvmlDeviceGetCount_v2(out count) != 0 || count == 0) { ResetLocked(); return r; }   // no eGPU
                int pick = PickIndex(count);
                if (pick < 0)
                {
                    ResetLocked();       // only internal NVIDIA GPU(s) here: not an eGPU. A fresh NVML start lets a newly attached eGPU be seen.
                    r.Note = NoExternalText;
                    return r;
                }
                if (nvmlDeviceGetHandleByIndex_v2((uint)pick, out dev) != 0) { ResetLocked(); return r; }
                uint t, v;
                if (nvmlDeviceGetTemperature(dev, 0, out t) != 0) { ResetLocked(); return r; }          // GPU went away
                StringBuilder name = new StringBuilder(96);
                nvmlDeviceGetName(dev, name, 96);
                r.Present = true;
                r.Name = name.ToString();
                r.TempC = (int)t;
                if (nvmlDeviceGetFanSpeed(dev, out v) == 0) r.FanPct = (int)v;
                Util u;
                if (nvmlDeviceGetUtilizationRates(dev, out u) == 0) r.LoadPct = (int)u.gpu;
                if (nvmlDeviceGetPowerUsage(dev, out v) == 0) r.PowerW = v / 1000.0;
                Mem m;
                if (nvmlDeviceGetMemoryInfo(dev, out m) == 0)
                {
                    r.VramUsedGb = m.used / 1073741824.0;
                    r.VramTotalGb = m.total / 1073741824.0;
                    r.VramFreeGb = m.free / 1073741824.0;
                }
                if (count == 1) { r.FanRpm = NvApi.TachRpm(); r.Note = NvApi.Note; }
                else r.Note = "unavailable, several NVIDIA GPUs in this PC (cannot tell which fan is which)";      // NvAPI's GPU order is not NVML's
            }
            catch (DllNotFoundException) { r.Error = "NVIDIA driver not found (nvml.dll)"; r.Present = false; }
            catch (Exception) { r.Present = false; ResetLocked(); }
        }
        return r;
    }

    public const string NoExternalText = "No external NVIDIA eGPU (internal GPU ignored)";
    public static bool AnyGpu;          // --any-gpu (ExternalOnly=false in config.ini): never refuse a GPU for looking internal
    static string pickKey = "";
    static DateTime pickAt = DateTime.MinValue;
    static int pickIndex;
    static bool pickSure;               // the remembered answer is a confirmed external GPU (kept longer: less work on battery)

    // Which NVML device is the eGPU?  One NVIDIA GPU: that one, as always.  Several (a laptop with its own NVIDIA GPU plus an
    // eGPU): the one Windows treats as external.  -1 = a NVIDIA GPU is present but none of them is external (internal GPUs are
    // ignored).  When Windows cannot tell, or ExternalOnly=false, nothing is refused and index 0 is used, as in earlier versions.
    // The answer is remembered while the set of GPUs is unchanged (a confirmed eGPU is rechecked every 30 minutes, anything else every minute).
    static int PickIndex(uint count)
    {
        try
        {
            if (AnyGpu && count == 1) return 0;
            uint[] bus = new uint[count], dev = new uint[count];
            bool[] known = new bool[count];
            string key = count.ToString();
            for (uint i = 0; i < count; i++)
            {
                IntPtr h;
                known[i] = nvmlDeviceGetHandleByIndex_v2(i, out h) == 0 && PciOf(h, out bus[i], out dev[i]);
                key += "|" + (known[i] ? bus[i] + ":" + dev[i] : "?");
            }
            if (key == pickKey && (DateTime.UtcNow - pickAt).TotalSeconds < (pickSure ? 1800 : 60)) return pickIndex;
            int found = -1;
            bool unsure = false;
            for (uint i = 0; i < count; i++)
            {
                int st = known[i] ? Eject.ExternalOfPci(bus[i], dev[i]) : -1;      // 1 external, 0 internal, -1 cannot tell
                if (st == 1) { found = (int)i; break; }
                if (st < 0) unsure = true;
            }
            pickIndex = found >= 0 ? found : ((unsure || AnyGpu) ? 0 : -1);
            pickSure = found >= 0;
            pickKey = key;
            pickAt = DateTime.UtcNow;
            return pickIndex;
        }
        catch { return 0; }
    }

    // PCI bus and device number of an NVML device (the first fields of nvmlPciInfo_t: busId[16], domain, bus, device).
    static bool PciOf(IntPtr dev, out uint bus, out uint device)
    {
        bus = 0; device = 0;
        IntPtr p = Marshal.AllocHGlobal(256);
        try
        {
            for (int i = 0; i < 256; i += 4) Marshal.WriteInt32(p, i, 0);
            if (nvmlDeviceGetPciInfo_v3(dev, p) != 0) return false;
            uint b = (uint)Marshal.ReadInt32(p, 20), d = (uint)Marshal.ReadInt32(p, 24);
            if (b > 255 || d > 31) return false;        // not a sensible PCI address: do not trust it
            bus = b; device = d;
            return true;
        }
        catch { return false; }
        finally { Marshal.FreeHGlobal(p); }
    }

    // Release every NVIDIA handle (also needed before ejecting, so we never block the removal).
    public static void Reset() { lock (Gate) { ResetLocked(); } }

    static void ResetLocked()
    {
        if (ready) { try { nvmlShutdown(); } catch { } ready = false; }
        NvApi.Unload();
    }
}

// ---- NvAPI: the fan tachometer (RPM). NVML only reports a percentage. ----
static class NvApi
{
    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr QueryInterface(uint id);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int InitFn();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int UnloadFn();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int EnumFn(IntPtr handles, out uint count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int TachFn(IntPtr gpu, out uint rpm);

    static bool ok, broken;
    public static volatile string Note = "";   // why RPM is unavailable, for the log ("" = working)
    static IntPtr buf = IntPtr.Zero;
    static EnumFn enumGpus;
    static TachFn tach;
    static UnloadFn unload;

    static T Get<T>(uint id) where T : class
    {
        IntPtr p = QueryInterface(id);
        if (p == IntPtr.Zero) return null;
        return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
    }

    // RPM, or -1 if this card/driver does not report one.
    public static int TachRpm()
    {
        if (broken) return -1;
        try
        {
            if (!ok)
            {
                InitFn init = Get<InitFn>(0x0150E828);
                enumGpus = Get<EnumFn>(0xE5AC921F);
                tach = Get<TachFn>(0x5F608315);
                unload = Get<UnloadFn>(0xD22BDD7E);
                if (init == null || enumGpus == null || tach == null) { broken = true; Note = "NvAPI functions not found, RPM unavailable"; return -1; }
                int st = init();
                if (st != 0) { Note = "NvAPI init failed (code " + st + ")"; return -1; }
                ok = true;
            }
            if (buf == IntPtr.Zero) buf = Marshal.AllocHGlobal(64 * IntPtr.Size);
            uint n, rpm;
            if (enumGpus(buf, out n) != 0 || n == 0) { Note = "NvAPI sees no GPU"; return -1; }
            int tst = tach(Marshal.ReadIntPtr(buf, 0), out rpm);
            if (tst != 0)
            {
                Note = "card does not report a fan tachometer (code " + tst + ")";
                if (tst == -104) broken = true;      // NVAPI_NOT_SUPPORTED never changes, so stop asking the driver every poll
                return -1;
            }
            Note = "";
            return (int)rpm;
        }
        catch (DllNotFoundException) { broken = true; Note = "nvapi64.dll not found, RPM unavailable"; return -1; }
        catch (EntryPointNotFoundException) { broken = true; Note = "NvAPI entry point missing, RPM unavailable"; return -1; }
        catch (Exception e) { Note = "NvAPI error: " + e.Message; return -1; }
    }

    public static void Unload()
    {
        try { if (ok && unload != null) unload(); } catch { }
        ok = false;
    }
}

// ---- The NVIDIA driver is only ever talked to from a small helper process (this same exe, started with --probe).
// When the eGPU is pulled out, NVML/NvAPI can crash inside the driver. That used to take the whole tray app with it;
// now only the helper dies and the tray simply shows "No eGPU detected". ----
static class Probe
{
    static readonly object Gate = new object();
    static readonly AutoResetEvent got = new AutoResetEvent(false);
    static volatile string reply;
    static Process proc;
    static string lastSaid = "";
    public static Action<string> Log;
    public static bool AnyGpu;      // ExternalOnly=false in config.ini: the reader helper is started with --any-gpu

    static void Say(string msg)
    {
        if (msg == lastSaid) return;      // don't repeat the same line on every poll
        lastSaid = msg;
        Action<string> l = Log;
        if (l != null) l(msg);
    }

    public static string MemoryText()
    {
        Process p = proc;
        try { if (p != null && !p.HasExited) { p.Refresh(); return (p.WorkingSet64 / 1048576) + " MB"; } } catch { }
        return "n/a";
    }

    public static string Info()
    {
        Process p = proc;
        try { if (p != null && !p.HasExited) return "running (pid " + p.Id + ")"; } catch { }
        return "not running";
    }

    static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }

    public static string Encode(Reading r)
    {
        CultureInfo ci = CultureInfo.InvariantCulture;
        return string.Join("\t", new string[] {
            r.Present ? "1" : "0", Clean(r.Name), Clean(r.Error), Clean(r.Note),
            r.TempC.ToString(ci), r.FanPct.ToString(ci), r.FanRpm.ToString(ci), r.LoadPct.ToString(ci),
            r.PowerW.ToString("R", ci), r.VramUsedGb.ToString("R", ci), r.VramTotalGb.ToString("R", ci), r.VramFreeGb.ToString("R", ci) });
    }

    static Reading Decode(string line)
    {
        Reading r = new Reading();
        try
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            string[] p = line.Split('\t');
            if (p.Length < 12) return r;
            r.Present = p[0] == "1";
            r.Name = p[1]; r.Error = p[2]; r.Note = p[3];
            r.TempC = int.Parse(p[4], ci); r.FanPct = int.Parse(p[5], ci); r.FanRpm = int.Parse(p[6], ci); r.LoadPct = int.Parse(p[7], ci);
            r.PowerW = double.Parse(p[8], ci); r.VramUsedGb = double.Parse(p[9], ci); r.VramTotalGb = double.Parse(p[10], ci); r.VramFreeGb = double.Parse(p[11], ci);
            return r;
        }
        catch { return new Reading(); }
    }

    static void OnLine(object sender, DataReceivedEventArgs e)
    {
        if (!object.ReferenceEquals(sender, proc)) return;
        reply = e.Data;          // null = the helper ended
        got.Set();
    }

    static bool Start()
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, AnyGpu ? "--probe --any-gpu" : "--probe");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardInput = true;
            psi.RedirectStandardOutput = true;
            psi.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
            Process p = Process.Start(psi);
            proc = p;
            p.OutputDataReceived += OnLine;
            p.BeginOutputReadLine();
            return true;
        }
        catch (Exception e) { Say("Could not start the NVIDIA reader process: " + e.Message); return false; }
    }

    static void Kill()
    {
        Process p = proc;
        proc = null;
        if (p == null) return;
        try { p.OutputDataReceived -= OnLine; } catch { }
        try { if (!p.HasExited) p.Kill(); } catch { }
        try { p.Dispose(); } catch { }
    }

    // One reading. Never throws, never crashes the tray app.
    public static Reading Read()
    {
        lock (Gate)
        {
            try
            {
                bool dead = false;
                try { dead = proc == null || proc.HasExited; } catch { dead = true; }
                if (dead)
                {
                    Kill();
                    if (!Start()) { Reading f = new Reading(); f.Error = "Could not start the NVIDIA reader"; return f; }
                }
                reply = null;
                got.Reset();
                try { proc.StandardInput.WriteLine("r"); proc.StandardInput.Flush(); }
                catch { Say("The NVIDIA reader process stopped (eGPU removed?)."); Kill(); return new Reading(); }
                if (!got.WaitOne(10000))
                {
                    Say("The NVIDIA reader did not answer for 10 s; restarting it.");
                    Kill();
                    Reading t = new Reading();
                    t.Error = "NVIDIA driver not responding";
                    return t;
                }
                string line = reply;
                if (line == null) { Say("The NVIDIA reader process stopped (eGPU removed?)."); Kill(); return new Reading(); }
                lastSaid = "";
                return Decode(line);
            }
            catch (Exception e) { Say("Reader error: " + e.Message); Kill(); return new Reading(); }
        }
    }

    // Drop the helper so the next reading starts a fresh one (a fresh driver connection). Call it from the poll thread only.
    public static void Restart()
    {
        lock (Gate) { Kill(); lastSaid = ""; }
    }

    // Kill the helper so it holds no NVIDIA handles (used before an eject and on exit).
    // Does not wait for the lock, so it never blocks the UI.
    public static void Stop()
    {
        Process p = proc;
        try { if (p != null && !p.HasExited) p.Kill(); } catch { }
    }
}

// What the helper process runs: answer "r" lines with one reading each, until the tray app closes our stdin.
static class ProbeChild
{
    public static void Run()
    {
        try
        {
            while (Console.In.ReadLine() != null)
            {
                Reading r = Nvml.Read();
                Console.Out.WriteLine(Probe.Encode(r));
                Console.Out.Flush();
            }
        }
        catch { }
        try { Nvml.Reset(); } catch { }
    }
}

// ---- eject: the same Windows call the "Safely Remove Hardware" menu uses ----
static class Eject
{
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint dn, string id, uint flags);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Parent(out uint parent, uint dn, uint flags);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Child(out uint child, uint dn, uint flags);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Sibling(out uint sibling, uint dn, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_IDW(uint dn, StringBuilder buf, int len, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_DevNode_Registry_PropertyW")]
    static extern int CM_Get_PropString(uint dn, uint prop, out uint regType, StringBuilder buf, ref uint len, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_DevNode_Registry_PropertyW")]
    static extern int CM_Get_PropUInt(uint dn, uint prop, out uint regType, out uint value, ref uint len, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Request_Device_EjectW(uint dn, out int vetoType, StringBuilder vetoName, int len, uint flags);

    [DllImport("cfgmgr32.dll")] static extern int CM_Get_DevNode_Status(out uint status, out uint problem, uint dn, uint flags);

    public static string LastGpuId;     // the NVIDIA GPU found by the last Candidates() call

    const uint DN_STARTED = 0x8, DN_HAS_PROBLEM = 0x400, DN_WILL_BE_REMOVED = 0x40000;

    // Is the device still up and running? After a successful eject Windows keeps the device in the tree but stops its
    // driver ("held for eject", problem 47), so "gone" means: not found, being removed, held for eject, or not started.
    public static bool IsPresent(string id)
    {
        uint dn, st, pr;
        if (id == null || !Locate(id, out dn)) return false;
        if (CM_Get_DevNode_Status(out st, out pr, dn, 0) != 0) return false;
        if ((st & DN_WILL_BE_REMOVED) != 0) return false;
        if ((st & DN_HAS_PROBLEM) != 0 && (pr == 47 || pr == 24 || pr == 45)) return false;   // held for eject / not there / phantom
        return (st & DN_STARTED) != 0;
    }

    public static string State(string id)
    {
        uint dn, st, pr;
        if (id == null || !Locate(id, out dn)) return "not found";
        if (CM_Get_DevNode_Status(out st, out pr, dn, 0) != 0) return "no status";
        return "status 0x" + st.ToString("X") + ", problem " + pr;
    }

    // The GPU has been ejected: its driver is stopped (not just disabled by the user).
    public static bool IsStopped(string id)
    {
        uint dn, st, pr;
        if (id == null || !Locate(id, out dn)) return false;
        if (CM_Get_DevNode_Status(out st, out pr, dn, 0) != 0) return false;
        if ((st & DN_HAS_PROBLEM) != 0 && pr == 22) return false;       // 22 = disabled in Device Manager
        return !IsPresent(id);
    }

    // The instance id of the NVIDIA GPU (PCI\VEN_10DE...), or null. With several NVIDIA GPUs the one named `preferName`
    // (the name NVML reported for the eGPU) wins, so an internal NVIDIA GPU is not mistaken for the eGPU.
    public static string FindGpuId(string preferName)
    {
        string last = null, match = null, lastExt = null, matchExt = null;
        try
        {
            using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, PNPDeviceID FROM Win32_VideoController"))
                foreach (ManagementObject o in s.Get())
                {
                    string id = Convert.ToString(o["PNPDeviceID"]);
                    if (id == null || !id.StartsWith(@"PCI\VEN_10DE", StringComparison.OrdinalIgnoreCase)) continue;
                    bool ext = ExternalOfId(id) == 1;
                    last = id;
                    if (ext) lastExt = id;
                    if (!string.IsNullOrEmpty(preferName) && string.Equals(Convert.ToString(o["Name"]), preferName, StringComparison.OrdinalIgnoreCase))
                    {
                        match = id;
                        if (ext) matchExt = id;
                    }
                }
        }
        catch { }
        return matchExt ?? match ?? lastExt ?? last;
    }

    // Names of the devices around the last eject target, so the log shows what was touched.
    static Dictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    static List<string> Watch = new List<string>();      // devices that were running just before the eject

    public static string Label(string id)
    {
        string l;
        return (id != null && Labels.TryGetValue(id, out l) && l.Length > 0) ? l : "unknown device";
    }

    // Which of the watched devices have stopped since Candidates() ran.
    public static string StoppedSince()
    {
        List<string> names = new List<string>();
        foreach (string id in Watch) if (!IsPresent(id)) names.Add(Label(id));
        return string.Join("; ", names.ToArray());
    }

    // Waits until the device is gone (true) or the time runs out (false).
    public static bool WaitGone(string id, int ms)
    {
        DateTime end = DateTime.Now.AddMilliseconds(ms);
        while (true)
        {
            if (!IsPresent(id)) return true;
            if (DateTime.Now >= end) return false;
            Thread.Sleep(250);
        }
    }

    const uint CM_DRP_DEVICEDESC = 0x01, CM_DRP_FRIENDLYNAME = 0x0D, CM_DRP_CAPABILITIES = 0x10, CM_DRP_BUSNUMBER = 0x16, CM_DRP_ADDRESS = 0x1D;
    const uint CAP_EJECT = 0x2, CAP_REMOVABLE = 0x4;
    public const int CR_REMOVE_VETOED = 0x17;

    class Node
    {
        public uint Dn; public int Depth; public string Id = "", Desc = "", Friendly = "", WmiName = ""; public uint Caps;
        public bool Removable { get { return (Caps & (CAP_EJECT | CAP_REMOVABLE)) != 0; } }
        public string Label { get { return Friendly.Length > 0 ? Friendly : (Desc.Length > 0 ? Desc : WmiName); } }
    }

    static bool Locate(string id, out uint dn) { return CM_Locate_DevNodeW(out dn, id, 0) == 0; }
    static bool Parent(uint dn, out uint p) { return CM_Get_Parent(out p, dn, 0) == 0; }

    static string PropStr(uint dn, uint prop)
    {
        StringBuilder sb = new StringBuilder(512);
        uint len = 1024, t;
        return CM_Get_PropString(dn, prop, out t, sb, ref len, 0) == 0 ? sb.ToString() : "";
    }

    static Node Describe(uint dn, int depth, Dictionary<string, string> wmi)
    {
        Node n = new Node();
        n.Dn = dn; n.Depth = depth;
        StringBuilder sb = new StringBuilder(512);
        if (CM_Get_Device_IDW(dn, sb, 512, 0) == 0) n.Id = sb.ToString();
        n.Desc = PropStr(dn, CM_DRP_DEVICEDESC);
        n.Friendly = PropStr(dn, CM_DRP_FRIENDLYNAME);
        uint t, v, len = 4;
        if (CM_Get_PropUInt(dn, CM_DRP_CAPABILITIES, out t, out v, ref len, 0) == 0) n.Caps = v;
        string w;
        if (wmi.TryGetValue(n.Id.ToUpperInvariant(), out w)) n.WmiName = w;
        return n;
    }

    // Does Windows treat this GPU as external?  1 = yes, 0 = no, -1 = cannot tell.  An eGPU sits behind a port Windows marks
    // removable/ejectable (what "Safely Remove Hardware" lists): the port itself, a PCI device next to the GPU (its audio
    // function) or one of the ports above it. Monitors and USB devices do not count, and an internal GPU has none of these.
    static int PortLooksExternal(uint gpuDn)
    {
        uint port;
        if (!Parent(gpuDn, out port)) return -1;
        Dictionary<string, string> none = new Dictionary<string, string>();
        List<Node> tree = new List<Node>();
        Walk(port, 0, tree, none);
        foreach (Node n in tree)
            if (n.Removable && n.Id.StartsWith(@"PCI\", StringComparison.OrdinalIgnoreCase)) return 1;
        uint a = port;
        for (int i = 0; i < 4; i++)
        {
            uint pa;
            if (!Parent(a, out pa)) break;
            if (Describe(pa, -1, none).Removable) return 1;
            a = pa;
        }
        return 0;
    }

    // The same answer for the device with this instance id.
    public static int ExternalOfId(string id)
    {
        try
        {
            uint dn;
            if (id == null || !Locate(id, out dn)) return -1;
            return PortLooksExternal(dn);
        }
        catch { return -1; }
    }

    // The same answer for the NVIDIA GPU at this PCI bus / device number (what NVML reports). -1 when it cannot be matched.
    public static int ExternalOfPci(uint bus, uint device)
    {
        try
        {
            using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT PNPDeviceID FROM Win32_VideoController"))
                foreach (ManagementObject o in s.Get())
                {
                    string id = Convert.ToString(o["PNPDeviceID"]);
                    uint dn;
                    if (id == null || !id.StartsWith(@"PCI\VEN_10DE", StringComparison.OrdinalIgnoreCase) || !Locate(id, out dn)) continue;
                    uint t, b, addr, len = 4;
                    if (CM_Get_PropUInt(dn, CM_DRP_BUSNUMBER, out t, out b, ref len, 0) != 0) continue;
                    len = 4;
                    if (CM_Get_PropUInt(dn, CM_DRP_ADDRESS, out t, out addr, ref len, 0) != 0) continue;
                    if (b == bus && (addr >> 16) == device) return PortLooksExternal(dn);
                }
        }
        catch { }
        return -1;
    }

    static void Walk(uint dn, int depth, List<Node> into, Dictionary<string, string> wmi)
    {
        if (depth > 6 || into.Count > 80) return;
        into.Add(Describe(dn, depth, wmi));
        uint c;
        if (CM_Get_Child(out c, dn, 0) != 0) return;
        while (true)
        {
            Walk(c, depth + 1, into, wmi);
            uint next;
            if (CM_Get_Sibling(out next, c, 0) != 0) break;
            c = next;
        }
    }

    static bool NameMatches(Node n, string pattern)
    {
        if (pattern.Length == 0) return false;
        try { return NameMatchesRaw(n, pattern); } catch (ArgumentException) { return false; }    // bad regex in config.ini
    }

    static bool NameMatchesRaw(Node n, string pattern)
    {
        return Regex.IsMatch(n.Desc, pattern, RegexOptions.IgnoreCase)
            || Regex.IsMatch(n.Friendly, pattern, RegexOptions.IgnoreCase)
            || Regex.IsMatch(n.WmiName, pattern, RegexOptions.IgnoreCase);
    }

    static void Add(List<string> list, Node n) { if (n.Id.Length > 0 && !list.Contains(n.Id)) list.Add(n.Id); }

    // Instance ids to try ejecting, best first. `diag` is a description of the devices around the eGPU (for log.txt).
    // The name pattern is compared with the device description, the friendly name AND the WMI name: Windows' "Safely
    // Remove Hardware" shows the first one, while WMI usually reports the friendly name ("NVIDIA High Definition Audio").
    public static List<string> Candidates(string pattern, string gpuName, bool preview, out string diag)
    {
        List<string> result = new List<string>();
        StringBuilder d = new StringBuilder();
        Dictionary<string, string> wmi = new Dictionary<string, string>();
        if (pattern.Length > 0)      // names are only needed for the optional name pattern (this WMI query is slow)
            using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, PNPDeviceID FROM Win32_PnPEntity"))
                foreach (ManagementObject o in s.Get())
                {
                    string id = Convert.ToString(o["PNPDeviceID"]);
                    if (id != null) wmi[id.ToUpperInvariant()] = Convert.ToString(o["Name"]);
                }
        string gpuId = FindGpuId(gpuName);

        if (!preview) LastGpuId = gpuId;
        uint gpuDn, port;
        if (gpuId == null || !Locate(gpuId, out gpuDn) || !Parent(gpuDn, out port))
        {
            diag = "Could not find the NVIDIA GPU in the Windows device tree.";
            return result;
        }

        // Only the PCIe port the GPU sits on and what is behind it can ever be ejected. The ports above are only listed for the log.
        List<Node> tree = new List<Node>();
        Walk(port, 0, tree, wmi);
        List<Node> up = new List<Node>();                   // the ports above it
        uint a = port;
        for (int i = 1; i <= 4; i++)
        {
            uint pa;
            if (!Parent(a, out pa)) break;
            up.Add(Describe(pa, -i, wmi));
            a = pa;
        }

        Dictionary<string, string> lab = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        List<string> watch = new List<string>();
        foreach (Node n in tree) if (n.Id.Length > 0) { lab[n.Id] = n.Label; if (!preview && IsPresent(n.Id)) watch.Add(n.Id); }
        foreach (Node n in up) if (n.Id.Length > 0) lab[n.Id] = n.Label;
        if (!preview) { Labels = lab; Watch = watch; }      // a preview (start-up self-check) must not touch the real eject's data

        d.AppendLine("Devices around the eGPU (depth | removable | id | name):");
        foreach (Node n in up) d.AppendLine("  [above] " + n.Id + " | " + (n.Removable ? "removable" : "-") + " | " + n.Label + " | caps 0x" + n.Caps.ToString("X"));
        foreach (Node n in tree) d.AppendLine("  " + new string(' ', n.Depth * 2) + n.Id + " | " + (n.Removable ? "removable" : "-") + " | " + n.Label + " | caps 0x" + n.Caps.ToString("X"));

        // 1) devices whose name matches the pattern
        foreach (Node n in tree) if (NameMatches(n, pattern)) Add(result, n);
        int byName = result.Count;
        // 2) devices Windows marks removable. PCI devices first (e.g. the eGPU's "High Definition Audio Controller"), deepest first.
        //    Monitors (DISPLAY\...) are never a target: ejecting one reports success but does not remove the eGPU.
        List<Node> byDepth = new List<Node>(tree);
        byDepth.Sort(delegate (Node x, Node y) { return y.Depth.CompareTo(x.Depth); });
        foreach (Node n in byDepth)
            if (n.Removable && n.Dn != gpuDn && n.Id.StartsWith(@"PCI\", StringComparison.OrdinalIgnoreCase)) Add(result, n);
        foreach (Node n in byDepth)
            if (n.Removable && !n.Id.StartsWith(@"DISPLAY\", StringComparison.OrdinalIgnoreCase)
                && !n.Id.StartsWith(@"MONITOR\", StringComparison.OrdinalIgnoreCase)) Add(result, n);
        // 3) last resort: the GPU itself
        result.Add(gpuId);
        if (byName == 0 && pattern.Length > 0) d.AppendLine("No device is named like \"" + pattern + "\"; trying devices Windows marks as removable instead.");
        diag = d.ToString().TrimEnd();
        if (preview)      // dry run: say what would be ejected, touch nothing
        {
            string l;
            string list = diag;
            diag = ((result.Count > 0 && lab.TryGetValue(result[0], out l)) ? "eject would target: " + l + " (" + result[0] + ")" : "eject target not found")
                 + "\r\n" + list;
        }
        return result;
    }

    // Names of the monitors that are connected to the eGPU (they turn off when it is ejected).
    public static List<string> Monitors(string gpuId)
    {
        List<string> names = new List<string>();
        uint gpuDn;
        if (gpuId == null || !Locate(gpuId, out gpuDn)) return names;
        List<Node> nodes = new List<Node>();
        Walk(gpuDn, 0, nodes, new Dictionary<string, string>());
        foreach (Node n in nodes)
            if (n.Id.StartsWith(@"DISPLAY\", StringComparison.OrdinalIgnoreCase) && IsPresent(n.Id))
                names.Add(n.Label.Length > 0 ? n.Label : n.Id);
        return names;
    }

    // Returns null on success, otherwise a message. cr = the CONFIGRET code.
    public static string Do(string instanceId, out int cr)
    {
        cr = 0;
        uint dn;
        if (!Locate(instanceId, out dn)) { cr = -1; return "Windows can't find the device any more."; }
        int vetoType;
        StringBuilder veto = new StringBuilder(260);
        cr = CM_Request_Device_EjectW(dn, out vetoType, veto, veto.Capacity, 0);
        if (cr == 0) return null;
        return veto.Length > 0 ? "Windows refused: " + veto : "Windows refused (code " + cr + ", veto type " + vetoType + ").";
    }
}

// ---- the same call as Device Manager's "Scan for hardware changes" ----
static class Hardware
{
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint dn, string id, uint flags);
    [DllImport("cfgmgr32.dll")] static extern int CM_Reenumerate_DevNode(uint dn, uint flags);
    const uint CM_REENUMERATE_SYNCHRONOUS = 0x1;
    public const int CR_ACCESS_DENIED = 0x33;

    // Returns 0 on success, otherwise a CONFIGRET error code (0x33 = needs administrator).
    public static int Rescan()
    {
        uint root;
        int cr = CM_Locate_DevNodeW(out root, null, 0);      // null = the root of the device tree
        if (cr != 0) return cr;
        return CM_Reenumerate_DevNode(root, CM_REENUMERATE_SYNCHRONOUS);
    }
}

class Settings
{
    public int PollSeconds = 5;
    public int DisconnectedPollSeconds = 60;   // safety-net checks while no eGPU is connected (plug-in is detected instantly)
    public bool Logging = true;
    public string EjectDevicePattern = "";     // empty = detect the eGPU's eject entry automatically
    public bool ConfirmEject = true;
    public bool ExternalOnly = true;           // only a NVIDIA GPU that Windows treats as external counts as the eGPU (false = old behaviour)
    public string ProfileInspectorPath = "";    // empty = nvidiaProfileInspector.exe next to this exe
    public bool ProfileInspectorPreRelease = true;   // when downloading it: newest release, including pre-releases (what you have now)

    public static Settings Load(string path)
    {
        Settings s = new Settings();
        try
        {
            if (!File.Exists(path)) return s;
            foreach (string raw in File.ReadAllLines(path))
            {
                try
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    int eq = line.IndexOf('=');
                    if (eq < 0) continue;
                    string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                    switch (k)
                    {
                        case "PollSeconds": s.PollSeconds = Math.Max(1, int.Parse(v)); break;
                        case "DisconnectedPollSeconds": s.DisconnectedPollSeconds = Math.Max(1, int.Parse(v)); break;
                        case "EjectDevicePattern": s.EjectDevicePattern = v; break;
                        case "ProfileInspectorPath": s.ProfileInspectorPath = v.Trim('"'); break;
                        case "ProfileInspectorPreRelease": s.ProfileInspectorPreRelease = bool.Parse(v); break;
                        case "ConfirmEject": s.ConfirmEject = bool.Parse(v); break;
                        case "ExternalOnly": s.ExternalOnly = bool.Parse(v); break;
                        case "Logging": s.Logging = bool.Parse(v); break;
                    }
                }
                catch { }      // ignore a bad line, keep reading the rest
            }
        }
        catch { }
        return s;
    }
}

// ================================================================================================================
// New UI. Everything below only draws when a menu or dialog is actually on screen:
// no timers, no animations, no background threads, no per-poll work. Fonts are created once and reused.
// ================================================================================================================

// An icon (Segoe MDL2 Assets code) attached to a menu item through its Tag.
class Glyph
{
    public string Code;
    public Glyph(string code) { Code = code; }
}

// Colours, fonts, DPI and Windows 11 rounded corners, shared by the menus and the dialogs.
static class UiTheme
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    public static bool Dark;
    public static float Scale = 1f;
    public static Color Surface, Hover, Text, Sub, Line, Track, Disabled, DialogBg, Footer, Field, FieldHover;
    public static readonly Color Accent = Color.FromArgb(0, 120, 212);
    public static readonly Color AccentHover = Color.FromArgb(16, 110, 190);
    public static readonly Color Good = Color.FromArgb(46, 160, 67);
    public static readonly Color Warn = Color.FromArgb(214, 140, 0);
    public static readonly Color Bad = Color.FromArgb(205, 49, 37);
    public static readonly Color BadHover = Color.FromArgb(180, 40, 30);
    public static readonly Color Neutral = Color.FromArgb(128, 128, 128);

    public static Font FTitle, FSub, FLabel, FValue, FHead, FBody, FButton, FGlyph;
    public static bool HasGlyphs;

    // If a drawing routine ever fails, the menu falls back to Windows' own look and the first few errors go to log.txt.
    public static Action<string> Report;
    static int paintErrors;

    public static void PaintFailed(string where, Exception ex)
    {
        try
        {
            paintErrors++;
            Action<string> report = Report;
            if (report != null && paintErrors <= 3)
                report("UI drawing error in " + where + ": " + ex.Message + (paintErrors == 3 ? " (further drawing errors are not logged)" : ""));
        }
        catch { }
    }

    public static string Describe()
    {
        return (Dark ? "dark" : "light") + " theme, display scale " + Math.Round(Scale * 100) + "%, icon font " + (HasGlyphs ? "ok" : "missing (menu icons hidden)");
    }

    // Called once at start-up, before any window exists.
    public static void Init()
    {
        try { SetProcessDPIAware(); } catch { }                 // crisp menus and dialogs instead of a blurry bitmap-scaled look
        try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Scale = Math.Max(1f, g.DpiX / 96f); } catch { }
        FTitle = new Font("Segoe UI Semibold", 10f);
        FSub = new Font("Segoe UI", 8.5f);
        FLabel = new Font("Segoe UI", 9f);
        FValue = new Font("Segoe UI Semibold", 9f);
        FHead = new Font("Segoe UI Semibold", 12f);
        FBody = new Font("Segoe UI", 9.5f);
        FButton = new Font("Segoe UI", 9f);
        FGlyph = new Font("Segoe MDL2 Assets", 10f);
        HasGlyphs = string.Equals(FGlyph.Name, "Segoe MDL2 Assets", StringComparison.OrdinalIgnoreCase);
        Refresh();
    }

    public static int S(int v) { return (int)Math.Round(v * Scale); }

    // Reads Windows' light/dark choice (one registry value). Called each time a menu or dialog opens, so a theme switch is picked up.
    public static void Refresh()
    {
        bool dark = false;
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                if (v is int) dark = (int)v == 0;
            }
        }
        catch { }
        Dark = dark;
        if (dark)
        {
            Surface = Color.FromArgb(43, 43, 43); Hover = Color.FromArgb(63, 63, 63); Text = Color.FromArgb(255, 255, 255);
            Sub = Color.FromArgb(171, 171, 171); Line = Color.FromArgb(70, 70, 70); Track = Color.FromArgb(78, 78, 78);
            Disabled = Color.FromArgb(118, 118, 118); DialogBg = Color.FromArgb(32, 32, 32); Footer = Color.FromArgb(25, 25, 25);
            Field = Color.FromArgb(55, 55, 55); FieldHover = Color.FromArgb(68, 68, 68);
        }
        else
        {
            Surface = Color.FromArgb(252, 252, 252); Hover = Color.FromArgb(237, 237, 237); Text = Color.FromArgb(27, 27, 27);
            Sub = Color.FromArgb(98, 98, 98); Line = Color.FromArgb(225, 225, 225); Track = Color.FromArgb(224, 224, 224);
            Disabled = Color.FromArgb(150, 150, 150); DialogBg = Color.FromArgb(255, 255, 255); Footer = Color.FromArgb(243, 243, 243);
            Field = Color.FromArgb(253, 253, 253); FieldHover = Color.FromArgb(245, 245, 245);
        }
    }

    public static Color HeatColor(int tempC)
    {
        return tempC < 65 ? Good : (tempC < 80 ? Warn : Bad);
    }

    public static GraphicsPath Round(Rectangle r, int radius)
    {
        int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // Windows 11: rounded corners for pop-ups and a dark title bar for dialogs. Silently ignored on older Windows.
    public static void Polish(IntPtr handle, bool form)
    {
        try { int round = 2; DwmSetWindowAttribute(handle, 33, ref round, 4); } catch { }
        if (form)
        {
            try { int dark = Dark ? 1 : 0; DwmSetWindowAttribute(handle, 20, ref dark, 4); } catch { }
        }
    }

    public static ToolStripSeparator Sep()
    {
        ToolStripSeparator s = new ToolStripSeparator();
        s.Margin = new Padding(0, S(3), 0, S(3));
        return s;
    }

    // Menu look for one drop-down: no old-style image column, a little breathing room, rounded corners on Windows 11.
    public static void StyleDropDown(ToolStripDropDown dd) { StyleDropDown(dd, true); }

    // icons: true for menus of clickable items (Windows reserves an icon column on the left, where the icon or check mark is drawn).
    public static void StyleDropDown(ToolStripDropDown dd, bool icons)
    {
        ToolStripDropDownMenu m = dd as ToolStripDropDownMenu;
        if (m != null)
        {
            m.ShowImageMargin = icons;
            m.ShowCheckMargin = false;
            if (icons) m.ImageScalingSize = new Size(S(28), S(16));
            m.Padding = new Padding(S(4));
        }
        dd.Opened += delegate { try { Polish(dd.Handle, false); } catch { } };
    }

    // Frees the placeholder icons of rows that are about to be thrown away (the "Apps and GPU" list is rebuilt every time it opens).
    public static void ReleaseImages(IEnumerable items)
    {
        foreach (ToolStripItem it in items)
        {
            ToolStripMenuItem mi = it as ToolStripMenuItem;
            if (mi == null) continue;
            Image img = mi.Image;
            if (img != null) { mi.Image = null; img.Dispose(); }
            if (mi.DropDownItems.Count > 0) ReleaseImages(mi.DropDownItems);
        }
    }

    // Roomier rows for every menu item (also the sub-menus, whatever is in them right now).
    public static void Style(ToolStripItemCollection items)
    {
        foreach (ToolStripItem it in items)
        {
            ToolStripMenuItem mi = it as ToolStripMenuItem;
            if (mi == null) continue;
            if (mi.Image == null)      // an empty (transparent) icon makes Windows reserve the icon column for this row
            {
                mi.Image = new Bitmap(S(28), S(16));
                mi.ImageScaling = ToolStripItemImageScaling.None;
            }
            if (mi.DropDownItems.Count > 0)
            {
                StyleDropDown(mi.DropDown);
                Style(mi.DropDownItems);
            }
        }
    }
}

// The pop-up menus' painter: flat surface, rounded hover, thin separators, vector check marks and chevrons.
class ModernRenderer : ToolStripProfessionalRenderer
{
    public ModernRenderer() { RoundedEdges = false; }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        try { RenderSurface(e); }
        catch (Exception ex) { UiTheme.PaintFailed("menu background", ex); base.OnRenderToolStripBackground(e); }
    }

    void RenderSurface(ToolStripRenderEventArgs e)
    {
        using (SolidBrush b = new SolidBrush(UiTheme.Surface)) e.Graphics.FillRectangle(b, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        try { RenderEdge(e); }
        catch (Exception ex) { UiTheme.PaintFailed("menu border", ex); base.OnRenderToolStripBorder(e); }
    }

    void RenderEdge(ToolStripRenderEventArgs e)
    {
        Rectangle r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        using (Pen p = new Pen(UiTheme.Line)) e.Graphics.DrawRectangle(p, r);
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        try { RenderMenuRow(e); }
        catch (Exception ex) { UiTheme.PaintFailed("menu item", ex); base.OnRenderMenuItemBackground(e); }
    }

    void RenderMenuRow(ToolStripItemRenderEventArgs e)
    {
        ToolStripItem it = e.Item;
        Graphics g = e.Graphics;
        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (it.Enabled && (it.Selected || it.Pressed))
        {
            Rectangle r = new Rectangle(0, UiTheme.S(1), it.Width, Math.Max(1, it.Height - UiTheme.S(2)));
            using (GraphicsPath gp = UiTheme.Round(r, UiTheme.S(5)))
            using (SolidBrush b = new SolidBrush(UiTheme.Hover))
                g.FillPath(b, gp);
        }
        ToolStripMenuItem mi = it as ToolStripMenuItem;
        if (mi != null && mi.Checked)
        {
            int size = UiTheme.S(10), x = UiTheme.S(13), y = (it.Height - size) / 2;
            using (Pen p = new Pen(UiTheme.Accent, Math.Max(1.6f, UiTheme.Scale * 1.8f)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new PointF[] {
                    new PointF(x, y + size * 0.55f), new PointF(x + size * 0.38f, y + size * 0.9f), new PointF(x + size, y + size * 0.12f) });
            }
        }
        Glyph gl = it.Tag as Glyph;
        if (gl != null && UiTheme.HasGlyphs)
        {
            Rectangle gr = new Rectangle(UiTheme.S(8), 0, UiTheme.S(24), it.Height);
            TextRenderer.DrawText(g, gl.Code, UiTheme.FGlyph, gr, it.Enabled ? UiTheme.Sub : UiTheme.Disabled,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
        g.SmoothingMode = old;
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { }      // drawn above, with the item

    // The blank placeholder icons only reserve the icon column. Not drawing them also removes the highlighted square Windows
    // puts behind the icon of a checked row.
    protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e) { }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        try { RenderRowText(e); }
        catch (Exception ex) { UiTheme.PaintFailed("menu text", ex); base.OnRenderItemText(e); }
    }

    void RenderRowText(ToolStripItemTextRenderEventArgs e)
    {
        Color c = e.Item.Enabled ? UiTheme.Text : UiTheme.Disabled;
        // Windows' own text box (it already leaves room for the icon column and the arrow), centred vertically in the row.
        Rectangle r = new Rectangle(e.TextRectangle.X, 0, Math.Max(10, e.TextRectangle.Width), e.Item.Height);
        TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, r, c,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis | TextFormatFlags.HidePrefix);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        try { RenderChevron(e); }
        catch (Exception ex) { UiTheme.PaintFailed("menu arrow", ex); base.OnRenderArrow(e); }
    }

    void RenderChevron(ToolStripArrowRenderEventArgs e)
    {
        Graphics g = e.Graphics;
        Rectangle r = e.ArrowRectangle;
        int cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2, s = UiTheme.S(3);
        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (Pen p = new Pen(UiTheme.Sub, Math.Max(1.2f, UiTheme.Scale * 1.3f)))
        {
            p.StartCap = LineCap.Round;
            p.EndCap = LineCap.Round;
            p.LineJoin = LineJoin.Round;
            g.DrawLines(p, new Point[] { new Point(cx - s / 2, cy - s), new Point(cx + s / 2, cy), new Point(cx - s / 2, cy + s) });
        }
        g.SmoothingMode = old;
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        try { RenderRule(e); }
        catch (Exception ex) { UiTheme.PaintFailed("menu separator", ex); base.OnRenderSeparator(e); }
    }

    void RenderRule(ToolStripSeparatorRenderEventArgs e)
    {
        int y = e.Item.Height / 2;
        using (Pen p = new Pen(UiTheme.Line)) e.Graphics.DrawLine(p, UiTheme.S(8), y, e.Item.Width - UiTheme.S(8), y);
    }
}

// A menu row: Windows' own size for it, plus a little extra room around the text and a roomier height.
class ModernMenuItem : ToolStripMenuItem
{
    public ModernMenuItem(string text) : base(text) { }

    public override Size GetPreferredSize(Size constrainingSize)
    {
        Size s = base.GetPreferredSize(constrainingSize);      // Windows' own width (icon column + text + arrow), then extra room
        return new Size(s.Width + UiTheme.S(16), Math.Max(s.Height + UiTheme.S(8), UiTheme.S(32)));
    }
}

// Card name with a status dot (and an optional second line). Used at the top of the right-click menu and of the left-click panel.
class HeaderItem : ToolStripItem
{
    string sub = "";
    Color dot = UiTheme.Neutral;
    public bool Rule;           // thin line under the header

    public string Sub
    {
        get { return sub; }
        set { value = value ?? ""; if (value != sub) { sub = value; Invalidate(); } }
    }

    public Color Dot
    {
        get { return dot; }
        set { if (value != dot) { dot = value; Invalidate(); } }
    }

    public override bool CanSelect { get { return false; } }

    public override Size GetPreferredSize(Size constrainingSize)
    {
        return new Size(UiTheme.S(256), UiTheme.S(54));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        try { PaintHeader(e); }
        catch (Exception ex) { UiTheme.PaintFailed("header", ex); }
    }

    void PaintHeader(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        int w = Width, h = Height, pad = UiTheme.S(14), dotD = UiTheme.S(10);
        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush b = new SolidBrush(dot)) g.FillEllipse(b, pad, (h - dotD) / 2, dotD, dotD);
        g.SmoothingMode = old;

        int tx = pad + dotD + UiTheme.S(10), tw = Math.Max(10, w - tx - pad);
        TextFormatFlags f = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        int th = UiTheme.FTitle.Height, sh = UiTheme.FSub.Height;
        if (sub.Length == 0)
        {
            TextRenderer.DrawText(g, Text, UiTheme.FTitle, new Rectangle(tx, (h - th) / 2, tw, th), UiTheme.Text, f);
        }
        else
        {
            int top = (h - (th + sh + UiTheme.S(1))) / 2;
            TextRenderer.DrawText(g, Text, UiTheme.FTitle, new Rectangle(tx, top, tw, th), UiTheme.Text, f);
            TextRenderer.DrawText(g, sub, UiTheme.FSub, new Rectangle(tx, top + th + UiTheme.S(1), tw, sh), UiTheme.Sub, f);
        }
        if (Rule)
        {
            using (Pen p = new Pen(UiTheme.Line)) g.DrawLine(p, UiTheme.S(10), h - 1, w - UiTheme.S(10), h - 1);
        }
    }
}

// One reading in the left-click panel: label on the left, value on the right, and an optional thin bar underneath.
class StatItem : ToolStripItem
{
    readonly bool hasBar;
    string label = "", value = "";
    float frac = -1f;
    Color barColor = UiTheme.Accent;

    public StatItem(bool bar) { hasBar = bar; }

    public override bool CanSelect { get { return false; } }

    public override Size GetPreferredSize(Size constrainingSize)
    {
        return new Size(UiTheme.S(256), UiTheme.S(hasBar ? 44 : 32));
    }

    // frac: 0..1 draws the bar, below 0 draws none. Repaints only when something changed.
    public void Set(string newLabel, string newValue, float newFrac, Color newColor)
    {
        if (newFrac > 1f) newFrac = 1f;
        if (newLabel == label && newValue == value && newFrac == frac && newColor == barColor) return;
        label = newLabel; value = newValue; frac = newFrac; barColor = newColor;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        try { PaintStat(e); }
        catch (Exception ex) { UiTheme.PaintFailed("stat row", ex); }
    }

    void PaintStat(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        int w = Width, h = Height, pad = UiTheme.S(14);
        bool bar = hasBar;
        int rowY = bar ? UiTheme.S(6) : 0, rowH = bar ? UiTheme.S(20) : h;
        TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

        int vw = TextRenderer.MeasureText(g, value, UiTheme.FValue, new Size(w, rowH), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
        int maxV = Math.Max(10, w - 2 * pad - UiTheme.S(60));
        if (vw > maxV) vw = maxV;
        TextRenderer.DrawText(g, label, UiTheme.FLabel, new Rectangle(pad, rowY, Math.Max(10, w - 2 * pad - vw - UiTheme.S(8)), rowH), UiTheme.Sub, f | TextFormatFlags.Left);
        TextRenderer.DrawText(g, value, UiTheme.FValue, new Rectangle(w - pad - vw, rowY, vw, rowH), UiTheme.Text, f | TextFormatFlags.Right);

        if (bar && frac >= 0f)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(pad, h - UiTheme.S(12), w - 2 * pad, UiTheme.S(4));
            using (GraphicsPath tp = UiTheme.Round(track, UiTheme.S(2)))
            using (SolidBrush tb = new SolidBrush(UiTheme.Track))
                g.FillPath(tb, tp);
            int fw = (int)Math.Round(track.Width * frac);
            if (frac > 0f && fw < track.Height) fw = track.Height;
            if (fw > 0)
            {
                Rectangle fill = new Rectangle(track.X, track.Y, fw, track.Height);
                using (GraphicsPath fp = UiTheme.Round(fill, UiTheme.S(2)))
                using (SolidBrush fb = new SolidBrush(barColor))
                    g.FillPath(fb, fp);
            }
            g.SmoothingMode = old;
        }
    }
}

// Shared look for the app's dialogs: heading, text, a footer strip with flat buttons, dark/light to match Windows.
// Picked = index of the button that was chosen, -1 when closed another way.
class ModernDialog : Form
{
    public int Picked = -1;

    // primary: button drawn in the accent colour (-1 none). danger: the first button is drawn red.
    // def: the button Enter presses. cancel: the button Esc presses (-1 none).
    public ModernDialog(string title, string heading, string body, string[] buttons, int primary, int def, int cancel, bool danger)
    {
        UiTheme.Refresh();
        Text = title;
        Font = UiTheme.FBody;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        BackColor = UiTheme.DialogBg;
        ForeColor = UiTheme.Text;
        HandleCreated += delegate { UiTheme.Polish(Handle, true); };
        Shown += delegate { Activate(); };

        int pad = UiTheme.S(24), gap = UiTheme.S(8), btnH = UiTheme.S(32);
        TextFormatFlags mf = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        int[] bw = new int[buttons.Length];
        int total = 0;
        for (int i = 0; i < buttons.Length; i++)
        {
            bw[i] = Math.Max(UiTheme.S(88), TextRenderer.MeasureText(buttons[i], UiTheme.FButton, new Size(int.MaxValue, btnH), mf).Width + UiTheme.S(32));
            total += bw[i] + (i > 0 ? gap : 0);
        }
        int clientW = Math.Max(UiTheme.S(460), total + 2 * pad);
        int cw = clientW - 2 * pad;

        TextFormatFlags wf = TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        int headH = TextRenderer.MeasureText(heading, UiTheme.FHead, new Size(cw, int.MaxValue), wf).Height + UiTheme.S(4);
        int bodyH = TextRenderer.MeasureText(body, UiTheme.FBody, new Size(cw, int.MaxValue), wf).Height + UiTheme.S(6);
        int footerH = UiTheme.S(68);
        int y = UiTheme.S(3) + UiTheme.S(22);

        Panel strip = new Panel();                      // thin colour strip at the top
        strip.BackColor = danger ? UiTheme.Bad : UiTheme.Accent;
        strip.SetBounds(0, 0, clientW, UiTheme.S(3));
        Controls.Add(strip);

        Label head = new Label();
        head.AutoSize = false;
        head.UseMnemonic = false;
        head.Font = UiTheme.FHead;
        head.ForeColor = UiTheme.Text;
        head.BackColor = UiTheme.DialogBg;
        head.Text = heading;
        head.SetBounds(pad, y, cw, headH);
        Controls.Add(head);
        y += headH + UiTheme.S(10);

        Label text = new Label();
        text.AutoSize = false;
        text.UseMnemonic = false;
        text.Font = UiTheme.FBody;
        text.ForeColor = UiTheme.Sub;
        text.BackColor = UiTheme.DialogBg;
        text.Text = body;
        text.SetBounds(pad, y, cw, bodyH);
        Controls.Add(text);
        y += bodyH + UiTheme.S(24);

        Panel footer = new Panel();
        footer.BackColor = UiTheme.Footer;
        footer.SetBounds(0, y, clientW, footerH);
        Controls.Add(footer);

        Button[] made = new Button[buttons.Length];
        int x = clientW - pad;
        for (int i = buttons.Length - 1; i >= 0; i--)
        {
            x -= bw[i];
            Button b = new Button();
            int index = i;
            bool red = danger && i == 0, accent = !danger && i == primary;
            b.Text = buttons[i];
            b.Font = UiTheme.FButton;
            b.UseVisualStyleBackColor = false;
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Default;
            if (red || accent)
            {
                b.BackColor = red ? UiTheme.Bad : UiTheme.Accent;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = red ? UiTheme.BadHover : UiTheme.AccentHover;
                b.FlatAppearance.MouseDownBackColor = red ? UiTheme.BadHover : UiTheme.AccentHover;
            }
            else
            {
                b.BackColor = UiTheme.Field;
                b.ForeColor = UiTheme.Text;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = UiTheme.Line;
                b.FlatAppearance.MouseOverBackColor = UiTheme.FieldHover;
                b.FlatAppearance.MouseDownBackColor = UiTheme.FieldHover;
            }
            b.SetBounds(x, (footerH - btnH) / 2, bw[i], btnH);
            b.Click += delegate { Picked = index; Close(); };
            footer.Controls.Add(b);
            made[i] = b;
            x -= gap;
        }
        if (def >= 0 && def < made.Length) { AcceptButton = made[def]; ActiveControl = made[def]; }
        if (cancel >= 0 && cancel < made.Length) CancelButton = made[cancel];
        ClientSize = new Size(clientW, y + footerH);
    }
}

// A two-button dialog whose buttons say what they do (a MessageBox can only say Yes / No).
// Enter and Esc both pick the second, safe button unless defaultAccept is set (then Enter picks the first).
class AskForm : ModernDialog
{
    public bool Accepted { get { return Picked == 0; } }

    public AskForm(string title, string heading, string body, string acceptText, string declineText)
        : this(title, heading, body, acceptText, declineText, false, false) { }

    public AskForm(string title, string heading, string body, string acceptText, string declineText, bool defaultAccept, bool danger)
        : base(title, heading, body, new string[] { acceptText, declineText }, defaultAccept ? 0 : 1, defaultAccept ? 0 : 1, 1, danger) { }
}

// The "download Profile Inspector?" prompt. A MessageBox only has three buttons, so this small dialog has one per choice.
class InspectorChoiceForm : ModernDialog
{
    // "stable", "prerelease", "browser", or null when cancelled
    public string Choice
    {
        get { return Picked == 0 ? "stable" : (Picked == 1 ? "prerelease" : (Picked == 2 ? "browser" : null)); }
    }

    public InspectorChoiceForm(string target, bool preferPreRelease)
        : base("NVIDIA Profile Inspector", "NVIDIA Profile Inspector was not found",
            "It was not found next to eGPU Status.\n\n"
            + "Download it from github.com/Orbmu2k/nvidiaProfileInspector and unpack it into:\n" + target + "\n\n"
            + "Stable = the newest release GitHub marks as the latest.\n"
            + "Pre-release = the newest build, which may be a test version.\n\n"
            + "This app runs as administrator, so the downloaded program will too. Only continue if you trust that project.",
            new string[] { "Stable", "Pre-release", "Open download page", "Cancel" },
            preferPreRelease ? 1 : 0, preferPreRelease ? 1 : 0, 3, false) { }
}

// Hidden window that receives Windows' "the device list changed" broadcast (plug, unplug, wake from sleep).
class DeviceWatcher : NativeWindow
{
    const int WM_DEVICECHANGE = 0x0219, DBT_DEVNODES_CHANGED = 0x0007;
    public event Action Changed;

    public DeviceWatcher() { CreateHandle(new CreateParams()); }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_DEVICECHANGE && m.WParam.ToInt32() == DBT_DEVNODES_CHANGED)
        {
            Action a = Changed;
            if (a != null) { try { a(); } catch { } }
        }
        base.WndProc(ref m);
    }
}

// ---- per-program graphics preference: the same list as Windows Settings > System > Display > Graphics ----
// Everything about it lives in this class. It is only used when "Programs and GPU" is opened in the right-click menu
// (and for one read-only line in the start-up report). Nothing here runs in the background.
static class GpuPrefs
{
    public const string KeyPath = @"Software\Microsoft\DirectX\UserGpuPreferences";     // per user; one value per program: its full path
    const string Token = "GpuPreference=";                                              // 0 Windows decides, 1 power saving, 2 high performance

    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "QueryFullProcessImageNameW", SetLastError = true)]
    static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder buffer, ref int size);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);

    delegate bool EnumWindowsProc(IntPtr window, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr window);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    // ---- the value Windows stores, e.g. "GpuPreference=2;" (other settings in the same string are kept as they are) ----
    public static int PrefOf(string data)
    {
        if (string.IsNullOrEmpty(data)) return 0;
        foreach (string part in data.Split(';'))
        {
            string t = part.Trim();
            if (t.StartsWith(Token, StringComparison.OrdinalIgnoreCase))
            {
                int v;
                return int.TryParse(t.Substring(Token.Length), out v) ? v : -1;
            }
        }
        return 0;
    }

    // The new string for `value`. Other settings in the same string are kept. "Auto" is written as GpuPreference=0, so the app
    // stays in Windows' list just like when you choose "Let Windows decide" in Settings (nothing is ever deleted).
    public static string WithPref(string data, int value)
    {
        List<string> tokens = new List<string>();
        bool replaced = false;
        if (!string.IsNullOrEmpty(data))
            foreach (string part in data.Split(';'))
            {
                string t = part.Trim();
                if (t.Length == 0) continue;
                if (t.StartsWith(Token, StringComparison.OrdinalIgnoreCase))
                {
                    if (!replaced) { tokens.Add(Token + value); replaced = true; }
                }
                else tokens.Add(t);
            }
        if (!replaced) tokens.Insert(0, Token + value);
        return string.Join(";", tokens.ToArray()) + ";";
    }

    public static string PrefText(int pref)
    {
        return pref == 0 ? "Auto" : pref == 1 ? "iGPU" : pref == 2 ? "eGPU" : "Custom";
    }

    // ---- which programs may be changed ----
    public static bool IsEligible(string path)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return false;
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (windows.Length > 0 && path.StartsWith(windows + "\\", StringComparison.OrdinalIgnoreCase)) return false;     // Windows itself
            if (path.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) >= 0) return false;                     // Store apps
            if (string.Equals(path, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase)) return false;           // this app
            return File.Exists(path);
        }
        catch { return false; }
    }

    public static string ImagePathOf(int pid)
    {
        IntPtr h = OpenProcess(0x1000, false, pid);          // PROCESS_QUERY_LIMITED_INFORMATION
        if (h == IntPtr.Zero) return null;
        try
        {
            StringBuilder sb = new StringBuilder(1024);
            int size = sb.Capacity;
            return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : null;
        }
        finally { CloseHandle(h); }
    }

    static string NameOf(string path)
    {
        string name = "";
        try { name = (FileVersionInfo.GetVersionInfo(path).FileDescription ?? "").Trim(); } catch { }
        if (name.Length == 0 || name.Length > 40) name = Path.GetFileNameWithoutExtension(path);
        return name;
    }

    // Open programs that have a visible window: one entry per exe, sorted by name. Key = full path, value = display name.
    public static List<KeyValuePair<string, string>> ListPrograms()
    {
        Dictionary<string, string> found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Process p in Process.GetProcesses())
        {
            try
            {
                if (p.MainWindowHandle == IntPtr.Zero || p.MainWindowTitle.Length == 0) continue;
                string path = ImagePathOf(p.Id);
                if (!found.ContainsKey(path ?? "") && IsEligible(path)) found[path] = NameOf(path);
            }
            catch { }
            finally { p.Dispose(); }
        }
        List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>(found);
        list.Sort(delegate (KeyValuePair<string, string> a, KeyValuePair<string, string> b)
            { return string.Compare(a.Value, b.Value, StringComparison.OrdinalIgnoreCase); });
        return list;
    }

    // ---- writing one program's preference. Returns null on success, otherwise why not. ----
    public static string Apply(string path, int value, out string oldData, out string newData)
    {
        oldData = null;
        newData = null;
        if (!IsEligible(path)) return "that app can't be changed from here";
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
        {
            if (key == null) return "Windows' graphics list couldn't be opened";
            object raw = key.GetValue(path);
            if (raw != null && !(raw is string)) return "Windows stores this entry in a format this app doesn't recognize, so it was left as is";
            oldData = raw as string;
            if (PrefOf(oldData) == value) { newData = oldData; return null; }      // already set: nothing to write
            newData = WithPref(oldData, value);
            key.SetValue(path, newData, RegistryValueKind.String);
            object check = key.GetValue(path);
            if (!(check is string) || (string)check != newData) return "Windows didn't keep the new value";
        }
        return null;
    }

    // ---- closing an app, politely ----
    public static List<Process> ProcessesOf(string path)
    {
        List<Process> list = new List<Process>();
        foreach (Process p in Process.GetProcesses())
        {
            bool match = false;
            try { match = string.Equals(ImagePathOf(p.Id), path, StringComparison.OrdinalIgnoreCase); } catch { }
            if (match) list.Add(p); else p.Dispose();
        }
        return list;
    }

    public static bool IsRunning(string path)
    {
        List<Process> list = ProcessesOf(path);
        bool running = list.Count > 0;
        foreach (Process p in list) p.Dispose();
        return running;
    }

    static bool AllExited(List<Process> list)
    {
        foreach (Process p in list)
        {
            try { if (!p.HasExited) return false; } catch { return false; }       // unknown counts as "still open"
        }
        return true;
    }

    // Sends the normal "close" request (WM_CLOSE, like clicking X) to every visible window of these processes.
    // A browser such as Chrome keeps all its windows in one process, so closing only the "main window" is not enough.
    static int AskWindowsToClose(HashSet<int> pids)
    {
        int asked = 0;
        EnumWindowsProc callback = delegate (IntPtr window, IntPtr lParam)
        {
            uint pid;
            GetWindowThreadProcessId(window, out pid);
            if (pids.Contains((int)pid) && IsWindowVisible(window)
                && GetWindow(window, 4) == IntPtr.Zero          // GW_OWNER: dialogs belong to a main window and close with it
                && GetWindowTextLength(window) > 0)
            {
                if (PostMessage(window, 0x0010, IntPtr.Zero, IntPtr.Zero)) asked++;      // WM_CLOSE
            }
            return true;
        };
        EnumWindows(callback, IntPtr.Zero);
        return asked;
    }

    // Asks the app to close all its windows the way you would (it is never forced, and it is not reopened).
    // Waits up to 20 s and returns a message for the user. `windows` is how many windows were asked to close (for the log).
    public static string CloseApp(string path, string name, out int windows)
    {
        windows = 0;
        List<Process> procs = ProcessesOf(path);
        try
        {
            if (procs.Count == 0) return name + " isn't open.";
            HashSet<int> pids = new HashSet<int>();
            foreach (Process p in procs)
            {
                try { pids.Add(p.Id); } catch { }
            }
            windows = AskWindowsToClose(pids);
            if (windows == 0)       // no ordinary window found: last resort, ask each process's main window
                foreach (Process p in procs)
                {
                    try { if (p.MainWindowHandle != IntPtr.Zero && p.CloseMainWindow()) windows++; } catch { }
                }
            if (windows == 0) return name + " has no window to close from here. Close it yourself, then reopen it.";
            for (int i = 0; i < 80 && !AllExited(procs); i++) Thread.Sleep(250);
            if (!AllExited(procs)) return name + " is still open (it may be waiting for you, or running in the tray). Close it fully, then reopen it.";
            return name + " closed. Reopen it to use the new setting.";
        }
        finally { foreach (Process p in procs) p.Dispose(); }
    }

    // ---- for the start-up report (read-only) ----
    public static string SummaryText()
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
        {
            if (key == null) return "list not created yet (Windows creates it when a program is first given a preference)";
            string[] names = key.GetValueNames();
            int high = 0, low = 0, custom = 0;
            List<string> shown = new List<string>();
            foreach (string n in names)
            {
                string data = key.GetValue(n) as string;
                int pref = PrefOf(data);
                if (pref == 2) high++; else if (pref == 1) low++; else if (pref != 0) custom++;
                if (pref != 0 && shown.Count < 8)
                {
                    string shortName;
                    try { shortName = Path.GetFileName(n); } catch { shortName = n; }      // an odd entry name must not hide the rest
                    shown.Add(shortName + "=" + PrefText(pref));
                }
            }
            return names.Length + " program(s) listed (" + high + " eGPU/high performance, " + low + " iGPU/power saving, " + custom + " custom)"
                + (shown.Count > 0 ? ": " + string.Join(", ", shown.ToArray()) : "");
        }
    }

    // Open programs that are set to the high-performance GPU, i.e. the ones likely to be using the eGPU. For the eGPU report.
    public static string OpenOnEgpuText()
    {
        List<string> names = new List<string>();
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
        {
            if (key == null) return "none";
            foreach (KeyValuePair<string, string> program in ListPrograms())
                if (PrefOf(key.GetValue(program.Key) as string) == 2) names.Add(program.Value);
        }
        return names.Count > 0 ? string.Join(", ", names.ToArray()) : "none";
    }
}

class TrayApp : ApplicationContext
{
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "eGPU-Status";
    const string TaskName = "eGPU-Status";

    readonly string exeDir = AppDomain.CurrentDomain.BaseDirectory;
    readonly Settings cfg;
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Control sync = new Control();               // lets the polling thread update the UI
    readonly ManualResetEvent stop = new ManualResetEvent(false);
    readonly AutoResetEvent wake = new AutoResetEvent(false);   // "check right now"
    readonly HeaderItem title = new HeaderItem();               // header of the right-click menu (card name or state)
    // The left-click panel: the readings as a small pop-up, so the right-click menu can be only buttons.
    readonly HeaderItem sTitle = new HeaderItem();              // card name; its second line is the PC this eGPU is paired with, e.g. "ASUS ROG Xbox Ally X (RC73XA)"
    readonly StatItem sTemp = new StatItem(true), sFan = new StatItem(true), sLoad = new StatItem(true),
        sPower = new StatItem(false), sVram = new StatItem(true);
    readonly ContextMenuStrip statsMenu = new ContextMenuStrip();
    readonly ContextMenuStrip gpuChoiceMenu = new ContextMenuStrip();      // the "which GPU for this app" pop-up (opens on click, so there is no hover race)
    string lastTip = "";
    readonly ToolStripMenuItem refreshItem = new ModernMenuItem("Refresh (scan for hardware changes)");
    readonly ToolStripMenuItem ejectItem = new ModernMenuItem("Eject eGPU...");
    readonly ToolStripMenuItem logItem = new ModernMenuItem("Open log");
    readonly ToolStripMenuItem inspectorItem = new ModernMenuItem("NVIDIA Profile Inspector");
    readonly ToolStripMenuItem programsItem = new ModernMenuItem("Apps and GPU");
    readonly ToolStripMenuItem startupItem = new ModernMenuItem("Start with Windows");
    readonly object logGate = new object();
    volatile bool ejecting;
    volatile bool safeToUnplug;
    volatile bool downloadingInspector;
    string knownGpuId;                     // the eGPU's instance id, to tell "ejected" from "unplugged"
    volatile bool wasPresent;
    bool triedGpuId;
    string iconText;
    int iconArgb;
    volatile bool scanRequested;
    // If the eGPU is not there after start-up or wake, Windows may simply not have enumerated it yet. The same "scan for
    // hardware changes" as the Refresh button is then done automatically, a few times at most (administrator only).
    volatile int autoScansLeft = IsAdmin() ? 3 : 0;
    DateTime nextAutoScan = DateTime.UtcNow.AddSeconds(20);      // give Windows a chance to find it by itself first
    volatile bool devChanged;               // Windows reported a device-tree change (plug, unplug, wake)
    volatile int fastRetries;               // extra quick checks after a hardware change or wake
    volatile Reading latest;                // the most recent reading
    readonly ManualResetEvent firstPoll = new ManualResetEvent(false);
    DeviceWatcher watcher;
    PowerModeChangedEventHandler powerHandler;
    const int BusyLoadPct = 15;             // eject prompt warns above this GPU load
    const double BusyVramGb = 2.0;          // ... or above this much video memory in use
    string lastName = "";
    string lastState = "", lastNote = "";
    bool vramFull;
    bool vramFullLogged;                    // the "reads full" line was written, so write the matching "back to normal" one
    DateTime lastVramLog = DateTime.MinValue;
    bool sawAbsent;                         // poll thread only: the eGPU was missing since the reader started
    string lastPollError = "";
    DateTime freshReaderAt = DateTime.MinValue;
    long lastMemMb;                         // baseline for the memory trail
    volatile bool selfCheckDone;
    int egpuReported;                       // 0 until the eGPU-specific start-up checks have been claimed
    int selfOk, selfWarn;
    bool powerOk;
    // Session numbers for the log. Only the poll thread touches them, so no locking is needed.
    DateTime sessionStart;
    int peakTemp, peakLoad;
    double peakPower, peakVram;

    // Update speeds (seconds). Picked in the tray menu, saved next to the exe, and they win over config.ini.
    volatile int pollSeconds, idlePollSeconds;
    static readonly string[] SpeedKeys = { "2", "5", "15" };
    static readonly string[] SpeedNames = { "Fast (2 s)", "Normal (5 s)", "Slow (15 s)" };
    static readonly string[] IdleKeys = { "2", "5", "15", "60" };      // plug-in is detected instantly, so slow safety-net checks are fine
    static readonly string[] IdleNames = { "Fast (2 s)", "Normal (5 s)", "Slow (15 s)", "Very slow (60 s)" };

    public TrayApp()
    {
        cfg = Settings.Load(Path.Combine(exeDir, "config.ini"));
        Probe.AnyGpu = !cfg.ExternalOnly;
        IntPtr unused = sync.Handle;                      // create the handle on the UI thread
        pollSeconds = LoadSeconds("pollspeed.txt", cfg.PollSeconds);
        idlePollSeconds = LoadSeconds("idlepollspeed.txt", cfg.DisconnectedPollSeconds);

        ToolStripManager.Renderer = new ModernRenderer();      // flat, rounded pop-up menus (drawn only while a menu is open)
        sTitle.Rule = true;
        refreshItem.Click += delegate { RefreshNow(); };
        ejectItem.Click += delegate { OnEject(); };
        logItem.Click += delegate { OpenLog(); };
        inspectorItem.Click += delegate { OpenProfileInspector(); };
        ToolStripMenuItem loadingItem = new ModernMenuItem("Loading\u2026");      // a submenu needs one item before it can open
        loadingItem.Enabled = false;
        programsItem.DropDownItems.Add(loadingItem);
        programsItem.DropDownOpening += delegate { BuildProgramsMenu(); };
        Probe.Log = delegate (string m) { Log(m); };
        UiTheme.Report = delegate (string m) { Log(m); };
        ThreadPool.QueueUserWorkItem(delegate      // schtasks can take a moment: never on the UI thread
        {
            bool on = StartupEnabled();
            try { sync.BeginInvoke(new MethodInvoker(delegate { startupItem.Checked = on; })); } catch { }
        });
        startupItem.Click += delegate
        {
            bool want = !startupItem.Checked;
            startupItem.Enabled = false;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string msg = SetStartup(want);
                bool on = StartupEnabled();
                Log("Start with Windows is now " + (on ? "ON" : "OFF") + (msg != null ? " (" + msg + ")" : "") + ".");
                try
                {
                    sync.BeginInvoke(new MethodInvoker(delegate
                    {
                        startupItem.Checked = on;
                        startupItem.Enabled = true;
                        if (msg != null) tray.ShowBalloonTip(8000, "Start with Windows", msg, ToolTipIcon.Warning);
                    }));
                }
                catch { }
            });
        };
        ToolStripMenuItem exit = new ModernMenuItem("Exit");
        exit.Click += delegate { Quit(); };

        ToolStripMenuItem speedMenu = new ModernMenuItem("Update speed");
        speedMenu.DropDownItems.Add(ChoiceMenu("Status Report", SpeedKeys, SpeedNames,
            delegate () { return pollSeconds.ToString(); }, delegate (string k) { SetPollSeconds(k, false); }));
        speedMenu.DropDownItems.Add(ChoiceMenu("Connection Check", IdleKeys, IdleNames,
            delegate () { return idlePollSeconds.ToString(); }, delegate (string k) { SetPollSeconds(k, true); }));

        ContextMenuStrip menu = new ContextMenuStrip();
        refreshItem.Tag = new Glyph("\uE72C");
        ejectItem.Tag = new Glyph("\uE74A");
        inspectorItem.Tag = new Glyph("\uE713");
        programsItem.Tag = new Glyph("\uE71D");
        speedMenu.Tag = new Glyph("\uE916");
        logItem.Tag = new Glyph("\uE8A5");
        exit.Tag = new Glyph("\uE711");
        menu.Items.AddRange(new ToolStripItem[] { title,
            UiTheme.Sep(), refreshItem, ejectItem, UiTheme.Sep(), inspectorItem, programsItem, speedMenu, logItem, UiTheme.Sep(), startupItem, exit,
            UiTheme.Sep(), DisabledItem("Version " + AppInfo.Version + " (" + AppInfo.Channel + ")") });      // dim, not clickable
        UiTheme.StyleDropDown(menu);
        UiTheme.Style(menu.Items);
        menu.Opening += delegate { UiTheme.Refresh(); wake.Set(); };      // right-click always shows fresh numbers (and follows Windows' light/dark setting)
        tray.ContextMenuStrip = menu;
        statsMenu.Items.AddRange(new ToolStripItem[] { sTitle, sTemp, sFan, sLoad, sPower, sVram });
        UiTheme.StyleDropDown(statsMenu, false);
        UiTheme.StyleDropDown(gpuChoiceMenu);
        ThreadPool.QueueUserWorkItem(delegate       // read once, in the background: nothing is polled
        {
            string hostText = "";
            try { string[] hostParts = GetHost(); hostText = HostName(hostParts[0], hostParts[1]); } catch { }
            if (hostText.Length == 0) return;
            try { sync.BeginInvoke(new MethodInvoker(delegate { sTitle.Sub = hostText; })); } catch { }
        });
        statsMenu.Opening += delegate { UiTheme.Refresh(); wake.Set(); };      // the panel opens with fresh numbers too
        tray.MouseUp += delegate (object sender, MouseEventArgs args) { if (args.Button == MouseButtons.Left) ShowStats(); };
        ShowNotConnected("Starting...");
        tray.Visible = true;
        try { watcher = new DeviceWatcher(); watcher.Changed += OnDeviceChange; }
        catch (Exception ex) { watcher = null; Log("Hardware-change listener failed: " + ex.Message); }
        powerHandler = OnPowerMode;
        try { SystemEvents.PowerModeChanged += powerHandler; powerOk = true; }
        catch (Exception ex) { Log("Sleep/wake listener failed: " + ex.Message); }

        Log("Started eGPU Status " + AppInfo.Full + ". Update every " + pollSeconds + "s (every " + idlePollSeconds
            + "s while no eGPU). Eject device: " + (cfg.EjectDevicePattern.Length > 0 ? cfg.EjectDevicePattern : "automatic")
            + (IsAdmin() ? " (running as administrator)" : " (not administrator)"));
        Thread poll = new Thread(PollLoop);
        poll.IsBackground = true;
        poll.Start();
        if (cfg.Logging)
        {
            Thread check = new Thread(SelfCheck);
            check.IsBackground = true;
            check.Start();
        }
    }

    // ---- instant detection ----
    void OnDeviceChange()
    {
        devChanged = true;
        if (!wasPresent) fastRetries = 3;      // a plugged-in eGPU needs a few seconds before its driver answers
        wake.Set();
    }

    void OnPowerMode(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.Resume) return;
        Log("Resumed from sleep or hibernate: restarting the NVIDIA reader and checking the eGPU.");
        Probe.Stop();                          // its driver connection may be stale after sleep; the next poll starts a fresh one
        autoScansLeft = IsAdmin() ? 3 : 0;     // the eGPU may need a scan to come back after wake too
        nextAutoScan = DateTime.UtcNow.AddSeconds(8);
        fastRetries = 4;
        devChanged = true;
        wake.Set();
    }

    // Device changes arrive in bursts. Wait until it has been quiet for a second (at most 5 s). False = shutting down.
    bool SettleDevices()
    {
        int waited = 0;
        while (waited < 5000)
        {
            devChanged = false;
            if (stop.WaitOne(1000)) return false;
            waited += 1000;
            if (!devChanged) break;
        }
        devChanged = false;
        return true;
    }

    // ---- polling ----
    void PollLoop()
    {
        int wait = pollSeconds;
        while (!stop.WaitOne(0))
        {
            if (!ejecting)
            {
                try
                {
                    if (scanRequested) { scanRequested = false; RescanHardware(); }
                    Reading r = Probe.Read();
                    // After a replug the reader's driver connection can report wrong video memory (stuck at "full"). Once the
                    // card has had a few seconds to settle, the reader is restarted one time so it opens a fresh connection.
                    if (!r.Present) { sawAbsent = true; freshReaderAt = DateTime.MinValue; }
                    else if (sawAbsent) { sawAbsent = false; freshReaderAt = DateTime.UtcNow.AddSeconds(20); }
                    else if (freshReaderAt != DateTime.MinValue && DateTime.UtcNow >= freshReaderAt)
                    {
                        freshReaderAt = DateTime.MinValue;
                        Probe.Restart();
                        Log("NVIDIA reader restarted once after the eGPU came back (fresh driver connection).");
                    }
                    if (r.Present && !wasPresent) knownGpuId = Eject.FindGpuId(r.Name);
                    else if (!r.Present && !triedGpuId && knownGpuId == null) knownGpuId = Eject.FindGpuId(lastName);
                    triedGpuId = true;
                    wasPresent = r.Present;
                    r.Held = !r.Present && r.Error.Length == 0 && Eject.IsStopped(knownGpuId);
                    latest = r;
                    LogChanges(r);
                    sync.BeginInvoke(new MethodInvoker(delegate { Show(r); }));
                    if (r.Present) autoScansLeft = 0;       // found: no more automatic scans (re-armed after a wake)
                    if (!r.Present && !r.Held && r.Error.Length == 0 && autoScansLeft > 0 && DateTime.UtcNow >= nextAutoScan)
                    {
                        autoScansLeft--;
                        nextAutoScan = DateTime.UtcNow.AddSeconds(30);
                        Log("No eGPU yet: asking Windows to scan for hardware changes (automatic, " + autoScansLeft + " more scan(s) possible).");
                        int cr = Hardware.Rescan();
                        if (cr == 0) { Log("Hardware scan done."); fastRetries = 3; }      // then look again every 3 s while the driver attaches
                        else { autoScansLeft = 0; Log("Automatic hardware scan not possible (code " + cr + "); use the Refresh button instead."); }
                    }
                    wait = r.Present ? pollSeconds : idlePollSeconds;
                    if (r.Present) fastRetries = 0;
                    else if (fastRetries > 0) { fastRetries--; wait = 3; }     // right after a plug-in or wake: look again soon
                    firstPoll.Set();
                    lastPollError = "";
                }
                catch (Exception e)
                {
                    if (e.Message != lastPollError) { lastPollError = e.Message; Log("Poll error: " + e.Message); }      // not again on every poll
                }
            }
            // Sleep until the next poll, a hardware change, the "Refresh now" button, or shutdown.
            int which = WaitHandle.WaitAny(new WaitHandle[] { stop, wake }, wait * 1000);
            if (which == 0) break;
            if (which == 1 && devChanged && !SettleDevices()) break;
        }
    }

    // ---- start-up report ----
    // One block in log.txt after every start: facts about the PC and the app (INFO) and pass/fail checks (OK / WARN).
    // The eGPU-specific part runs once, as soon as the eGPU is there: at start-up, or later if it shows up late.
    void Rep(bool good, string msg)
    {
        if (good) selfOk++; else selfWarn++;
        Log("Self-check: " + (good ? "OK   " : "WARN ") + msg);
    }

    // One fact. A failure in one lookup is written as "unavailable" and never stops the rest of the report.
    void Info(string label, Func<string> get)
    {
        string value;
        try { value = get(); }
        catch (Exception ex) { value = "unavailable (" + ex.Message + ")"; }
        Log("Self-check: INFO " + label + ": " + value);
    }

    bool Claim() { return Interlocked.CompareExchange(ref egpuReported, 1, 0) == 0; }

    void SelfCheck()
    {
        try
        {
            Info("windows", delegate { return WindowsText() + ", up " + FormatSpan(TimeSpan.FromMilliseconds(GetTickCount64())); });
            Info("runtime", delegate { return RuntimeText(); });
            Info("machine", delegate { return MachineText() + " | " + PowerText(); });
            Info("app", delegate { return "eGPU Status " + AppInfo.Full + " | " + Application.ExecutablePath + " (modified " + File.GetLastWriteTime(Application.ExecutablePath).ToString("yyyy-MM-dd HH:mm") + ")"; });
            Info("screens", delegate { return ScreensText(); });
            Info("video adapters", delegate { return VideoText(); });
            Info("nvidia libraries", delegate { return NvidiaLibsText(); });
            Info("files", delegate { return FilesText(); });
            Info("interface", delegate { return UiTheme.Describe(); });
            Info("graphics preferences", delegate { return GpuPrefs.SummaryText(); });

            Rep(true, "settings: " + pollSeconds + " s while connected, " + idlePollSeconds + " s while no eGPU, confirm eject "
                + (cfg.ConfirmEject ? "on" : "off") + ", external-NVIDIA-only check " + (cfg.ExternalOnly ? "on" : "off (ExternalOnly=false)") + ", config.ini " + (File.Exists(Path.Combine(exeDir, "config.ini")) ? "found" : "not present (defaults)"));
            bool admin = IsAdmin();
            Rep(admin, admin ? "running as administrator (hardware scan available)" : "not running as administrator (the Refresh hardware scan will be refused)");
            Rep(watcher != null, watcher != null ? "hardware-change listener active (instant plug and unplug detection)"
                                                 : "hardware-change listener NOT active (only timed checks)");
            Rep(powerOk, powerOk ? "sleep/wake listener active" : "sleep/wake listener NOT active");
            Rep(true, admin ? "automatic hardware scan available (up to 3 scans if no eGPU shows up after start-up or wake)"
                            : "automatic hardware scan off (needs administrator); use the Refresh button");

            bool answered = firstPoll.WaitOne(20000);
            Reading r = latest;
            if (!answered || r == null) Rep(false, "no status reading within 20 s");
            else if (r.Error.Length > 0) Rep(false, "NVIDIA reader: " + r.Error);
            else Rep(true, "NVIDIA reader process " + Probe.Info() + (r.Present ? ", readings OK (" + r.Name + ", " + r.TempC + " C)" : ", answering, no eGPU connected"));
            Info("memory", delegate { return MemoryText(); });
            try { using (Process me = Process.GetCurrentProcess()) lastMemMb = me.WorkingSet64 / 1048576; } catch { }      // baseline for the memory trail

            string inspector = FindProfileInspector();
            Rep(true, inspector != null ? "NVIDIA Profile Inspector found (" + inspector + ", version " + FileVer(inspector) + ")" : "NVIDIA Profile Inspector not found (optional menu item)");

            string xml;
            int rc = RunSchtasks("/Query /TN \"" + TaskName + "\" /XML", out xml);
            if (rc == 0)
            {
                bool elevated = xml.IndexOf("HighestAvailable", StringComparison.OrdinalIgnoreCase) >= 0;
                bool samePath = xml.IndexOf(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0;
                Rep(samePath, "startup task present, " + (elevated ? "runs elevated" : "normal rights")
                    + (samePath ? "" : ", but it points to a different exe location (tick Start with Windows off and on again)"));
                Info("startup task history", delegate { return TaskHistoryText(); });
            }
            else if (RunKeyHas()) Rep(false, "Start with Windows uses the basic Run-key entry, which may not start an exe that needs administrator rights (tick it off and on again as administrator)");
            else Rep(true, "Start with Windows is off");

            if (r != null && r.Present) { if (Claim()) EgpuReport(); }
            else Log("Self-check: INFO eGPU not connected yet; its checks (device tree, eject target, monitors) run once it connects.");
            selfCheckDone = true;
            if (latest != null && latest.Present && Claim()) EgpuReport();      // it connected while this report was running

            Log("Self-check done: " + selfOk + " OK, " + selfWarn + " warning(s).");
        }
        catch (Exception ex) { Log("Self-check error: " + ex.Message); }
    }

    // The checks that need the eGPU to be present. Runs once per start, on a background thread.
    void EgpuReport()
    {
        int ok0 = selfOk, warn0 = selfWarn;
        try
        {
            Reading r = latest;
            Log("Self-check: eGPU is connected, running its checks.");
            if (r != null) Info("eGPU reading", delegate { return r.Name + " | " + r.TempC + " C | fan " + FanText(r) + MoreStats(r); });
            Info("reader process", delegate { return Probe.Info() + ", memory " + Probe.MemoryText(); });
            Info("open programs set to the eGPU", delegate { return GpuPrefs.OpenOnEgpuText(); });
            Info("monitors on the eGPU", delegate
            {
                List<string> mons = Eject.Monitors(knownGpuId);
                return (mons.Count > 0 ? string.Join(", ", mons.ToArray()) : "none") + " (screens in Windows: " + Screen.AllScreens.Length + ")";
            });
            int ext = Eject.ExternalOfId(knownGpuId);
            Rep(ext == 1, ext == 1 ? "Windows treats this GPU as external (a removable port or device is next to or above it)"
                : ext == 0 ? "Windows does NOT mark this GPU's port as removable, so it looks internal. If it really is your eGPU (for example over OCuLink), set ExternalOnly=false in config.ini"
                : "could not tell whether Windows treats this GPU as external");
            string diag;
            Eject.Candidates(cfg.EjectDevicePattern, r != null ? r.Name : lastName, true, out diag);
            Rep(diag.StartsWith("eject would target"), diag);
        }
        catch (Exception ex) { Log("Self-check (eGPU) error: " + ex.Message); }
        Log("Self-check (eGPU) done: " + (selfOk - ok0) + " OK, " + (selfWarn - warn0) + " warning(s).");
    }

    static string WindowsText()
    {
        using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
        {
            if (k == null) return Environment.OSVersion.ToString();
            string name = Convert.ToString(k.GetValue("ProductName")), version = Convert.ToString(k.GetValue("DisplayVersion"));
            string build = Convert.ToString(k.GetValue("CurrentBuildNumber")), ubr = Convert.ToString(k.GetValue("UBR"));
            int number;
            if (int.TryParse(build, out number) && number >= 22000) name = name.Replace("Windows 10", "Windows 11");      // the registry still says "10" on Windows 11
            return name + " " + version + " (build " + build + "." + ubr + "), " + (Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit");
        }
    }

    static string RuntimeText()
    {
        string release = "";
        using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"))
        {
            object v = k == null ? null : k.GetValue("Release");
            if (v != null)
            {
                int n = Convert.ToInt32(v);
                release = ", .NET Framework " + (n >= 533320 ? "4.8.1" : n >= 528040 ? "4.8" : n >= 461808 ? "4.7.2" : "older than 4.7.2") + " (release " + n + ")";
            }
        }
        return "CLR " + Environment.Version + release + ", " + (Environment.Is64BitProcess ? "64-bit" : "32-bit") + " process";
    }

    static string[] hostInfo;
    static readonly object hostGate = new object();

    // The PC's maker and model as the firmware (BIOS) reports them to Windows. Read once and kept.
    static string[] GetHost()
    {
        lock (hostGate)
        {
            if (hostInfo == null)
            {
                string maker = "", model = "";
                using (ManagementObjectSearcher q = new ManagementObjectSearcher("SELECT Manufacturer, Model FROM Win32_ComputerSystem"))
                    foreach (ManagementObject o in q.Get())
                    {
                        maker = Convert.ToString(o["Manufacturer"]).Trim();
                        model = Convert.ToString(o["Model"]).Trim();
                        break;
                    }
                hostInfo = new string[] { maker, model };
            }
            return hostInfo;
        }
    }

    // Firmware text that is not a real name (common on desktop motherboards).
    static bool IsPlaceholder(string text)
    {
        string t = (text ?? "").Trim().ToLowerInvariant();
        if (t.Length == 0 || t.Contains("to be filled")) return true;
        switch (t)
        {
            case "system product name": case "system manufacturer": case "system version": case "default string":
            case "not applicable": case "not specified": case "n/a": case "none": case "unknown": case "default":
            case "o.e.m.": case "oem": case "type1productconfigid":
                return true;
        }
        return false;
    }

    // "ASUSTeK COMPUTER INC." + "ROG Xbox Ally X RC73XA_RC73XA"  ->  "ASUS ROG Xbox Ally X (RC73XA)"
    // Returns "" when there is no real model name, so the panel hides the row.
    static string HostName(string maker, string model)
    {
        maker = (maker ?? "").Trim();
        model = (model ?? "").Trim();
        if (IsPlaceholder(model)) return "";
        if (IsPlaceholder(maker)) maker = "";
        if (maker.StartsWith("ASUS", StringComparison.OrdinalIgnoreCase)) maker = "ASUS";
        else maker = Regex.Replace(maker, @"\s+(Inc\.?|Corporation|Corp\.?|Co\.?,? Ltd\.?|Computer Inc\.?)$", "", RegexOptions.IgnoreCase);
        Match m = Regex.Match(model, @"^(.*?)\s+([A-Za-z0-9]+)_\2$");      // the firmware repeats the model code: show it once
        if (m.Success) model = m.Groups[1].Value + " (" + m.Groups[2].Value + ")";
        if (model.Length == 0) return maker;
        return (maker.Length > 0 && !model.StartsWith(maker, StringComparison.OrdinalIgnoreCase) ? maker + " " : "") + model;
    }

    static string MachineText()
    {
        string[] h = GetHost();
        string raw = (h[0] + " " + h[1]).Trim();
        return raw.Length > 0 ? raw : "unknown";
    }

    static string PowerText()
    {
        PowerStatus ps = SystemInformation.PowerStatus;
        string source = ps.PowerLineStatus == PowerLineStatus.Online ? "on AC power"
                      : ps.PowerLineStatus == PowerLineStatus.Offline ? "on battery" : "power source unknown";
        float pct = ps.BatteryLifePercent;
        return source + (pct >= 0 && pct <= 1 ? ", battery " + Math.Round(pct * 100) + "%" : "");
    }

    static string ScreensText()
    {
        List<string> parts = new List<string>();
        foreach (Screen sc in Screen.AllScreens)
            parts.Add(sc.DeviceName.TrimStart('\\', '.') + " " + sc.Bounds.Width + "x" + sc.Bounds.Height + (sc.Primary ? " primary" : ""));
        return parts.Count + " screen(s): " + string.Join("; ", parts.ToArray());
    }

    static string VideoText()
    {
        List<string> parts = new List<string>();
        using (ManagementObjectSearcher q = new ManagementObjectSearcher("SELECT Name, DriverVersion, Status, ConfigManagerErrorCode FROM Win32_VideoController"))
            foreach (ManagementObject o in q.Get())
            {
                string name = Convert.ToString(o["Name"]), driver = Convert.ToString(o["DriverVersion"]);
                parts.Add(name + " (driver " + driver + NvidiaVersion(name, driver) + ", status " + Convert.ToString(o["Status"])
                    + ", error code " + Convert.ToString(o["ConfigManagerErrorCode"]) + ")");
            }
        return parts.Count > 0 ? string.Join(" | ", parts.ToArray()) : "none reported";
    }

    // Windows shows an NVIDIA driver as 32.0.15.9649, which is NVIDIA's 596.49 (the last five digits).
    static string NvidiaVersion(string name, string driver)
    {
        if (name == null || name.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) < 0) return "";
        string[] p = (driver ?? "").Split('.');
        if (p.Length != 4) return "";
        string digits = p[2] + p[3];
        if (digits.Length < 5) return "";
        digits = digits.Substring(digits.Length - 5);
        return " = NVIDIA " + digits.Substring(0, 3) + "." + digits.Substring(3);
    }

    static string FileVer(string path)
    {
        try { return FileVersionInfo.GetVersionInfo(path).FileVersion ?? "?"; } catch { return "?"; }
    }

    static string NvidiaLibsText()
    {
        string sys = Environment.SystemDirectory;
        string nvml = Path.Combine(sys, "nvml.dll"), alt = @"C:\Program Files\NVIDIA Corporation\NVSMI\nvml.dll", api = Path.Combine(sys, "nvapi64.dll");
        string where = File.Exists(nvml) ? nvml : (File.Exists(alt) ? alt : null);
        return (where == null ? "nvml.dll NOT FOUND" : "nvml.dll " + FileVer(where) + " (" + where + ")")
            + " | nvapi64.dll " + (File.Exists(api) ? FileVer(api) : "NOT FOUND");
    }

    string FilesText()
    {
        FileInfo log = new FileInfo(LogPath());
        return "config.ini " + (File.Exists(Path.Combine(exeDir, "config.ini")) ? "found" : "not present")
            + ", pollspeed.txt " + SettingFileText("pollspeed.txt") + ", idlepollspeed.txt " + SettingFileText("idlepollspeed.txt")
            + ", log.txt " + (log.Exists ? (log.Length / 1024) + " KB" : "new");
    }

    string SettingFileText(string name)
    {
        string f = Path.Combine(exeDir, name);
        try { return File.Exists(f) ? "\"" + File.ReadAllText(f).Trim() + "\"" : "not present"; } catch { return "unreadable"; }
    }

    static string MemoryText()
    {
        string tray;
        using (Process me = Process.GetCurrentProcess()) tray = (me.WorkingSet64 / 1048576) + " MB";
        return "tray " + tray + ", helper " + Probe.MemoryText();
    }

    // When the startup task last ran and how it ended (English Windows only: the labels are localized).
    static string TaskHistoryText()
    {
        string output;
        if (RunSchtasks("/Query /TN \"" + TaskName + "\" /V /FO LIST", out output) != 0) return "not available";
        List<string> keep = new List<string>();
        foreach (string line in output.Split('\n'))
        {
            string t = line.Trim();
            if (t.StartsWith("Last Run Time:", StringComparison.OrdinalIgnoreCase) || t.StartsWith("Last Result:", StringComparison.OrdinalIgnoreCase)
                || t.StartsWith("Status:", StringComparison.OrdinalIgnoreCase)) keep.Add(t);
        }
        return keep.Count > 0 ? string.Join(", ", keep.ToArray()) : "not shown (non-English Windows?)";
    }

    // ---- update speed choices ----
    int LoadSeconds(string file, int fallback)
    {
        try
        {
            string path = Path.Combine(exeDir, file);
            int n;
            if (File.Exists(path) && int.TryParse(File.ReadAllText(path).Trim(), out n) && n >= 1 && n <= 3600) return n;
        }
        catch { }
        return fallback;
    }

    void SetPollSeconds(string key, bool whileNoEGpu)
    {
        int n = int.Parse(key);
        if (whileNoEGpu) idlePollSeconds = n; else pollSeconds = n;
        try { File.WriteAllText(Path.Combine(exeDir, whileNoEGpu ? "idlepollspeed.txt" : "pollspeed.txt"), key); } catch { }
        Log("Update speed " + (whileNoEGpu ? "while no eGPU" : "while connected") + " set to " + n + "s.");
        wake.Set();    // apply right away
    }

    ToolStripMenuItem ChoiceMenu(string title, string[] keys, string[] names, Func<string> get, Action<string> set)
    {
        ToolStripMenuItem m = new ModernMenuItem(title);
        for (int i = 0; i < keys.Length; i++)
        {
            string key = keys[i];
            ToolStripMenuItem it = new ModernMenuItem(names[i]);
            it.Tag = key;
            it.Click += delegate { set(key); };
            m.DropDownItems.Add(it);
        }
        m.DropDownOpening += delegate
        {
            foreach (ToolStripItem x in m.DropDownItems)
            {
                ToolStripMenuItem mi = x as ToolStripMenuItem;
                if (mi != null) mi.Checked = ((string)mi.Tag == get());
            }
        };
        return m;
    }

    void RefreshNow()
    {
        Log("Refresh requested (hardware scan + status check).");
        SetTip("eGPU: scanning for hardware changes...");
        scanRequested = true;
        wake.Set();
    }

    // Like Device Manager > Action > Scan for hardware changes. Runs on the polling thread.
    void RescanHardware()
    {
        int cr = Hardware.Rescan();
        if (cr == 0)
        {
            Log("Hardware scan done.");
            stop.WaitOne(1500);     // give the NVIDIA driver a moment to attach before we look
        }
        else if (cr == Hardware.CR_ACCESS_DENIED)
        {
            Log("Hardware scan refused: needs administrator rights.");
            try
            {
                sync.BeginInvoke(new MethodInvoker(delegate
                {
                    tray.ShowBalloonTip(6000, "Hardware scan needs administrator",
                        "Windows only lets administrators rescan hardware. Run eGPU Status as administrator to use it. The status was still refreshed.",
                        ToolTipIcon.Warning);
                }));
            }
            catch { }
        }
        else Log("Hardware scan failed (code " + cr + ").");
    }

    // Log only when something changes, so the file stays small.
    void LogChanges(Reading r)
    {
        string state = r.Present ? "up" : (r.Held ? "held" : (r.Error.Length > 0 ? "err:" + r.Error : "down" + r.Note));
        string note = r.Note;
        string prev = lastState;
        if (state != lastState)
        {
            lastState = state;
            if (prev == "up") Log("Session ended after " + FormatSpan(DateTime.UtcNow - sessionStart) + " | peak " + PeakText() + " | memory " + MemoryText());
            if (r.Present)
            {
                sessionStart = DateTime.UtcNow;
                peakTemp = 0; peakLoad = 0; peakPower = 0; peakVram = 0;
                Log("eGPU connected: " + r.Name + " | " + r.TempC + " C | fan " + FanText(r) + MoreStats(r));
                if (selfCheckDone && Claim()) ThreadPool.QueueUserWorkItem(delegate { EgpuReport(); });      // it showed up after start-up
            }
            else if (r.Held) Log("eGPU ejected: Windows is waiting for it to be unplugged. Unplug and replug it to use it again.");
            else if (r.Error.Length > 0) Log("Problem: " + r.Error);
            else Log(r.Note.Length > 0 ? "No eGPU detected: " + r.Note + "." : "No eGPU detected.");
        }
        if (r.Present && note != lastNote)
        {
            lastNote = note;
            Log(note.Length > 0 ? "Fan RPM: " + note : "Fan RPM: reported.");
        }
        // Record when the driver says the video memory is (almost) full, and when it stops saying so, with the raw numbers.
        if (r.Present && r.VramTotalGb > 0)
        {
            // "Full" starts at 95% and only ends below 85%, so a game hovering near the limit does not flip the state every few seconds.
            bool full = r.VramUsedGb >= r.VramTotalGb * (vramFull ? 0.85 : 0.95);
            if (full != vramFull)
            {
                vramFull = full;
                string numbers = "used " + r.VramUsedGb.ToString("0.00") + " GB, free "
                    + r.VramFreeGb.ToString("0.00") + " GB, total " + r.VramTotalGb.ToString("0.00") + " GB | GPU load "
                    + r.LoadPct + "% | power " + r.PowerW.ToString("0") + " W";
                if (full)
                {
                    // Only logged while the GPU is nearly idle (full VRAM with nothing running is the odd case; a game filling it is
                    // normal), at most once every 10 minutes. Its "back to normal" line is only written when this one was.
                    vramFullLogged = r.LoadPct >= 0 && r.LoadPct < 10 && DateTime.UtcNow - lastVramLog >= TimeSpan.FromMinutes(10);
                    if (vramFullLogged) { lastVramLog = DateTime.UtcNow; Log("VRAM reads full: " + numbers); }
                }
                else if (vramFullLogged) { vramFullLogged = false; Log("VRAM back to normal: " + numbers); }
            }
        }
        else if (!r.Present) { vramFull = false; vramFullLogged = false; }

        if (r.Present) UpdatePeaks(r);       // tracked from readings the app already takes; used for the session-end line
    }

    string MoreStats(Reading r)
    {
        return " | load " + (r.LoadPct >= 0 ? r.LoadPct + "%" : "n/a")
            + " | " + (r.PowerW >= 0 ? r.PowerW.ToString("0") + " W" : "power n/a")
            + (r.VramTotalGb > 0 ? " | VRAM " + r.VramUsedGb.ToString("0.0") + "/" + r.VramTotalGb.ToString("0.0") + " GB" : "");
    }

    string PeakText()
    {
        return (peakTemp > 0 ? peakTemp + " C" : "n/a") + ", " + (peakPower > 0 ? peakPower.ToString("0") + " W" : "n/a")
            + ", load " + peakLoad + "%, VRAM " + (peakVram > 0 ? peakVram.ToString("0.0") + " GB" : "n/a");
    }

    void UpdatePeaks(Reading r)
    {
        if (r.TempC > peakTemp) peakTemp = r.TempC;
        if (r.LoadPct > peakLoad) peakLoad = r.LoadPct;
        if (r.PowerW > peakPower) peakPower = r.PowerW;
        if (r.VramUsedGb > peakVram) peakVram = r.VramUsedGb;
    }

    static string FormatSpan(TimeSpan t)
    {
        if (t.TotalHours >= 1) return (int)t.TotalHours + "h " + t.Minutes + "m";
        if (t.TotalMinutes >= 1) return t.Minutes + "m " + t.Seconds + "s";
        return (int)t.TotalSeconds + "s";
    }

    void Show(Reading r)
    {
        if (ejecting) return;
        if (r.Present) safeToUnplug = false;
        else if (safeToUnplug || r.Held) { ShowNotConnected("Ejected - unplug and replug to use again"); return; }
        if (!r.Present) { ShowNotConnected(r.Error.Length > 0 ? r.Error : (r.Note.Length > 0 ? r.Note : "No eGPU detected")); return; }

        lastName = r.Name;
        Color heat = UiTheme.HeatColor(r.TempC);
        title.Text = r.Name;
        title.Sub = "Connected";
        title.Dot = heat;
        sTitle.Text = r.Name;
        sTitle.Dot = heat;
        sTemp.Set("Temperature", r.TempC + " \u00B0C", r.TempC / 100f, heat);
        string fanValue = r.FanRpm >= 0 && r.FanPct >= 0 ? r.FanRpm + " RPM  \u00B7  " + r.FanPct + "%"
            : (r.FanRpm >= 0 ? r.FanRpm + " RPM" : (r.FanPct >= 0 ? r.FanPct + "%" : "n/a"));
        sFan.Set("Fan", fanValue, r.FanPct >= 0 ? r.FanPct / 100f : -1f, UiTheme.Accent);
        sLoad.Set("GPU load", r.LoadPct >= 0 ? r.LoadPct + "%" : "n/a", r.LoadPct >= 0 ? r.LoadPct / 100f : -1f, UiTheme.Accent);
        sPower.Set("Power", r.PowerW >= 0 ? r.PowerW.ToString("0") + " W" : "n/a", -1f, UiTheme.Accent);
        bool vramHigh = r.VramTotalGb > 0 && r.VramUsedGb >= r.VramTotalGb * 0.95;
        sVram.Set("VRAM", r.VramTotalGb >= 0 ? r.VramUsedGb.ToString("0.0") + " / " + r.VramTotalGb.ToString("0.0") + " GB" : "n/a",
            r.VramTotalGb > 0 ? (float)(r.VramUsedGb / r.VramTotalGb) : -1f, vramHigh ? UiTheme.Bad : UiTheme.Accent);
        sTemp.Visible = sFan.Visible = sLoad.Visible = sPower.Visible = sVram.Visible = true;
        ejectItem.Enabled = true;

        Color bg = r.TempC < 65 ? Color.FromArgb(46, 139, 61) : (r.TempC < 80 ? Color.FromArgb(201, 138, 0) : Color.FromArgb(192, 57, 43));
        SetIcon(r.TempC.ToString(), bg);
        // Hover tooltip (plain text, up to ~120 characters): the same readings on three short lines.
        string fanTip = r.FanRpm >= 0 ? r.FanRpm + " RPM" : (r.FanPct >= 0 ? r.FanPct + "%" : "n/a");
        string tip = Regex.Replace(r.Name, "^NVIDIA( GeForce)? ", "") + "  " + r.TempC + "\u00B0C"
            + "\nFan " + fanTip + "  |  Load " + (r.LoadPct >= 0 ? r.LoadPct + "%" : "n/a")
            + "\nPower " + (r.PowerW >= 0 ? r.PowerW.ToString("0") + " W" : "n/a")
            + "  |  VRAM " + (r.VramTotalGb >= 0 ? r.VramUsedGb.ToString("0.0") + "/" + r.VramTotalGb.ToString("0.0") + " GB" : "n/a");
        SetTip(tip);
    }

    void ShowNotConnected(string text)
    {
        Color dotColor = text.StartsWith("Ejected") ? UiTheme.Warn : UiTheme.Neutral;
        title.Text = text;
        title.Sub = "";
        title.Dot = dotColor;
        sTitle.Text = text;
        sTitle.Dot = dotColor;
        sTemp.Visible = sFan.Visible = sLoad.Visible = sPower.Visible = sVram.Visible = false;
        ejectItem.Enabled = false;
        SetIcon("-", Color.FromArgb(90, 90, 90));
        SetTip("eGPU: " + text);
    }

    static string FanText(Reading r)
    {
        if (r.FanRpm >= 0 && r.FanPct >= 0) return r.FanRpm + " RPM (" + r.FanPct + "%)";
        if (r.FanRpm >= 0) return r.FanRpm + " RPM";
        if (r.FanPct >= 0) return r.FanPct + "%  (RPM not reported by this card)";
        return "n/a";
    }

    static string FanShort(Reading r)
    {
        if (r.FanRpm >= 0) return r.FanRpm + " RPM";
        if (r.FanPct >= 0) return r.FanPct + "% fan";
        return "";
    }

    void SetTip(string s)
    {
        if (s == lastTip) return;                    // no shell update when nothing changed
        lastTip = s;
        try { tray.Text = s.Length > 120 ? s.Substring(0, 120) : s; }
        catch (ArgumentOutOfRangeException) { try { tray.Text = s.Length > 63 ? s.Substring(0, 63) : s; } catch { } }   // older .NET allows only 63
    }

    // Left-click on the tray icon: the readings as a small pop-up next to the icon.
    void ShowStats()
    {
        try
        {
            statsMenu.Close();
            SetForegroundWindow(sync.Handle);        // so the pop-up closes when you click somewhere else
            statsMenu.Show(Cursor.Position);
        }
        catch (Exception ex) { Log("Could not show the stats panel: " + ex.Message); }
    }

    // ---- tray icon: the temperature drawn as a number ----
    void SetIcon(string text, Color bg)
    {
        if (text == iconText && bg.ToArgb() == iconArgb) return;      // nothing changed
        iconText = text;
        iconArgb = bg.ToArgb();
        Icon old = tray.Icon;
        tray.Icon = MakeIcon(text, bg);
        if (old != null) old.Dispose();
    }

    static Icon MakeIcon(string text, Color bg)
    {
        using (Bitmap bmp = new Bitmap(32, 32))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (GraphicsPath path = RoundRect(new Rectangle(0, 0, 31, 31), 7))
            using (Brush b = new SolidBrush(bg))
                g.FillPath(b, path);
            float size = text.Length >= 3 ? 17f : 23f;
            using (Font f = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                SizeF sz = g.MeasureString(text, f);
                g.DrawString(text, f, Brushes.White, (32 - sz.Width) / 2f, (32 - sz.Height) / 2f);
            }
            IntPtr h = bmp.GetHicon();
            try { return (Icon)Icon.FromHandle(h).Clone(); }
            finally { DestroyIcon(h); }
        }
    }

    static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        int d = radius * 2;
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // ---- eject ----
    void OnEject()
    {
        string name = lastName.Length > 0 ? lastName : "the eGPU";

        // Warnings shown in the prompt (and written to the log): a busy card, and monitors that will go dark.
        List<string> warn = new List<string>();
        bool serious = false;
        Reading r = latest;
        if (r != null && r.Present)
        {
            if (r.LoadPct >= BusyLoadPct)
            {
                warn.Add("The eGPU is busy (GPU load " + r.LoadPct + "%). Whatever is using it will be closed or lose its work.");
                serious = true;
            }
            else if (r.VramTotalGb > 0 && r.VramUsedGb >= BusyVramGb)
            {
                warn.Add("The eGPU is holding " + r.VramUsedGb.ToString("0.0") + " GB of video memory, so something is probably still using it.");
                serious = true;
            }
        }
        List<string> monitors = new List<string>();
        try { monitors = Eject.Monitors(knownGpuId); } catch { }
        if (monitors.Count > 0)
        {
            string names = string.Join(", ", monitors.ToArray());
            int screens = 0;
            try { screens = Screen.AllScreens.Length; } catch { }
            if (screens > 0 && monitors.Count >= screens)
            {
                warn.Add("Your only screen is connected to the eGPU (" + names + "). It will go dark until you plug the eGPU back in or connect another display.");
                serious = true;
            }
            else warn.Add("Connected to the eGPU: " + names + ". It will turn off.");
        }

        string text = (warn.Count > 0 ? string.Join("\n\n", warn.ToArray()) + "\n\n" : "")
                    + "Close any game or app that is using the eGPU first.";
        if (cfg.ConfirmEject)
        {
            bool go;
            try
            {
                // Same defaults as before: when the warning is serious, Enter picks Cancel; otherwise Enter picks Eject.
                using (AskForm ask = new AskForm("Eject eGPU", "Eject " + name + "?", text, "Eject", "Cancel", !serious, serious))
                {
                    ask.ShowDialog();
                    go = ask.Accepted;
                }
            }
            catch (Exception promptError)
            {
                Log("The eject dialog failed (" + promptError.Message + "); using the standard Windows prompt instead.");
                go = MessageBox.Show("Eject " + name + "?\n\n" + text, "Eject eGPU", MessageBoxButtons.YesNo,
                    serious ? MessageBoxIcon.Warning : MessageBoxIcon.Question,
                    serious ? MessageBoxDefaultButton.Button2 : MessageBoxDefaultButton.Button1) == DialogResult.Yes;
            }
            if (!go) return;
        }
        Log("Eject requested for " + name + (warn.Count > 0 ? " [" + string.Join(" | ", warn.ToArray()) + "]" : "") + ".");
        ejecting = true;
        ejectItem.Enabled = false;
        SetTip("Ejecting " + name + "...");
        ThreadPool.QueueUserWorkItem(delegate
        {
            Probe.Stop();    // stop the NVIDIA reader process so it can't hold the driver or block the removal
            string err = "Could not find the eGPU's eject entry. See log.txt.";
            string dumpDiag = "";
            try
            {
                string diag;
                List<string> targets = Eject.Candidates(cfg.EjectDevicePattern, lastName, false, out diag);
                dumpDiag = diag;
                int tries = 0;
                foreach (string id in targets)
                {
                    if (++tries > 3) break;         // never work through a long list of devices
                    Log("Eject target: " + Eject.Label(id) + " (" + id + ")");
                    int cr;
                    string e = Eject.Do(id, out cr);
                    if (e == null)
                    {
                        if (Eject.WaitGone(Eject.LastGpuId, 6000)) { Log("  -> eGPU stopped (" + Eject.State(Eject.LastGpuId) + ")."); Log("  -> Stopped by this eject: " + Eject.StoppedSince()); err = null; break; }
                        Log("  -> Windows accepted it, but the GPU still looks active (" + Eject.State(Eject.LastGpuId) + "); trying the next device.");
                        err = "Windows accepted the eject request but the eGPU is still connected.";
                        continue;
                    }
                    Log("  -> " + e);
                    if (targets.IndexOf(id) == 0 || cr == Eject.CR_REMOVE_VETOED) err = e;     // keep the most meaningful message
                    if (cr == Eject.CR_REMOVE_VETOED) break;                                     // something is using the eGPU: stop here
                }
            }
            catch (Exception ex) { err = "Eject error: " + ex.Message; }
            Log(err == null ? "Eject OK." : "Eject failed: " + err);
            if (err != null && dumpDiag.Length > 0) Log(dumpDiag);      // the device list is only logged when something went wrong
            try { sync.BeginInvoke(new MethodInvoker(delegate { FinishEject(name, err); })); } catch { ejecting = false; }
        });
    }

    void FinishEject(string name, string err)
    {
        ejecting = false;     // polling resumes and will show "No eGPU detected" once it is gone
        wake.Set();           // check right away
        if (err == null) safeToUnplug = true;
        if (err == null) tray.ShowBalloonTip(4000, "eGPU ejected", "You can unplug " + name + " now.", ToolTipIcon.Info);
        else tray.ShowBalloonTip(6000, "Could not eject the eGPU", err, ToolTipIcon.Warning);
    }

    // ---- start with Windows ----
    // A scheduled "at log on" task is used (not the registry Run key): Windows silently skips Run-key programs that need
    // administrator rights (e.g. an exe set to "Run as administrator"), which is the usual reason such an entry is
    // "enabled" in Task Manager but never starts. A task can start the exe elevated, without a UAC prompt.
    static bool IsAdmin()
    {
        try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
        catch { return false; }
    }

    static int RunSchtasks(string args, out string output)
    {
        output = "";
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            using (Process p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd(), e = p.StandardError.ReadToEnd();
                if (!p.WaitForExit(15000)) { try { p.Kill(); } catch { } output = "schtasks timed out"; return -1; }
                output = (o + " " + e).Trim();
                return p.ExitCode;
            }
        }
        catch (Exception ex) { output = ex.Message; return -1; }
    }

    static bool TaskExists() { string o; return RunSchtasks("/Query /TN \"" + TaskName + "\"", out o) == 0; }

    static bool RunKeyHas()
    {
        try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null; }
        catch { return false; }
    }

    static void RunKeySet(bool on)
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
                else k.DeleteValue(RunName, false);
            }
        }
        catch { }
    }

    static bool StartupEnabled() { return TaskExists() || RunKeyHas(); }

    static string Xml(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;"); }

    // Returns null on success, otherwise why it failed.
    static string CreateTask(bool elevated)
    {
        string user = WindowsIdentity.GetCurrent().Name;
        string exe = Application.ExecutablePath;
        string xml =
            "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
            "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
            "  <RegistrationInfo><Description>eGPU Status tray app</Description></RegistrationInfo>\r\n" +
            "  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + Xml(user) + "</UserId><Delay>PT15S</Delay></LogonTrigger></Triggers>\r\n" +
            "  <Principals><Principal id=\"Author\"><UserId>" + Xml(user) + "</UserId><LogonType>InteractiveToken</LogonType>" +
            "<RunLevel>" + (elevated ? "HighestAvailable" : "LeastPrivilege") + "</RunLevel></Principal></Principals>\r\n" +
            "  <Settings>\r\n" +
            "    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n" +
            "    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n" +
            "    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n" +
            "    <AllowHardTerminate>true</AllowHardTerminate>\r\n" +
            "    <StartWhenAvailable>true</StartWhenAvailable>\r\n" +
            "    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n" +
            "    <Priority>7</Priority>\r\n" +
            "    <Enabled>true</Enabled>\r\n" +
            "  </Settings>\r\n" +
            "  <Actions Context=\"Author\"><Exec><Command>" + Xml(exe) + "</Command>" +
            "<WorkingDirectory>" + Xml(Path.GetDirectoryName(exe)) + "</WorkingDirectory></Exec></Actions>\r\n" +
            "</Task>\r\n";
        string tmp = Path.Combine(Path.GetTempPath(), "egpu-status-task.xml");
        try
        {
            File.WriteAllText(tmp, xml, Encoding.Unicode);      // schtasks wants UTF-16
            string o;
            int rc = RunSchtasks("/Create /TN \"" + TaskName + "\" /XML \"" + tmp + "\" /F", out o);
            return rc == 0 ? null : o;
        }
        catch (Exception ex) { return ex.Message; }
        finally { try { File.Delete(tmp); } catch { } }
    }

    // Returns null when everything worked, otherwise a message for the user.
    string SetStartup(bool on)
    {
        if (!on)
        {
            RunKeySet(false);
            if (TaskExists())
            {
                string o;
                if (RunSchtasks("/Delete /TN \"" + TaskName + "\" /F", out o) != 0)
                    return "Could not remove the startup task (" + o + "). Run eGPU Status as administrator and try again.";
            }
            return null;
        }
        bool admin = IsAdmin();
        string err = CreateTask(admin);
        if (err == null)
        {
            RunKeySet(false);        // the task replaces the old registry entry (no double start)
            return null;
        }
        Log("Startup task could not be created: " + err);
        RunKeySet(true);
        return "Windows would not create the startup task without administrator rights, so the basic registry entry was used. "
             + "If it still doesn't start at sign-in, run eGPU Status as administrator once and tick \"Start with Windows\" again.";
    }

    string LogPath() { return Path.Combine(exeDir, "log.txt"); }

    void Log(string msg)
    {
        if (!cfg.Logging) return;
        lock (logGate)
        {
            try
            {
                string f = LogPath();
                if (File.Exists(f) && new FileInfo(f).Length > 200000)
                {
                    string old = Path.Combine(exeDir, "log.old.txt");      // keep the previous log instead of losing it
                    try { if (File.Exists(old)) File.Delete(old); File.Move(f, old); } catch { File.Delete(f); }
                }
                File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss") + "  " + msg + "\r\n");
            }
            catch { }
        }
    }

    // ---- NVIDIA Profile Inspector (optional): nvidiaProfileInspector.exe next to this exe, or ProfileInspectorPath in config.ini ----
    string FindProfileInspector()
    {
        string[] candidates = {
            cfg.ProfileInspectorPath,
            Path.Combine(exeDir, "nvidiaProfileInspector.exe") };
        foreach (string c in candidates)
        {
            try { if (!string.IsNullOrEmpty(c) && File.Exists(c)) return c; } catch { }
        }
        try      // the folder the automatic download unpacks into
        {
            string dir = Path.Combine(exeDir, "NVIDIA Profile Inspector");
            if (Directory.Exists(dir))
            {
                string[] found = Directory.GetFiles(dir, "nvidiaProfileInspector.exe", SearchOption.AllDirectories);
                if (found.Length > 0) return found[0];
            }
        }
        catch { }
        return null;
    }

    void OpenProfileInspector()
    {
        string path = FindProfileInspector();
        if (path == null)
        {
            if (!string.IsNullOrEmpty(cfg.ProfileInspectorPath))      // a path was set on purpose: don't guess, just say it is wrong
            {
                tray.ShowBalloonTip(6000, "NVIDIA Profile Inspector", "Not found at ProfileInspectorPath in config.ini: " + cfg.ProfileInspectorPath, ToolTipIcon.Warning);
                return;
            }
            OfferInspectorDownload();
            return;
        }
        try
        {
            // Already open? Bring it to the front instead of starting a second copy.
            foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path)))
            {
                IntPtr h = p.MainWindowHandle;
                if (h != IntPtr.Zero)
                {
                    ShowWindow(h, 9);              // SW_RESTORE
                    SetForegroundWindow(h);
                    Log("NVIDIA Profile Inspector was already open; brought it to the front.");
                    return;
                }
            }
            ProcessStartInfo psi = new ProcessStartInfo(path);
            psi.WorkingDirectory = Path.GetDirectoryName(path);      // it needs its Reference.xml and .config next to it
            psi.UseShellExecute = true;
            Process.Start(psi);
            Log("Opened NVIDIA Profile Inspector.");
        }
        catch (Exception ex)
        {
            Log("Could not open NVIDIA Profile Inspector: " + ex.Message);
            tray.ShowBalloonTip(6000, "NVIDIA Profile Inspector", "Could not open it: " + ex.Message, ToolTipIcon.Error);
        }
    }

    // Writes a log line only when the tray app's memory has moved by 15 MB or more since the last line, and says after what.
    // It shows which action causes a jump without writing anything on every poll.
    void NoteMemory(string after)
    {
        try
        {
            long now;
            using (Process me = Process.GetCurrentProcess()) now = me.WorkingSet64 / 1048576;
            long before = lastMemMb;
            lastMemMb = now;
            if (before != 0 && Math.Abs(now - before) >= 10) Log("Memory: tray " + now + " MB after " + after + " (was " + before + " MB).");
        }
        catch { }
    }

    // ---- "Programs and GPU": choose which GPU a program uses (Windows' own per-program setting) ----
    static ToolStripMenuItem DisabledItem(string text)
    {
        ToolStripMenuItem item = new ModernMenuItem(text);
        item.Enabled = false;
        return item;
    }

    void AddChoice(ToolStripItemCollection items, string text, string tip, int value, int current, string path, string name)
    {
        ToolStripMenuItem choice = new ModernMenuItem(text);
        choice.ToolTipText = tip;
        choice.Checked = current == value;
        choice.Click += delegate { ChangeGpuPreference(path, name, value); };
        items.Add(choice);
    }

    // Click on an app in "Apps and GPU": its three choices open in a small pop-up at the mouse. (As a hover sub-menu they closed as
    // soon as the mouse crossed a neighbouring row on its way to the choice.) Shown after the tray menu has closed, the same way
    // the left-click panel is shown.
    void ChooseGpu(string path, string name, int pref)
    {
        Point at = Cursor.Position;
        sync.BeginInvoke(new MethodInvoker(delegate
        {
            try
            {
                ToolStripItem[] old = new ToolStripItem[gpuChoiceMenu.Items.Count];
                gpuChoiceMenu.Items.CopyTo(old, 0);
                gpuChoiceMenu.Items.Clear();
                UiTheme.ReleaseImages(old);      // the blank icon of each row, freed right away
                foreach (ToolStripItem o in old) o.Dispose();

                gpuChoiceMenu.Items.Add(DisabledItem(name));
                gpuChoiceMenu.Items.Add(UiTheme.Sep());
                AddChoice(gpuChoiceMenu.Items, "Let Windows decide", "Windows picks the GPU itself", 0, pref, path, name);
                AddChoice(gpuChoiceMenu.Items, "eGPU  \u00B7  High performance", "Uses the high-performance GPU: your eGPU while it's connected", 2, pref, path, name);
                AddChoice(gpuChoiceMenu.Items, "iGPU  \u00B7  Power saving", "Uses the power-saving GPU: the built-in iGPU", 1, pref, path, name);
                UiTheme.Style(gpuChoiceMenu.Items);
                gpuChoiceMenu.Close();
                SetForegroundWindow(sync.Handle);        // so the pop-up closes when you click somewhere else
                gpuChoiceMenu.Show(at);
            }
            catch (Exception ex) { Log("Could not show the GPU choice pop-up: " + ex.Message); }
        }));
    }

    // Built every time the submenu opens, from the programs that are open right now; nothing is kept or polled.
    void BuildProgramsMenu()
    {
        try
        {
            ToolStripItem[] old = new ToolStripItem[programsItem.DropDownItems.Count];
            programsItem.DropDownItems.CopyTo(old, 0);
            programsItem.DropDownItems.Clear();
            UiTheme.ReleaseImages(old);      // the blank icon of each row, freed right away
            foreach (ToolStripItem o in old) o.Dispose();

            List<KeyValuePair<string, string>> programs = GpuPrefs.ListPrograms();
            if (programs.Count == 0) programsItem.DropDownItems.Add(DisabledItem("No open apps found"));
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(GpuPrefs.KeyPath))
            {
                int shown = 0;
                foreach (KeyValuePair<string, string> program in programs)
                {
                    if (shown++ >= 25) break;
                    string path = program.Key, name = program.Value;
                    int pref = GpuPrefs.PrefOf(key == null ? null : key.GetValue(path) as string);
                    ToolStripMenuItem item = new ModernMenuItem(name + "  \u00B7  " + GpuPrefs.PrefText(pref));
                    item.ToolTipText = "Click to choose the GPU for this app\n" + path;
                    item.Click += delegate { ChooseGpu(path, name, pref); };
                    programsItem.DropDownItems.Add(item);
                }
            }
            programsItem.DropDownItems.Add(UiTheme.Sep());
            programsItem.DropDownItems.Add(DisabledItem("Click an app to choose its GPU"));
            programsItem.DropDownItems.Add(DisabledItem("System and Store apps aren't listed"));
            UiTheme.Style(programsItem.DropDownItems);
            NoteMemory("listing programs");
        }
        catch (Exception ex)
        {
            Log("Could not list apps: " + ex.Message);
            programsItem.DropDownItems.Clear();
            programsItem.DropDownItems.Add(DisabledItem("Couldn't list apps (see log.txt)"));
            UiTheme.Style(programsItem.DropDownItems);
        }
    }

    void ChangeGpuPreference(string path, string name, int value)
    {
        try
        {
            string oldData, newData;
            string problem = GpuPrefs.Apply(path, value, out oldData, out newData);
            if (problem != null)
            {
                Log("Graphics preference for " + path + " NOT changed: " + problem + ".");
                tray.ShowBalloonTip(6000, "App graphics", "Couldn't change it: " + problem + ".", ToolTipIcon.Warning);
                return;
            }
            if (string.Equals(oldData, newData, StringComparison.Ordinal))
            {
                Log("Graphics preference for " + path + " is already " + GpuPrefs.PrefText(value) + "; nothing changed.");
                tray.ShowBalloonTip(3000, "App graphics", name + " is already set to that.", ToolTipIcon.Info);
                return;
            }
            Log("Graphics preference for " + path + ": " + (oldData ?? "(none)") + " -> " + newData + ".");

            string what = value == 2 ? "the eGPU" : value == 1 ? "the iGPU" : "the GPU Windows picks";
            if (!GpuPrefs.IsRunning(path))
            {
                tray.ShowBalloonTip(5000, "App graphics", name + " will use " + what + " the next time it opens.", ToolTipIcon.Info);
                return;
            }
            bool close;
            using (AskForm dialog = new AskForm("App graphics", name + " will use " + what + " next time it opens.",
                "Close all its windows now so the change applies when you reopen it? Unsaved work may be lost.", "Close app", "Leave open"))
            {
                dialog.ShowDialog();
                close = dialog.Accepted;
            }
            Log("Close prompt for " + path + ": " + (close ? "you chose Close app." : "you chose Leave open."));
            if (!close) return;

            tray.ShowBalloonTip(3000, "App graphics", "Closing " + name + "\u2026", ToolTipIcon.Info);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string result;
                int windows = 0;
                try { result = GpuPrefs.CloseApp(path, name, out windows); }
                catch (Exception ex) { result = "Couldn't close " + name + ": " + ex.Message; }
                Log("Close of " + path + ": " + result + " (asked " + windows + " window(s) to close)");
                try { sync.BeginInvoke(new MethodInvoker(delegate { tray.ShowBalloonTip(6000, "App graphics", result, ToolTipIcon.Info); })); } catch { }
            });
        }
        catch (Exception ex)
        {
            Log("Graphics preference error for " + path + ": " + ex.Message);
            tray.ShowBalloonTip(6000, "App graphics", "Something went wrong: " + ex.Message, ToolTipIcon.Warning);
        }
    }

    // ---- optional automatic download of NVIDIA Profile Inspector (only after you confirm) ----
    const string InspectorReleasesPage = "https://github.com/Orbmu2k/nvidiaProfileInspector/releases";
    const string InspectorLatestStable = "https://github.com/Orbmu2k/nvidiaProfileInspector/releases/latest/download/nvidiaProfileInspector.zip";

    void OfferInspectorDownload()
    {
        if (downloadingInspector)
        {
            tray.ShowBalloonTip(3000, "NVIDIA Profile Inspector", "It is already being downloaded...", ToolTipIcon.Info);
            return;
        }
        string target = Path.Combine(exeDir, "NVIDIA Profile Inspector");
        string choice;
        using (InspectorChoiceForm dialog = new InspectorChoiceForm(target, cfg.ProfileInspectorPreRelease))
        {
            dialog.ShowDialog();
            choice = dialog.Choice;
        }
        if (choice == "browser") { OpenInBrowser(InspectorReleasesPage); return; }
        if (choice != "stable" && choice != "prerelease") return;
        bool includePre = choice == "prerelease";

        downloadingInspector = true;
        tray.ShowBalloonTip(3000, "NVIDIA Profile Inspector", "Downloading...", ToolTipIcon.Info);
        ThreadPool.QueueUserWorkItem(delegate
        {
            string tag = "";
            string err;
            try { err = DownloadInspector(includePre, out tag); }
            catch (Exception ex) { err = ex.Message; }
            Log(err == null ? "NVIDIA Profile Inspector " + tag + " downloaded and unpacked." : "NVIDIA Profile Inspector download failed: " + err);
            NoteMemory("downloading Profile Inspector");
            try { sync.BeginInvoke(new MethodInvoker(delegate { InspectorDownloaded(err, tag); })); }
            catch { downloadingInspector = false; }
        });
    }

    void InspectorDownloaded(string err, string tag)
    {
        downloadingInspector = false;
        if (err == null)
        {
            tray.ShowBalloonTip(4000, "NVIDIA Profile Inspector", "Downloaded " + tag + ". Opening it...", ToolTipIcon.Info);
            OpenProfileInspector();
            return;
        }
        tray.ShowBalloonTip(8000, "NVIDIA Profile Inspector", "Download failed: " + err + ". Opening the download page instead.", ToolTipIcon.Warning);
        OpenInBrowser(InspectorReleasesPage);
    }

    void OpenInBrowser(string url)
    {
        try { Process.Start("explorer.exe", url); }      // through explorer, so the browser opens normally and not with this app's administrator rights
        catch (Exception ex) { Log("Could not open the browser: " + ex.Message); }
    }

    // Returns null on success, otherwise why it failed. Runs on a background thread.
    string DownloadInspector(bool includePre, out string tag)
    {
        tag = "";
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | ServicePointManager.SecurityProtocol;     // GitHub needs TLS 1.2
        string url = null, sha = null;
        try { FindInspectorRelease(includePre, out url, out sha, out tag); }
        catch (Exception ex) { Log("GitHub release lookup failed (" + ex.Message + "); using the latest stable release instead."); }
        if (url == null) { url = InspectorLatestStable; sha = null; tag = "latest stable"; }

        string target = Path.Combine(exeDir, "NVIDIA Profile Inspector");
        string tmp = Path.Combine(Path.GetTempPath(), "nvidiaProfileInspector-" + Guid.NewGuid().ToString("N") + ".zip");
        try
        {
            Log("Downloading NVIDIA Profile Inspector " + tag + " from " + url);
            using (WebClient wc = new WebClient())
            {
                wc.Headers[HttpRequestHeader.UserAgent] = "eGPU-Status";
                wc.DownloadFile(url, tmp);
            }
            long size = new FileInfo(tmp).Length;
            if (size < 10000 || size > 50L * 1024 * 1024) return "the downloaded file has an unexpected size (" + size + " bytes)";

            if (sha != null)
            {
                string actual;
                using (SHA256 hasher = SHA256.Create())
                using (FileStream fs = File.OpenRead(tmp))
                    actual = BitConverter.ToString(hasher.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                if (actual != sha) return "the file did not match GitHub's checksum, so it was discarded";
                Log("Download checksum (SHA-256) matches GitHub's.");
            }
            else Log("GitHub did not list a checksum for this file; skipped the check.");

            ExtractZipSafely(tmp, target);
            if (FindProfileInspector() == null) return "the zip did not contain nvidiaProfileInspector.exe";
            return null;
        }
        finally { try { File.Delete(tmp); } catch { } }
    }

    // Newest release that has nvidiaProfileInspector.zip (the list is newest first). Sets url/sha/tag, or leaves url null.
    static void FindInspectorRelease(bool includePre, out string url, out string sha, out string tag)
    {
        url = null; sha = null; tag = "";
        string json;
        using (WebClient wc = new WebClient())
        {
            wc.Headers[HttpRequestHeader.UserAgent] = "eGPU-Status";
            wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
            json = wc.DownloadString("https://api.github.com/repos/Orbmu2k/nvidiaProfileInspector/releases?per_page=5");
        }
        JavaScriptSerializer js = new JavaScriptSerializer();
        js.MaxJsonLength = int.MaxValue;
        IEnumerable releases = js.DeserializeObject(json) as IEnumerable;
        if (releases == null) return;
        foreach (object ro in releases)
        {
            Dictionary<string, object> r = ro as Dictionary<string, object>;
            if (r == null) continue;
            if (r.ContainsKey("draft") && true.Equals(r["draft"])) continue;
            if (!includePre && r.ContainsKey("prerelease") && true.Equals(r["prerelease"])) continue;
            IEnumerable assets = r.ContainsKey("assets") ? r["assets"] as IEnumerable : null;
            if (assets == null) continue;
            foreach (object ao in assets)
            {
                Dictionary<string, object> a = ao as Dictionary<string, object>;
                if (a == null || !a.ContainsKey("name") || !a.ContainsKey("browser_download_url")) continue;
                if (!string.Equals(Convert.ToString(a["name"]), "nvidiaProfileInspector.zip", StringComparison.OrdinalIgnoreCase)) continue;
                url = Convert.ToString(a["browser_download_url"]);
                string digest = a.ContainsKey("digest") ? Convert.ToString(a["digest"]) : null;
                if (!string.IsNullOrEmpty(digest) && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                    sha = digest.Substring(7).ToLowerInvariant();
                tag = r.ContainsKey("tag_name") ? Convert.ToString(r["tag_name"]) : "";
                return;
            }
        }
    }

    // Unpacks the zip into `target`, refusing anything that would land outside it or look oversized.
    static void ExtractZipSafely(string zipPath, string target)
    {
        string root = Path.GetFullPath(target);
        if (!root.EndsWith(Path.DirectorySeparatorChar.ToString())) root += Path.DirectorySeparatorChar;
        Directory.CreateDirectory(root);
        int files = 0;
        long total = 0;
        using (FileStream fs = File.OpenRead(zipPath))
        using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read))
        {
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name)) continue;          // a folder entry
                string dest = Path.GetFullPath(Path.Combine(root, entry.FullName));
                if (!dest.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new IOException("unsafe path in the zip: " + entry.FullName);
                files++;
                total += entry.Length;
                if (files > 200 || total > 100L * 1024 * 1024) throw new IOException("the zip is larger than expected");
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                using (Stream src = entry.Open())
                using (FileStream dst = File.Create(dest))
                    src.CopyTo(dst);
            }
        }
    }

    void OpenLog()
    {
        try
        {
            if (File.Exists(LogPath())) Process.Start("notepad.exe", "\"" + LogPath() + "\"");
            else tray.ShowBalloonTip(3000, "No log yet", cfg.Logging ? "Nothing has been logged yet." : "Logging is off (Logging=false in config.ini).", ToolTipIcon.Info);
        }
        catch { }
    }

    void Quit()
    {
        stop.Set();
        try { SystemEvents.PowerModeChanged -= powerHandler; } catch { }
        try { if (watcher != null) watcher.DestroyHandle(); } catch { }
        tray.Visible = false;
        tray.Dispose();
        Probe.Stop();
        Log("Exited.");
        ExitThread();
    }
}

static class Program
{
    static void CrashLog(string what)
    {
        try { File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log.txt"),
                DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss") + "  CRASH (" + AppInfo.Full + "): " + what + "\r\n"); }
        catch { }
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--probe") { Nvml.AnyGpu = Array.IndexOf(args, "--any-gpu") >= 0; ProbeChild.Run(); return; }   // NVIDIA reader helper, see Probe

        AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e) { CrashLog(Convert.ToString(e.ExceptionObject)); };
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e) { CrashLog(e.Exception.ToString()); };

        bool created;
        using (Mutex m = new Mutex(true, "eGPU-Status-Tray", out created))
        {
            if (!created) return;
            UiTheme.Init();          // DPI awareness, fonts and colours for the new look (before any window exists)
            Application.EnableVisualStyles();
            Application.Run(new TrayApp());
        }
    }
}
