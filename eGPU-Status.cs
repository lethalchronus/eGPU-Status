// eGPU Status (tray app) v1.14.2 (Stable): shows the NVIDIA eGPU's name, temperature, fan speed, load, power and VRAM,
// and can safely eject the eGPU (same Windows call as "Safely Remove Hardware").
// Build with build.bat (64-bit Windows, .NET Framework 4.x, NVIDIA driver installed).
//
// ===== NOTES FOR ANYONE (HUMAN OR AI) EDITING THIS FILE =====
// READ README.txt FIRST (section BUILDER NOTES): background, protected behaviour, checklist and what was never tested.
// Keep README.txt and the CHANGELOG below in step with every build. Comments and public text stay neutral: describe what the
// program does and why; background about a request or a log belongs in README.txt.
// This is the STABLE line, version 1.14.2 (Stable). The owner keeps a separate EXPERIMENTAL build with other features.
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
//
//  CHANGELOG (newest first)
//   1.14.2 [Clearer Restore Prompt] The Restore Windows defaults prompt is shorter and readable at a glance: two plain choices, "Undo app changes" (only what the app changed; shows what is saved) and "Reset to defaults" (a short list of the five settings and the value each gets), plus Cancel. Only the wording changed; the behaviour is the same as 1.14.0.
//   1.14.1 [Overlay Background] The overlay Background choices (Solid / 25% / 50% / 75%) now look different from each other: the panel opacity had a minimum of 200 (of 255), so every see-through choice was drawn at the same opacity and only Solid differed. The minimum is now 24, so 25% is about 75% opaque, 50% half and 75% mostly see-through; the text stays fully opaque. Nothing else changed.
//   1.14.0 [Power Management Menu] (1) New right-click item "Power Management", directly above Settings. It holds GPU Power Mode, Link State Power, USB Selective Suspend and "Restore Windows defaults" (moved out of Settings), so every power-related switch and the way back are in one place on the front. (2) Restore Windows defaults now shows what is saved and what each choice will do, and offers two clear choices: "Restore earlier" (the values saved before the app's changes) and "Windows defaults" (Game Mode on, Link State Power Moderate and USB Selective Suspend Enabled in the current power plan, the GPU power mode and Resizable BAR back to the driver's own), plus Cancel (the default). It runs in the background, so the menu and tray never freeze while a driver helper works. (3) Restore faults fixed: Resizable BAR was dropped from the restore list when the eGPU was unplugged (the driver setting then stayed Off for good) and was reported as put back even when the change was skipped because another one was running; the driver is now read first and the result is checked. The Game Mode value AllowAutoGameMode is now saved and restored too, and a Game Mode click that cannot save the earlier value no longer changes anything (like the other switches). Nothing else changed.
//   1.13.0 [Power Mode In Menu] (1) GPU power mode moved from Settings to the right-click menu (one place for each function): a \"GPU Power Mode\" item right below Resizable BAR opens a short list (Default / Optimal power / Adaptive / Maximum performance) with a check mark on what the driver holds. The Settings row and its \"NVIDIA driver\" section are gone. A choice made while the menu is still reading the driver is kept and applied right after, instead of being dropped. (2) Restore Windows defaults, GPU power mode: the app now also records the value it applied (pstateapp line) and puts the earlier value back only when the driver still holds that value; a Default click that returns to the earlier value drops both lines (before, the saved line stayed for ever and a later change made by hand in another tool could be undone by mistake, the same fault 1.12.2 fixed for Resizable BAR). The current value is read first, so nothing is written when it already equals the earlier one, and a running driver change is reported instead of silently skipped. A line written by 1.12.x (no applied value) keeps the old behaviour. (3) linkpower.txt is written through a temporary file and replaced in one step, under a lock (the file is touched from the UI thread and from worker threads), so a crash or two clicks at once cannot leave a half-written file. (4) The log says what the power mode was before each change and what Restore put back, and a power mode that cannot be read (no NVIDIA driver) is logged once per reason, not on every menu open. (5) Clicking the mode already set does nothing. Everything else is unchanged.
//   1.12.2 [Restore Only What The App Changed] Two gaps found in a real log: (1) "Restore Windows defaults" put Resizable BAR back to default whenever it read Off, even when the owner had set it Off elsewhere. Now the state before the app's own Off is saved first (linkpower.txt, first value only; if it cannot be saved Off is not applied) and Restore only acts on a Resizable BAR the app switched Off from Default; the saved line is dropped once it reads Default again. (2) After a click put Link State Power or USB selective suspend back, its saved line stayed, so a later hand-made Off could have been "restored" by mistake; the line is now dropped when it has been used. Nothing else changed.
//   1.12.1 [Safe Driver Changes] Safety pass on the NVIDIA driver settings changes (Resizable BAR and GPU power mode): (1) the two helper processes now take a shared lock before they touch the driver's settings, so two of them can never load and save the settings at the same time and overwrite each other's change (a helper that cannot get the lock within 20 seconds changes nothing and says so); (2) Eject does not start while a driver change is running, and says so; (3) the Max notification says that it keeps the GPU clocks high, so it runs warmer and uses more power at idle. Nothing else changed.
//   1.12.0 [GPU Power Mode] New Settings row "GPU power mode" (section "NVIDIA driver"): Default / Optimal / Adaptive / Max sets NVIDIA's "Power management mode" (Control Panel: Normal or Optimal power / Adaptive / Prefer maximum performance) in the driver's GLOBAL profile, through NVAPI like Resizable BAR and without Profile Inspector. Default removes the setting (the driver's own value). Games that have their own profile keep it. The earlier value is saved first in linkpower.txt (first value only; if it cannot be saved nothing is changed except going back to Default), and "Restore Windows defaults" puts it back. Needs administrator rights, like Resizable BAR. Nothing else changed.
//   1.11.1 [Restore In Settings] "Restore Windows defaults" moved from the right-click menu to Settings (new section "Windows changes", above Help), to keep the menu short. Same confirmation (Cancel is the default) and same behaviour; the menu item is gone. Nothing else changed.
//   1.11.0 [Restore Defaults] New right-click item "Restore Windows defaults" (after USB Selective Suspend), with a confirmation whose default button is Cancel. It puts back what this app changed in Windows, from the values saved before each change: Game Mode, Link State Power and USB selective suspend (for every power plan the app changed, not only the active one), the "hidden" flag of those two settings in Power Options (the 1.10.0 change is now undone too, so it can be hidden again), and Resizable BAR (driver default). Anything the owner changed by hand afterwards is left alone. The earlier Game Mode value and the earlier "hidden" flag are now saved (first value only) in linkpower.txt before they are changed; if the flag cannot be saved it is not changed. Start with Windows and the per-app graphics choice are not touched (they keep their own switches). Nothing else changed.
//   1.10.0 [Show In Power Options] When Link State Power or USB Selective Suspend is switched (Off, or back), the setting is also made visible in Control Panel > Power Options > Change advanced power settings if Windows hides it there (the same thing as powercfg -attributes ... -ATTRIB_HIDE). Only the "hidden" flag of that one setting is cleared, and only after the change itself worked; nothing is hidden again afterwards. It needs administrator rights; without them the change to the power plan still works and the log says the list entry could not be shown. Nothing else changed.
//   1.9.1 [Safe Link Power] Safety for the two power-plan items: the earlier values are saved first and, if they cannot be saved (for example the app folder is read-only), nothing is changed and a plain message says why; if the second of the two writes (battery, plugged in) fails, the first is put back; values read back from linkpower.txt are only used when Windows defines them (Link State Power 0 to 2, USB selective suspend 0 or 1). The two tooltips and the notification now say that Off can use a little more battery. Nothing else changed.
//   1.9.0 [Link Power] Two new right-click items directly below Resizable BAR: \"Link State Power  .  On/Off\" (Windows' PCI Express Link State Power Management) and \"USB Selective Suspend  .  On/Off\" (Windows' USB selective suspend). They change the current power plan, on battery and plugged in, through Windows' power functions; Off keeps the connection awake, and the next click puts back the values that were there. Clicking keeps the menu open (like Game Mode); the result is read back and a warning shows if Windows did not keep it. The Profile Inspector tooltip no longer says \"the two items above\". Nothing else changed.
//   1.8.0 [Overlay] Optional in-game overlay, taken from the experimental build and redesigned: the game's FPS, 1% low FPS and a frame-time graph on top, the host battery beside 1% low, then CPU, iGPU and eGPU blocks (usage, temperature, watts, memory) in that order, with the panel widened so model names are not cut off. Any other discrete GPU (AMD, Intel Arc) is shown as a dGPU block from Windows counters. An Overlay item sits before Settings in the right-click menu; its options are a new Overlay section in Settings. Off until switched on; FPS and frame times need administrator rights. Nothing else changed.
//   1.7.9 [Highlights] In the "Restart as administrator?" dialog the highlighted (blue) button is now Always instead of Just this time; Enter still presses Not now. The Profile Inspector download dialog now highlights Stable instead of Pre-release (config.ini ProfileInspectorPreRelease=true brings the old highlight back). All buttons stay available. Nothing else changed.
//   1.7.8 [Quieter Log] "Resizable BAR state not read" is written once per reason instead of on every right-click while no eGPU is connected (the menu read runs each time it opens). Nothing else changed.
//   1.7.7 [Thank-You Pop-up] Clicking the support item shows a grateful pop-up (a random thank-you with emoji, 201 lines, plus a short note that ko-fi.com is opening and giving is optional), and the item's hover text is now a light-hearted line (51 of them, each ending with the plain note that it is optional and opens ko-fi.com). The click still opens the same page. Nothing else changed.
//   1.7.6 [Quiet Start] Removed the start-up pop-up about missing administrator rights and the hidden adminhint.txt it wrote; an old adminhint.txt is no longer used. Instead the Refresh item gets a tooltip when the app is not elevated. The Refresh click and the hardware-scan message are unchanged.
//   1.7.5 [Witty Support] The support item in the right-click menu shows a different light-hearted line each time the menu opens (a coffee, a snack, a pun; about 217 of them, each short enough not to widen the menu). The tooltip still says plainly that it opens ko-fi.com in your browser.
//   1.7.4 [Hints + Credits] Plain hints where a choice needs one: Apps and GPU says that Windows applies the choice when the app next starts and that some apps ignore it; short tooltips on Game Mode, Resizable BAR and Profile Inspector; the About page now lists credits (NVIDIA Profile Inspector by Orbmu2k, NVIDIA driver libraries, Windows icon font), trademarks, what the app changes on the PC and how the per-app graphics choice works.
//   1.7.3 [ReBAR Safe] Game Mode and Resizable BAR clicks keep the right-click menu open so the change can be watched (Resizable BAR shows \"Working\" while the driver is changed); both are read back after a change and a warning shows if the value did not stick; Resizable BAR changes only the \"Resizable BAR - Enable\" setting and waits while an eject runs; Profile Inspector sits under Game Mode and Resizable BAR, just above Settings; no \"...\" on Eject eGPU, Settings and Update.
//   1.7.1 [ReBAR Guard] Resizable BAR item hidden unless the connected card supports it AND the driver offers the setting (no more showing it for an unsupported card because the setting read "Off"); card-name check fixed for RTX 2000 Ada and "4090D"; the left-click readings panel can no longer collapse to a few pixels (fixed size, pop-up pinned to it).
//   1.7.0 [ReBAR Direct] Resizable BAR off / driver default straight through the NVIDIA driver (no Profile Inspector needed); Game Mode and Resizable BAR sit together above Settings in the right-click menu; the menu shows the state the driver really holds.
//   1.6.5 [Centred + Game Mode] Windows stay centred on their screen when the scaling changes; the readings panel is drawn as one block that fills the pop-up evenly; Game Mode on/off item at the top of the right-click menu.
//   1.6.4 [Panel Fix] Readings panel back to its normal width; even spacing in About and dialogs; Settings edges line up.
//   1.6.3 [Polish] Plainer wording in messages and dialogs, steadier spacing in the readings panel and dialogs, smoother Settings, no layout changes.
//   1.6.2 [Dot Logo] The header logo is a simple status dot. Tray icon, menu and readings panel are unchanged from 1.6.1.
//   1.6.1 [Visual Polish] Own-drawn buttons and switch (no jagged or highlighted edges); new About page; new header icon; plainer wording.
//   1.6.0 [Settings Window] One Settings window replaces the nested menus; duplicate menu items removed; dialogs are borderless cards.
//   1.5.0 [Instant Popups] The app draws its own pop-ups; instant unplug notice; safety fixes; About and disclaimer.
//   1.4.0 [Updates] Update check and in-app update from GitHub Releases; Buy me a coffee; tidier menu.
//   1.3.1 [Sticky Admin] "Always run as administrator", with the reason shown before restarting.
//   1.3.0 [Eject Apps] Apps using the eGPU listed at eject, "Close and eject", per-screen scaling, new look.
// =============================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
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
[assembly: System.Reflection.AssemblyVersion("1.14.2.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.14.2.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.14.2 (Stable)")]

// The ONE place to change the version. Shown in the log and as a dim line at the bottom of the right-click menu (no build date on the GUI).
static class AppInfo
{
    public const string Version = "1.14.2";
    public const string Channel = "Stable";                       // the experimental build uses "Experimental"
    public const string Full = "v" + Version + " (" + Channel + ")";     // e.g. "v1.4.0 (Stable)"
}

// ---- updates from GitHub Releases (same approach as SimpleLauncher) ----
static class Updater
{
    public const string Project = "https://github.com/lethalchronus/eGPU-Status";
    public const string Releases = Project + "/releases";
    public const string Support = "https://ko-fi.com/payaso13th";
    const string Api = "https://api.github.com/repos/lethalchronus/eGPU-Status/releases?per_page=15";

    public class Rel { public string Tag, Url, Sha256; public Version Ver; }

    static WebClient Client()
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;      // TLS 1.2
        WebClient w = new WebClient();
        w.Headers[HttpRequestHeader.UserAgent] = "eGPU-Status/" + AppInfo.Version;
        return w;
    }

    public static void Cleanup()      // leftovers of the last update
    {
        foreach (string x in new string[] { ".old", ".download" })
            try { File.Delete(Application.ExecutablePath + x); } catch { }
    }

    // The newest stable release above this version, or null when up to date. Throws when GitHub cannot be read.
    public static Rel Check()
    {
        string json;
        using (WebClient w = Client()) json = Encoding.UTF8.GetString(w.DownloadData(Api));
        Rel best = null;
        foreach (Dictionary<string, object> r in (IEnumerable)new JavaScriptSerializer().DeserializeObject(json))
        {
            if ((bool)r["draft"] || (bool)r["prerelease"]) continue;
            string tag = Convert.ToString(r["tag_name"]);
            Match m = Regex.Match(tag, @"^v(\d+\.\d+\.\d+)");
            if (!m.Success || tag.IndexOf("experimental", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            Version v = new Version(m.Groups[1].Value);
            if (v <= new Version(AppInfo.Version) || (best != null && v <= best.Ver)) continue;
            best = new Rel(); best.Tag = tag; best.Ver = v;
            foreach (Dictionary<string, object> a in (IEnumerable)r["assets"])
            {
                if (Convert.ToString(a["name"]) != "eGPU-Status.exe") continue;
                string url = Convert.ToString(a["browser_download_url"]);
                string digest = a.ContainsKey("digest") ? Convert.ToString(a["digest"]) : "";
                if (url.StartsWith(Project + "/releases/download/", StringComparison.OrdinalIgnoreCase)) best.Url = url;
                if (digest.StartsWith("sha256:")) best.Sha256 = digest.Substring(7);
            }
        }
        return best;
    }

    // Downloads, verifies the checksum, then swaps the exe (a running exe can be renamed). Throws on any failure.
    public static void Install(Rel r)
    {
        string exe = Application.ExecutablePath, tmp = exe + ".download", old = exe + ".old";
        using (WebClient w = Client()) w.DownloadFile(r.Url, tmp);
        string got;
        using (SHA256 sha = SHA256.Create())
        using (FileStream fs = File.OpenRead(tmp))
            got = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
        if (!string.Equals(got, r.Sha256, StringComparison.OrdinalIgnoreCase)) { File.Delete(tmp); throw new IOException("The download failed its checksum."); }
        File.Delete(old);
        File.Move(exe, old);
        try { File.Move(tmp, exe); }
        catch { File.Move(old, exe); throw; }
    }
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

// ---- Windows power plan: PCI Express "Link State Power Management" and USB "USB selective suspend" (right-click menu) ----
// The same two settings as Control Panel > Power Options > Change advanced power settings. They are read and written for the ACTIVE
// power plan only, on battery and plugged in, through Windows' own power functions (powrprof.dll): no text is parsed and no other
// program is started. "Off" writes 0; the values that were there are kept in linkpower.txt (next to the exe, per power plan), so the
// next click puts back exactly what the plan held (Windows' usual value if nothing was kept). The BIOS, drivers and other plans are not touched.
static class PowerLink
{
    public sealed class Setting
    {
        public readonly string Key;
        public readonly Guid Sub, Id;
        public readonly uint Fallback;      // what is written back when nothing was kept
        public readonly uint Max;      // the highest value Windows defines for the setting; anything above it is never written
        public Setting(string key, Guid sub, Guid id, uint fallback, uint max) { Key = key; Sub = sub; Id = id; Fallback = fallback; Max = max; }
    }

    static readonly Guid SubPci = new Guid("501a4d13-42af-4429-9fd1-a8218c268e20");
    static readonly Guid Aspm = new Guid("ee12f906-d277-404b-b6da-e5fa1a576df5");
    static readonly Guid SubUsb = new Guid("2a737441-1930-4402-8d77-b2bebba308a3");
    static readonly Guid UsbSuspend = new Guid("48e6b7a6-50f5-4782-a5d4-53bb8f07e226");
    public static readonly Setting Link = new Setting("link", SubPci, Aspm, 1, 2);      // 0 Off, 1 Moderate power savings, 2 Maximum power savings
    public static readonly Setting Usb = new Setting("usb", SubUsb, UsbSuspend, 1, 1);      // 0 Disabled, 1 Enabled

    [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr userRoot, out IntPtr scheme);
    [DllImport("powrprof.dll")] static extern uint PowerSetActiveScheme(IntPtr userRoot, ref Guid scheme);
    [DllImport("powrprof.dll")] static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")] static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")] static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);
    [DllImport("powrprof.dll")] static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr mem);

    static bool ActiveScheme(out Guid scheme)
    {
        scheme = Guid.Empty;
        IntPtr p = IntPtr.Zero;
        try
        {
            if (PowerGetActiveScheme(IntPtr.Zero, out p) != 0 || p == IntPtr.Zero) return false;
            scheme = (Guid)Marshal.PtrToStructure(p, typeof(Guid));
            return true;
        }
        catch { return false; }
        finally { if (p != IntPtr.Zero) LocalFree(p); }
    }

    // The values of the active plan (on battery = dc, plugged in = ac); false when Windows does not give them.
    static bool Read(Setting it, Guid scheme, out uint ac, out uint dc)
    {
        ac = 0; dc = 0;
        try
        {
            Guid sub = it.Sub, id = it.Id;
            return PowerReadACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref id, out ac) == 0
                && PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref id, out dc) == 0;
        }
        catch { return false; }
    }

    // "off" (both 0), "on" (both the same, not 0), "moderate" / "maximum" (Link State Power only), "mixed" (battery and plugged in differ),
    // or "" when Windows does not give the value.
    public static string State(Setting it)
    {
        Guid scheme;
        uint ac, dc;
        if (!ActiveScheme(out scheme) || !Read(it, scheme, out ac, out dc)) return "";
        if (ac == 0 && dc == 0) return "off";
        if (ac != dc) return "mixed";
        if (it == Link) return ac == 1 ? "moderate" : (ac == 2 ? "maximum" : "on");
        return "on";
    }

    // Turns the saving off (0 on battery and plugged in), or puts back what was there before. Returns "" when it worked, otherwise a
    // short reason for the log; denied is true when Windows refused for lack of rights.
    // notKept is true when nothing was written because the earlier values could not be saved first (so they could not be put back).
    public static string Set(Setting it, bool off, string memoryFile, out bool denied, out bool notKept)
    {
        denied = false;
        notKept = false;
        try
        {
            Guid scheme;
            if (!ActiveScheme(out scheme)) return "Windows did not name the active power plan";
            uint ac, dc;
            if (!Read(it, scheme, out ac, out dc)) return "Windows did not give the current value";
            uint wantAc = 0, wantDc = 0;
            if (off)
            {
                // Never change what cannot be put back: the earlier values are saved first. If that fails, nothing is written, unless the
                // plan already holds the usual value (then the usual value is what comes back anyway).
                if ((ac != 0 || dc != 0) && !Remember(memoryFile, it, scheme, ac, dc) && !(ac == it.Fallback && dc == it.Fallback))
                {
                    notKept = true;
                    return "the earlier values could not be saved, so nothing was changed";
                }
            }
            else if (!Recall(memoryFile, it, scheme, out wantAc, out wantDc)) { wantAc = it.Fallback; wantDc = it.Fallback; }
            Guid sub = it.Sub, id = it.Id;
            uint r = PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref id, wantAc);
            if (r == 0)
            {
                r = PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref id, wantDc);
                if (r != 0) PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref id, ac);      // the second write failed: put the first one back
            }
            if (r == 0) r = PowerSetActiveScheme(IntPtr.Zero, ref scheme);      // makes Windows apply the change now
            if (r == 0 && !off) Forget(memoryFile, it.Key + "|" + scheme.ToString("D"));      // the saved values were used: drop them, so Restore Windows defaults never acts on a later hand-made Off
            if (r == 5) denied = true;
            return r == 0 ? "" : "Windows returned error " + r;
        }
        catch (Exception ex) { return ex.Message; }
    }

    // Makes the setting appear in Control Panel > Power Options > Change advanced power settings. Windows (or the PC maker) can hide a
    // setting there with bit 0 of the "Attributes" value of the setting's key; this clears that one bit, which is what
    // powercfg -attributes <subgroup> <setting> -ATTRIB_HIDE does. No other bit and no other key is touched, and it is never set again.
    // Returns 1 when the setting was hidden and now is not, 0 when it was already visible, -1 when it could not be done (usually
    // missing administrator rights); the plan values themselves are not affected either way.
    public static int Expose(Setting it, string memoryFile)
    {
        try
        {
            string path = @"SYSTEM\CurrentControlSet\Control\Power\PowerSettings\" + it.Sub.ToString("D") + @"\" + it.Id.ToString("D");
            using (RegistryKey root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (RegistryKey k = root.OpenSubKey(path, true))
            {
                if (k == null) return -1;
                object v = k.GetValue("Attributes");
                if (v == null || !(v is int)) return 0;      // no flag (or not a number): nothing hides it
                int a = (int)v;
                if ((a & 1) == 0) return 0;
                if (!RememberOnce(memoryFile, "attr|" + it.Key, a.ToString())) return -1;      // never change what cannot be put back (Restore Windows defaults)
                k.SetValue("Attributes", a & ~1, RegistryValueKind.DWord);
                return 1;
            }
        }
        catch { return -1; }
    }

    // ---- Restore Windows defaults: everything this app changed in Windows, put back from the values saved in linkpower.txt ----
    // Lines of linkpower.txt: "link|<plan>|<battery>|<plugged in>" and "usb|<plan>|..." (before Off), "attr|<link or usb>|<flags>" (before the
    // setting was made visible in Power Options), "game|<0, 1 or absent>" (before Game Mode was changed). Only the FIRST value is kept for attr
    // and game, so a later click cannot overwrite the true earlier value.
    public static bool RememberOnce(string file, string tag, string value)
    {
        lock (FileGate)
        {
            try
            {
                List<string> all = new List<string>();
                if (File.Exists(file))
                    foreach (string l in File.ReadAllLines(file))
                    {
                        if (l.Length == 0) continue;
                        if (l.StartsWith(tag + "|", StringComparison.OrdinalIgnoreCase)) return true;      // already kept
                        all.Add(l);
                    }
                all.Add(tag + "|" + value);
                WriteLines(file, all.ToArray());
                return true;
            }
            catch { return false; }
        }
    }

    // linkpower.txt is read and changed from the UI thread and from worker threads (GPU power mode): one lock for every change, and every
    // write goes to a temporary file first and replaces the real one in a single step, so a crash or a full disk cannot leave half a file.
    static readonly object FileGate = new object();

    static void WriteLines(string file, string[] lines)
    {
        string tmp = file + ".tmp";
        try
        {
            File.WriteAllLines(tmp, lines);
            if (File.Exists(file)) File.Replace(tmp, file, null); else File.Move(tmp, file);
        }
        catch
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            throw;
        }
    }

    // Like RememberOnce, but the value is replaced every time (the value the app last applied). False when it could not be written.
    public static bool Replace(string file, string tag, string value)
    {
        lock (FileGate)
        {
            try
            {
                List<string> all = new List<string>();
                if (File.Exists(file))
                    foreach (string l in File.ReadAllLines(file))
                        if (l.Length > 0 && !l.StartsWith(tag + "|", StringComparison.OrdinalIgnoreCase)) all.Add(l);
                all.Add(tag + "|" + value);
                WriteLines(file, all.ToArray());
                return true;
            }
            catch { return false; }
        }
    }

    // The value kept by RememberOnce under tag, or null.
    public static string Saved(string file, string tag)
    {
        lock (FileGate)
        {
            try
            {
                if (!File.Exists(file)) return null;
                foreach (string l in File.ReadAllLines(file))
                    if (l.StartsWith(tag + "|", StringComparison.OrdinalIgnoreCase)) return l.Substring(tag.Length + 1);
            }
            catch { }
            return null;
        }
    }

    // Removes the kept value (after it was put back, or when it is damaged); the file goes when nothing else is in it.
    public static void Forget(string file, string tag)
    {
        lock (FileGate)
        {
            try
            {
                if (!File.Exists(file)) return;
                List<string> keep = new List<string>();
                foreach (string l in File.ReadAllLines(file))
                    if (l.Length > 0 && !l.StartsWith(tag + "|", StringComparison.OrdinalIgnoreCase)) keep.Add(l);
                if (keep.Count == 0) File.Delete(file); else WriteLines(file, keep.ToArray());
            }
            catch { }
        }
    }

    const string GameKey = @"Software\Microsoft\GameBar";

    // Keeps the Game Mode value that was there before the app first changes it. Best effort: Windows' usual state (on) is the fallback.
    // Returns false when the value could not be saved (the caller then changes nothing, like the other switches).
    public static bool RememberGame(string file)
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(GameKey))
            {
                object v = k == null ? null : k.GetValue("AutoGameModeEnabled");
                object a = k == null ? null : k.GetValue("AllowAutoGameMode");      // the app also sets this one when it turns Game Mode on
                bool one = RememberOnce(file, "game", v is int ? ((int)v == 0 ? "0" : "1") : "absent");
                bool two = RememberOnce(file, "gameallow", a is int ? ((int)a == 0 ? "0" : "1") : "absent");
                return one && two;
            }
        }
        catch { return false; }
    }

    // Plain names of what linkpower.txt holds right now (shown in the Restore dialog).
    public static void Preview(string file, List<string> names)
    {
        lock (FileGate)
        {
            try
            {
                if (!File.Exists(file)) return;
                foreach (string l in File.ReadAllLines(file))
                {
                    string[] p = l.Split('|');
                    string n = null;
                    if (p.Length == 4 && p[0] == "link") n = "Link State Power";
                    else if (p.Length == 4 && p[0] == "usb") n = "USB Selective Suspend";
                    else if (p.Length == 3 && p[0] == "attr") n = "the Power Options entries";
                    else if (p.Length == 2 && (p[0] == "game" || p[0] == "gameallow")) n = "Game Mode";
                    if (n != null && !names.Contains(n)) names.Add(n);
                }
            }
            catch { }
        }
    }

    // "Windows defaults": Game Mode back to Windows' own state (no value = on).
    public static void ResetGame(List<string> done, List<string> failed)
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(GameKey, true))
            {
                if (k != null && k.GetValue("AutoGameModeEnabled") != null)
                {
                    k.DeleteValue("AutoGameModeEnabled", false);
                    if (!done.Contains("Game Mode")) done.Add("Game Mode");
                }
            }
        }
        catch { if (!failed.Contains("Game Mode")) failed.Add("Game Mode"); }
    }

    // "Windows defaults": Link State Power and USB selective suspend of the CURRENT plan to the usual value (Fallback), battery and plugged in.
    // Nothing is written when the plan already holds it or Windows gives no value; a failed second write puts the first back.
    public static void ResetUsual(string file, List<string> done, List<string> failed)
    {
        foreach (Setting it in new Setting[] { Link, Usb })
        {
            string name = it == Link ? "Link State Power" : "USB Selective Suspend";
            try
            {
                Guid scheme; uint ac, dc;
                if (!ActiveScheme(out scheme) || !Read(it, scheme, out ac, out dc)) continue;
                if (ac == it.Fallback && dc == it.Fallback) continue;
                if (!WriteBoth(it, scheme, it.Fallback, it.Fallback)) { WriteBoth(it, scheme, ac, dc); failed.Add(name); continue; }
                PowerSetActiveScheme(IntPtr.Zero, ref scheme);      // makes Windows apply it now
                Forget(file, it.Key + "|" + scheme.ToString("D"));      // the plan is at the usual value: nothing left to restore for it
                if (!done.Contains(name)) done.Add(name);
            }
            catch { if (!failed.Contains(name)) failed.Add(name); }
        }
    }

    static bool WriteBoth(Setting it, Guid scheme, uint ac, uint dc)
    {
        Guid sub = it.Sub, id = it.Id;
        if (PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref id, ac) != 0) return false;
        if (PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref id, dc) != 0) return false;
        return true;
    }

    // Puts back every saved earlier value. A line is dropped once it is done, or when there is nothing left to do (the plan is gone, the
    // setting was changed by hand since, the value is damaged); a line whose write failed stays, so the next try can still do it.
    // done: plain names of what was put back; failed: plain names of what could not be.
    public static void RestoreSaved(string file, List<string> done, List<string> failed)
    {
        string[] lines;
        try { lines = File.Exists(file) ? File.ReadAllLines(file) : new string[0]; }
        catch { failed.Add("the saved earlier values (the file could not be read)"); return; }
        Guid active;
        bool haveActive = ActiveScheme(out active);
        List<string> left = new List<string>();
        foreach (string l in lines)
        {
            if (l.Length == 0) continue;
            string[] p = l.Split('|');
            bool keep = false;
            try
            {
                if (p.Length == 4 && (p[0] == "link" || p[0] == "usb"))
                {
                    Setting it = p[0] == "link" ? Link : Usb;
                    string name = p[0] == "link" ? "Link State Power" : "USB Selective Suspend";
                    Guid sc; uint a, d, ca, cd;
                    if (Guid.TryParse(p[1], out sc) && uint.TryParse(p[2], out a) && uint.TryParse(p[3], out d) && a <= it.Max && d <= it.Max
                        && Read(it, sc, out ca, out cd) && ca == 0 && cd == 0)      // only what the app switched Off; a value changed by hand is left alone
                    {
                        if (!WriteBoth(it, sc, a, d)) { WriteBoth(it, sc, 0, 0); keep = true; failed.Add(name); }
                        else
                        {
                            if (haveActive && sc == active) PowerSetActiveScheme(IntPtr.Zero, ref sc);      // makes Windows apply it now
                            if (!done.Contains(name)) done.Add(name);
                        }
                    }
                }
                else if (p.Length == 3 && p[0] == "attr")
                {
                    Setting it = p[1] == "link" ? Link : (p[1] == "usb" ? Usb : null);
                    int orig;
                    if (it != null && int.TryParse(p[2], out orig))
                    {
                        string path = @"SYSTEM\CurrentControlSet\Control\Power\PowerSettings\" + it.Sub.ToString("D") + @"\" + it.Id.ToString("D");
                        using (RegistryKey root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                        using (RegistryKey k = root.OpenSubKey(path, true))
                        {
                            if (k == null) { keep = true; failed.Add("the Power Options entries (administrator rights are needed)"); }
                            else
                            {
                                object v = k.GetValue("Attributes");
                                if (v is int && (int)v != orig) k.SetValue("Attributes", orig, RegistryValueKind.DWord);
                                if (!done.Contains("the Power Options entries")) done.Add("the Power Options entries");
                            }
                        }
                    }
                }
                else if (p.Length == 2 && p[0] == "game")
                {
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(GameKey))
                    {
                        if (p[1] == "absent") k.DeleteValue("AutoGameModeEnabled", false);      // no value = Windows' own state
                        else if (p[1] == "0" || p[1] == "1") k.SetValue("AutoGameModeEnabled", int.Parse(p[1]), RegistryValueKind.DWord);
                        if (!done.Contains("Game Mode")) done.Add("Game Mode");
                    }
                }
                else if (p.Length == 2 && p[0] == "gameallow")
                {
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(GameKey))
                    {
                        if (p[1] == "absent") k.DeleteValue("AllowAutoGameMode", false);
                        else if (p[1] == "0" || p[1] == "1") k.SetValue("AllowAutoGameMode", int.Parse(p[1]), RegistryValueKind.DWord);
                        if (!done.Contains("Game Mode")) done.Add("Game Mode");
                    }
                }
                else keep = true;      // not a line this version knows: left as it is
            }
            catch
            {
                keep = true;
                string what = p.Length > 0 && (p[0] == "game" || p[0] == "gameallow") ? "Game Mode" : (p.Length > 0 && p[0] == "attr" ? "the Power Options entries (administrator rights are needed)"
                    : (p.Length > 0 && p[0] == "usb" ? "USB Selective Suspend" : "Link State Power"));
                if (!failed.Contains(what)) failed.Add(what);
            }
            if (keep) left.Add(l);
        }
        try
        {
            lock (FileGate)
            {
                if (left.Count == 0) { if (File.Exists(file)) File.Delete(file); }
                else WriteLines(file, left.ToArray());
            }
        }
        catch { }
    }

    static bool Remember(string file, Setting it, Guid scheme, uint ac, uint dc)
    {
        try
        {
            string tag = it.Key + "|" + scheme.ToString("D") + "|";
            lock (FileGate)
            {
                List<string> keep = new List<string>();
                if (File.Exists(file))
                    foreach (string l in File.ReadAllLines(file))
                        if (l.Length > 0 && !l.StartsWith(tag, StringComparison.OrdinalIgnoreCase)) keep.Add(l);
                keep.Add(tag + ac + "|" + dc);
                WriteLines(file, keep.ToArray());
            }
            return true;
        }
        catch { return false; }      // nothing kept: Set then changes nothing (see there)
    }

    static bool Recall(string file, Setting it, Guid scheme, out uint ac, out uint dc)
    {
        ac = 0; dc = 0;
        try
        {
            if (!File.Exists(file)) return false;
            string tag = it.Key + "|" + scheme.ToString("D") + "|";
            foreach (string l in File.ReadAllLines(file))
            {
                if (!l.StartsWith(tag, StringComparison.OrdinalIgnoreCase)) continue;
                string[] p = l.Substring(tag.Length).Split('|');
                uint a, d;
                if (p.Length == 2 && uint.TryParse(p[0], out a) && uint.TryParse(p[1], out d) && (a != 0 || d != 0) && a <= it.Max && d <= it.Max) { ac = a; dc = d; return true; }
            }
        }
        catch { }
        return false;
    }
}

// ---- Resizable BAR in the NVIDIA driver's profiles, written straight through NVAPI's driver-settings (DRS) functions in
// nvapi64.dll: the same functions NVIDIA Profile Inspector uses, so nothing else has to be installed. It runs only in a short-lived
// helper process (this exe started with --rebar off | default | status), like the NVML reader, and prints one result line.
// The setting is "Resizable BAR - Enable" (0x000F00BA, a plain number). Off = 0 in the base profile and in every profile that has
// it switched on (the driver's own game list). Default = the setting is removed from the base profile and put back to NVIDIA's own
// value in the profiles that were changed. Writing needs administrator rights. The BIOS side of Resizable BAR is not touched. ----
static class RebarDrs
{
    const uint IdEnable = 0x000F00BA;      // "rBAR - Enable". It is the only setting this app reads or writes; Options, Size Limit and the other flags are never touched
    // NVDRS_SETTING (version 1): version, name (2048 wide chars), id, type, location, isCurrentPredefined, isPredefinedValid,
    // then two 4100-byte value unions (predefined, current). Total 12320 bytes.
    const int SettingSize = 12320, OffId = 4100, OffType = 4104, OffCurrentPredefined = 4112, OffValue = 8220;
    const uint SettingVersion = (uint)(SettingSize | (1 << 16));

    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr QueryInterface(uint id);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int InitFn();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int CreateFn(out IntPtr session);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int SessionFn(IntPtr session);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int BaseFn(IntPtr session, out IntPtr profile);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int EnumFn(IntPtr session, uint index, out IntPtr profile);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int GetFn(IntPtr session, IntPtr profile, uint id, IntPtr setting);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int SetFn(IntPtr session, IntPtr profile, IntPtr setting);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int IdFn(IntPtr session, IntPtr profile, uint id);

    static CreateFn create; static SessionFn destroy, load, save; static BaseFn getBase; static EnumFn enumProfiles;
    static GetFn getSetting; static SetFn setSetting; static IdFn deleteSetting, restoreSetting;
    static IntPtr buf = IntPtr.Zero;

    static T Fn<T>(uint id) where T : class
    {
        IntPtr p = QueryInterface(id);
        return p == IntPtr.Zero ? null : (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
    }

    static void Clear() { Marshal.Copy(new byte[SettingSize], 0, buf, SettingSize); Marshal.WriteInt32(buf, 0, unchecked((int)SettingVersion)); }

    // status 0 = found. value/predefined are only meaningful then.
    static int Read(IntPtr session, IntPtr profile, uint id, out uint value, out bool userChanged, out int type)
    {
        Clear();
        int st = getSetting(session, profile, id, buf);
        value = 0; userChanged = false; type = -1;
        if (st != 0) return st;
        type = Marshal.ReadInt32(buf, OffType);
        value = unchecked((uint)Marshal.ReadInt32(buf, OffValue));
        userChanged = Marshal.ReadInt32(buf, OffCurrentPredefined) == 0;
        return 0;
    }

    static int Write(IntPtr session, IntPtr profile, uint id, uint value)
    {
        Clear();
        Marshal.WriteInt32(buf, OffId, unchecked((int)id));
        Marshal.WriteInt32(buf, OffType, 0);          // plain number
        Marshal.WriteInt32(buf, OffValue, unchecked((int)value));
        return setSetting(session, profile, buf);
    }

    // Looks at the base profile and at every profile in the driver's list. "has" counts the profiles that carry the setting;
    // if none does and the base profile has none either, this driver does not offer Resizable BAR at all.
    static void Scan(IntPtr session, IntPtr bp, out bool baseSet, out uint baseValue, out int has, out int nonZero)
    {
        uint bv; bool bu; int bt;
        baseSet = Read(session, bp, IdEnable, out bv, out bu, out bt) == 0 && bt == 0;
        baseValue = baseSet ? bv : 0;
        has = 0; nonZero = 0;
        for (uint i = 0; i < 20000; i++)
        {
            IntPtr prof;
            if (enumProfiles(session, i, out prof) != 0) break;
            uint v; bool user; int type;
            if (Read(session, prof, IdEnable, out v, out user, out type) == 0 && type == 0) { has++; if (v != 0) nonZero++; }
        }
    }

    // Prints one line (state=off|default|on|mixed|unsupported;changed=N;error=text) and returns 0 when nothing went wrong.
    // state=unsupported: the driver has no Resizable BAR setting; nothing is written in that case.
    public static int Run(string action)
    {
        IntPtr session = IntPtr.Zero;
        int changed = 0;
        string error = "";
        try
        {
            InitFn init = Fn<InitFn>(0x0150E828);
            create = Fn<CreateFn>(0x0694D52E); destroy = Fn<SessionFn>(0xDAD9CFF8); load = Fn<SessionFn>(0x375DBD6B); save = Fn<SessionFn>(0xFCBC7E14);
            getBase = Fn<BaseFn>(0xDA8466A0); enumProfiles = Fn<EnumFn>(0xBC371EE0);
            getSetting = Fn<GetFn>(0x73BF8338); setSetting = Fn<SetFn>(0x577DD202);
            deleteSetting = Fn<IdFn>(0xE4A26362); restoreSetting = Fn<IdFn>(0x53F0381E);
            if (init == null || create == null || destroy == null || load == null || save == null || getBase == null || enumProfiles == null
                || getSetting == null || setSetting == null || deleteSetting == null || restoreSetting == null)
            { Console.Out.WriteLine("state=unknown;changed=0;error=the driver does not offer the settings functions"); return 2; }
            int st = init();
            if (st != 0) { Console.Out.WriteLine("state=unknown;changed=0;error=NvAPI start failed (code " + st + ")"); return 2; }
            buf = Marshal.AllocHGlobal(SettingSize + 256);
            st = create(out session);
            if (st != 0) { session = IntPtr.Zero; Console.Out.WriteLine("state=unknown;changed=0;error=could not open the driver settings (code " + st + ")"); return 2; }
            st = load(session);
            if (st != 0) { Console.Out.WriteLine("state=unknown;changed=0;error=could not load the driver settings (code " + st + ")"); return 2; }
            IntPtr bp;
            st = getBase(session, out bp);
            if (st != 0) { Console.Out.WriteLine("state=unknown;changed=0;error=no base profile (code " + st + ")"); return 2; }

            bool baseSet0; uint baseValue0; int has0, nonZero0;
            Scan(session, bp, out baseSet0, out baseValue0, out has0, out nonZero0);
            if (!baseSet0 && has0 == 0)
            {
                Console.Out.WriteLine("state=unsupported;changed=0" + (action == "status" ? "" : ";error=this NVIDIA driver does not offer the Resizable BAR setting"));
                return action == "status" ? 0 : 1;
            }

            if (action == "off" || action == "default")
            {
                bool off = action == "off";
                if (off)
                {
                    st = Write(session, bp, IdEnable, 0);
                    if (st != 0) error = "could not write the base profile (code " + st + ")";
                }
                else deleteSetting(session, bp, IdEnable);
                if (error.Length == 0)
                {
                    for (uint i = 0; i < 20000; i++)
                    {
                        IntPtr prof;
                        if (enumProfiles(session, i, out prof) != 0) break;      // end of the list
                        uint v; bool user; int type;
                        if (Read(session, prof, IdEnable, out v, out user, out type) != 0 || type != 0) continue;      // this profile does not have it
                        if (off) { if (v != 0 && Write(session, prof, IdEnable, 0) == 0) changed++; }
                        else if (user && restoreSetting(session, prof, IdEnable) == 0) changed++;
                    }
                    st = save(session);
                    if (st != 0) error = st == -137 || st == -5 ? "administrator rights are needed (code " + st + ")" : "could not save (code " + st + ")";
                }
            }

            // what it looks like now
            bool baseSet; uint bv; int has, nonZero;
            Scan(session, bp, out baseSet, out bv, out has, out nonZero);
            string state = !baseSet ? "default" : (bv == 0 && nonZero == 0 ? "off" : (bv != 0 ? "on" : "mixed"));
            if (baseSet && bv == 0 && nonZero > 0) state = "mixed";
            Console.Out.WriteLine("state=" + state + ";changed=" + changed + (error.Length > 0 ? ";error=" + error : ""));
            return error.Length > 0 ? 1 : 0;
        }
        catch (Exception ex)
        {
            try { Console.Out.WriteLine("state=unknown;changed=" + changed + ";error=" + ex.Message.Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ')); } catch { }
            return 2;
        }
        finally
        {
            try { if (session != IntPtr.Zero && destroy != null) destroy(session); } catch { }
            try { if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf); } catch { }
        }
    }

    // ---- Power management mode ("PREFERRED_PSTATE", 0x1057EB71) in the driver's GLOBAL (base) profile only; per-game profiles are never read or
    // written. Values: 0 Adaptive, 1 Prefer maximum performance, 5 Optimal power (2, 3 and 4 exist but are not offered). "default" removes the
    // setting from the base profile, so the driver uses its own value (Optimal power in current drivers). Prints one line:
    // state=default|set;value=N;error=text (state=unknown on failure) and returns 0 when nothing went wrong. Actions: status | set N | default.
    // Saving needs administrator rights; reading does not. ----
    const uint IdPstate = 0x1057EB71;

    // One driver-settings change at a time, across processes: each helper loads the whole settings database and saves it back, so two at
    // once could overwrite each other. The lock is held until the helper process ends. False = another helper still held it after 20 s
    // (nothing is touched then). If Windows will not create the lock at all, the helper goes on without it.
    static Mutex drsLock;
    public static bool Lock()
    {
        try
        {
            drsLock = new Mutex(false, @"Local\eGPUStatusDriverSettings");
            try { return drsLock.WaitOne(20000); }
            catch (AbandonedMutexException) { return true; }      // the previous helper ended while holding it: the lock is ours now
        }
        catch { return true; }
    }

    public static int RunPstate(string action, string arg)
    {
        IntPtr session = IntPtr.Zero;
        string error = "";
        try
        {
            uint want = 0;
            if (!(action == "status" || action == "default" || (action == "set" && uint.TryParse(arg, out want) && want <= 5)))
            { Console.Out.WriteLine("state=unknown;value=0;error=unknown request"); return 1; }
            InitFn init = Fn<InitFn>(0x0150E828);
            create = Fn<CreateFn>(0x0694D52E); destroy = Fn<SessionFn>(0xDAD9CFF8); load = Fn<SessionFn>(0x375DBD6B); save = Fn<SessionFn>(0xFCBC7E14);
            getBase = Fn<BaseFn>(0xDA8466A0);
            getSetting = Fn<GetFn>(0x73BF8338); setSetting = Fn<SetFn>(0x577DD202); deleteSetting = Fn<IdFn>(0xE4A26362);
            if (init == null || create == null || destroy == null || load == null || save == null || getBase == null
                || getSetting == null || setSetting == null || deleteSetting == null)
            { Console.Out.WriteLine("state=unknown;value=0;error=the driver does not offer the settings functions"); return 2; }
            int st = init();
            if (st != 0) { Console.Out.WriteLine("state=unknown;value=0;error=NvAPI start failed (code " + st + ")"); return 2; }
            buf = Marshal.AllocHGlobal(SettingSize + 256);
            st = create(out session);
            if (st != 0) { session = IntPtr.Zero; Console.Out.WriteLine("state=unknown;value=0;error=could not open the driver settings (code " + st + ")"); return 2; }
            st = load(session);
            if (st != 0) { Console.Out.WriteLine("state=unknown;value=0;error=could not load the driver settings (code " + st + ")"); return 2; }
            IntPtr bp;
            st = getBase(session, out bp);
            if (st != 0) { Console.Out.WriteLine("state=unknown;value=0;error=no base profile (code " + st + ")"); return 2; }

            if (action == "set")
            {
                st = Write(session, bp, IdPstate, want);
                if (st != 0) error = "could not write the base profile (code " + st + ")";
            }
            else if (action == "default") deleteSetting(session, bp, IdPstate);      // not found = already the driver's own value
            if (error.Length == 0 && action != "status")
            {
                st = save(session);
                if (st != 0) error = st == -137 || st == -5 ? "administrator rights are needed (code " + st + ")" : "could not save (code " + st + ")";
            }

            uint v; bool user; int type;
            bool has = Read(session, bp, IdPstate, out v, out user, out type) == 0 && type == 0 && user;
            Console.Out.WriteLine("state=" + (has ? "set" : "default") + ";value=" + (has ? v : 0) + (error.Length > 0 ? ";error=" + error : ""));
            return error.Length > 0 ? 1 : 0;
        }
        catch (Exception ex)
        {
            try { Console.Out.WriteLine("state=unknown;value=0;error=" + ex.Message.Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ')); } catch { }
            return 2;
        }
        finally
        {
            try { if (session != IntPtr.Zero && destroy != null) destroy(session); } catch { }
            try { if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf); } catch { }
        }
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
    public static volatile bool Paused;   // true during an eject: no new reader may start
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
                if (Paused) return new Reading();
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

// ---- which apps hold video memory on the NVIDIA adapter (the counters Task Manager uses) ----
static class GpuUsers
{
    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid iid, out IntPtr factory);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int EnumFn(IntPtr self, uint i, out IntPtr adapter);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int DescFn(IntPtr self, out Desc d);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Desc
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Name;
        public uint Vendor, Device, SubSys, Revision;
        public UIntPtr Video, System, Shared;
        public uint LuidLow; public int LuidHigh; public uint Flags;
    }
    static T Method<T>(IntPtr obj, int slot) where T : class
    {
        IntPtr p = Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj), slot * IntPtr.Size);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
    }
    static List<string> Luids(string gpuName)
    {
        List<string> byName = new List<string>(), nvidia = new List<string>();
        Guid iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
        IntPtr f, a;
        if (CreateDXGIFactory1(ref iid, out f) != 0) return byName;
        try
        {
            for (uint i = 0; Method<EnumFn>(f, 12)(f, i, out a) == 0; i++)
            {
                Desc d;
                if (Method<DescFn>(a, 10)(a, out d) == 0 && d.Vendor == 0x10DE)
                {
                    string l = "luid_0x" + d.LuidHigh.ToString("X8") + "_0x" + d.LuidLow.ToString("X8");
                    nvidia.Add(l);
                    if (string.Equals(d.Name, gpuName, StringComparison.OrdinalIgnoreCase)) byName.Add(l);
                }
                Marshal.Release(a);
            }
        }
        finally { Marshal.Release(f); }
        return byName.Count > 0 ? byName : nvidia;
    }

    static readonly string[] Skip = { "dwm", "explorer", "csrss", "winlogon", "system", "egpu-status", "textinputhost",
        "shellexperiencehost", "startmenuexperiencehost", "searchhost", "applicationframehost", "lockapp" };

    // apps = have a window and can be asked to close; background = the others. Throws when Windows has no such counters.
    public static void Find(string gpuName, List<Process> apps, List<string> background)
    {
        List<string> luids = Luids(gpuName);
        if (luids.Count == 0) return;
        InstanceDataCollection used = new PerformanceCounterCategory("GPU Process Memory").ReadCategory()["Dedicated Usage"];
        if (used == null) return;
        List<int> seen = new List<int>();
        int me = Process.GetCurrentProcess().Id;
        foreach (InstanceData d in used.Values)
        {
            string n = d.InstanceName;
            Match m = Regex.Match(n, @"^pid_(\d+)_");
            if (!m.Success || d.RawValue < 20L * 1048576) continue;
            if (!luids.Exists(delegate (string l) { return n.IndexOf(l, StringComparison.OrdinalIgnoreCase) >= 0; })) continue;
            int pid = int.Parse(m.Groups[1].Value);
            if (pid == me || seen.Contains(pid)) continue;
            seen.Add(pid);
            try
            {
                Process p = Process.GetProcessById(pid);
                if (Array.IndexOf(Skip, p.ProcessName.ToLowerInvariant()) >= 0) continue;
                if (p.MainWindowHandle != IntPtr.Zero) apps.Add(p);
                else if (!background.Contains(p.ProcessName)) background.Add(p.ProcessName);
            }
            catch { }
        }
    }

    // A readable name for a program: "steamwebhelper" -> "Steam", "RadeonSoftware" -> "Radeon Software".
    public static string Nice(string process)
    {
        string n = (process ?? "").Trim();
        if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4);
        switch (n.ToLowerInvariant())
        {
            case "steamwebhelper": case "steam": return "Steam";
            case "msedge": case "msedgewebview2": return "Microsoft Edge";
            case "chrome": return "Google Chrome";
            case "radeonsoftware": return "AMD Software";
            case "obs64": case "obs32": return "OBS Studio";
        }
        n = Regex.Replace(n.Replace('_', ' ').Replace('-', ' '), "([a-z0-9])([A-Z])", "$1 $2");
        return n.Length > 0 ? char.ToUpperInvariant(n[0]) + n.Substring(1) : "An app";
    }

    // Asks each app to close (like clicking X). Nothing is force-killed. Returns the names still open.
    public static List<string> Close(List<Process> apps)
    {
        foreach (Process p in apps) try { p.CloseMainWindow(); } catch { }
        List<string> open = new List<string>();
        DateTime end = DateTime.UtcNow.AddSeconds(10);
        foreach (Process p in apps)
        {
            try { if (!p.WaitForExit(Math.Max(0, (int)(end - DateTime.UtcNow).TotalMilliseconds))) open.Add(p.ProcessName); }
            catch      // e.g. an app running as administrator: we cannot wait on it, so look it up instead
            {
                try { using (Process now = Process.GetProcessById(p.Id)) open.Add(now.ProcessName); } catch (ArgumentException) { }      // it has closed
            }
        }
        return open;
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

    // Is the device physically there (running or held for eject)?
    public static bool IsPlugged(string id) { uint dn; return id != null && Locate(id, out dn); }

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
    public bool ProfileInspectorPreRelease = false;   // when downloading it: false = the dialog highlights Stable (newest stable release); true = highlights Pre-release. Both buttons are always there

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
    public static readonly Color Accent = Color.FromArgb(24, 119, 242);
    public static readonly Color AccentHover = Color.FromArgb(22, 106, 218);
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

    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point p, uint flags);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern int AddFontResourceEx(string file, uint flags, IntPtr reserved);
    static PrivateFontCollection inter;
    public static Action Rescaled;

    // Called once at start-up, before any window exists.
    public static void Init()
    {
        bool perMonitor = false;
        try { perMonitor = SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }
        if (!perMonitor) try { SetProcessDPIAware(); } catch { }
        try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Scale = Math.Max(1f, g.DpiX / 96f); } catch { }
        try      // optional: the same Inter files SimpleLauncher uses, in a Fonts folder next to the exe
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fonts");
            PrivateFontCollection c = new PrivateFontCollection();
            foreach (string n in new string[] { "Inter-Regular.ttf", "Inter-SemiBold.ttf" })
            {
                string file = Path.Combine(dir, n);
                if (File.Exists(file)) { AddFontResourceEx(file, 0x10, IntPtr.Zero); c.AddFontFile(file); }
            }
            if (c.Families.Length > 0) inter = c;
        }
        catch { }
        MakeFonts();
        Refresh();
    }

    static Font Make(float points, bool bold)
    {
        float px = points * 96f / 72f * Scale;
        if (inter != null)
            foreach (FontFamily f in inter.Families)
                if ((f.Name.IndexOf("Semi", StringComparison.OrdinalIgnoreCase) >= 0) == bold && f.IsStyleAvailable(FontStyle.Regular))
                    return new Font(f, px, FontStyle.Regular, GraphicsUnit.Pixel);
        return new Font(bold ? "Segoe UI Semibold" : "Segoe UI", px, GraphicsUnit.Pixel);
    }

    static void MakeFonts()      // old fonts are left to the GC: an open control may still be using them
    {
        FTitle = Make(10f, true); FSub = Make(8.5f, false); FLabel = Make(9f, false); FValue = Make(9f, true);
        FHead = Make(12f, true); FBody = Make(9.5f, false); FButton = Make(9f, true);
        FGlyph = new Font("Segoe MDL2 Assets", 10f * 96f / 72f * Scale, GraphicsUnit.Pixel);
        HasGlyphs = string.Equals(FGlyph.Name, "Segoe MDL2 Assets", StringComparison.OrdinalIgnoreCase);
    }

    // Follow the scaling of the screen the menu or dialog is about to open on.
    public static void FitScreen()
    {
        try
        {
            uint x, y;
            if (GetDpiForMonitor(MonitorFromPoint(Cursor.Position, 2), 0, out x, out y) != 0) return;
            float now = Math.Max(1f, x / 96f);
            if (Math.Abs(now - Scale) < 0.01f) return;
            Scale = now;
            MakeFonts();
            if (Rescaled != null) Rescaled();
        }
        catch { }      // older Windows: keep the start-up scale
    }

    public static void Rescale(ToolStripDropDown dd)
    {
        dd.Font = FBody;
        ToolStripDropDownMenu m = dd as ToolStripDropDownMenu;
        if (m != null) { m.Padding = new Padding(S(6)); if (m.ShowImageMargin) m.ImageScalingSize = new Size(S(28), S(16)); }
        foreach (ToolStripItem it in dd.Items)
        {
            if (it is ToolStripSeparator) it.Margin = new Padding(0, S(3), 0, S(3));
            ToolStripMenuItem mi = it as ToolStripMenuItem;
            if (mi == null) continue;
            if (mi.Image != null) { Image old = mi.Image; mi.Image = new Bitmap(S(28), S(16)); old.Dispose(); }
            if (mi.DropDownItems.Count > 0) Rescale(mi.DropDown);
        }
        dd.PerformLayout();
    }

    public static int S(int v) { return (int)Math.Round(v * Scale); }

    // Centres a window on the working area of a screen (the area without the taskbar).
    public static void CenterOn(Form f, Screen screen)
    {
        try
        {
            Rectangle a = screen.WorkingArea;
            f.Location = new Point(a.X + Math.Max(0, (a.Width - f.Width) / 2), a.Y + Math.Max(0, (a.Height - f.Height) / 2));
        }
        catch { }
    }

    // Called from the WndProc of every dialog. A window is drawn at one fixed scale, so when Windows announces another
    // scaling (WM_DPICHANGED) the window is not resized (that would leave the content off-centre or cut off); it is
    // simply centred again. A change of screens or resolution (WM_DISPLAYCHANGE) centres it again too.
    // Returns true when the message was handled here.
    public static bool KeepCentered(Form f, ref Message m)
    {
        if (m.Msg == 0x02E0) { CenterOn(f, Screen.FromControl(f)); return true; }
        if (m.Msg == 0x007E && f.IsHandleCreated)
            f.BeginInvoke(new MethodInvoker(delegate { CenterOn(f, Screen.FromControl(f)); }));
        return false;
    }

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
            Surface = Color.FromArgb(36, 37, 38);
            Hover = Color.FromArgb(58, 59, 60);
            Text = Color.FromArgb(228, 230, 235);
            Sub = Color.FromArgb(176, 179, 184);
            Line = Color.FromArgb(58, 59, 60);
            Track = Color.FromArgb(58, 59, 60);
            Disabled = Color.FromArgb(138, 141, 145);
            DialogBg = Color.FromArgb(36, 37, 38);
            Footer = Color.FromArgb(36, 37, 38);
            Field = Color.FromArgb(58, 59, 60);
            FieldHover = Color.FromArgb(78, 79, 80);
        }
        else
        {
            Surface = Color.FromArgb(255, 255, 255);
            Hover = Color.FromArgb(228, 230, 235);
            Text = Color.FromArgb(5, 5, 5);
            Sub = Color.FromArgb(101, 103, 107);
            Line = Color.FromArgb(228, 230, 235);
            Track = Color.FromArgb(228, 230, 235);
            Disabled = Color.FromArgb(138, 141, 145);
            DialogBg = Color.FromArgb(255, 255, 255);
            Footer = Color.FromArgb(255, 255, 255);
            Field = Color.FromArgb(228, 230, 235);
            FieldHover = Color.FromArgb(216, 218, 221);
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

    // Same as Round but with fractional coordinates, so pills and circles stay centred at any scaling.
    public static GraphicsPath RoundF(RectangleF r, float radius)
    {
        float d = Math.Max(1f, Math.Min(radius * 2f, Math.Min(r.Width, r.Height)));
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

    // Thin outline around a borderless window (Windows 11).
    public static void Outline(IntPtr handle)
    {
        try { int c = Line.R | (Line.G << 8) | (Line.B << 16); DwmSetWindowAttribute(handle, 34, ref c, 4); } catch { }
    }

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    // Lets a window without a title bar be moved by dragging this control.
    public static void Draggable(Control grip, Form f)
    {
        grip.MouseDown += delegate (object s, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(f.Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
        };
    }

    public static PillButton Pill(string text, int w, int h, Color back, Color hover, Color fore)
    {
        return Pill(text, w, h, back, hover, fore, DialogBg);
    }

    // under: the colour behind the button, so the rounded corners blend in.
    public static PillButton Pill(string text, int w, int h, Color back, Color hover, Color fore, Color under)
    {
        PillButton b = new PillButton(back, hover, fore, under);
        b.Text = text;
        b.Font = FButton;
        b.Size = new Size(w, h);
        return b;
    }

    public static PillButton CloseButton(Form f, Color back)
    {
        PillButton x = Pill(HasGlyphs ? "\uE711" : "x", S(30), S(30), back, Hover, Sub, back);
        if (HasGlyphs) x.Font = FGlyph;
        x.AccessibleName = "Close";
        x.TabStop = false;
        x.Click += delegate { f.Close(); };
        return x;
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
        int column = -1;
        foreach (ToolStripItem it in e.ToolStrip.Items) if (it is ModernMenuItem) { column = it.Bounds.X + UiTheme.S(20); break; }
        foreach (ToolStripItem it in e.ToolStrip.Items)
        {
            HeaderItem h = it as HeaderItem;
            if (h == null || !h.LogoOutside || column < 0) continue;
            int d = UiTheme.S(28);
            SmoothingMode old = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            HeaderItem.DrawLogo(e.Graphics, new Rectangle(column - d / 2, h.Bounds.Y + (h.Height - d) / 2, d, d), h.Dot);
            e.Graphics.SmoothingMode = old;
        }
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
            using (GraphicsPath gp = UiTheme.Round(r, UiTheme.S(9)))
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
// The light-hearted wording of the support item in the right-click menu. One line is picked each time the menu opens (never twice
// in a row). Keep every line short (28 characters at most) so the menu does not get wider, and keep them friendly: no guilt, no
// made-up hardship, no brand names. The item still opens the same page and its tooltip says so.
static class SupportLines
{
    static readonly Random Dice = new Random();
    static int last = -1;
    static readonly string[] All = new string[] {
        "Buy me a coffee",
        "Fuel the developer",
        "Caffeinate the coder",
        "Bribe me with espresso",
        "Espresso some love",
        "Turn caffeine into code",
        "One latte, zero bugs",
        "Bugs run on coffee",
        "Coffee in, features out",
        "Decaf? Not on my watch",
        "Brew me a feature",
        "Latte love for this app",
        "Mug refill, please",
        "Tea works too, honestly",
        "Chai-p thrills, big thanks",
        "Beans for the bean counter",
        "Make my mug less empty",
        "A cappuccino, a little joy",
        "Sponsor my morning cup",
        "I run on beans and hope",
        "Half-caf, full heart",
        "Be the cream to my coffee",
        "Roast me some support",
        "Grounds for a thank-you",
        "Feed me a bread",
        "Toast to this tool",
        "A bagel for a kind soul",
        "Slice of pizza, slice of joy",
        "Carbs for the creator",
        "Fund my snack drawer",
        "Noodles power this app",
        "A tortilla for the cause",
        "Pay me in pancakes",
        "A samosa for my soul",
        "Dumplings equal happiness",
        "A cookie? Count me in",
        "Sponsor my second breakfast",
        "I'm a simple dev: snacks",
        "Butter me up a little",
        "Bread winner wanted",
        "Chips and good vibes",
        "Waffle you consider it?",
        "Sprinkle some support on me",
        "Donut leave me hungry",
        "Pie on my plate, please",
        "Share a slice of your day",
        "Ramen, ramen, tip-top",
        "Overclock my motivation",
        "Give my VRAM a hug",
        "Cool my fan with kindness",
        "Boost my clock speed",
        "Thermal paste for my soul",
        "Plug in some support",
        "Hot-swap my bad mood",
        "Safely eject my hunger",
        "Eject boredom, insert tip",
        "Ping me a thank-you",
        "Cache some love here",
        "Safely remove a few coins",
        "A bolt of generosity",
        "Upgrade my snack VRAM",
        "Teraflops of thanks",
        "Buffer some kindness",
        "No lag, just love",
        "Render me a smile",
        "Compile some gratitude",
        "Debug my empty mug",
        "Ctrl+C, Ctrl+V a tip",
        "Press any key to tip",
        "Reboot my motivation",
        "Patch my snack supply",
        "Update: dev needs snacks",
        "Error 404: coffee not found",
        "Warning: snacks running low",
        "Memory full of snack ideas",
        "Tip jar, but digital",
        "Spare change? Spare joy",
        "Not required. Much loved",
        "Your good deed of the day",
        "A tiny tip, a giant grin",
        "Make a dev blush today",
        "App: free. Snacks: not",
        "Be someone's hero. Mine",
        "Your kindness, my fuel",
        "Support small, feel big",
        "Small app, big dreams",
        "I blush easily. Tip me",
        "Smile and send snacks",
        "Brighten my day, tap here",
        "A coin for the dev",
        "Love the app? Show it",
        "Like the app? Feed the dev",
        "Treat the maker",
        "Be my favorite human",
        "Make my day, and lunch",
        "Do it for the vibes",
        "Good karma, low price",
        "Instant karma, no shipping",
        "Sponsor a happy dev",
        "Happy dev, happy tool",
        "Tiny tips grow big apps",
        "Plant a tip, grow a feature",
        "Water the dev, please",
        "Vote with your snacks",
        "Thank-you tokens accepted",
        "Applause is nice. Snacks too",
        "Say thanks in snack form",
        "Your tip, my tiny parade",
        "Gratitude, now in cash",
        "High-five, wallet edition",
        "Virtual hug, real snack",
        "Hugs are free, snacks aren't",
        "Brew-tiful of you",
        "You're the best, a-mug-ing",
        "Don't be a bean counter",
        "A cup-ful of kindness",
        "Give me a byte to eat",
        "Tip-top app, tip-top you",
        "Dough-nate today",
        "Fund-amentals: snacks",
        "Tip of the day: tip me",
        "Pun-ish me with a tip",
        "Do-nut ignore this button",
        "I won't beg. I will pun",
        "Moo-ve over, boring buttons",
        "Chai once, chai twice",
        "Mocha my day",
        "Matcha made in heaven",
        "Latte be friends",
        "Soy sorry to ask",
        "You're my cup of tea",
        "Boba for the builder",
        "Pay me in dumplings",
        "Tacos fix everything",
        "An empanada for the dev",
        "A pad thai for the dev",
        "Sushi? Don't mind if I do",
        "Biryani solves bugs",
        "Curry up and tip",
        "Baklava, baklava, baklava",
        "Pierogi for the programmer",
        "Gelato fixes everything",
        "A fika for the dev",
        "A chai break for the maker",
        "Pho real, thank you",
        "Ramen budget needs love",
        "Tapas for the dev",
        "Churros are a love language",
        "A pastel de nata, por favor",
        "Bao-ly good support",
        "Pizza is a love language",
        "An arepa for the dev",
        "A stroopwafel for effort",
        "Poutine in a good word",
        "A pretzel for the cause",
        "Monday needs your help",
        "Make it a good Monday",
        "Weekend snack fund",
        "Adulting is expensive",
        "Snacks cost more than code",
        "Procrastinate by tipping",
        "Nap fund. Nap fund. Nap fund",
        "Your tip, my tiny victory",
        "Tip like nobody's watching",
        "Tip like it's payday",
        "Boost your karma by one",
        "Leveling up my snack game",
        "Achievement unlocked: tipper",
        "Side quest: feed the dev",
        "Loot drop: one tip, please",
        "Spawn a snack, hero",
        "Press F to fund",
        "Insert coin to continue",
        "Extra life: one snack",
        "Health potion: one coffee",
        "Respawn my motivation",
        "Level up my lunch",
        "Save point: snacks here",
        "Co-op mode: you and me",
        "Be player two",
        "Mana refill, please",
        "Critical hit of kindness",
        "Roll for generosity",
        "New high score: your tip",
        "Unlock the secret snack",
        "Skip the cutscene, tip",
        "Free app, priceless you",
        "Tip me, I'm shy",
        "Kindness has no cooldown",
        "Cheer up a dev",
        "Warm fuzzy feelings, inside",
        "Feel good in two taps",
        "Two taps, one happy dev",
        "Be the plot twist",
        "Add a smile to my day",
        "A thank-you goes far",
        "Say it with snacks",
        "Send snacks, get smiles",
        "Snack diplomacy works",
        "Join the snack alliance",
        "Befriend a developer",
        "Make a maker's day",
        "Cheers from the tray icon",
        "Your eGPU says thanks",
        "Your eGPU says please",
        "Even my fan is smiling",
        "Keep the dev in good spirits",
        "A bigger smile than 4K",
        "Frames per smile: infinite",
        "Zero lag between us",
        "Low latency to my heart",
        "Wired for kindness",
        "Streaming gratitude, please",
        "Download some goodwill",
        "Backup my good mood",
        "Sync my snack levels",
        "Defrag my hunger"
    };

    public static string Next()
    {
        try
        {
            int i = Dice.Next(All.Length);
            if (i == last) i = (i + 1) % All.Length;
            last = i;
            return All[i];
        }
        catch { return "Buy me a coffee"; }
    }
}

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
    public bool LogoOutside;    // the renderer draws the logo in the menu's icon column
    public Action Repaint;      // set when the row is drawn by ReadingsPanel instead of a menu
    public int PreferredHeight { get { return UiTheme.S(54); } }

    public string Sub
    {
        get { return sub; }
        set { value = value ?? ""; if (value != sub) { sub = value; Invalidate(); if (Repaint != null) Repaint(); } }
    }

    public Color Dot
    {
        get { return dot; }
        set { if (value != dot) { dot = value; Invalidate(); if (Owner != null) Owner.Invalidate(); if (Repaint != null) Repaint(); } }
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

    // One status dot with a soft ring around it. Drawn from simple shapes, so it scales cleanly.
    public static void DrawLogo(Graphics g, Rectangle logo, Color dot)
    {
        SmoothingMode oldMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float d = logo.Width, core = d * 0.46f, ring = d * 0.80f;
        float cx = logo.X + d / 2f, cy = logo.Y + logo.Height / 2f;
        using (SolidBrush b = new SolidBrush(Color.FromArgb(UiTheme.Dark ? 64 : 52, dot)))
            g.FillEllipse(b, cx - ring / 2f, cy - ring / 2f, ring, ring);
        using (SolidBrush b = new SolidBrush(dot))
            g.FillEllipse(b, cx - core / 2f, cy - core / 2f, core, core);
        g.SmoothingMode = oldMode;
    }

    void PaintHeader(PaintEventArgs e) { PaintTo(e.Graphics, Width, Height, 0); }

    // Draws the row w pixels wide and h high with its top edge at oy (so ReadingsPanel can stack rows without a transform).
    public void PaintTo(Graphics g, int w, int h, int oy)
    {
        int pad = UiTheme.S(12), dotD = UiTheme.S(32);
        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (!LogoOutside) DrawLogo(g, new Rectangle(pad, oy + (h - dotD) / 2, dotD, dotD), dot);
        g.SmoothingMode = old;

        int tx = LogoOutside ? 0 : pad + dotD + UiTheme.S(10), tw = Math.Max(10, w - tx - pad);
        TextFormatFlags f = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        int th = UiTheme.FTitle.Height, sh = UiTheme.FSub.Height;
        if (sub.Length == 0)
        {
            TextRenderer.DrawText(g, Text, UiTheme.FTitle, new Rectangle(tx, oy + (h - th) / 2, tw, th), UiTheme.Text, f);
        }
        else
        {
            int top = (h - (th + sh + UiTheme.S(1))) / 2;
            TextRenderer.DrawText(g, Text, UiTheme.FTitle, new Rectangle(tx, oy + top, tw, th), UiTheme.Text, f);
            TextRenderer.DrawText(g, sub, UiTheme.FSub, new Rectangle(tx, oy + top + th + UiTheme.S(1), tw, sh), UiTheme.Sub, f);
        }
        if (Rule)
        {
            using (Pen p = new Pen(UiTheme.Line)) g.DrawLine(p, UiTheme.S(14), oy + h - 1, w - UiTheme.S(14), oy + h - 1);
        }
    }
}

// A panel that paints without flicker (the Settings and About pages scroll on a screen that is too small).
class SmoothPanel : Panel
{
    public SmoothPanel() { DoubleBuffered = true; ResizeRedraw = true; }
}

// One reading in the left-click panel: label on the left, value on the right, and an optional thin bar underneath.
class StatItem : ToolStripItem
{
    readonly bool hasBar;
    string label = "", value = "";
    float frac = -1f;
    Color barColor = UiTheme.Accent;

    public int Tail;      // extra room under the row (used by the last one, so it does not touch the panel's edge)
    public Action Repaint;      // set when the row is drawn by ReadingsPanel instead of a menu
    public int PreferredHeight { get { return UiTheme.S(hasBar ? 44 : 32) + UiTheme.S(Tail); } }

    public StatItem(bool bar) { hasBar = bar; }

    public override bool CanSelect { get { return false; } }

    public override Size GetPreferredSize(Size constrainingSize)
    {
        return new Size(UiTheme.S(256), UiTheme.S(hasBar ? 44 : 32) + UiTheme.S(Tail));
    }

    // frac: 0..1 draws the bar, below 0 draws none. Repaints only when something changed.
    public void Set(string newLabel, string newValue, float newFrac, Color newColor)
    {
        if (newFrac > 1f) newFrac = 1f;
        if (newLabel == label && newValue == value && newFrac == frac && newColor == barColor) return;
        label = newLabel; value = newValue; frac = newFrac; barColor = newColor;
        Invalidate();
        if (Repaint != null) Repaint();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        try { PaintStat(e); }
        catch (Exception ex) { UiTheme.PaintFailed("stat row", ex); }
    }

    void PaintStat(PaintEventArgs e) { PaintTo(e.Graphics, Width, Height, 0); }

    // Draws the row w pixels wide with its top edge at oy. Everything is measured from the row's own width, so the space
    // left and right of the text and the bar is always the same.
    public void PaintTo(Graphics g, int w, int fullH, int oy)
    {
        int h = fullH - UiTheme.S(Tail), pad = UiTheme.S(14);
        bool bar = hasBar;
        int rowY = oy + (bar ? UiTheme.S(6) : 0), rowH = bar ? UiTheme.S(20) : h;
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
            Rectangle track = new Rectangle(pad, oy + h - UiTheme.S(12), w - 2 * pad, UiTheme.S(4));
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

// The left-click readings panel. It is one control that draws all its rows itself, at one fixed width, and the pop-up is
// exactly as wide as this control plus its equal padding, so the space left and right is the same at every scaling.
class ReadingsPanel : Control
{
    readonly HeaderItem head;
    readonly StatItem[] rows;
    bool showRows = true;

    public ReadingsPanel(HeaderItem head, StatItem[] rows)
    {
        this.head = head;
        this.rows = rows;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
        Action again = delegate { if (IsHandleCreated) Invalidate(); };
        head.Repaint = again;
        head.TextChanged += delegate { again(); };
        foreach (StatItem r in rows) r.Repaint = again;
        Size = GetPreferredSize(Size.Empty);
    }

    public void ShowRows(bool on)
    {
        if (on == showRows) return;
        showRows = on;
        Relayout();
    }

    public override Size GetPreferredSize(Size constrainingSize)
    {
        int h = head.PreferredHeight;
        if (showRows) foreach (StatItem r in rows) h += r.PreferredHeight;
        return new Size(UiTheme.S(256), h);
    }

    // The size is decided only here (GetPreferredSize). Whoever sets Width or Height (the pop-up's layout, a stretch, a leftover
    // default size) gets the panel's own size back, so the rows can never be squeezed into a few pixels.
    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        if (head != null && rows != null)
        {
            Size want = GetPreferredSize(Size.Empty);
            width = want.Width;
            height = want.Height;
        }
        base.SetBoundsCore(x, y, width, height, specified);
    }

    // Called when the scaling or the rows change; the pop-up around it follows.
    public void Relayout()
    {
        Size want = GetPreferredSize(Size.Empty);
        if (Size != want) Size = want;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        try
        {
            Graphics g = e.Graphics;
            g.Clear(UiTheme.Surface);
            int y = 0, hh = head.PreferredHeight;
            head.PaintTo(g, Width, hh, y);
            y += hh;
            if (!showRows) return;
            foreach (StatItem r in rows)
            {
                int rh = r.PreferredHeight;
                r.PaintTo(g, Width, rh, y);
                y += rh;
            }
        }
        catch (Exception ex) { UiTheme.PaintFailed("readings panel", ex); }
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
        UiTheme.FitScreen();
        UiTheme.Refresh();
        Text = title;
        Font = UiTheme.FBody;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = UiTheme.DialogBg;
        ForeColor = UiTheme.Text;
        Screen home = Screen.FromPoint(Cursor.Position);
        HandleCreated += delegate { UiTheme.Polish(Handle, false); UiTheme.Outline(Handle); };
        Shown += delegate { UiTheme.CenterOn(this, home); Activate(); };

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

        int headH = TextFit.Height(heading, UiTheme.FHead, cw - UiTheme.S(32)) + UiTheme.S(4);
        int bodyH = TextFit.Height(body, UiTheme.FBody, cw) + UiTheme.S(6);
        int footerH = UiTheme.S(64);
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
        head.SetBounds(pad, y, cw - UiTheme.S(32), headH);
        Controls.Add(head);
        UiTheme.Draggable(head, this);
        UiTheme.Draggable(this, this);
        Button closeX = UiTheme.CloseButton(this, UiTheme.DialogBg);
        closeX.Location = new Point(clientW - UiTheme.S(42), UiTheme.S(14));
        Controls.Add(closeX);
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
        y += bodyH + UiTheme.S(20);

        Panel footer = new Panel();
        footer.BackColor = UiTheme.Footer;
        footer.SetBounds(0, y, clientW, footerH);
        Controls.Add(footer);

        Button[] made = new Button[buttons.Length];
        int x = clientW - pad;
        for (int i = buttons.Length - 1; i >= 0; i--)
        {
            x -= bw[i];
            int index = i;
            bool red = danger && i == 0, accent = !danger && i == primary;
            PillButton b = red ? UiTheme.Pill(buttons[i], bw[i], btnH, UiTheme.Bad, UiTheme.BadHover, Color.White, UiTheme.Footer)
                : (accent ? UiTheme.Pill(buttons[i], bw[i], btnH, UiTheme.Accent, UiTheme.AccentHover, Color.White, UiTheme.Footer)
                : UiTheme.Pill(buttons[i], bw[i], btnH, UiTheme.Field, UiTheme.FieldHover, UiTheme.Text, UiTheme.Footer));
            b.Location = new Point(x, (footerH - btnH) / 2);
            b.Click += delegate { Picked = index; Close(); };
            footer.Controls.Add(b);
            made[i] = b;
            x -= gap;
        }
        if (def >= 0 && def < made.Length) { AcceptButton = made[def]; ActiveControl = made[def]; }
        if (cancel >= 0 && cancel < made.Length) CancelButton = made[cancel];
        ClientSize = new Size(clientW, y + footerH);
        UiTheme.CenterOn(this, home);
    }

    protected override void WndProc(ref Message m)
    {
        if (UiTheme.KeepCentered(this, ref m)) return;
        base.WndProc(ref m);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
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
            "It is a free tool for advanced driver settings, made by someone else. eGPU Status can download it for you and put it in its own folder.\n\n"
            + "Stable is the safe choice. Pre-release is newer but may still have bugs.\n\n"
            + "Only continue if you trust the project.",
            new string[] { "Stable", "Pre-release", "Open download page", "Cancel" },
            preferPreRelease ? 1 : 0, 3, 3, false) { }
}

// The About page: a short intro and a few titled paragraphs in a card, with the project link in the footer.
// Picked = 0 for "Project page", 1 or -1 for Close.
static class TextFit
{
    // Height of a wrapped text, measured by a label itself so it always matches what the label draws.
    public static int Height(string text, Font font, int width)
    {
        using (Label l = new Label())
        {
            l.AutoSize = false;
            l.UseMnemonic = false;
            l.Font = font;
            l.Text = text;
            return Math.Max(font.Height, l.GetPreferredSize(new Size(width, 0)).Height);
        }
    }
}

class AboutForm : Form
{
    public int Picked = -1;

    public AboutForm(string title, string version, string intro, string[] heads, string[] texts)
    {
        UiTheme.FitScreen();
        UiTheme.Refresh();
        Color card = UiTheme.Dark ? Color.FromArgb(48, 49, 51) : Color.FromArgb(244, 245, 247);
        Text = "About " + title;
        Font = UiTheme.FBody;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = UiTheme.DialogBg;
        ForeColor = UiTheme.Text;
        Screen home = Screen.FromPoint(Cursor.Position);
        HandleCreated += delegate { UiTheme.Polish(Handle, false); UiTheme.Outline(Handle); };
        Shown += delegate { UiTheme.CenterOn(this, home); Activate(); };

        int w = UiTheme.S(480), pad = UiTheme.S(20), inset = UiTheme.S(14), gap = UiTheme.S(3), vpad = UiTheme.S(12);
        int cardW = w - 2 * pad, textW = cardW - 2 * inset, footerH = UiTheme.S(64);

        Label t = Line(title, UiTheme.FHead, UiTheme.Text, UiTheme.DialogBg, pad, UiTheme.S(16), w - 2 * pad - UiTheme.S(40));
        Label v = Line(version, UiTheme.FSub, UiTheme.Sub, UiTheme.DialogBg, pad, t.Bottom + UiTheme.S(1), w - 2 * pad - UiTheme.S(40));
        Controls.Add(t);
        Controls.Add(v);
        UiTheme.Draggable(t, this);
        UiTheme.Draggable(v, this);
        UiTheme.Draggable(this, this);
        Button x = UiTheme.CloseButton(this, UiTheme.DialogBg);
        x.Location = new Point(w - UiTheme.S(42), UiTheme.S(14));
        Controls.Add(x);

        int top = v.Bottom + UiTheme.S(14);
        int introH = TextFit.Height(intro, UiTheme.FBody, w - 2 * pad) + UiTheme.S(4);
        Label lead = new Label();
        lead.AutoSize = false;
        lead.UseMnemonic = false;
        lead.Font = UiTheme.FBody;
        lead.ForeColor = UiTheme.Text;
        lead.BackColor = UiTheme.DialogBg;
        lead.Text = intro;
        lead.SetBounds(pad, top, w - 2 * pad, introH);
        Controls.Add(lead);
        top = lead.Bottom + UiTheme.S(12);

        // the card: each paragraph is a small bold title over its text, with a thin line between paragraphs
        Panel body = new SmoothPanel();
        body.BackColor = UiTheme.DialogBg;
        List<Rectangle> rules = new List<Rectangle>();
        int y = vpad / 2;
        int cardTop = y;
        for (int i = 0; i < heads.Length; i++)
        {
            if (i > 0) rules.Add(new Rectangle(pad + inset, y, textW, 1));
            y += vpad;
            int hh = UiTheme.FValue.Height + UiTheme.S(1);
            int bh = TextFit.Height(texts[i], UiTheme.FBody, textW) + UiTheme.S(2);
            Label hl = Line(heads[i], UiTheme.FValue, UiTheme.Text, card, pad + inset, y, textW);
            Label tl = new Label();
            tl.AutoSize = false;
            tl.UseMnemonic = false;
            tl.Font = UiTheme.FBody;
            tl.ForeColor = UiTheme.Sub;
            tl.BackColor = card;
            tl.Text = texts[i];
            tl.SetBounds(pad + inset, y + hh + gap, textW, bh);
            body.Controls.Add(hl);
            body.Controls.Add(tl);
            y += hh + gap + bh + vpad;
        }
        Rectangle cardBox = new Rectangle(pad, cardTop, cardW, y - cardTop);
        int contentH = y + vpad / 2;
        body.Paint += delegate (object s, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TranslateTransform(body.AutoScrollPosition.X, body.AutoScrollPosition.Y);
            using (GraphicsPath p = UiTheme.Round(cardBox, UiTheme.S(10)))
            using (SolidBrush b = new SolidBrush(card))
                e.Graphics.FillPath(b, p);
            Color rule = UiTheme.Dark ? Color.FromArgb(62, 63, 66) : Color.FromArgb(230, 232, 236);
            using (SolidBrush rb = new SolidBrush(rule))
                foreach (Rectangle r in rules) e.Graphics.FillRectangle(rb, r);
        };

        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        int bodyH = Math.Min(contentH, area.Height - top - footerH - UiTheme.S(24));
        body.SetBounds(0, top, w, bodyH);
        if (bodyH < contentH) { body.AutoScrollMinSize = new Size(0, contentH); body.Scroll += delegate { body.Invalidate(); }; }
        Controls.Add(body);

        Panel footer = new Panel();
        footer.BackColor = UiTheme.Footer;
        footer.SetBounds(0, top + bodyH, w, footerH);
        Controls.Add(footer);
        int bh2 = UiTheme.S(32);
        int closeW = UiTheme.S(88), linkW = Math.Max(UiTheme.S(110), TextRenderer.MeasureText("Project page", UiTheme.FButton) .Width + UiTheme.S(32));
        PillButton close = UiTheme.Pill("Close", closeW, bh2, UiTheme.Field, UiTheme.FieldHover, UiTheme.Text, UiTheme.Footer);
        PillButton link = UiTheme.Pill("Project page", linkW, bh2, UiTheme.Accent, UiTheme.AccentHover, Color.White, UiTheme.Footer);
        close.Location = new Point(w - pad - closeW, (footerH - bh2) / 2);
        link.Location = new Point(close.Left - UiTheme.S(8) - linkW, (footerH - bh2) / 2);
        close.Click += delegate { Picked = 1; Close(); };
        link.Click += delegate { Picked = 0; Close(); };
        footer.Controls.Add(close);
        footer.Controls.Add(link);
        AcceptButton = close;
        CancelButton = close;
        ActiveControl = close;
        ClientSize = new Size(w, top + bodyH + footerH);
        UiTheme.CenterOn(this, home);
    }

    protected override void WndProc(ref Message m)
    {
        if (UiTheme.KeepCentered(this, ref m)) return;
        base.WndProc(ref m);
    }

    static Label Line(string text, Font font, Color fore, Color back, int x, int top, int w)
    {
        Label l = new Label();
        l.AutoSize = false;
        l.UseMnemonic = false;
        l.AutoEllipsis = true;
        l.Font = font;
        l.ForeColor = fore;
        l.BackColor = back;
        l.Text = text;
        l.SetBounds(x, top, w, font.Height + UiTheme.S(1));
        return l;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}

// The thank-you pop-up shown when the support item is clicked, and the hover text on that item. Like SupportLines it only picks
// a string and never repeats one twice in a row. Every thank-you thanks the person for the click, not for a payment, and the body
// always says plainly that ko-fi.com is opening and that giving is optional. Hover lines are picked when the menu opens and always
// end with the plain note, so the tooltip stays honest. Source text stays ASCII: emoji are written as \u escapes.
static class SupportThanks
{
    static readonly Random Dice = new Random();
    static int lastHead = -1, lastBody = -1, lastTip = -1;

    static readonly string[] Heads = new string[] {
        "You clicked it! Legend!",
        "Oh my gosh, you clicked!",
        "Stop it, you're too kind!",
        "Be still, my beating heart!",
        "A click! A glorious click!",
        "You just made my day!",
        "Best click of the week!",
        "I'm doing a happy dance!",
        "You are officially awesome!",
        "My heart just did a backflip!",
        "Look at you being wonderful!",
        "Thank you, thank you, thank you!",
        "You click like a champion!",
        "This calls for confetti!",
        "Cue the confetti cannon!",
        "You have excellent taste!",
        "The dev is blushing right now",
        "I may have teared up a little",
        "Someone call the party planner!",
        "That click had style!",
        "You're a certified good human",
        "Gold star for you!",
        "Hall of fame click!",
        "You make tiny apps feel big",
        "Applause, applause, applause!",
        "You, sir or madam, rock!",
        "High five through the screen!",
        "Virtual hug incoming!",
        "You are a ray of sunshine!",
        "Kindness detected. Wow!",
        "Warm fuzzies delivered!",
        "You're the plot twist I needed",
        "Achievement unlocked: Kind soul",
        "Level up! You're a good egg",
        "Player two has entered!",
        "Bonus points for you!",
        "New high score in kindness!",
        "Side quest complete: be nice",
        "Critical hit of kindness!",
        "You found the secret button!",
        "Easter egg: you're lovely",
        "Insert hug to continue",
        "Loading gratitude... 100%",
        "Gratitude buffer: full",
        "Thank-you compiled, no errors",
        "Zero bugs, one big thanks",
        "Ping received. Heart pinged back",
        "Hot-swapped straight into my heart",
        "Safely ejecting... joy overflow",
        "Thermals up, hearts warm",
        "My fans are spinning for you",
        "Clock speed: boosted by you",
        "VRAM full of good vibes",
        "Framerate of joy: unlimited",
        "No lag in my thanks",
        "Rendering a giant smile",
        "Ray tracing a thank-you",
        "Cache hit: you're awesome",
        "Download complete: happiness",
        "Update installed: more joy",
        "Connection stable. Love strong",
        "You plugged into my heart",
        "External GPU, internal joy",
        "Hot plug, hotter gratitude",
        "Overclocked with happiness",
        "Fan RPM: pure excitement",
        "Bandwidth of thanks: maximum",
        "That click had great latency",
        "Kernel panic... from joy",
        "Stack overflow of thank-yous",
        "Syntax error: too much love",
        "Merge conflict? None. Just love",
        "Ship it! Ship the thanks!",
        "Commit message: you rock",
        "Pushed to main: my gratitude",
        "Deployed: one grateful dev",
        "Tests passed. You're awesome",
        "Build succeeded. Heart too",
        "All green. All thankful",
        "Warm toast, served fresh!",
        "This toast is for you!",
        "Toast to your kindness!",
        "Buttery thanks, fresh toast",
        "You're the jam to my toast",
        "Fresh out of the oven: thanks",
        "Thanks, you absolute legend",
        "Cheers, mate!",
        "Cheers, my friend!",
        "Bravo! Encore!",
        "Muchas gracias, amigo!",
        "Merci beaucoup!",
        "Danke sch\u00F6n!",
        "Grazie mille!",
        "Arigato gozaimasu!",
        "Obrigado, friend!",
        "Salamat po!",
        "Dank je wel!",
        "Tack s\u00E5 mycket!",
        "Dzi\u0119kuj\u0119 bardzo!",
        "Terima kasih!",
        "Shukran, shukran!",
        "Gracias, compadre!",
        "Xi\u00E8xie, friend!",
        "Kamsahamnida!",
        "Dhanyavaad, friend!",
        "Takk, takk, takk!",
        "Mahalo, friend!",
        "Cheers, you absolute star!",
        "Top-notch human spotted",
        "Rare kind soul detected",
        "A wild kind person appeared!",
        "Not all heroes wear capes",
        "Capes optional, you're a hero",
        "You've got main-character energy",
        "Okay, show-off, so generous!",
        "You make small projects glow",
        "Indie dev joy, unlocked by you",
        "One small click for you",
        "One giant leap for my morale",
        "Houston, we have a smile",
        "Mission accomplished: thanks",
        "You're out of this world",
        "Stellar choice, friend",
        "You sparkle brighter than RGB",
        "More colourful than RGB lights",
        "You just lit up my RGB",
        "My RGB turned heart-shaped",
        "Your click is pure gold",
        "Click of the century!",
        "That was smooth, thank you",
        "Smooth like butter. Thanks!",
        "Sweet as pie, you are",
        "Pancakes would be proud",
        "My snack drawer salutes you",
        "My mug salutes you",
        "Coffee fairy approves",
        "Tea fairy approves too",
        "Cookie-level kindness",
        "You're the sprinkles on my donut",
        "You're the cherry on top",
        "Extra cheese for you!",
        "Taco-lly awesome of you!",
        "You're one in a melon!",
        "Olive you very much!",
        "You're berry nice!",
        "Thanks a latte!",
        "Thanks a bunch, bunch of thanks",
        "Thanks a million, really",
        "Thanks a ton, friend",
        "Thanks for stopping by!",
        "Thanks for being you!",
        "Thanks for the lovely click",
        "Thanks for caring about tiny apps",
        "Thanks for being kind",
        "Thanks, truly and deeply",
        "Wow, just wow. Thank you!",
        "Whoa! A real person clicked!",
        "It's not a drill: thanks!",
        "Breaking news: you're great",
        "Alert: awesomeness detected",
        "Weather report: sunny with you",
        "Forecast: 100% chance of thanks",
        "Today's forecast: gratitude",
        "Plot twist: you're amazing",
        "Spoiler: you're the best",
        "Fun fact: you're awesome",
        "Fun fact: you made me smile",
        "Roses are red, you're kind, thanks!",
        "Violets are blue, thanks to you",
        "Knock knock. Who's there? Joy!",
        "Why so kind? We love it",
        "Do you bake? You're a keeper",
        "Did someone say kindness?",
        "Is that a halo I see?",
        "Hold on, wiping a happy tear",
        "Sniff... onions? No, just joy",
        "Happy dance mode: engaged",
        "Victory lap, coming right up",
        "Moonwalking across my desk",
        "Doing cartwheels (virtually)",
        "Pinky promise: I'll keep improving",
        "I'll keep polishing this app",
        "More updates, thanks to you",
        "Fuel for the next feature",
        "Features powered by kindness",
        "Your kindness is my update",
        "Great things start with a click",
        "Little clicks, big hearts",
        "Tiny click, huge smile",
        "Small act, big warm feeling",
        "Gentle high five, from afar",
        "Fist bump, digital edition",
        "Squeezing you in a pixel hug",
        "A bear hug in 4K",
        "Sending good vibes your way",
        "Good vibes: sent and received",
        "May your frame rates stay high",
        "May your fans stay quiet",
        "May your drivers never crash",
        "May all your games run smooth",
        "Go game on, you wonderful human",
    };

    static readonly string[] Bodies = new string[] {
        "Opening ko-fi.com in your browser. Giving is optional, the smile is free.",
        "Your browser is opening ko-fi.com. A kind thought counts just as much.",
        "Taking you to ko-fi.com now. No pressure, only appreciation.",
        "ko-fi.com is opening. Whatever you decide, thanks for stopping by.",
        "Heading to ko-fi.com in your browser. Thanks for caring about small apps.",
        "Opening ko-fi.com. Totally optional, and totally appreciated.",
        "One click, one page: ko-fi.com is loading in your browser.",
        "ko-fi.com is on its way. Enjoy the app, that already makes me happy.",
        "Your browser is loading ko-fi.com. Thank you for the kindness.",
        "Opening the tip jar at ko-fi.com. Looking is free, too.",
        "Sending you to ko-fi.com. Thanks for making a small project feel seen.",
        "ko-fi.com coming up. Using the app is already a great way to say hi.",
        "Opening ko-fi.com. Every bit of support, big or small, is wonderful.",
        "Your browser is opening ko-fi.com. Thanks for being here.",
        "Loading ko-fi.com. Even just the click made my day.",
        "Heading to ko-fi.com. Support is a gift, never a duty.",
        "ko-fi.com is opening now. Thanks for giving this app a thought.",
        "Opening ko-fi.com in your browser. You are the best part of this project.",
        "Taking you to ko-fi.com. Thank you for being so kind.",
        "ko-fi.com is opening. Hope your eGPU treats you well today.",
        "Opening ko-fi.com. Thanks for supporting independent tools.",
        "Loading ko-fi.com in your browser. Thanks for the good vibes.",
        "Your page at ko-fi.com is opening. Thank you, really.",
        "ko-fi.com coming right up. Thanks for being awesome.",
    };

    static readonly string[] Tips = new string[] {
        "Psst. This button is 100% bug-free and 0% evil",
        "Click me. I dare you. I double dare you",
        "Pressing this may cause spontaneous happiness",
        "Side effects: smiling, warm fuzzies, one very happy dev",
        "This button has never bitten anyone. Probably",
        "Free to hover, priceless to click",
        "The dev's snack drawer is judging this tooltip",
        "No pressure, but this button looks lonely",
        "A tiny click for you, a giant leap for my snacks",
        "Your click powers the next update",
        "Warning: contains traces of gratitude",
        "Hover achieved. Click for bonus points",
        "You are one click away from being a legend",
        "Fun fact: developers also run on snacks",
        "Nobody has ever regretted clicking a friendly button",
        "This button is powered by good vibes",
        "Click for a surprise. It is a thank-you",
        "Behind this button: one very grateful human",
        "Make a developer do a happy dance",
        "The button says: pick me, pick me",
        "Totally optional. Totally appreciated",
        "Be the hero this tiny app deserves",
        "Click to unlock the secret thank-you screen",
        "Your future self will thank you for clicking",
        "A click a day keeps the bugs away",
        "Cooler than your GPU on idle",
        "Your eGPU is fed. How about its dev?",
        "Your GPU has VRAM. Your dev has snacks. Fair?",
        "Warning: may cause confetti",
        "Press to receive a heartfelt thank-you",
        "This is the good button. Trust me",
        "One small click, one big smile",
        "Go on, make my day. Make it a good one",
        "I promise nothing explodes. Only gratitude",
        "Hovering is nice. Clicking is nicer",
        "Plot twist: clicking is really fun",
        "Help keep this little app alive and kicking",
        "Even tiny apps need a little love",
        "Free app, optional love",
        "Support indie tools. Be someone's favourite",
        "The dev will remember this. Fondly",
        "Click me and I'll say something nice",
        "Not a trap. Pinky promise",
        "Your click equals one very happy dev",
        "The button is shy. Give it a nudge",
        "A friendly nudge from a friendly tooltip",
        "Hint: this is the fun button",
        "Join the kind-hearted click club",
        "Be a legend. It takes one click",
        "Make a small app's day",
        "Free hugs not included, but thank-yous are",
    };

    static readonly string[] Marks = new string[] {
        "\uD83C\uDF89",
        "\uD83E\uDD73",
        "\uD83E\uDD29",
        "\uD83D\uDE0D",
        "\uD83E\uDD79",
        "\uD83D\uDE4F",
        "\uD83D\uDC96",
        "\u2728",
        "\uD83D\uDE80",
        "\uD83C\uDF8A",
        "\uD83E\uDD17",
        "\uD83D\uDE0E",
        "\uD83C\uDF1F",
        "\uD83D\uDCAB",
        "\uD83D\uDE4C",
        "\uD83D\uDC4F",
        "\uD83D\uDC8C",
        "\uD83E\uDEF6",
        "\uD83E\uDDE1",
        "\uD83C\uDF40",
        "\uD83D\uDD25",
        "\uD83C\uDF88",
        "\uD83C\uDFC6",
        "\uD83C\uDF6A",
        "\u2615",
        "\uD83E\uDD70",
    };

    static string Pick(string[] all, ref int last)
    {
        int i = Dice.Next(all.Length);
        if (i == last) i = (i + 1) % all.Length;
        last = i;
        return all[i];
    }

    // Two different emoji around a thank-you line.
    public static string Head()
    {
        try
        {
            int a = Dice.Next(Marks.Length), b = (a + 1 + Dice.Next(Marks.Length - 1)) % Marks.Length;
            return Marks[a] + " " + Pick(Heads, ref lastHead) + " " + Marks[b];
        }
        catch { return "Thank you!"; }
    }

    public static string Body()
    {
        try { return Pick(Bodies, ref lastBody); }
        catch { return "Opening ko-fi.com in your browser. Giving is optional."; }
    }

    public static string Tip()
    {
        try { return Pick(Tips, ref lastTip) + "  (optional, opens ko-fi.com)"; }
        catch { return "Optional. Opens ko-fi.com in your browser"; }
    }
}

// ---- instant pop-up, drawn by the app itself (Windows queues and delays its own notifications).
// Nothing exists while no pop-up is on screen: one window and one timer, both freed when it closes.
// It never takes focus, so a game or an app keeps the keyboard and controller.
class Toast : Form
{
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);

    static Toast current;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly string head, body;
    readonly ToolTipIcon kind;
    readonly Action action;
    readonly Rectangle closeBox;

    // True while a full-screen exclusive game or presentation mode hides normal windows.
    static bool Covered()
    {
        try { int s; return SHQueryUserNotificationState(out s) == 0 && (s == 3 || s == 4); }
        catch { return false; }
    }

    public static void Close_() { if (current != null) current.Close(); }

    // False = could not be shown; the caller then uses a Windows notification instead.
    public static bool Pop(int ms, string head, string body, ToolTipIcon kind, Action action)
    {
        try
        {
            if (Covered()) return false;
            Close_();
            current = new Toast(ms, head, body, kind, action);
            current.Show();
            return true;
        }
        catch (Exception ex) { UiTheme.PaintFailed("pop-up", ex); return false; }
    }

    Toast(int ms, string head, string body, ToolTipIcon kind, Action action)
    {
        UiTheme.FitScreen();
        UiTheme.Refresh();
        this.head = head; this.body = body; this.kind = kind; this.action = action;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        BackColor = UiTheme.Surface;

        int w = UiTheme.S(360), tw = w - UiTheme.S(96);
        TextFormatFlags wf = TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        int hh = TextRenderer.MeasureText(head, UiTheme.FTitle, new Size(tw, int.MaxValue), wf).Height;
        int bh = TextRenderer.MeasureText(body, UiTheme.FBody, new Size(tw, int.MaxValue), wf).Height;
        int h = Math.Max(UiTheme.S(72), hh + bh + UiTheme.S(30));
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Bounds = new Rectangle(area.Right - w - UiTheme.S(16), area.Bottom - h - UiTheme.S(16), w, h);
        closeBox = new Rectangle(w - UiTheme.S(34), UiTheme.S(8), UiTheme.S(26), UiTheme.S(26));
        if (action != null) Cursor = Cursors.Hand;

        timer.Interval = ms;
        timer.Tick += delegate { Close(); };
        timer.Start();
        HandleCreated += delegate { UiTheme.Polish(Handle, false); };
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008;      // no activate, not in Alt+Tab, on top
            return p;
        }
    }

    protected override void OnMouseEnter(EventArgs e) { timer.Stop(); base.OnMouseEnter(e); }          // stays while you read it
    protected override void OnMouseLeave(EventArgs e) { timer.Start(); base.OnMouseLeave(e); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        Action a = closeBox.Contains(e.Location) || e.Button != MouseButtons.Left ? null : action;
        Close();
        if (a != null) a();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Dispose();
        if (current == this) current = null;
        base.OnFormClosed(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        try
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color tint = kind == ToolTipIcon.Warning ? UiTheme.Warn : (kind == ToolTipIcon.Error ? UiTheme.Bad : UiTheme.Accent);
            Rectangle ic = new Rectangle(UiTheme.S(16), (Height - UiTheme.S(32)) / 2, UiTheme.S(32), UiTheme.S(32));
            using (SolidBrush b = new SolidBrush(Color.FromArgb(48, tint))) g.FillEllipse(b, ic);
            TextFormatFlags mid = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
            if (UiTheme.HasGlyphs)
            {
                TextRenderer.DrawText(g, kind == ToolTipIcon.Info ? "\uE946" : "\uE7BA", UiTheme.FGlyph, ic, tint, mid);
                TextRenderer.DrawText(g, "\uE711", UiTheme.FGlyph, closeBox, UiTheme.Sub, mid);
            }
            else TextRenderer.DrawText(g, "x", UiTheme.FBody, closeBox, UiTheme.Sub, mid);
            int tx = UiTheme.S(60), tw = Width - UiTheme.S(96);
            TextFormatFlags wf = TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            int hh = TextRenderer.MeasureText(head, UiTheme.FTitle, new Size(tw, int.MaxValue), wf).Height;
            int bh = TextRenderer.MeasureText(body, UiTheme.FBody, new Size(tw, int.MaxValue), wf).Height;
            int y = (Height - hh - bh - UiTheme.S(3)) / 2;
            TextRenderer.DrawText(g, head, UiTheme.FTitle, new Rectangle(tx, y, tw, hh), UiTheme.Text, wf);
            TextRenderer.DrawText(g, body, UiTheme.FBody, new Rectangle(tx, y + hh + UiTheme.S(3), tw, bh), UiTheme.Sub, wf);
            using (Pen p = new Pen(UiTheme.Line))
            using (GraphicsPath edge = UiTheme.Round(new Rectangle(0, 0, Width - 1, Height - 1), UiTheme.S(8)))
                g.DrawPath(p, edge);
        }
        catch (Exception ex) { UiTheme.PaintFailed("pop-up", ex); }
    }
}

// A flat pill button painted by the app. Windows' own button drawing adds a border to the default button and a clipped
// region has jagged edges; painting it here gives clean, anti-aliased edges and a hover colour, nothing else.
class PillButton : Button
{
    readonly Color fill, hot, ink, under;
    bool over, down;

    public PillButton(Color fill, Color hot, Color ink, Color under)
    {
        this.fill = fill; this.hot = hot; this.ink = ink; this.under = under;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Default;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(under);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath p = UiTheme.RoundF(new RectangleF(0, 0, Width, Height), Height / 2f))
        using (SolidBrush b = new SolidBrush(over || down ? hot : fill))
            g.FillPath(b, p);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), Enabled ? ink : UiTheme.Disabled,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues)      // only after the keyboard was used
            using (Pen pen = new Pen(Color.FromArgb(150, ink), 1.5f))
            using (GraphicsPath p = UiTheme.RoundF(new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f), (Height - 5f) / 2f))
                g.DrawPath(pen, p);
    }

    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = false; down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
}

// ---- on / off switch and segmented choice, drawn like SimpleLauncher's settings. They only paint when shown or changed. ----
// Both are drawn from their own size with fractional coordinates, so the knob and the choices stay centred at any scaling.
class Toggle : Control
{
    readonly Func<bool> on;

    public Toggle(Func<bool> isOn)
    {
        on = isOn;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        Size = new Size(UiTheme.S(44), UiTheme.S(24));
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.CheckButton;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool isOn = on();
        Color off = UiTheme.Dark ? Color.FromArgb(100, 102, 106) : Color.FromArgb(182, 185, 190);
        using (GraphicsPath p = UiTheme.RoundF(new RectangleF(0, 0, Width, Height), Height / 2f))
        using (SolidBrush b = new SolidBrush(!Enabled ? UiTheme.Disabled : (isOn ? UiTheme.Accent : off)))
            g.FillPath(b, p);
        int m = UiTheme.S(3), d = Height - 2 * m;
        float x = isOn ? Width - m - d : m;
        using (SolidBrush b = new SolidBrush(Enabled ? Color.White : Color.FromArgb(236, 236, 236)))
            g.FillEllipse(b, x, m, d, d);
        if (Focused && ShowFocusCues)
            using (Pen pen = new Pen(UiTheme.Text, 1.5f))
            using (GraphicsPath p = UiTheme.RoundF(new RectangleF(1f, 1f, Width - 2f, Height - 2f), (Height - 2f) / 2f))
                g.DrawPath(pen, p);
    }

    protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { e.Handled = true; OnClick(EventArgs.Empty); }
        base.OnKeyDown(e);
    }
}

class Segments : Control
{
    readonly string[] keys, names;
    readonly Func<string> get;
    readonly Action<string> set;

    public Segments(string[] keys, string[] names, Func<string> get, Action<string> set, int cellW = 52)
    {
        this.keys = keys; this.names = names; this.get = get; this.set = set;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        Size = new Size(UiTheme.S(cellW) * keys.Length, UiTheme.S(30));
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath p = UiTheme.RoundF(new RectangleF(0, 0, Width, Height), Height / 2f))
        using (SolidBrush b = new SolidBrush(UiTheme.Field))
            g.FillPath(b, p);
        int m = UiTheme.S(3);
        float cell = (Width - 2f * m) / keys.Length;
        string now = get();
        for (int i = 0; i < keys.Length; i++)
        {
            RectangleF r = new RectangleF(m + i * cell, m, cell, Height - 2f * m);
            bool sel = keys[i] == now;
            if (sel)
                using (GraphicsPath p = UiTheme.RoundF(r, r.Height / 2f))
                using (SolidBrush b = new SolidBrush(UiTheme.Accent))
                    g.FillPath(b, p);
            TextRenderer.DrawText(g, names[i], UiTheme.FButton, Rectangle.Round(r), sel ? Color.White : UiTheme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
        if (Focused && ShowFocusCues)
            using (Pen pen = new Pen(UiTheme.Text, 1.5f))
            using (GraphicsPath p = UiTheme.RoundF(new RectangleF(1f, 1f, Width - 2f, Height - 2f), (Height - 2f) / 2f))
                g.DrawPath(pen, p);
    }

    void Pick(int i)
    {
        if (i < 0 || i >= keys.Length || keys[i] == get()) return;
        set(keys[i]);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        int m = UiTheme.S(3);
        float cell = (Width - 2f * m) / keys.Length;
        if (e.Button == MouseButtons.Left) Pick(Math.Max(0, Math.Min(keys.Length - 1, (int)((e.X - m) / cell))));
        base.OnMouseDown(e);
    }

    protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        int i = Array.IndexOf(keys, get());
        if (e.KeyCode == Keys.Left) Pick(i - 1);
        else if (e.KeyCode == Keys.Right) Pick(i + 1);
        base.OnKeyDown(e);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
}

// The Settings window: titled sections, each a rounded card of rows (name, one-line hint, control). Changes apply at once.
class SettingsForm : Form
{
    readonly Panel body = new SmoothPanel();
    readonly List<Rectangle> cards = new List<Rectangle>();
    readonly List<Rectangle> rules = new List<Rectangle>();
    readonly List<MethodInvoker> detach = new List<MethodInvoker>();
    readonly Color card;
    readonly int width;
    int y, cardTop = -1;

    public SettingsForm()
    {
        UiTheme.FitScreen();
        UiTheme.Refresh();
        card = UiTheme.Dark ? Color.FromArgb(48, 49, 51) : Color.FromArgb(244, 245, 247);
        width = UiTheme.S(480);
        Text = "eGPU Status settings";
        Font = UiTheme.FBody;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        BackColor = UiTheme.DialogBg;
        ForeColor = UiTheme.Text;
        HandleCreated += delegate { UiTheme.Polish(Handle, false); UiTheme.Outline(Handle); };

        Label title = Words("Settings", UiTheme.FHead, UiTheme.Text, UiTheme.DialogBg, UiTheme.S(20), UiTheme.S(12), width - UiTheme.S(80));
        Label version = Words("eGPU Status " + AppInfo.Full, UiTheme.FSub, UiTheme.Sub, UiTheme.DialogBg, UiTheme.S(20), title.Bottom, width - UiTheme.S(80));
        Controls.Add(title);
        Controls.Add(version);
        UiTheme.Draggable(title, this);
        UiTheme.Draggable(version, this);
        UiTheme.Draggable(this, this);
        Button x = UiTheme.CloseButton(this, UiTheme.DialogBg);
        x.Location = new Point(width - UiTheme.S(42), UiTheme.S(14));
        Controls.Add(x);

        body.BackColor = UiTheme.DialogBg;
        body.Paint += delegate (object s, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TranslateTransform(body.AutoScrollPosition.X, body.AutoScrollPosition.Y);
            foreach (Rectangle r in cards)
                using (GraphicsPath p = UiTheme.Round(r, UiTheme.S(10)))
                using (SolidBrush b = new SolidBrush(card))
                    e.Graphics.FillPath(b, p);
            Color rule = UiTheme.Dark ? Color.FromArgb(62, 63, 66) : Color.FromArgb(230, 232, 236);
            using (SolidBrush rb = new SolidBrush(rule))
                foreach (Rectangle r in rules) e.Graphics.FillRectangle(rb, r);
        };
    }

    static Label Words(string text, Font font, Color fore, Color back, int x, int top, int w)
    {
        Label l = new Label();
        l.AutoSize = false;
        l.UseMnemonic = false;
        l.AutoEllipsis = true;
        l.Font = font;
        l.ForeColor = fore;
        l.BackColor = back;
        l.Text = text;
        l.SetBounds(x, top, w, font.Height + UiTheme.S(1));
        return l;
    }

    void EndCard()
    {
        if (cardTop < 0) return;
        cards.Add(new Rectangle(UiTheme.S(20), cardTop, width - UiTheme.S(40), y - cardTop));
        cardTop = -1;
    }

    public void Section(string name)
    {
        EndCard();
        y += UiTheme.S(8);
        body.Controls.Add(Words(name, UiTheme.FSub, UiTheme.Sub, UiTheme.DialogBg, UiTheme.S(20), y, width - UiTheme.S(40)));
        y += UiTheme.S(22);
        cardTop = y;
    }

    Label Row(string name, string hint, Control control)
    {
        int h = UiTheme.S(52), left = UiTheme.S(34), right = width - UiTheme.S(34);
        if (y > cardTop) rules.Add(new Rectangle(left, y, right - left, 1));      // thin line between rows of a card
        control.Location = new Point(right - control.Width, y + (h - control.Height) / 2);
        control.AccessibleName = name;
        int w = control.Left - left - UiTheme.S(10);
        int top = y + (h - (UiTheme.FValue.Height + UiTheme.FSub.Height + UiTheme.S(3))) / 2;
        Label n = Words(name, UiTheme.FValue, UiTheme.Text, card, left, top, w);
        Label s = Words(hint, UiTheme.FSub, UiTheme.Sub, card, left, n.Bottom + UiTheme.S(1), w);
        body.Controls.Add(n);
        body.Controls.Add(s);
        body.Controls.Add(control);
        y += h;
        return s;
    }

    // item: the menu item that owns the switch. fix: when available, a "Fix" button is shown beside the switch.
    public void Switch(string name, Func<string> hint, ToolStripMenuItem item, ToolStripMenuItem fix)
    {
        Toggle t = new Toggle(delegate { return item.Checked; });
        t.BackColor = card;
        int rowTop = y;
        Label sub = Row(name, hint(), t);
        t.Enabled = item.Enabled;
        t.Click += delegate { item.PerformClick(); };
        Button repair = null;
        if (fix != null)
        {
            repair = UiTheme.Pill("Fix", UiTheme.S(56), UiTheme.S(28), UiTheme.Accent, UiTheme.AccentHover, Color.White, card);
            repair.Location = new Point(t.Left - repair.Width - UiTheme.S(8), rowTop + (UiTheme.S(52) - repair.Height) / 2);
            repair.Visible = fix.Available;
            sub.Width = repair.Left - sub.Left - UiTheme.S(8);
            repair.Click += delegate { fix.PerformClick(); };
            body.Controls.Add(repair);
            repair.BringToFront();      // above the row's text
        }
        EventHandler sync = delegate
        {
            t.Enabled = item.Enabled;
            t.Invalidate();
            sub.Text = hint();
            if (repair != null) repair.Visible = fix.Available;
        };
        item.CheckedChanged += sync;
        item.EnabledChanged += sync;
        if (fix != null) fix.AvailableChanged += sync;
        detach.Add(delegate
        {
            item.CheckedChanged -= sync;
            item.EnabledChanged -= sync;
            if (fix != null) fix.AvailableChanged -= sync;
        });
    }

    public void Choice(string name, string hint, string[] keys, string[] names, Func<string> get, Action<string> set, int cellW = 52)
    {
        Segments s = new Segments(keys, names, get, set, cellW);
        s.BackColor = card;
        Row(name, hint, s);
    }

    public void Action(string name, string hint, string button, MethodInvoker run)
    {
        Button b = UiTheme.Pill(button, UiTheme.S(76), UiTheme.S(30), UiTheme.Field, UiTheme.FieldHover, UiTheme.Text, card);
        b.Click += delegate { run(); };
        Row(name, hint, b);
    }

    // Sizes and centres the window; scrolls on a screen too small to hold every row.
    public void Finish()
    {
        EndCard();
        y += UiTheme.S(16);
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        int top = UiTheme.S(60), h = Math.Min(y, area.Height - top - UiTheme.S(16));
        body.SetBounds(0, top, width, h);
        if (h < y) { body.AutoScrollMinSize = new Size(0, y); body.Scroll += delegate { body.Invalidate(); }; }
        Controls.Add(body);
        ClientSize = new Size(width, top + h);
        Screen home = Screen.FromPoint(Cursor.Position);
        UiTheme.CenterOn(this, home);
        Shown += delegate { UiTheme.CenterOn(this, home); };
    }

    protected override void WndProc(ref Message m)
    {
        if (UiTheme.KeepCentered(this, ref m)) return;
        base.WndProc(ref m);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        foreach (MethodInvoker d in detach) d();
        detach.Clear();
        base.OnFormClosed(e);
    }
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
    ToolStripMenuItem rebarItem;
    volatile string rebarState = "";      // "", "off", "default", "on", "mixed" or "unsupported" (the driver has no such setting), as last read from the driver
    volatile bool rebarBusy;
    string rebarErrLogged = "";      // the last "state not read" reason written to the log, so the same reason is not repeated on every menu open
    volatile bool rebarChanging;      // a change (not just a read) is running: the item shows \"Working\" and is greyed out
    int keepOpenStamp = -100000;      // Environment.TickCount of the last click on Game Mode / Resizable BAR (see menu.Closing)
    volatile bool rebarGpu;      // the connected eGPU is a model that can use Resizable BAR (see RebarCapable)
    volatile string pstateState = "";      // GPU power mode as last read: "" (not read), "default" or "set"
    volatile int pstateValue;      // the driver's number when pstateState is "set" (0 Adaptive, 1 Maximum, 5 Optimal)
    volatile bool pstateBusy;
    volatile bool pstateChanging;      // a change (not just a read) is running: the menu item shows "Working" and is greyed out
    string pstatePending;      // a choice made while a read was still running; applied as soon as the read ends (UI thread only)
    string pstateErrLogged = "";      // the last "could not be read" reason written to the log, so it is not repeated on every menu open
    ToolStripMenuItem powerItem;      // "GPU Power Mode" in the right-click menu, with one row per choice (powerChoices, same order as PstateKeys)
    ToolStripMenuItem[] powerChoices;
    static readonly string[] PstateKeys = { "default", "optimal", "adaptive", "max" };
    ToolStripMenuItem linkItem, usbItem;      // Link State Power / USB Selective Suspend, just below Resizable BAR (see PowerLink)
    string linkMissLogged = "";      // names already logged as \"not readable\", so the menu does not log them on every open
    ReadingsPanel statsPanel;
    ToolStripControlHost statsHost;
    readonly ContextMenuStrip gpuChoiceMenu = new ContextMenuStrip();      // the "which GPU for this app" pop-up (opens on click, so there is no hover race)
    string lastTip = "";
    readonly ToolStripMenuItem refreshItem = new ModernMenuItem("Refresh");
    readonly ToolStripMenuItem ejectItem = new ModernMenuItem("Eject eGPU");
    readonly ToolStripMenuItem logItem = new ModernMenuItem("Open log");
    readonly ToolStripMenuItem inspectorItem = new ModernMenuItem("NVIDIA Profile Inspector");
    readonly ToolStripMenuItem programsItem = new ModernMenuItem("Apps and GPU");
    readonly ToolStripMenuItem startupItem = new ModernMenuItem("Start with Windows");
    readonly ToolStripMenuItem overlayItem = new ModernMenuItem("Overlay");      // right-click menu: switches the overlay on and off
    readonly ToolStripMenuItem overlayOnItem = new ModernMenuItem("Show overlay"), overlayGamesItem = new ModernMenuItem("Only in games"),
        overlayKeyItem = new ModernMenuItem("Overlay hotkey");      // not in the menu: they own the switches shown in Settings
    EgpuOverlay overlay;                   // in-game stats box, see EgpuOverlay below
    bool hotkeyDialogOpen;                 // the "Set hotkey" window is showing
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
    static readonly string[] IdleKeys = { "2", "5", "15", "60" };      // plug-in is detected instantly, so slow safety-net checks are fine

    public TrayApp()
    {
        cfg = Settings.Load(Path.Combine(exeDir, "config.ini"));
        Probe.AnyGpu = !cfg.ExternalOnly;
        IntPtr unused = sync.Handle;                      // create the handle on the UI thread
        pollSeconds = LoadSeconds("pollspeed.txt", cfg.PollSeconds);
        idlePollSeconds = LoadSeconds("idlepollspeed.txt", cfg.DisconnectedPollSeconds);

        ToolStripManager.Renderer = new ModernRenderer();      // flat, rounded pop-up menus (drawn only while a menu is open)
        sTitle.Rule = true;
        sVram.Tail = 6;
        if (!IsAdmin())
        {
            refreshItem.Text = "Refresh (needs administrator)";
            refreshItem.ToolTipText = "Windows only lets administrators scan for hardware changes. Click to be asked about restarting as administrator, or turn on Always run as administrator in Settings. The readings keep updating either way";
        }
        refreshItem.Click += delegate
        {
            if (IsAdmin()) RefreshNow();
            else if (!AskForAdmin("Refresh scans for hardware changes, and Windows only lets administrators do that.")) wake.Set();      // still re-read the status
        };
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
            if (!IsAdmin() && AskForAdmin("As administrator, eGPU Status can start with Windows with full rights and no permission prompt. Not now keeps the current rights. After a restart, choose Start with Windows again.")) return;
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
                        if (msg != null) Notify(8000, "Start with Windows", msg, ToolTipIcon.Warning);
                    }));
                }
                catch { }
            });
        };
        ToolStripMenuItem alwaysItem = new ModernMenuItem("Always run as administrator");
        alwaysItem.Checked = File.Exists(AdminFlag);
        alwaysItem.Click += delegate
        {
            if (alwaysItem.Checked)
            {
                SaveAlways(false);
                alwaysItem.Checked = false;
                ThreadPool.QueueUserWorkItem(delegate { string o; if (RunSchtasks("/Delete /TN \"" + AdminTask + "\" /F", out o) != 0) Log("Could not remove the administrator task: " + o); });
            }
            else if (IsAdmin())
            {
                SaveAlways(true);
                alwaysItem.Checked = true;
                ThreadPool.QueueUserWorkItem(delegate { string err = CreateTask(true, AdminTask, false, "--elevated"); if (err != null) Log("Could not create the administrator task: " + err); });
            }
            else AskForAdmin("To always open as administrator, eGPU Status has to set that up once with administrator rights.");
        };
        if (IsAdmin() && File.Exists(AdminFlag))      // create it, or repair it after the folder moved
            ThreadPool.QueueUserWorkItem(delegate
            {
                if (AdminTaskReady()) return;
                string err = CreateTask(true, AdminTask, false, "--elevated");
                Log(err == null ? "Always run as administrator is set up." : "Could not create the administrator task: " + err);
            });
        ToolStripMenuItem fixItem = new ModernMenuItem("Fix Start with Windows");
        fixItem.Tag = new Glyph("\uE90F");
        fixItem.Available = false;
        fixItem.Click += delegate
        {
            if (!IsAdmin()) { AskForAdmin("Fixing Start with Windows needs administrator rights, because the startup task runs elevated. After the restart, choose Fix Start with Windows again."); return; }
            fixItem.Available = false;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string msg = SetStartup(true);
                Log("Start with Windows repaired" + (msg != null ? " with a problem: " + msg : "") + ".");
                try { sync.BeginInvoke(new MethodInvoker(delegate { startupItem.Checked = true; Notify(5000, "Start with Windows", msg ?? "Fixed. It now starts this copy.", ToolTipIcon.Info); })); } catch { }
            });
        };
        ThreadPool.QueueUserWorkItem(delegate
        {
            string xml;
            if (RunSchtasks("/Query /TN \"" + TaskName + "\" /XML", out xml) != 0 || PointsHere(xml)) return;
            try { sync.BeginInvoke(new MethodInvoker(delegate { fixItem.Available = true; })); } catch { }
        });
        ToolStripMenuItem exit = new ModernMenuItem("Exit");
        exit.Click += delegate { Quit(); };
        overlay = new EgpuOverlay(Path.Combine(exeDir, "overlay.txt"), delegate { return wasPresent && !ejecting; }, delegate (string m) { Log(m); });
        MethodInvoker overlayText = delegate { overlayItem.Text = "Overlay  \u00B7  " + (overlay.IsOn ? "On" : "Off"); overlayOnItem.Checked = overlay.IsOn; };
        overlayText();
        overlayGamesItem.Checked = overlay.GamesOnly;
        overlayKeyItem.Checked = overlay.HotkeyOn;
        overlay.OverlayToggled += delegate { overlayText(); };      // also follows the hotkey
        overlayOnItem.Click += delegate { overlay.SetEnabled(!overlay.IsOn); };
        overlayGamesItem.Click += delegate { overlay.SetGamesOnly(!overlay.GamesOnly); overlayGamesItem.Checked = overlay.GamesOnly; };
        overlayKeyItem.Click += delegate { overlay.SetHotkey(!overlay.HotkeyOn); overlayKeyItem.Checked = overlay.HotkeyOn; };
        overlayItem.Tag = new Glyph("\uE7F4");
        overlayItem.ToolTipText = "Shows FPS, 1% low FPS, a frame-time graph and CPU, iGPU and eGPU readings over your game. FPS needs administrator. Options are in Settings";
        overlayItem.Click += delegate { keepOpenStamp = Environment.TickCount; overlay.SetEnabled(!overlay.IsOn); };      // the menu stays open, like Game Mode

        ContextMenuStrip menu = new ContextMenuStrip();
        refreshItem.Tag = new Glyph("\uE72C");
        ejectItem.Tag = new Glyph("\uE74A");
        inspectorItem.Tag = new Glyph("\uE713");
        programsItem.Tag = new Glyph("\uE71D");
        logItem.Tag = new Glyph("\uE8A5");
        exit.Tag = new Glyph("\uE711");
        title.LogoOutside = true;
        ToolStripMenuItem updateItem = new ModernMenuItem("Check for updates  \u00B7  v" + AppInfo.Version);
        updateItem.Tag = new Glyph("\uE895");
        ToolStripMenuItem coffeeItem = new ModernMenuItem("Buy me a coffee");
        coffeeItem.Tag = new Glyph("\uEB51");
        coffeeItem.ToolTipText = "Optional. Opens ko-fi.com in your browser";
        coffeeItem.Click += delegate
        {
            try { Notify(7000, SupportThanks.Head(), SupportThanks.Body(), ToolTipIcon.Info); }      // a grateful pop-up, drawn by the app
            catch (Exception ex) { Log("Thank-you pop-up failed: " + ex.Message); }
            OpenWeb(Updater.Support);
        };
        menu.Opening += delegate { coffeeItem.Text = SupportLines.Next(); coffeeItem.ToolTipText = SupportThanks.Tip(); };      // a fresh line and hover text every time the menu opens
        string noAuto = Path.Combine(exeDir, "noautoupdate.txt");
        ToolStripMenuItem autoItem = new ModernMenuItem("Check for updates daily");
        autoItem.Checked = !File.Exists(noAuto);
        autoItem.Click += delegate
        {
            try { if (autoItem.Checked) File.WriteAllText(noAuto, "1"); else File.Delete(noAuto); autoItem.Checked = !autoItem.Checked; }
            catch (Exception ex) { Log("Could not save the update setting: " + ex.Message); }
        };
        SetupUpdates(updateItem, noAuto);
        ToolStripMenuItem settingsItem = new ModernMenuItem("Settings");
        settingsItem.Tag = new Glyph("\uE713");
        fixItem.AvailableChanged += delegate { settingsItem.Text = fixItem.Available ? "Settings  \u00B7  1 to fix" : "Settings"; };
        settingsItem.Click += delegate { ShowSettings(startupItem, fixItem, alwaysItem, autoItem); };
        inspectorItem.Tag = new Glyph("\uE9E9");
        inspectorItem.ToolTipText = "Optional separate tool to look at or change NVIDIA driver settings. Game Mode and Resizable BAR do not need it";
        ToolStripMenuItem gameItem = new ModernMenuItem("Game Mode");      // Windows' own Game Mode setting (current user, no administrator rights needed)
        gameItem.Tag = new Glyph("\uE7FC");
        gameItem.ToolTipText = "Windows' own Game Mode setting (Settings > Gaming > Game Mode). Click to switch it";
        const string gameKey = @"Software\Microsoft\GameBar";
        Func<bool> gameOn = delegate
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(gameKey))
                {
                    object v = k == null ? null : k.GetValue("AutoGameModeEnabled");
                    return !(v is int) || (int)v != 0;      // Windows has it on unless the value says 0
                }
            }
            catch { return true; }
        };
        MethodInvoker gameText = delegate { gameItem.Text = "Game Mode  \u00B7  " + (gameOn() ? "On" : "Off"); };
        gameText();
        gameItem.Click += delegate
        {
            keepOpenStamp = Environment.TickCount;      // the menu stays open so the change can be watched
            bool target = !gameOn();
            bool wrote = false;
            if (!PowerLink.RememberGame(Path.Combine(exeDir, "linkpower.txt")))      // the earlier value, kept once, for Restore Windows defaults; never change what cannot be put back
            {
                Log("Game Mode was not changed: the earlier setting could not be saved.");
                Notify(7000, "Game Mode", "Nothing was changed: the app could not save your earlier setting in its folder. Move the app to a folder you can write to.", ToolTipIcon.Warning);
                gameText();
                return;
            }
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(gameKey))
                {
                    k.SetValue("AutoGameModeEnabled", target ? 1 : 0, RegistryValueKind.DWord);
                    if (target) k.SetValue("AllowAutoGameMode", 1, RegistryValueKind.DWord);
                }
                wrote = true;
            }
            catch (Exception ex)
            {
                Log("Could not change Game Mode: " + ex.Message);
                Notify(6000, "Game Mode", "It could not be changed. Details are in the log.", ToolTipIcon.Warning);
            }
            if (wrote)
            {
                bool now = gameOn();      // read back: the menu shows what Windows holds, not what was asked for
                if (now == target) Log("Game Mode turned " + (target ? "on" : "off") + ".");
                else
                {
                    Log("Game Mode: asked for " + (target ? "on" : "off") + " but Windows reports " + (now ? "on" : "off") + ".");
                    Notify(6000, "Game Mode", "Windows did not keep the change (a policy may control it). The menu shows the real state.", ToolTipIcon.Warning);
                }
            }
            gameText();
        };
        menu.Opening += delegate { gameText(); overlayText(); RebarRefresh(); };      // read when the menu opens; nothing is polled
        rebarItem = new ModernMenuItem("Resizable BAR");
        rebarItem.Tag = new Glyph("\uE772");
        rebarItem.ToolTipText = "Turns Resizable BAR off for all games in the NVIDIA driver, or back to NVIDIA's own setting. Needs administrator. Games read it when they start. The BIOS is not changed";
        rebarItem.Click += delegate { keepOpenStamp = Environment.TickCount; RebarToggle(); };
        RebarRefresh();
        powerItem = new ModernMenuItem("GPU Power Mode");      // NVIDIA's \"Power management mode\" in the driver's global profile (see RebarDrs.RunPstate)
        powerItem.Tag = new Glyph("\uE945");
        powerItem.ToolTipText = "NVIDIA's Power management mode for all games (global profile). Needs administrator. Games read it when they start; a game with its own profile keeps that one. Default is NVIDIA's own setting";
        string[] powerNames = { "Default", "Optimal power", "Adaptive", "Maximum performance" };
        string[] powerTips = { "NVIDIA's own setting (the app's change is removed)", "Lets the GPU save power when it can", "Adapts the clocks to the load",
            "Keeps the GPU clocks high: warmer and more power at idle" };
        powerChoices = new ToolStripMenuItem[PstateKeys.Length];
        for (int pi = 0; pi < PstateKeys.Length; pi++)
        {
            string pkey = PstateKeys[pi];
            ToolStripMenuItem pc = new ModernMenuItem(powerNames[pi]);
            pc.ToolTipText = powerTips[pi];
            pc.Click += delegate { PstateSet(pkey); };
            powerChoices[pi] = pc;
            powerItem.DropDownItems.Add(pc);
        }
        PstateText();
        menu.Opening += delegate { PstateRefresh(); };      // read when the menu opens; nothing is polled
        linkItem = new ModernMenuItem("Link State Power");      // Windows' own PCI Express Link State Power Management, current power plan (see PowerLink)
        linkItem.Tag = new Glyph("\uE71B");
        linkItem.ToolTipText = "Windows' own Link State Power Management (Power Options > PCI Express). Off stops Windows from putting the link to the eGPU to sleep to save power. Applies to the current power plan, on battery and plugged in. It can use a little more battery. Click to switch; the earlier setting comes back";
        linkItem.Click += delegate { keepOpenStamp = Environment.TickCount; LinkToggle(PowerLink.Link, "Link State Power Management"); };
        usbItem = new ModernMenuItem("USB Selective Suspend");
        usbItem.Tag = new Glyph("\uE88E");
        usbItem.ToolTipText = "Windows' own USB selective suspend (Power Options > USB settings). Off stops Windows from suspending USB devices to save power, which can include the USB4 connection. Applies to the current power plan, on battery and plugged in. It can use a little more battery. Click to switch; the earlier setting comes back";
        usbItem.Click += delegate { keepOpenStamp = Environment.TickCount; LinkToggle(PowerLink.Usb, "USB Selective Suspend"); };
        menu.Opening += delegate { LinkText(); };      // read when the menu opens; nothing is polled
        ToolStripMenuItem restoreItem = new ModernMenuItem("Restore Windows defaults");      // moved here from Settings: the way back for everything in Power Management and more
        restoreItem.Tag = new Glyph("\uE777");
        restoreItem.ToolTipText = "Asks first and shows what it will do. Puts back what this app changed in Windows and the NVIDIA driver, or sets those settings to Windows' own defaults";
        restoreItem.Click += delegate { RestoreDefaults(); };
        ToolStripMenuItem powerMgmtItem = new ModernMenuItem("Power Management");      // one place on the front for the power switches and the way back
        powerMgmtItem.Tag = new Glyph("\uE7E8");
        powerMgmtItem.ToolTipText = "GPU power mode, Link State Power and USB Selective Suspend, and Restore Windows defaults. Each change can be undone";
        powerMgmtItem.DropDownItems.AddRange(new ToolStripItem[] { powerItem, linkItem, usbItem, UiTheme.Sep(), restoreItem });
        // Clicking Game Mode, Resizable BAR, Link State Power, USB Selective Suspend or Overlay keeps the menu open. Every other item, Esc and a click elsewhere close it as usual.
        // The item under the pointer is checked as well as the click time, so this does not depend on which event Windows raises first.
        menu.Closing += delegate(object cs, ToolStripDropDownClosingEventArgs ce)
        {
            if (ce.CloseReason != ToolStripDropDownCloseReason.ItemClicked) return;
            bool recent = unchecked(Environment.TickCount - keepOpenStamp) < 600;
            ToolStripItem hit = null;
            try { hit = menu.GetItemAt(menu.PointToClient(Cursor.Position)); } catch { }
            if (recent || hit == gameItem || hit == rebarItem || hit == overlayItem) ce.Cancel = true;
        };
        // Link State Power and USB Selective Suspend sit in the Power Management sub-menu, which has its own Closing event.
        powerMgmtItem.DropDown.Closing += delegate(object ps, ToolStripDropDownClosingEventArgs pe)
        {
            if (pe.CloseReason != ToolStripDropDownCloseReason.ItemClicked) return;
            bool recent = unchecked(Environment.TickCount - keepOpenStamp) < 600;
            ToolStripItem hit = null;
            try { hit = powerMgmtItem.DropDown.GetItemAt(powerMgmtItem.DropDown.PointToClient(Cursor.Position)); } catch { }
            if (recent || hit == linkItem || hit == usbItem) pe.Cancel = true;
        };
        menu.Items.AddRange(new ToolStripItem[] { title,
            UiTheme.Sep(), ejectItem, refreshItem, UiTheme.Sep(), programsItem, UiTheme.Sep(), gameItem, rebarItem, inspectorItem, UiTheme.Sep(), overlayItem, powerMgmtItem, settingsItem,
            UiTheme.Sep(), updateItem, coffeeItem, UiTheme.Sep(), exit });
        UiTheme.StyleDropDown(menu);
        UiTheme.Style(menu.Items);
        UiTheme.Rescaled = delegate
        {
            foreach (ContextMenuStrip c in new ContextMenuStrip[] { menu, statsMenu, gpuChoiceMenu }) UiTheme.Rescale(c);
        };
        menu.Opening += delegate { UiTheme.FitScreen(); UiTheme.Refresh(); wake.Set(); };      // right-click always shows fresh numbers (and follows Windows' light/dark setting)
        tray.ContextMenuStrip = menu;
        statsPanel = new ReadingsPanel(sTitle, new StatItem[] { sTemp, sFan, sLoad, sPower, sVram });
        statsHost = new ToolStripControlHost(statsPanel);
        statsHost.AutoSize = false;
        statsHost.Margin = Padding.Empty;
        statsHost.Padding = Padding.Empty;
        statsHost.Size = statsPanel.Size;
        statsMenu.Items.Add(statsHost);
        statsMenu.AutoSize = false;      // the size is set (and pinned) by SizeStatsMenu, so Windows cannot add or take room on one side
        UiTheme.StyleDropDown(statsMenu, false);
        UiTheme.StyleDropDown(gpuChoiceMenu);
        UiTheme.Rescaled();
        ThreadPool.QueueUserWorkItem(delegate       // read once, in the background: nothing is polled
        {
            string hostText = "";
            try { string[] hostParts = GetHost(); hostText = HostName(hostParts[0], hostParts[1]); } catch { }
            if (hostText.Length == 0) return;
            try { sync.BeginInvoke(new MethodInvoker(delegate { sTitle.Sub = hostText; })); } catch { }
        });
        statsMenu.Opening += delegate
        {
            UiTheme.FitScreen(); UiTheme.Refresh(); wake.Set();
            try { SizeStatsMenu(); } catch (Exception ex) { UiTheme.PaintFailed("readings panel size", ex); }
        };      // the panel opens with fresh numbers too
        statsMenu.Opened += delegate { try { if (statsMenu.Width != statsPanel.Width + statsMenu.Padding.Horizontal) SizeStatsMenu(); } catch { } };      // safety net: re-pin if anything changed the size while opening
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
        overlay.StartIfEnabled();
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
        CheckUnplugged();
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
                    bool scanned = false;
                    if (scanRequested) { scanRequested = false; scanned = RescanHardware(); }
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
                    sync.BeginInvoke(new MethodInvoker(delegate
                    {
                        bool wasGone = link == Link.Gone;
                        Show(r);
                        if (scanned && !(wasGone && r.Present))      // a new connection already has its own pop-up
                            Notify(5000, "Scan finished", r.Present ? r.Name + " is connected."
                                : r.Held ? "The eGPU is still ejected. Unplug and replug it to use it again."
                                : r.Error.Length > 0 ? r.Error
                                : "No eGPU found. Check the cable and the eGPU's power.", r.Present ? ToolTipIcon.Info : ToolTipIcon.Warning);
                    }));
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
            Info("overlay", delegate { return overlay.StatusText(); });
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
            Rep(true, inspector != null ? "NVIDIA Profile Inspector found (" + inspector + ", version " + FileVer(inspector) + ")" : "NVIDIA Profile Inspector not found (optional tool)");

            string xml;
            int rc = RunSchtasks("/Query /TN \"" + TaskName + "\" /XML", out xml);
            if (rc == 0)
            {
                bool elevated = xml.IndexOf("HighestAvailable", StringComparison.OrdinalIgnoreCase) >= 0;
                bool samePath = PointsHere(xml);
                Rep(samePath, "startup task present, " + (elevated ? "runs elevated" : "normal rights")
                    + (samePath ? "" : ", but it points to a different exe location (right-click > Settings > Fix)"));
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

    // "Settings > Overlay > Change hotkey": a window that records a keyboard shortcut or a gamepad button combination.
    void ChooseOverlayHotkey()
    {
        if (hotkeyDialogOpen) return;
        hotkeyDialogOpen = true;
        HotkeyAction chosen = HotkeyAction.None;
        overlay.SetHotkeysPaused(true);            // nothing may fire while the shortcut is being picked
        try
        {
            using (HotkeyDialog dlg = new HotkeyDialog(overlay))
            {
                dlg.ShowDialog();
                chosen = dlg.Choice;
                overlay.ApplyHotkeyChoice(dlg.Choice, dlg.KeyMods, dlg.KeyVk, dlg.PadMask);
            }
        }
        catch (Exception e) { Log("Overlay hotkey window error: " + e.GetType().Name + ": " + e.Message); }
        finally
        {
            hotkeyDialogOpen = false;
            overlay.SetHotkeysPaused(false);       // the chosen shortcut becomes live here
        }
        if ((chosen == HotkeyAction.SetKeyboard || chosen == HotkeyAction.Reset) && !overlay.KeyboardActive)
        {
            try { tray.ShowBalloonTip(6000, "Overlay hotkey", "Windows would not register that shortcut (another program may have just taken it). Pick a different one.", ToolTipIcon.Warning); }
            catch { }
        }
    }

    // ---- settings window ----
    // The menu items stay the single owners of each switch and its logic; the window only shows and clicks them.
    SettingsForm settings;

    void ShowSettings(ToolStripMenuItem startup, ToolStripMenuItem fix, ToolStripMenuItem always, ToolStripMenuItem auto)
    {
        if (settings != null) { settings.Activate(); return; }
        try
        {
            SettingsForm f = new SettingsForm();
            f.Section("General");
            f.Switch("Start with Windows", delegate { return fix.Available ? "Windows starts another copy. Press Fix to use this one." : "Opens in the tray when you sign in"; }, startup, fix);
            f.Switch("Always run as administrator", delegate { return IsAdmin() ? "Already running as administrator" : "Lets Refresh and the automatic scan work"; }, always, null);
            f.Section("Overlay");
            f.Switch("Show overlay", delegate { return IsAdmin() ? "FPS, frame times, CPU, iGPU and eGPU over a game" : "FPS and the frame graph need administrator"; }, overlayOnItem, null);
            f.Switch("Only in games", delegate { return "Hidden on the desktop and in other programs"; }, overlayGamesItem, null);
            f.Switch("Hotkey", delegate { return overlay.HotkeySummary; }, overlayKeyItem, null);
            f.Action("Change hotkey", "A keyboard shortcut or controller buttons", "Change", delegate { ChooseOverlayHotkey(); });
            f.Choice("Position", "Corner of the game's screen", EgpuOverlay.CornerKeys, EgpuOverlay.CornerNames,
                delegate { return overlay.Get("corner"); }, delegate (string k) { overlay.Set("corner", k); });
            f.Choice("Size", "Of the whole overlay", EgpuOverlay.SizeKeys, EgpuOverlay.SizeNames,
                delegate { return overlay.Get("size"); }, delegate (string k) { overlay.Set("size", k); });
            f.Choice("Background", "How see-through the panel is", EgpuOverlay.TransKeys, EgpuOverlay.TransNames,
                delegate { return overlay.Get("trans"); }, delegate (string k) { overlay.Set("trans", k); });
            f.Choice("Colour", "Main colour of the readings", EgpuOverlay.ColorKeys, EgpuOverlay.ColorNames,
                delegate { return overlay.Get("color"); }, delegate (string k) { overlay.Set("color", k); });
            f.Section("Readings");
            f.Choice("While connected", "How often the readings refresh", SpeedKeys, new string[] { "2 s", "5 s", "15 s" },
                delegate { return pollSeconds.ToString(); }, delegate (string k) { SetPollSeconds(k, false); });
            f.Choice("While no eGPU", "Plugging in is noticed at any speed", IdleKeys, new string[] { "2 s", "5 s", "15 s", "60 s" },
                delegate { return idlePollSeconds.ToString(); }, delegate (string k) { SetPollSeconds(k, true); });
            f.Section("Updates");
            f.Switch("Check for new versions", delegate { return "Once a day, using GitHub"; }, auto, null);
            f.Section("Help");
            f.Action("Log file", "A record of what the app did", "Open", delegate { OpenLog(); });
            f.Action("About eGPU Status", "Credits, disclaimer, privacy and project page", "View", delegate { ShowDisclaimer(); });
            f.FormClosed += delegate { settings = null; };
            settings = f;
            f.Finish();
            f.Show();
            f.Activate();
        }
        catch (Exception ex) { settings = null; Log("Could not open Settings: " + ex.Message); }
    }

    // ---- updates ----
    volatile Updater.Rel newer;
    volatile bool updating;
    volatile bool checking;

    void OpenWeb(string url)
    {
        OpenInBrowser(url);
    }

    void Ui(MethodInvoker a) { try { sync.BeginInvoke(a); } catch { } }

    // UI thread only. The app's own pop-up appears at once; a Windows notification is the fallback in full-screen.
    void Notify(int ms, string head, string body, ToolTipIcon kind) { Notify(ms, head, body, kind, null); }

    void Notify(int ms, string head, string body, ToolTipIcon kind, Action action)
    {
        if (!Toast.Pop(ms, head, body, kind, action)) tray.ShowBalloonTip(ms, head, body, kind);
    }

    // ---- connect / disconnect pop-ups ----
    enum Link { Unknown, Connected, Gone }
    Link link = Link.Unknown;          // UI thread only; Unknown = nothing to announce yet (start-up)
    string unpluggedId;
    bool firstSeenAbsent;              // one empty reading at start-up is not proof that no eGPU is there

    // Right after Windows reports a device change: has the eGPU been pulled out? One cheap look-up, no waiting for the poll.
    void CheckUnplugged()
    {
        string id = knownGpuId;
        if (ejecting || id == null || (link != Link.Connected && !safeToUnplug) || Eject.IsPlugged(id)) return;
        bool wasEjected = safeToUnplug;
        unpluggedId = id;
        safeToUnplug = false;
        wasPresent = false;            // the next reading looks the card up again
        link = Link.Gone;
        ShowNotConnected("No eGPU detected");
        if (wasEjected) Toast.Close_();      // expected after an eject: just clear "safe to unplug"
        else Notify(5000, "eGPU disconnected", lastName.Length > 0 ? lastName + " was unplugged or lost power." : "It was unplugged or lost power.", ToolTipIcon.Warning);
    }

    void SetupUpdates(ToolStripMenuItem item, string noAuto)
    {
        Updater.Cleanup();
        item.Click += delegate
        {
            if (updating) return;
            if (newer != null) OfferUpdate(newer);
            else if (!checking)
            {
                checking = true;
                Notify(20000, "Checking for updates...", "Asking GitHub.", ToolTipIcon.Info);
                ThreadPool.QueueUserWorkItem(delegate { CheckUpdates(item, true); checking = false; });
            }
        };
        tray.BalloonTipClicked += delegate { if (newer != null && tray.BalloonTipTitle == "Update available") OfferUpdate(newer); };
        Thread t = new Thread((ThreadStart)delegate
        {
            string stamp = Path.Combine(exeDir, "lastupdatecheck.txt");
            for (int wait = 30000; !stop.WaitOne(wait); wait = 3600000)
                if (!File.Exists(noAuto) && (!File.Exists(stamp) || (DateTime.UtcNow - File.GetLastWriteTimeUtc(stamp)).TotalHours >= 24))
                    if (CheckUpdates(item, false)) try { File.WriteAllText(stamp, "1"); } catch { }
        });
        t.IsBackground = true;
        t.Start();
    }

    // Background thread. asked = the person clicked, so also say "up to date" or what went wrong.
    bool CheckUpdates(ToolStripMenuItem item, bool asked)
    {
        try
        {
            Updater.Rel r = Updater.Check();
            Log("Update check: " + (r == null ? "up to date." : r.Tag + " is available."));
            Ui(delegate
            {
                newer = r;
                if (r != null)
                {
                    item.Text = "Update to " + r.Tag;
                    if (asked) OfferUpdate(r);
                    else Notify(8000, "Update available", "eGPU Status " + r.Tag + ". Click here or use the right-click menu.", ToolTipIcon.Info, delegate { OfferUpdate(r); });
                }
                else if (asked) Notify(4000, "eGPU Status", "You have the latest version (" + AppInfo.Version + ").", ToolTipIcon.Info);
            });
            return true;
        }
        catch (Exception ex)
        {
            Log("Update check failed: " + ex.Message);
            if (asked) Ui(delegate { Notify(6000, "Could not check for updates", "Check your internet connection and try again.", ToolTipIcon.Warning); });
            return false;
        }
    }

    void OfferUpdate(Updater.Rel r)
    {
        bool direct = r.Url != null && r.Sha256 != null;      // never install a file that cannot be verified
        using (ModernDialog d = new ModernDialog("Update", "eGPU Status " + r.Tag + " is available",
            "You have v" + AppInfo.Version + "." + (direct ? " Update downloads it, checks it and restarts the app." : " Get it from the release page."),
            direct ? new string[] { "Update", "What's new", "Not now" } : new string[] { "Open release page", "Not now" }, 0, 0, direct ? 2 : 1, false))
        {
            d.ShowDialog();
            if (d.Picked == (direct ? 1 : 0)) OpenWeb(Updater.Releases);
            if (!direct || d.Picked != 0) return;
        }
        if (updating || ejecting) return;
        updating = true;
        Notify(4000, "eGPU Status", "Downloading " + r.Tag + "...", ToolTipIcon.Info);
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                Updater.Install(r);
                Log("Updated to " + r.Tag + ", restarting.");
                Ui(delegate { Process.Start(Application.ExecutablePath, "--restart"); Quit(); });
            }
            catch (Exception ex)
            {
                updating = false;
                Log("Update failed: " + ex.Message);
                Ui(delegate { Notify(8000, "Update failed", "The update could not be downloaded. Check your internet connection and try again.", ToolTipIcon.Warning); });
            }
        });
    }

    void RefreshNow()
    {
        Log("Refresh requested (hardware scan + status check).");
        SetTip("eGPU: scanning for hardware changes...");
        Notify(8000, "Scanning...", "Looking for your eGPU.", ToolTipIcon.Info);
        scanRequested = true;
        wake.Set();
    }

    // Like Device Manager > Action > Scan for hardware changes. Runs on the polling thread.
    bool RescanHardware()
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
                    Notify(6000, "Hardware scan needs administrator",
                        "Only an administrator can rescan hardware. The readings were still refreshed.",
                        ToolTipIcon.Warning);
                }));
            }
            catch { }
        }
        else
        {
            Log("Hardware scan failed (code " + cr + ").");
            Ui(delegate { Notify(6000, "Scan failed", "Windows could not scan just now. Please try again.", ToolTipIcon.Warning); });
        }
        return cr == 0;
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
        if (r.Present && unpluggedId != null && knownGpuId == unpluggedId && !Eject.IsPlugged(unpluggedId)) return;   // a reading taken just before the unplug
        if (r.Present)
        {
            unpluggedId = null;
            if (link == Link.Gone) Notify(4000, "eGPU connected", r.Name + " is ready.", ToolTipIcon.Info);
            link = Link.Connected;
            safeToUnplug = false;
        }
        else
        {
            if (safeToUnplug && !r.Held && knownGpuId != null && !Eject.IsPlugged(knownGpuId)) safeToUnplug = false;    // unplugged after an eject
            if (link == Link.Connected && r.Held && !safeToUnplug) { Notify(6000, "eGPU ejected", "You can unplug it now.", ToolTipIcon.Info); link = Link.Gone; }
            else if (link == Link.Connected && r.Error.Length == 0 && knownGpuId != null && !Eject.IsPlugged(knownGpuId))
            { Notify(5000, "eGPU disconnected", lastName + " was unplugged or lost power.", ToolTipIcon.Warning); link = Link.Gone; }
            else if (link == Link.Unknown && firstSeenAbsent) link = Link.Gone;
            firstSeenAbsent = true;
            if (safeToUnplug || r.Held) { link = Link.Gone; ShowNotConnected("Ejected - unplug and replug to use again"); return; }
        }
        if (!r.Present) { ShowNotConnected(r.Error.Length > 0 ? r.Error : (r.Note.Length > 0 ? r.Note : "No eGPU detected")); return; }

        lastName = r.Name;
        Color heat = UiTheme.HeatColor(r.TempC);
        title.Text = r.Name;
        title.Sub = "Connected";
        title.Dot = heat;
        sTitle.Text = r.Name;
        sTitle.Dot = heat;
        rebarGpu = RebarCapable(r.Name);
        RebarText();
        sTemp.Set("Temperature", r.TempC + " \u00B0C", r.TempC / 100f, heat);
        string fanValue = r.FanRpm >= 0 && r.FanPct >= 0 ? r.FanRpm + " RPM  \u00B7  " + r.FanPct + "%"
            : (r.FanRpm >= 0 ? r.FanRpm + " RPM" : (r.FanPct >= 0 ? r.FanPct + "%" : "n/a"));
        sFan.Set("Fan", fanValue, r.FanPct >= 0 ? r.FanPct / 100f : -1f, UiTheme.Accent);
        sLoad.Set("GPU load", r.LoadPct >= 0 ? r.LoadPct + "%" : "n/a", r.LoadPct >= 0 ? r.LoadPct / 100f : -1f, UiTheme.Accent);
        sPower.Set("Power", r.PowerW >= 0 ? r.PowerW.ToString("0") + " W" : "n/a", -1f, UiTheme.Accent);
        bool vramHigh = r.VramTotalGb > 0 && r.VramUsedGb >= r.VramTotalGb * 0.95;
        sVram.Set("VRAM", r.VramTotalGb >= 0 ? r.VramUsedGb.ToString("0.0") + " / " + r.VramTotalGb.ToString("0.0") + " GB" : "n/a",
            r.VramTotalGb > 0 ? (float)(r.VramUsedGb / r.VramTotalGb) : -1f, vramHigh ? UiTheme.Bad : UiTheme.Accent);
        statsPanel.ShowRows(true); SizeStatsMenu();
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
        rebarGpu = false;
        RebarText();
        statsPanel.ShowRows(false); SizeStatsMenu();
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

    // Makes the pop-up exactly as big as the readings panel plus the menu's own equal padding.
    void SizeStatsMenu()
    {
        if (statsPanel == null || statsHost == null) return;
        statsPanel.Relayout();
        statsHost.Size = statsPanel.Size;
        Size want = new Size(statsPanel.Width + statsMenu.Padding.Horizontal, statsPanel.Height + statsMenu.Padding.Vertical);
        statsMenu.MinimumSize = Size.Empty;      // release the old pin first (the rows may have changed), then pin to the new size:
        statsMenu.MaximumSize = Size.Empty;      // Windows can then neither shrink nor stretch the pop-up, so left and right stay equal
        if (statsMenu.Size != want) statsMenu.Size = want;
        statsMenu.MinimumSize = want;
        statsMenu.MaximumSize = want;
        statsMenu.PerformLayout();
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

    // Short titled paragraphs in plain words, the same approach as SimpleLauncher's Disclaimer page.
    void ShowDisclaimer()
    {
        using (AboutForm d = new AboutForm("eGPU Status", AppInfo.Full,
            "Shows how your external NVIDIA graphics card is doing and lets you eject it safely.",
            new string[] { "Independent", "Credits", "Use at your own risk", "Before you eject", "Graphics choice per app", "Internet", "Changes on your PC", "Your log file" },
            new string[] {
                "Free and not made, endorsed or sponsored by NVIDIA, Microsoft, Intel, AMD or any PC or eGPU maker. NVIDIA, GeForce, Windows, Thunderbolt and other names belong to their owners and are used only to say what this app works with.",
                "NVIDIA Profile Inspector is made by Orbmu2k (MIT license). It is a separate tool: this app only opens it, or downloads it from GitHub if you choose. Readings and the Resizable BAR switch use the NVML and NVAPI libraries that come with your NVIDIA driver; no NVIDIA code is included here. Icons come from Windows' Segoe MDL2 Assets font.",
                "Provided as is, without any warranty. Changing driver or Windows settings can affect apps and games. Save your work before you eject.",
                "Close games and apps that use the eGPU first. Unplug only after the app says it is safe.",
                "This is Windows' own per-app setting. It applies when the app next starts, and for that app it replaces the preferred graphics processor in NVIDIA Control Panel. Some apps, mostly games, choose their own GPU and ignore it; check the app's own graphics settings.",
                "Only GitHub: a daily check for new versions, which you can turn off, and the Profile Inspector download if you choose it. No account, no ads, no tracking.",
                "Only when you choose them: a startup task, an administrator task, Windows' per-app graphics choice, Game Mode, the Resizable BAR setting and the global GPU power mode in the NVIDIA driver (Driver default undoes them), and the Link State Power Management and USB selective suspend settings of the current power plan (a second click puts the earlier values back, and the setting is also listed in Power Options if Windows hides it there). \"Restore Windows defaults\" in the right-click menu (Power Management) puts all of these back, or sets them to Windows' own defaults if you choose that. The BIOS and the card are never changed.",
                "log.txt can contain app names and device IDs. Check it before you share it." }))
        {
            d.ShowDialog();
            if (d.Picked == 0) OpenWeb(Updater.Project);
        }
    }

    // ---- eject ----
    bool preparingEject;       // UI thread only: blocks a second eject dialog

    // Looking up apps and monitors can take a moment, so it runs in the background and the click is answered at once.
    void OnEject()
    {
        if (preparingEject || ejecting || updating) return;
        if (rebarChanging || pstateBusy)      // a driver settings helper is running: do not eject under it
        {
            Notify(6000, "Eject eGPU", "A driver setting is being changed. Try again in a moment.", ToolTipIcon.Info);
            return;
        }
        preparingEject = true;
        string name = lastName.Length > 0 ? lastName : "the eGPU";
        Notify(20000, "Getting ready to eject", "Checking what is using " + name + ".", ToolTipIcon.Info);
        ThreadPool.QueueUserWorkItem(delegate
        {
        try      // an app can exit while it is being listed; that must never take the tray app down
        {
        // Warnings shown in the prompt (and written to the log): a busy card, and monitors that will go dark.
        List<string> warn = new List<string>();
        bool serious = false;
        Reading r = latest;
        if (r != null && r.Present)
        {
            if (r.LoadPct >= BusyLoadPct)
            {
                warn.Add("The eGPU is busy right now (" + r.LoadPct + "% load). Anything using it may close or lose unsaved work.");
                serious = true;
            }
            else if (r.VramTotalGb > 0 && r.VramUsedGb >= BusyVramGb)
            {
                warn.Add("The eGPU's video memory is in use (" + r.VramUsedGb.ToString("0.0") + " GB), so something is probably still using it.");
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
                warn.Add("Your only screen is plugged into the eGPU: " + names + ". It will go dark until you plug the eGPU back in or connect another display.");
                serious = true;
            }
            else warn.Add("Plugged into the eGPU: " + names + ". It will turn off.");
        }

        string text = (warn.Count > 0 ? string.Join("\n\n", warn.ToArray()) + "\n\n" : "")
                    + "Close any game or app that is using the eGPU first.";
        List<Process> apps = new List<Process>();
        List<string> background = new List<string>();
        try { GpuUsers.Find(name, apps, background); }
        catch (Exception ex) { Log("Could not list the apps using the eGPU: " + ex.Message); }
            Ui(delegate
            {
                Toast.Close_();
                try { ConfirmAndEject(name, warn, serious, text, apps, background); }
                catch (Exception ex) { Log("Eject dialog error: " + ex.Message); }
                finally { preparingEject = false; }
            });
        }
        catch (Exception ex)
        {
            Log("Could not prepare the eject: " + ex.Message);
            Ui(delegate { preparingEject = false; Notify(8000, "Could not prepare the eject", "Please try Eject again. If it keeps happening, open the log from Settings.", ToolTipIcon.Warning); });
        }
        });
    }

    // A name for an app in the eject prompt; an app can exit while it is being listed, so this never throws.
    static string AppLabel(Process p)
    {
        try { string t = p.MainWindowTitle; if (t.Length > 0 && t.Length < 50) return t; } catch { }
        try { return GpuUsers.Nice(p.ProcessName); } catch { return "An app"; }
    }

    void ConfirmAndEject(string name, List<string> warn, bool serious, string text, List<Process> apps, List<string> background)
    {
        if (apps.Count > 0)
        {
            string list = "";
            int listed = 0;
            foreach (Process p in apps)
            {
                if (listed++ >= 8) { list += "\n\u2022 and " + (apps.Count - 8) + " more"; break; }
                list += "\n\u2022 " + AppLabel(p);
            }
            text = "Using the eGPU now:" + list + "\n\n" + text;
            serious = true;
        }
        if (background.Count > 0)
        {
            List<string> nice = new List<string>();
            foreach (string b in background) { string n = GpuUsers.Nice(b); if (!nice.Contains(n)) nice.Add(n); }
            string more = nice.Count > 5 ? " and " + (nice.Count - 5) + " more" : "";
            if (nice.Count > 5) nice.RemoveRange(5, nice.Count - 5);
            text += "\n\nAlso running in the background: " + string.Join(", ", nice.ToArray()) + more + ".";
        }
        bool closeFirst = false;
        if (apps.Count > 0)      // shown even with ConfirmEject=false: closing apps always needs a yes
        {
            using (ModernDialog d = new ModernDialog("Eject eGPU", "Eject " + name + "?", text,
                new string[] { "Close and eject", "Eject anyway", "Cancel" }, 0, 2, 2, false))
            {
                d.ShowDialog();
                if (d.Picked != 0 && d.Picked != 1) return;
                closeFirst = d.Picked == 0;
            }
        }
        else if (cfg.ConfirmEject)
        {
            using (AskForm ask = new AskForm("Eject eGPU", "Eject " + name + "?", text, "Eject", "Cancel", !serious, serious))
            {
                ask.ShowDialog();
                if (!ask.Accepted) return;
            }
        }
        Log("Eject requested for " + name + (warn.Count > 0 ? " [" + string.Join(" | ", warn.ToArray()) + "]" : "") + ".");
        ejecting = true;
        ejectItem.Enabled = false;
        SetTip("Ejecting " + name + "...");
        Notify(30000, closeFirst ? "Closing apps, then ejecting" : "Ejecting...", "Keep the cable plugged in until this says it is safe.", ToolTipIcon.Info);
        ThreadPool.QueueUserWorkItem(delegate
        {
            Probe.Paused = true;
            Probe.Stop();    // unblocks a read in progress
            Probe.Restart(); // then waits for it, and makes sure no reader is left
            if (closeFirst)
            {
                List<string> open = GpuUsers.Close(apps);
                if (open.Count > 0)
                {
                    string still = "Still open: " + string.Join(", ", open.ToArray()) + ". Save your work, close it, then eject again.";
                    Log("Eject stopped. " + still);
                    try { sync.BeginInvoke(new MethodInvoker(delegate { FinishEject(name, still); })); } catch { Probe.Paused = false; ejecting = false; }
                    return;
                }
            }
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
            try { sync.BeginInvoke(new MethodInvoker(delegate { FinishEject(name, err); })); } catch { Probe.Paused = false; ejecting = false; }
        });
    }

    void FinishEject(string name, string err)
    {
        Probe.Paused = false;
        ejecting = false;     // polling resumes and will show "No eGPU detected" once it is gone
        wake.Set();           // check right away
        if (err == null) safeToUnplug = true;
        if (err == null) { link = Link.Gone; Notify(8000, "Safe to unplug", name + " has been ejected.", ToolTipIcon.Info); }
        else Notify(12000, "Could not eject the eGPU", "Something is still using it. Close any games or apps that use it and try again. Click here to open the log.", ToolTipIcon.Warning, delegate { OpenLog(); });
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
    static string CreateTask(bool elevated) { return CreateTask(elevated, TaskName, true, ""); }

    static string CreateTask(bool elevated, string taskName, bool atLogon, string arguments)
    {
        string user = WindowsIdentity.GetCurrent().Name;
        string exe = Application.ExecutablePath;
        string xml =
            "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
            "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
            "  <RegistrationInfo><Description>eGPU Status tray app</Description></RegistrationInfo>\r\n" +
            (atLogon ? "  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + Xml(user) + "</UserId><Delay>PT15S</Delay></LogonTrigger></Triggers>\r\n" : "") +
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
            "  <Actions Context=\"Author\"><Exec><Command>" + Xml(exe) + "</Command>" + (arguments.Length > 0 ? "<Arguments>" + arguments + "</Arguments>" : "") +
            "<WorkingDirectory>" + Xml(Path.GetDirectoryName(exe)) + "</WorkingDirectory></Exec></Actions>\r\n" +
            "</Task>\r\n";
        string tmp = Path.Combine(Path.GetTempPath(), "egpu-status-task.xml");
        try
        {
            File.WriteAllText(tmp, xml, Encoding.Unicode);      // schtasks wants UTF-16
            string o;
            int rc = RunSchtasks("/Create /TN \"" + taskName + "\" /XML \"" + tmp + "\" /F", out o);
            return rc == 0 ? null : o;
        }
        catch (Exception ex) { return ex.Message; }
        finally { try { File.Delete(tmp); } catch { } }
    }

    // ---- "Always run as administrator" ----
    // A second task with no trigger, started on demand: it runs this exe elevated without a UAC prompt.
    const string AdminTask = "eGPU-Status-Admin";
    static string AdminFlag { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "runadmin.txt"); } }

    // The task XML escapes characters such as & in the path.
    static bool PointsHere(string xml)
    {
        return xml.IndexOf(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0
            || xml.IndexOf(Xml(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static bool AdminTaskReady()
    {
        string xml;
        return RunSchtasks("/Query /TN \"" + AdminTask + "\" /XML", out xml) == 0 && PointsHere(xml);
    }

    // Called before the single-instance check. True = an elevated copy is starting, so this one must quit.
    public static bool HandOverToAdmin()
    {
        if (!File.Exists(AdminFlag) || IsAdmin()) return false;
        string o;
        if (AdminTaskReady() && RunSchtasks("/Run /TN \"" + AdminTask + "\"", out o) == 0) return true;
        return StartElevated() == null;      // the task is missing (folder moved?): ask Windows once
    }

    static string StartElevated()
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, "--restart");
            psi.Verb = "runas";
            Process.Start(psi);
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    void SaveAlways(bool on)
    {
        try { if (on) File.WriteAllText(AdminFlag, "1"); else File.Delete(AdminFlag); }
        catch (Exception ex) { Log("Could not save the administrator setting: " + ex.Message); }
    }

    // Says why, then restarts elevated if wanted. False = stay as we are.
    bool AskForAdmin(string why)
    {
        using (ModernDialog d = new ModernDialog("Administrator needed", "Restart as administrator?",
            why + "\n\nAlways: opens as administrator every time. Windows asks once.\n"
            + "Just this time: only until you close the app.\n\nChoose Always only if you trust this folder, because anything that replaces eGPU-Status.exe would also run as administrator.",
            new string[] { "Always", "Just this time", "Not now" }, 0, 2, 2, false))
        {
            d.ShowDialog();
            if (d.Picked != 0 && d.Picked != 1) return false;
            if (d.Picked == 0) SaveAlways(true);
            string err = StartElevated();
            if (err != null)
            {
                if (d.Picked == 0) SaveAlways(false);
                Log("Restart as administrator cancelled or failed: " + err);
                return false;
            }
        }
        Quit();
        return true;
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

    // ---- Resizable BAR (driver setting, see RebarDrs). The helper process does the work; this side only starts it and shows the result. ----
    string RebarRun(string action, out string error)
    {
        error = "";
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, "--rebar " + action);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            using (Process pr = Process.Start(psi))
            {
                if (pr == null) { error = "could not start the helper"; return ""; }
                if (!pr.WaitForExit(30000)) { try { pr.Kill(); } catch { } error = "it did not finish in time"; return ""; }
                string o = pr.StandardOutput.ReadToEnd();
                Match e = Regex.Match(o, @"error=([^\r\n]*)");
                if (e.Success) error = e.Groups[1].Value.Trim();
                Match m = Regex.Match(o, @"state=(\w+)");
                if (!m.Success) { if (error.Length == 0) error = "no answer from the helper"; return ""; }
                return m.Groups[1].Value == "unknown" ? "" : m.Groups[1].Value;
            }
        }
        catch (Exception ex) { error = ex.Message; return ""; }
    }

    // Resizable BAR needs a card that supports it. Unknown or older names (GTX, RTX 20 series, Quadro, Titan) are treated as "no".
    static bool RebarCapable(string name)
    {
        if (string.IsNullOrEmpty(name) || Regex.IsMatch(name, "Quadro|Titan|GTX", RegexOptions.IgnoreCase)) return false;
        if (Regex.IsMatch(name, @"RTX.*\b(Ada|Blackwell)\b", RegexOptions.IgnoreCase)) return true;      // RTX 2000 Ada, RTX PRO 4000 Blackwell: the number alone would say "20"
        Match m = Regex.Match(name, @"RTX\s*(\d{2})\d{2}(?!\d)", RegexOptions.IgnoreCase);      // GeForce RTX 3050 ... 5090 (also "4090D")
        if (m.Success) return int.Parse(m.Groups[1].Value) >= 30;
        return Regex.IsMatch(name, @"RTX\s*(A\d{3,4}|PRO\b)", RegexOptions.IgnoreCase);      // RTX A-series and RTX PRO workstation cards
    }

    void RebarText()
    {
        if (rebarItem == null) return;
        string s = rebarState == "off" ? "Off" : (rebarState == "default" ? "Driver default" : (rebarState == "on" ? "On" : (rebarState == "mixed" ? "Mixed" : "")));
        bool working = rebarChanging && s.Length > 0;
        rebarItem.Text = working ? "Resizable BAR  \u00B7  Working" : (s.Length == 0 ? "Resizable BAR" : "Resizable BAR  \u00B7  " + s);
        // Shown only when BOTH are true: the driver has the setting and could read it ("unsupported", an unreadable driver or no
        // NVIDIA driver all give an empty s), and the connected card is a model that can use Resizable BAR (GeForce RTX 30 series
        // or newer, RTX A / PRO / Ada / Blackwell workstation cards). Otherwise the item is hidden and nothing can be written.
        bool usable = s.Length > 0 && rebarGpu;
        rebarItem.Available = usable;
        rebarItem.Enabled = usable && !working;
    }

    // Reads the state in the background (reading needs no administrator rights); the text updates when the answer comes.
    void RebarRefresh()
    {
        RebarText();
        if (rebarBusy) return;
        rebarBusy = true;
        ThreadPool.QueueUserWorkItem(delegate
        {
            string err;
            string state = RebarRun("status", out err);
            Ui(delegate
            {
                rebarBusy = false;
                if (state == "unsupported")
                {
                    if (rebarState != state) Log("Resizable BAR: this NVIDIA driver does not offer the setting, so the menu item stays hidden.");
                    rebarState = state; RebarText();
                }
                else if (state.Length > 0) { rebarState = state; rebarErrLogged = ""; RebarText(); }
                else if (err.Length > 0 && err != rebarErrLogged) { rebarErrLogged = err; Log("Resizable BAR state not read: " + err); }
            });
        });
    }

    void RebarToggle()
    {
        if (rebarBusy || pstateBusy || ejecting) return;      // one driver change at a time (here and in GPU power mode), and none while an eject runs
        if (!rebarGpu || !(rebarState == "off" || rebarState == "default" || rebarState == "on" || rebarState == "mixed")) return;      // hidden item: never write
        if (!IsAdmin())
        {
            Notify(7000, "Resizable BAR", "Changing it needs administrator rights. Turn on \"Always run as administrator\" in Settings and restart.", ToolTipIcon.Info);
            return;
        }
        string action = rebarState == "off" ? "default" : "off";
        string rmem = Path.Combine(exeDir, "linkpower.txt");
        if (action == "off" && !PowerLink.RememberOnce(rmem, "rebar", rebarState))      // never change what cannot be put back (Restore Windows defaults)
        {
            Log("Resizable BAR was not changed: the earlier setting could not be saved.");
            Notify(7000, "Resizable BAR", "Nothing was changed: the app could not save your earlier setting in its folder. Move the app to a folder you can write to.", ToolTipIcon.Warning);
            return;
        }
        rebarBusy = true;
        rebarChanging = true;
        RebarText();      // shows \"Working\" right away
        ThreadPool.QueueUserWorkItem(delegate
        {
            string err;
            string state = RebarRun(action, out err);
            if (err.Length > 0)
            {
                // The change failed or only half worked: ask the driver again (in a fresh helper) so the menu never shows a state
                // that was not saved.
                string err2;
                string again = RebarRun("status", out err2);
                if (again.Length > 0) state = again;
            }
            Ui(delegate
            {
                rebarBusy = false;
                rebarChanging = false;
                if (state.Length > 0) rebarState = state;
                RebarText();
                string want = action == "off" ? "off" : "default";
                if (err.Length > 0)
                {
                    Log("Resizable BAR could not be changed: " + err);
                    Notify(7000, "Resizable BAR", "It could not be changed. Details are in the log.", ToolTipIcon.Warning);
                }
                else if (state != want)
                {
                    Log("Resizable BAR driver setting is " + (state.Length == 0 ? "not readable" : state) + " after asking for " + want + ".");
                    Notify(8000, "Resizable BAR", action == "off"
                        ? "The driver did not end up fully off, so some games may still use Resizable BAR. The menu shows what the driver holds."
                        : "The driver did not return to its own setting. The menu shows what the driver holds.", ToolTipIcon.Warning);
                }
                else
                {
                    Log("Resizable BAR driver setting is now: " + state + " (asked for " + action + ").");
                    if (action == "default") PowerLink.Forget(rmem, "rebar");      // back at the driver's own value: nothing left to restore
                    Notify(7000, action == "off" ? "Resizable BAR off" : "Resizable BAR back to default",
                        action == "off" ? "Off for all games in the driver. Restart a game for it to take effect." : "NVIDIA's own setting is back. Restart a game for it to take effect.", ToolTipIcon.Info);
                }
            });
        });
    }

    // ---- Link State Power Management and USB selective suspend (Windows power plan, see PowerLink). Reading and writing take a moment at most, so no helper thread. ----
    void LinkTextOne(ToolStripMenuItem item, string name, PowerLink.Setting it)
    {
        if (item == null) return;
        string s = PowerLink.State(it);
        string t = s == "off" ? "Off" : (s == "on" ? "On" : (s == "moderate" ? "Moderate" : (s == "maximum" ? "Maximum" : (s == "mixed" ? "Mixed" : ""))));
        item.Text = t.Length == 0 ? name : name + "  \u00B7  " + t;
        // Shown only when Windows gives the value for the current power plan; otherwise the item is hidden and nothing can be written.
        item.Available = t.Length > 0;
        item.Enabled = t.Length > 0;
        if (t.Length == 0 && linkMissLogged.IndexOf(name + ";") < 0)
        {
            linkMissLogged += name + ";";
            Log(name + ": Windows does not give the value for the current power plan, so the menu item stays hidden.");
        }
    }

    void LinkText()
    {
        LinkTextOne(linkItem, "Link State Power", PowerLink.Link);
        LinkTextOne(usbItem, "USB Selective Suspend", PowerLink.Usb);
    }

    void LinkToggle(PowerLink.Setting it, string title)
    {
        string before = PowerLink.State(it);
        if (before.Length == 0) return;      // hidden item: never write
        bool off = before != "off";      // anything but Off is switched to Off; Off puts back what was there
        bool denied, notKept;
        string err = PowerLink.Set(it, off, Path.Combine(exeDir, "linkpower.txt"), out denied, out notKept);
        string now = PowerLink.State(it);      // read back: the menu shows what Windows holds, not what was asked for
        LinkText();
        if (err.Length > 0)
        {
            Log(title + " could not be changed: " + err);
            Notify(7000, title, denied
                ? "Windows did not allow the change. Turn on \"Always run as administrator\" in Settings and restart."
                : (notKept ? "Nothing was changed: the app could not save your earlier setting in its folder. Move the app to a folder you can write to."
                           : "It could not be changed. Details are in the log."), ToolTipIcon.Warning);
        }
        else if (off ? now != "off" : now == "off")
        {
            Log(title + ": asked for " + (off ? "off" : "the earlier setting") + " but Windows reports " + (now.Length == 0 ? "nothing" : now) + ".");
            Notify(8000, title, "Windows did not keep the change (a policy or the PC maker's software may control it). The menu shows the real state.", ToolTipIcon.Warning);
        }
        else
        {
            Log(title + " is now " + now + " (asked for " + (off ? "off" : "the earlier setting") + ").");
            int shown = PowerLink.Expose(it, Path.Combine(exeDir, "linkpower.txt"));      // only after the change worked: list it in Power Options too (see PowerLink.Expose)
            if (shown == 1) Log(title + " is now listed in Power Options > Change advanced power settings (it was hidden there).");
            else if (shown < 0) Log(title + ": it could not be made visible in Power Options (administrator rights are needed). The setting itself was changed.");
            Notify(6000, title + (off ? " off" : " back"),
                (off ? "Windows keeps this connection awake in the current power plan, on battery and plugged in. It can use a little more battery."
                     : "The earlier setting is back in the current power plan.")
                + (shown == 1 ? " It is now also listed in Power Options; reopen that window to see it." : ""), ToolTipIcon.Info);
        }
    }

    // ---- GPU power mode (NVIDIA "Power management mode" in the global profile, see RebarDrs.RunPstate). The helper process does the work. ----
    bool PstateRun(string args, out string state, out int value, out string error)
    {
        state = ""; value = 0; error = "";
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, "--power " + args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            using (Process pr = Process.Start(psi))
            {
                if (pr == null) { error = "could not start the helper"; return false; }
                if (!pr.WaitForExit(30000)) { try { pr.Kill(); } catch { } error = "it did not finish in time"; return false; }
                string o = pr.StandardOutput.ReadToEnd();
                Match e = Regex.Match(o, @"error=([^\r\n]*)");
                if (e.Success) error = e.Groups[1].Value.Trim();
                Match m = Regex.Match(o, @"state=(\w+);value=(\d+)");
                if (!m.Success) { if (error.Length == 0) error = "no answer from the helper"; return false; }
                state = m.Groups[1].Value == "unknown" ? "" : m.Groups[1].Value;
                value = int.Parse(m.Groups[2].Value);
                return state.Length > 0;
            }
        }
        catch (Exception ex) { error = ex.Message; return false; }
    }

    string PstateKey()
    {
        if (pstateState == "default") return "default";
        if (pstateState == "set") return pstateValue == 5 ? "optimal" : (pstateValue == 0 ? "adaptive" : (pstateValue == 1 ? "max" : ""));
        return "";
    }

    static string PstateToken(string state, int value) { return state == "set" ? value.ToString() : "default"; }      // how a driver value is written in linkpower.txt

    static string PstateShort(string key) { return key == "max" ? "Max" : (key == "adaptive" ? "Adaptive" : (key == "optimal" ? "Optimal" : "Default")); }

    // Menu item text, check mark and visibility. Hidden until the driver's value has been read (no NVIDIA driver: it stays hidden).
    void PstateText()
    {
        if (powerItem == null) return;
        string key = PstateKey();
        bool known = pstateState.Length > 0;
        powerItem.Text = pstateChanging && known ? "GPU Power Mode  \u00B7  Working"
            : (!known ? "GPU Power Mode" : "GPU Power Mode  \u00B7  " + (key.Length > 0 ? PstateShort(key) : "Other"));      // "Other": a value set elsewhere that the menu does not offer
        powerItem.Available = known;
        powerItem.Enabled = known && !pstateChanging;
        for (int i = 0; i < powerChoices.Length; i++) powerChoices[i].Checked = key.Length > 0 && PstateKeys[i] == key;
    }

    static string PstateName(string key) { return key == "max" ? "Maximum performance" : (key == "adaptive" ? "Adaptive" : (key == "optimal" ? "Optimal power" : (key == "other" ? "a value set elsewhere" : "the driver's default"))); }

    // Reads the state in the background (reading needs no administrator rights); the Settings row redraws when the answer comes.
    void PstateRefresh()
    {
        if (pstateBusy) return;
        pstateBusy = true;
        ThreadPool.QueueUserWorkItem(delegate
        {
            string s, e; int v;
            bool ok = PstateRun("status", out s, out v, out e);
            Ui(delegate
            {
                pstateBusy = false;
                if (ok) { pstateState = s; pstateValue = v; pstateErrLogged = ""; }
                else if (e != pstateErrLogged) { pstateErrLogged = e; Log("GPU power mode: could not be read (" + e + ")."); }
                PstateText();
                string pend = pstatePending;      // a choice made while this read was running
                pstatePending = null;
                if (pend != null) PstateSet(pend);
            });
        });
    }

    void PstateSet(string key)
    {
        if (ejecting) return;
        if (pstateBusy) { if (!pstateChanging) pstatePending = key; return; }      // a read is running: this choice is applied when it ends
        if (pstateState.Length > 0 && PstateKey() == key) return;      // already what the driver holds: nothing to write
        if (rebarChanging) { Notify(5000, "GPU power mode", "Resizable BAR is being changed. Try again in a moment.", ToolTipIcon.Info); return; }
        if (!IsAdmin())
        {
            Notify(7000, "GPU power mode", "Changing it needs administrator rights. Turn on \"Always run as administrator\" in Settings and restart.", ToolTipIcon.Info);
            return;
        }
        string args = key == "default" ? "default" : "set " + (key == "max" ? "1" : (key == "adaptive" ? "0" : "5"));
        string memory = Path.Combine(exeDir, "linkpower.txt");
        pstateBusy = true;
        pstateChanging = true;
        PstateText();
        ThreadPool.QueueUserWorkItem(delegate
        {
            string s0 = "", e0 = "", s1 = "", e1 = "";
            int v0 = 0, v1 = 0;
            bool ok0 = PstateRun("status", out s0, out v0, out e0);
            // Never change what cannot be put back: the earlier value is saved first (the first one only). Going back to Default needs no copy.
            bool kept = ok0 && PowerLink.RememberOnce(memory, "pstate", s0 == "set" ? v0.ToString() : "default");
            bool refused = !ok0 || (!kept && key != "default");
            bool ok1 = false;
            if (!refused) ok1 = PstateRun(args, out s1, out v1, out e1);
            Ui(delegate
            {
                pstateBusy = false;
                pstateChanging = false;
                if (refused)
                {
                    if (ok0) { pstateState = s0; pstateValue = v0; }
                    Log("GPU power mode could not be changed: " + (!ok0 ? e0 : "the earlier value could not be saved, so nothing was changed") + ".");
                    Notify(7000, "GPU power mode", !ok0 ? "It could not be read. Details are in the log."
                        : "Nothing was changed: the app could not save your earlier setting in its folder. Move the app to a folder you can write to.", ToolTipIcon.Warning);
                }
                else
                {
                    if (s1.Length > 0) { pstateState = s1; pstateValue = v1; }
                    if (!ok1 || e1.Length > 0)
                    {
                        Log("GPU power mode could not be changed: " + e1 + ".");
                        Notify(7000, "GPU power mode", e1.IndexOf("administrator") >= 0 ? "Windows did not allow the change. Turn on \"Always run as administrator\" in Settings and restart."
                            : "It could not be changed. Details are in the log.", ToolTipIcon.Warning);
                    }
                    else if (PstateKey() != key)
                    {
                        Log("GPU power mode: asked for " + key + " but the driver reports " + pstateState + " " + pstateValue + ".");
                        Notify(8000, "GPU power mode", "The driver did not keep the change. The menu shows what it holds.", ToolTipIcon.Warning);
                    }
                    else
                    {
                        // Record what the app applied, so Restore only undoes this and never a later change made by hand. Back at the value from
                        // before the app's first change: nothing is left to restore.
                        string orig = PowerLink.Saved(memory, "pstate"), tok = PstateToken(s1, v1);
                        if (orig != null && orig == tok) { PowerLink.Forget(memory, "pstate"); PowerLink.Forget(memory, "pstateapp"); }
                        else PowerLink.Replace(memory, "pstateapp", tok);
                        Log("GPU power mode is now " + PstateName(key) + " (was " + (ok0 ? PstateName(s0 == "set" ? (v0 == 5 ? "optimal" : (v0 == 0 ? "adaptive" : (v0 == 1 ? "max" : "other"))) : "default") : "unknown") + ").");
                        Notify(6000, "GPU power mode", PstateName(key) + ". Games read it when they start; a game with its own profile keeps that one."
                            + (key == "max" ? " It keeps the GPU clocks high, so it runs warmer and uses more power at idle. Default undoes it." : ""), ToolTipIcon.Info);
                    }
                }
                PstateText();
                if (settings != null) settings.Invalidate(true);
            });
        });
    }

    // ---- Restore Windows defaults (right-click > Power Management). Asks first; Cancel is the default button. Two choices:
    //  "Restore earlier": puts back what this app changed, from the values saved before each change; what you changed yourself since is left alone.
    //  "Windows defaults": sets everything this app can change to Windows' own or usual value, whatever it is now.
    // The work runs in the background (a driver helper can take a while). While it runs the driver flags are set, so no other driver change,
    // no read and no eject starts in between. ----
    volatile bool restoring;

    static string RestoreText(string file)
    {
        List<string> saved = new List<string>();
        PowerLink.Preview(file, saved);
        if (PowerLink.Saved(file, "pstate") != null) saved.Add("GPU power mode");
        if (PowerLink.Saved(file, "rebar") != null) saved.Add("Resizable BAR");
        return "Undo app changes: puts back only what this app changed. Anything you changed yourself is left alone.\n"
            + (saved.Count > 0 ? "Saved to undo now: " + string.Join(", ", saved.ToArray()) + "." : "Nothing is saved to undo right now.")
            + "\n\nReset to defaults: sets these to Windows' own values:\n"
            + "   - Game Mode: On\n"
            + "   - Link State Power: Moderate\n"
            + "   - USB Selective Suspend: Enabled\n"
            + "   - GPU Power Mode: Default\n"
            + "   - Resizable BAR: Default (also clears per-game choices)\n\n"
            + "The GPU items need administrator. Cancel changes nothing.";
    }

    void RestoreDefaults()
    {
        if (ejecting || restoring) return;
        if (pstateBusy || rebarBusy || rebarChanging)
        {
            Notify(5000, "Windows defaults", "A driver change is running. Try again in a moment.", ToolTipIcon.Info);
            return;
        }
        string file = Path.Combine(exeDir, "linkpower.txt");
        bool reset;
        using (ModernDialog d = new ModernDialog("Restore Windows defaults", "Put the Windows settings back?", RestoreText(file),
            new string[] { "Undo app changes", "Reset to defaults", "Cancel" }, 0, 2, 2, false))
        {
            d.ShowDialog();
            if (d.Picked != 0 && d.Picked != 1) return;
            reset = d.Picked == 1;
        }
        if (ejecting || restoring || pstateBusy || rebarBusy || rebarChanging)      // the dialog is modal but the app keeps running: look again
        {
            Notify(5000, "Windows defaults", "Something changed while you decided (an eject or a driver change started). Nothing was changed; try again in a moment.", ToolTipIcon.Info);
            return;
        }
        restoring = true;
        pstateBusy = true; pstateChanging = true;      // block other reads and changes of the GPU power mode and Resizable BAR, and an eject
        rebarBusy = true; rebarChanging = true;
        PstateText();
        RebarText();
        bool admin = IsAdmin();
        ThreadPool.QueueUserWorkItem(delegate
        {
            List<string> done = new List<string>(), failed = new List<string>();
            try { RestoreWork(file, reset, admin, done, failed); }
            catch (Exception ex) { Log("Restore Windows defaults stopped early: " + ex.Message); failed.Add("the rest (details are in the log)"); }
            Ui(delegate
            {
                restoring = false;
                pstateBusy = false; pstateChanging = false;
                rebarBusy = false; rebarChanging = false;
                PstateText();
                RebarText();
                LinkText();
                string text = done.Count > 0 ? "Put back: " + string.Join(", ", done.ToArray()) + "."
                    : (failed.Count > 0 ? "" : (reset ? "Everything this app can change was already at Windows' defaults." : "There was nothing to put back."));
                if (failed.Count > 0) text += (text.Length > 0 ? " " : "") + "Could not put back: " + string.Join(", ", failed.ToArray()) + ". Details are in the log.";
                Log("Restore Windows defaults (" + (reset ? "Windows defaults" : "earlier values") + "): " + (done.Count > 0 ? "put back " + string.Join(", ", done.ToArray()) : "nothing to put back")
                    + (failed.Count > 0 ? "; could not put back " + string.Join(", ", failed.ToArray()) : "") + ".");
                Notify(8000, "Windows defaults", text, failed.Count > 0 ? ToolTipIcon.Warning : ToolTipIcon.Info);
            });
        });
    }

    // Runs on a worker thread. Order: Windows side first (Game Mode, power plans, Power Options entries), then the two driver settings.
    void RestoreWork(string file, bool reset, bool admin, List<string> done, List<string> failed)
    {
        PowerLink.RestoreSaved(file, done, failed);      // from the saved values; a hand-made change since is left alone
        if (reset)
        {
            PowerLink.ResetGame(done, failed);
            PowerLink.ResetUsual(file, done, failed);
        }
        RestorePstate(file, reset, admin, done, failed);
        RestoreRebar(file, reset, admin, done, failed);
    }

    // GPU power mode. Earlier: back to the value from before the app's first change, only while the driver still holds the value the app applied.
    // Windows defaults: removed from the global profile (the driver's own value), whatever it holds now.
    void RestorePstate(string file, bool reset, bool admin, List<string> done, List<string> failed)
    {
        string psaved = PowerLink.Saved(file, "pstate"), papp = PowerLink.Saved(file, "pstateapp");
        int pn;
        if (psaved != null && !(psaved == "default" || (int.TryParse(psaved, out pn) && pn >= 0 && pn <= 5)))      // damaged line: nothing to put back
        { PowerLink.Forget(file, "pstate"); PowerLink.Forget(file, "pstateapp"); psaved = null; papp = null; }
        if (psaved == null && !reset) { if (papp != null) PowerLink.Forget(file, "pstateapp"); return; }      // nothing to put back; a left-over applied value is dropped
        string cs, ce; int cv;
        if (!PstateRun("status", out cs, out cv, out ce))
        {
            Log("GPU power mode could not be read for the restore: " + ce + ".");
            if (psaved != null || pstateState.Length > 0) failed.Add("GPU power mode");      // no NVIDIA driver and nothing saved: nothing to report
            return;
        }
        pstateState = cs; pstateValue = cv;
        string want = reset ? "default" : psaved, cur = PstateToken(cs, cv);
        if (cur == want) { PowerLink.Forget(file, "pstate"); PowerLink.Forget(file, "pstateapp"); return; }      // already there
        if (!reset && papp != null && cur != papp)      // not what the app applied: it was changed since (by hand), so it is left alone
        {
            Log("GPU power mode left as it is: the driver holds " + cur + ", not the value the app applied (" + papp + ").");
            PowerLink.Forget(file, "pstate"); PowerLink.Forget(file, "pstateapp");
            return;
        }
        if (!admin) { failed.Add("GPU power mode (administrator rights are needed)"); return; }
        string ps, pe; int pv;
        bool ran = PstateRun(want == "default" ? "default" : "set " + want, out ps, out pv, out pe);
        if (ran && pe.Length == 0 && PstateToken(ps, pv) == want)
        {
            pstateState = ps; pstateValue = pv;
            PowerLink.Forget(file, "pstate"); PowerLink.Forget(file, "pstateapp");
            done.Add("GPU power mode");
            Log("GPU power mode put back to " + (want == "default" ? "the driver's default" : "driver value " + want) + " (it was " + cur + ").");
        }
        else
        {
            if (ps.Length > 0) { pstateState = ps; pstateValue = pv; }
            Log("GPU power mode could not be put back: " + (pe.Length > 0 ? pe : "the driver did not keep it") + ".");
            failed.Add("GPU power mode");
        }
    }

    // Resizable BAR. The driver is read first (it does not depend on an eGPU being connected: the setting lives in the driver), and the result
    // is checked. Earlier: only a Resizable BAR the app switched Off from Default goes back. Windows defaults: back to the driver's own whatever it is.
    void RestoreRebar(string file, bool reset, bool admin, List<string> done, List<string> failed)
    {
        string rsaved = PowerLink.Saved(file, "rebar");
        if (rsaved == null && !reset) return;
        string err;
        string st = RebarRun("status", out err);
        if (st.Length == 0)
        {
            Log("Resizable BAR could not be read for the restore: " + err + ".");
            if (rsaved != null || rebarState.Length > 0) failed.Add("Resizable BAR");      // the saved line stays, so the next try can still do it
            return;
        }
        rebarState = st;
        if (st == "unsupported" || st == "default") { PowerLink.Forget(file, "rebar"); return; }      // no such setting, or already the driver's own
        if (!reset && !(st == "off" && rsaved == "default"))
        {
            Log("Resizable BAR left as it is: the driver holds " + st + ", and this app only undoes its own Off from Default.");
            PowerLink.Forget(file, "rebar");      // changed since by hand, or it was not Default before: nothing this app can put back
            return;
        }
        if (!admin) { failed.Add("Resizable BAR (administrator rights are needed)"); return; }
        string err2;
        string after = RebarRun("default", out err2);
        if (after.Length > 0) rebarState = after;
        if (err2.Length == 0 && after == "default")
        {
            PowerLink.Forget(file, "rebar");
            done.Add("Resizable BAR");
            Log("Resizable BAR put back to the driver's default (it was " + st + ").");
        }
        else
        {
            Log("Resizable BAR could not be put back: " + (err2.Length > 0 ? err2 : "the driver reports " + (after.Length == 0 ? "nothing" : after)) + ".");
            failed.Add("Resizable BAR");
        }
    }

    void OpenProfileInspector()
    {
        string path = FindProfileInspector();
        if (path == null)
        {
            if (!string.IsNullOrEmpty(cfg.ProfileInspectorPath))      // a path was set on purpose: don't guess, just say it is wrong
            {
                Notify(6000, "NVIDIA Profile Inspector", "It was not found in the folder you chose in config.ini.", ToolTipIcon.Warning);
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
            Notify(6000, "NVIDIA Profile Inspector", "Could not open it. See the log for details.", ToolTipIcon.Error);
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
                gpuChoiceMenu.Items.Add(UiTheme.Sep());
                gpuChoiceMenu.Items.Add(DisabledItem("Applies when the app restarts"));
                gpuChoiceMenu.Items.Add(DisabledItem("Some apps ignore this choice"));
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
                    item.ToolTipText = "Click to choose the GPU for this app";
                    item.Click += delegate { ChooseGpu(path, name, pref); };
                    programsItem.DropDownItems.Add(item);
                }
            }
            programsItem.DropDownItems.Add(UiTheme.Sep());
            programsItem.DropDownItems.Add(DisabledItem("Click an app to choose its GPU"));
            programsItem.DropDownItems.Add(DisabledItem("System and Store apps aren't listed"));
            programsItem.DropDownItems.Add(DisabledItem("Some apps ignore this choice"));
            UiTheme.Style(programsItem.DropDownItems);
            NoteMemory("listing programs");
        }
        catch (Exception ex)
        {
            Log("Could not list apps: " + ex.Message);
            programsItem.DropDownItems.Clear();
            programsItem.DropDownItems.Add(DisabledItem("Couldn't list apps"));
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
                Notify(6000, "App graphics", "Couldn't change it. See the log for details.", ToolTipIcon.Warning);
                return;
            }
            if (string.Equals(oldData, newData, StringComparison.Ordinal))
            {
                Log("Graphics preference for " + path + " is already " + GpuPrefs.PrefText(value) + "; nothing changed.");
                Notify(3000, "App graphics", name + " is already set to that.", ToolTipIcon.Info);
                return;
            }
            Log("Graphics preference for " + path + ": " + (oldData ?? "(none)") + " -> " + newData + ".");

            string what = value == 2 ? "the eGPU" : value == 1 ? "the iGPU" : "the GPU Windows picks";
            if (!GpuPrefs.IsRunning(path))
            {
                Notify(7000, "App graphics", name + " will use " + what + " the next time it opens. Some apps ignore this and pick their own GPU; if so, use the app's own graphics settings.", ToolTipIcon.Info);
                return;
            }
            bool close;
            using (AskForm dialog = new AskForm("App graphics", name + " will use " + what + " next time it opens.",
                "Close all its windows now so the change applies when you reopen it? Unsaved work may be lost. Some apps ignore this choice and pick their own GPU; if so, use the app's own graphics settings.", "Close app", "Leave open"))
            {
                dialog.ShowDialog();
                close = dialog.Accepted;
            }
            Log("Close prompt for " + path + ": " + (close ? "you chose Close app." : "you chose Leave open."));
            if (!close) return;

            Notify(3000, "App graphics", "Closing " + name + "\u2026", ToolTipIcon.Info);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string result;
                int windows = 0;
                try { result = GpuPrefs.CloseApp(path, name, out windows); }
                catch (Exception ex) { result = "Couldn't close " + name + ": " + ex.Message; }
                Log("Close of " + path + ": " + result + " (asked " + windows + " window(s) to close)");
                try { sync.BeginInvoke(new MethodInvoker(delegate { Notify(6000, "App graphics", result, ToolTipIcon.Info); })); } catch { }
            });
        }
        catch (Exception ex)
        {
            Log("Graphics preference error for " + path + ": " + ex.Message);
            Notify(6000, "App graphics", "Something went wrong. See the log for details.", ToolTipIcon.Warning);
        }
    }

    // ---- optional automatic download of NVIDIA Profile Inspector (only after you confirm) ----
    const string InspectorReleasesPage = "https://github.com/Orbmu2k/nvidiaProfileInspector/releases";
    const string InspectorLatestStable = "https://github.com/Orbmu2k/nvidiaProfileInspector/releases/latest/download/nvidiaProfileInspector.zip";

    void OfferInspectorDownload()
    {
        if (downloadingInspector)
        {
            Notify(3000, "NVIDIA Profile Inspector", "It is already being downloaded...", ToolTipIcon.Info);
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
        Notify(3000, "NVIDIA Profile Inspector", "Downloading...", ToolTipIcon.Info);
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
            Notify(4000, "NVIDIA Profile Inspector", "Downloaded " + tag + ". Opening it...", ToolTipIcon.Info);
            OpenProfileInspector();
            return;
        }
        Notify(8000, "NVIDIA Profile Inspector", "The download did not work. Opening the download page instead.", ToolTipIcon.Warning);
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
            if (File.Exists(LogPath())) Process.Start("explorer.exe", "\"" + LogPath() + "\"");      // never an elevated editor
            else Notify(3000, "No log yet", cfg.Logging ? "Nothing has been logged yet." : "Logging is turned off.", ToolTipIcon.Info);
        }
        catch { }
    }

    void Quit()
    {
        stop.Set();
        Toast.Close_();
        if (settings != null) settings.Close();
        try { SystemEvents.PowerModeChanged -= powerHandler; } catch { }
        try { if (watcher != null) watcher.DestroyHandle(); } catch { }
        tray.Visible = false;
        tray.Dispose();
        try { overlay.Shutdown(); } catch { }
        Probe.Stop();
        Log("Exited.");
        ExitThread();
    }
}

// ================================================================================================================
// OVERLAY: in-game stats box and its hotkey. Ported from the experimental build and redesigned in 1.8.0.
// Top: the game's FPS, 1% low FPS and a frame-time graph. Below: CPU, iGPU and eGPU blocks (usage, temperature, memory).
// The FPS part is a C# 5 port of the ETW (DxgKrnl Present_Info) frame counter used by G-Helper's overlay (GPL-3.0).
// Everything about the eGPU itself comes from the existing NVIDIA reader process (Probe.Read), so the overlay never
// opens an NVIDIA handle and can not block an eject. Written for the C# 5 compiler used by build.bat.
// ================================================================================================================

// ---- overlay settings, saved next to the exe in overlay.txt ----
class OverlayPrefs
{
    public bool Enabled;
    public bool GamesOnly;
    public bool Hotkey = true;    // the hotkeys below switch the overlay on and off
    public uint KeyMods = KeyCombo.DefaultMods;   // keyboard shortcut (Ctrl = 2, Alt = 1, Shift = 4); Ctrl + Alt + Shift + E until it is changed
    public uint KeyVk = KeyCombo.DefaultVk;       // its key; 0 = no keyboard shortcut
    public uint PadMask = 0;                      // gamepad button combination (PadCombo bits); 0 = no gamepad shortcut
    public int PadHoldMs = PadCombo.DefaultHoldMs;    // how long the gamepad combination must be held
    public int Corner = 0;        // 0 top left, 1 top right, 2 bottom left, 3 bottom right
    public int Size = 100;        // percent
    public int Trans = 50;        // background transparency, percent
    public int Color = 0;         // index into EgpuOverlay.Palette
    string path;
    public Action<string> Log;

    public static OverlayPrefs Load(string path, Action<string> log)
    {
        OverlayPrefs p = new OverlayPrefs();
        p.path = path;
        p.Log = log;
        try
        {
            if (!File.Exists(path)) return p;
            foreach (string raw in File.ReadAllLines(path))
            {
                int eq = raw.IndexOf('=');
                if (eq < 0) continue;
                string k = raw.Substring(0, eq).Trim().ToLowerInvariant(), v = raw.Substring(eq + 1).Trim();
                int n;
                if (!int.TryParse(v, out n)) continue;
                switch (k)
                {
                    case "enabled": p.Enabled = n != 0; break;
                    case "gamesonly": p.GamesOnly = n != 0; break;
                    case "hotkey": p.Hotkey = n != 0; break;
                    case "keymods": p.KeyMods = n < 0 ? 0u : (uint)n; break;
                    case "keyvk": p.KeyVk = n < 0 ? 0u : (uint)n; break;
                    case "padbuttons": p.PadMask = n < 0 ? 0u : (uint)n; break;
                    case "padhold": p.PadHoldMs = Math.Max(PadCombo.MinHoldMs, Math.Min(PadCombo.MaxHoldMs, n)); break;
                    case "corner": p.Corner = Math.Max(0, Math.Min(3, n)); break;
                    case "size": p.Size = Math.Max(30, Math.Min(300, n)); break;
                    case "transparency": p.Trans = Math.Max(0, Math.Min(100, n)); break;
                    case "color": p.Color = Math.Max(0, Math.Min(EgpuOverlay.Palette.Length - 1, n)); break;
                }
            }
            // A hand-edited or damaged file must not leave a shortcut that can misfire: an invalid one is dropped.
            if (p.KeyVk != 0)
            {
                string badKey = KeyCombo.CheckShape(p.KeyMods, p.KeyVk);
                if (badKey != null)
                {
                    if (log != null) log("Overlay: the keyboard shortcut saved in " + Path.GetFileName(path) + " is not usable (" + badKey + ") and was dropped.");
                    p.KeyMods = 0;
                    p.KeyVk = 0;
                }
            }
            if (p.PadMask != 0)
            {
                string badPad = PadCombo.Validate(p.PadMask);
                if (badPad != null)
                {
                    if (log != null) log("Overlay: the gamepad shortcut saved in " + Path.GetFileName(path) + " is not usable (" + badPad + ") and was dropped.");
                    p.PadMask = 0;
                }
            }
        }
        catch (Exception e) { if (log != null) log("Overlay: could not read " + Path.GetFileName(path) + ", using defaults (" + e.Message + ")."); }
        return p;
    }

    public void Save()
    {
        try
        {
            string text = string.Join("\r\n", new string[] {
                "enabled=" + (Enabled ? 1 : 0), "gamesonly=" + (GamesOnly ? 1 : 0), "hotkey=" + (Hotkey ? 1 : 0), "corner=" + Corner,
                "size=" + Size, "transparency=" + Trans, "color=" + Color,
                "keymods=" + KeyMods, "keyvk=" + KeyVk, "padbuttons=" + PadMask, "padhold=" + PadHoldMs });
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text);
            File.Copy(tmp, path, true);
            try { File.Delete(tmp); } catch { }
        }
        catch (Exception e) { if (Log != null) Log("Overlay: could not save " + Path.GetFileName(path) + " (" + e.Message + ").");  }
    }
}

// ---- FPS counter: one real-time ETW session on the DxgKrnl provider, counting present events of one process ----
sealed class EtwFps : IDisposable
{
    public static Action<string> Log;

    const uint ERROR_SUCCESS = 0;
    const uint EVENT_CONTROL_CODE_ENABLE_PROVIDER = 1;
    const uint EVENT_CONTROL_CODE_DISABLE_PROVIDER = 0;
    const uint EVENT_TRACE_CONTROL_FLUSH = 3;
    const byte TRACE_LEVEL_INFORMATION = 4;
    const uint PROCESS_TRACE_MODE_REAL_TIME = 0x00000100;
    const uint PROCESS_TRACE_MODE_EVENT_RECORD = 0x10000000;
    const uint PROCESS_TRACE_MODE_RAW_TIMESTAMP = 0x00001000;
    const uint WNODE_FLAG_TRACED_GUID = 0x00020000;
    const uint EVENT_FILTER_TYPE_EVENT_ID = 0x80000200;
    const uint ENABLE_TRACE_PARAMETERS_VERSION_2 = 2;

    // The real Windows build. Environment.OSVersion lies on Windows 10/11 when the exe has no manifest.
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct OSVERSIONINFOEX
    {
        public int dwOSVersionInfoSize, dwMajorVersion, dwMinorVersion, dwBuildNumber, dwPlatformId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szCSDVersion;
        public ushort wServicePackMajor, wServicePackMinor, wSuiteMask;
        public byte wProductType, wReserved;
    }
    [DllImport("ntdll.dll")] static extern int RtlGetVersion(ref OSVERSIONINFOEX v);

    static int WinBuild()
    {
        try
        {
            OSVERSIONINFOEX v = new OSVERSIONINFOEX();
            v.dwOSVersionInfoSize = Marshal.SizeOf(typeof(OSVERSIONINFOEX));
            if (RtlGetVersion(ref v) == 0 && v.dwBuildNumber > 0) return v.dwBuildNumber;
        }
        catch { }
        return Environment.OSVersion.Version.Build;
    }

    static readonly bool IsWin10 = WinBuild() < 22000;
    static readonly Guid DxgKrnlProviderId = IsWin10
        ? new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9")
        : new Guid("802EC45A-1E99-4B83-9920-87C98277BA9D");
    static readonly Guid FlipProviderId = new Guid("802EC45A-1E99-4B83-9920-87C98277BA9D");
    static readonly ushort EVENT_DXGKRNL_PRESENT_INFO = (ushort)(IsWin10 ? 42 : 184);
    static readonly ulong DXGKRNL_KEYWORD_PRESENT = IsWin10 ? 0UL : 0x0000000008000000UL;

    // Own session name, so it never collides with G-Helper's overlay (which uses "FpsMonitorSession").
    const string SessionName = "eGPUStatusFpsSession";

    [StructLayout(LayoutKind.Sequential)]
    struct WNODE_HEADER
    {
        public uint BufferSize;
        public uint ProviderId;
        public ulong HistoricalContext;
        public ulong TimeStamp;
        public Guid Guid;
        public uint ClientContext;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct EVENT_TRACE_PROPERTIES
    {
        public WNODE_HEADER Wnode;
        public uint BufferSize;
        public uint MinimumBuffers;
        public uint MaximumBuffers;
        public uint MaximumFileSize;
        public uint LogFileMode;
        public uint FlushTimer;
        public uint EnableFlags;
        public int AgeLimit;
        public uint NumberOfBuffers;
        public uint FreeBuffers;
        public uint EventsLost;
        public uint BuffersWritten;
        public uint LogBuffersLost;
        public uint RealTimeBuffersLost;
        public IntPtr LoggerThreadId;
        public uint LogFileNameOffset;
        public uint LoggerNameOffset;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 1024)] public string LoggerName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 1024)] public string LogFileName;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct EVENT_RECORD
    {
        public EVENT_HEADER EventHeader;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct EVENT_HEADER
    {
        public ushort Size;
        public ushort HeaderType;
        public ushort Flags;
        public ushort EventProperty;
        public uint ThreadId;
        public uint ProcessId;
        public long TimeStamp;
        public Guid ProviderId;
        public ushort Id;
        public byte Version;
        public byte Channel;
        public byte Level;
        public byte Opcode;
        public ushort Task;
        public ulong Keyword;
        public uint KernelTime;
        public uint UserTime;
        public Guid ActivityId;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct EVENT_FILTER_DESCRIPTOR
    {
        public ulong Ptr;
        public uint Size;
        public uint Type;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ENABLE_TRACE_PARAMETERS
    {
        public uint Version;
        public uint EnableProperty;
        public uint ControlFlags;
        public Guid SourceId;
        public IntPtr EnableFilterDesc;
        public uint FilterDescCount;
    }

    [StructLayout(LayoutKind.Explicit, Size = 448)]
    struct EVENT_TRACE_LOGFILE
    {
        [FieldOffset(8)] public IntPtr LoggerName;
        [FieldOffset(28)] public uint ProcessTraceMode;
        [FieldOffset(400)] public IntPtr BufferCallback;
        [FieldOffset(424)] public IntPtr EventRecordCallback;
        [FieldOffset(440)] public IntPtr Context;
    }

    delegate void EventRecordCallback([In] ref EVENT_RECORD eventRecord);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    static extern uint StartTrace(out long sessionHandle, string sessionName, ref EVENT_TRACE_PROPERTIES properties);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    static extern uint StopTrace(long sessionHandle, string sessionName, ref EVENT_TRACE_PROPERTIES properties);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    static extern uint ControlTrace(long sessionHandle, string sessionName, ref EVENT_TRACE_PROPERTIES properties, uint controlCode);
    [DllImport("advapi32.dll")]
    static extern uint EnableTraceEx2(long sessionHandle, ref Guid providerId, uint controlCode, byte level,
        ulong matchAnyKeyword, ulong matchAllKeyword, uint timeout, IntPtr enableParameters);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern long OpenTrace(ref EVENT_TRACE_LOGFILE logfile);
    [DllImport("advapi32.dll")]
    static extern uint ProcessTrace(long[] handles, uint count, IntPtr startTime, IntPtr endTime);
    [DllImport("advapi32.dll")]
    static extern uint CloseTrace(long traceHandle);

    long sessionHandle;
    long traceHandle;
    const int FlushIntervalMs = 200;
    const int MinFlushFps = 10;
    System.Threading.Timer flushTimer;
    long lastFlushTick;
    volatile int targetPid = -1;
    volatile bool dxgiActiveForCurrentPid;
    bool disposed;

    public const int RollingWindowSize = 4096;      // about 15 s of frames at 240 FPS: enough for the 1% low
    readonly long[] frameTimes = new long[RollingWindowSize];
    volatile int frameHead;
    volatile int framesFilled;
    EventRecordCallback callbackRef;

    // Foreground PID to count; 0 = nothing to count (provider paused).
    public int TargetPid
    {
        get { return targetPid; }
        set
        {
            if (targetPid == value) return;
            bool wasPaused = targetPid == 0;
            targetPid = value;
            frameHead = 0;
            framesFilled = 0;
            dxgiActiveForCurrentPid = false;
            if (sessionHandle == 0) return;
            if (value == 0)
            {
                Guid g = DxgKrnlProviderId;
                EnableTraceEx2(sessionHandle, ref g, EVENT_CONTROL_CODE_DISABLE_PROVIDER, 0, 0, 0, 0, IntPtr.Zero);
            }
            else if (wasPaused) EnableProvider();
        }
    }

    static void Say(string m)
    {
        Action<string> l = Log;
        if (l != null) l(m);
    }

    void EnableProvider()
    {
        Guid flip = FlipProviderId, dxg = DxgKrnlProviderId;
        if (IsWin10)
            EnableTraceEx2(sessionHandle, ref flip, EVENT_CONTROL_CODE_ENABLE_PROVIDER,
                TRACE_LEVEL_INFORMATION, 0x0000040000000000UL, 0, 0, IntPtr.Zero);

        IntPtr desc = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(EVENT_FILTER_DESCRIPTOR)));
        IntPtr eventIdBuf = Marshal.AllocHGlobal(8);
        IntPtr paramsPtr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(ENABLE_TRACE_PARAMETERS)));
        try
        {
            // EVENT_FILTER_EVENT_ID: FilterIn, Reserved, Count, Events[Count]
            Marshal.WriteByte(eventIdBuf, 0, 1);
            Marshal.WriteByte(eventIdBuf, 1, 0);
            Marshal.WriteInt16(eventIdBuf, 2, 1);
            Marshal.WriteInt16(eventIdBuf, 4, (short)EVENT_DXGKRNL_PRESENT_INFO);

            EVENT_FILTER_DESCRIPTOR fd = new EVENT_FILTER_DESCRIPTOR();
            fd.Ptr = (ulong)eventIdBuf.ToInt64();
            fd.Size = 6;
            fd.Type = EVENT_FILTER_TYPE_EVENT_ID;
            Marshal.StructureToPtr(fd, desc, false);

            ENABLE_TRACE_PARAMETERS ep = new ENABLE_TRACE_PARAMETERS();
            ep.Version = ENABLE_TRACE_PARAMETERS_VERSION_2;
            ep.EnableFilterDesc = desc;
            ep.FilterDescCount = 1;
            Marshal.StructureToPtr(ep, paramsPtr, false);

            uint hr = EnableTraceEx2(sessionHandle, ref dxg, EVENT_CONTROL_CODE_ENABLE_PROVIDER,
                TRACE_LEVEL_INFORMATION, DXGKRNL_KEYWORD_PRESENT, 0, 0, paramsPtr);
            if (hr != ERROR_SUCCESS)
            {
                Say("FPS: EnableTraceEx2 with filter failed (0x" + hr.ToString("X") + "), using the unfiltered provider.");
                uint hr2 = EnableTraceEx2(sessionHandle, ref dxg, EVENT_CONTROL_CODE_ENABLE_PROVIDER,
                    TRACE_LEVEL_INFORMATION, DXGKRNL_KEYWORD_PRESENT, 0, 0, IntPtr.Zero);
                if (hr2 != ERROR_SUCCESS) Say("FPS: could not enable the graphics provider at all (0x" + hr2.ToString("X") + "), FPS will stay at 0.");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(paramsPtr);
            Marshal.FreeHGlobal(eventIdBuf);
            Marshal.FreeHGlobal(desc);
        }
    }

    // Starts the session and then blocks while it delivers events: run it on its own thread. Needs administrator.
    public void Start()
    {
        EVENT_TRACE_PROPERTIES stopProps = BuildSessionProperties();
        StopTrace(0, SessionName, ref stopProps);          // clear a stale session from an unclean exit

        EVENT_TRACE_PROPERTIES props = BuildSessionProperties();
        uint hr = StartTrace(out sessionHandle, SessionName, ref props);
        if (hr == 0xB7)                                    // ERROR_ALREADY_EXISTS
        {
            StopTrace(0, SessionName, ref stopProps);
            hr = StartTrace(out sessionHandle, SessionName, ref props);
        }
        if (hr != ERROR_SUCCESS)
            throw new InvalidOperationException("StartTrace failed: 0x" + hr.ToString("X") + (hr == 5 ? " (needs administrator)" : ""));

        EnableProvider();

        callbackRef = OnEventRecord;
        int openErr = 0;
        IntPtr loggerNamePtr = Marshal.StringToHGlobalUni(SessionName);
        try
        {
            EVENT_TRACE_LOGFILE logfile = new EVENT_TRACE_LOGFILE();
            logfile.LoggerName = loggerNamePtr;
            logfile.ProcessTraceMode = PROCESS_TRACE_MODE_REAL_TIME | PROCESS_TRACE_MODE_EVENT_RECORD | PROCESS_TRACE_MODE_RAW_TIMESTAMP;
            logfile.EventRecordCallback = Marshal.GetFunctionPointerForDelegate(callbackRef);
            traceHandle = OpenTrace(ref logfile);
            openErr = Marshal.GetLastWin32Error();
        }
        finally { Marshal.FreeHGlobal(loggerNamePtr); }

        if (traceHandle == -1L || traceHandle == 0)
        {
            Stop();
            throw new InvalidOperationException("OpenTrace failed: error " + openErr);
        }
        if (disposed) { Stop(); return; }
        Say("FPS counter running (Windows build " + WinBuild() + ", " + (IsWin10 ? "Windows 10" : "Windows 11") + " event IDs).");
        flushTimer = new System.Threading.Timer(delegate (object o) { FlushSession(); }, null, FlushIntervalMs, FlushIntervalMs);
        uint pr = ProcessTrace(new long[] { traceHandle }, 1, IntPtr.Zero, IntPtr.Zero);     // returns after CloseTrace
        if (!disposed && pr != 0) Say("FPS: the trace ended by itself (error " + pr + "), FPS will stay at 0 until the overlay restarts.");
    }

    public void Stop()
    {
        System.Threading.Timer t = flushTimer;
        flushTimer = null;
        if (t != null) t.Dispose();
        long session = sessionHandle;
        sessionHandle = 0;
        EVENT_TRACE_PROPERTIES props = BuildSessionProperties();
        StopTrace(session, SessionName, ref props);
        if (traceHandle != 0) CloseTrace(traceHandle);
    }

    void FlushSession()
    {
        try { FlushCore(); } catch { }                        // runs on a timer thread: never let it throw
    }

    void FlushCore()
    {
        if (sessionHandle == 0) return;
        long now = Stopwatch.GetTimestamp();
        bool idleFlushDue = now - lastFlushTick >= Stopwatch.Frequency;
        if (SampleFps() < MinFlushFps && !idleFlushDue) return;
        lastFlushTick = now;
        EVENT_TRACE_PROPERTIES props = BuildSessionProperties();
        ControlTrace(sessionHandle, null, ref props, EVENT_TRACE_CONTROL_FLUSH);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Stop();
        Say("FPS counter stopped.");
    }

    void OnEventRecord(ref EVENT_RECORD record)
    {
        try { OnEventRecordCore(ref record); } catch { }     // an exception must never travel back into the native trace thread
    }

    void OnEventRecordCore(ref EVENT_RECORD record)
    {
        bool flip = IsWin10 && record.EventHeader.ProviderId == FlipProviderId
            && record.EventHeader.Task == 14 && record.EventHeader.Opcode == 1;       // Flip_Start (Windows 10 only)
        if (!flip && (record.EventHeader.ProviderId != DxgKrnlProviderId
            || record.EventHeader.Id != EVENT_DXGKRNL_PRESENT_INFO)) return;

        int pid = targetPid;
        if (pid <= 0 || (int)record.EventHeader.ProcessId != pid) return;

        if (flip && dxgiActiveForCurrentPid) return;
        if (IsWin10 && !flip) dxgiActiveForCurrentPid = true;

        frameTimes[frameHead] = record.EventHeader.TimeStamp;
        frameHead = (frameHead + 1) % RollingWindowSize;
        if (framesFilled < RollingWindowSize) framesFilled++;
    }

    // Frames per second over the last second of frames; 0 when nothing was drawn lately.
    public double SampleFps()
    {
        int filled = framesFilled;
        if (filled < 2) return 0;
        long freq = Stopwatch.Frequency;
        int head = frameHead;
        long newest = frameTimes[(head - 1 + RollingWindowSize) % RollingWindowSize];
        if (Stopwatch.GetTimestamp() - newest > 4 * freq) return 0;

        long cutoff = newest - freq;
        int count = 1;
        long oldest = newest;
        for (int i = 2; i <= filled; i++)
        {
            long t = frameTimes[(head - i + RollingWindowSize) % RollingWindowSize];
            if (t < cutoff) break;
            oldest = t;
            count++;
        }
        double elapsed = (double)(newest - oldest) / freq;
        if (elapsed <= 0) return 0;
        return (count - 1) / elapsed;
    }

    // Frame times in milliseconds of the newest frames, oldest first (for the frame-time graph). Returns how many were filled in;
    // 0 when nothing was drawn lately.
    public int CopyFrameTimes(float[] dest)
    {
        int filled = framesFilled;
        if (filled < 2) return 0;
        long freq = Stopwatch.Frequency;
        int head = frameHead;
        int N = RollingWindowSize;
        long newest = frameTimes[(head - 1 + N) % N];
        if (Stopwatch.GetTimestamp() - newest > 4 * freq) return 0;
        int n = Math.Min(dest.Length, filled - 1);
        for (int i = 0; i < n; i++)
        {
            long a = frameTimes[(head - 1 - i + N) % N];
            long b = frameTimes[(head - 2 - i + N) % N];
            dest[n - 1 - i] = (float)((a - b) * 1000.0 / freq);
        }
        return n;
    }

    // 1% low FPS: the frame rate of the slowest 1% of frames in the last windowSeconds. 0 when there are too few frames to say.
    // scratch must hold RollingWindowSize values (it is reused so nothing is allocated every second).
    public double SampleLow1(float[] scratch, double windowSeconds)
    {
        int filled = framesFilled;
        if (filled < 3) return 0;
        long freq = Stopwatch.Frequency;
        int head = frameHead;
        int N = RollingWindowSize;
        long newest = frameTimes[(head - 1 + N) % N];
        if (Stopwatch.GetTimestamp() - newest > 4 * freq) return 0;
        long cutoff = newest - (long)(windowSeconds * freq);
        int n = 0;
        for (int i = 0; i < filled - 1 && n < scratch.Length; i++)
        {
            long a = frameTimes[(head - 1 - i + N) % N];
            if (a < cutoff) break;
            long b = frameTimes[(head - 2 - i + N) % N];
            scratch[n++] = (float)((a - b) * 1000.0 / freq);
        }
        if (n < 30) return 0;
        Array.Sort(scratch, 0, n);
        int k = Math.Max(1, (int)Math.Ceiling(n * 0.01));
        double sum = 0;
        for (int i = n - k; i < n; i++) sum += scratch[i];
        double avg = sum / k;
        return avg > 0 ? 1000.0 / avg : 0;
    }

    static EVENT_TRACE_PROPERTIES BuildSessionProperties()
    {
        EVENT_TRACE_PROPERTIES p = new EVENT_TRACE_PROPERTIES();
        p.Wnode = new WNODE_HEADER();
        p.Wnode.BufferSize = (uint)Marshal.SizeOf(typeof(EVENT_TRACE_PROPERTIES));
        p.Wnode.Flags = WNODE_FLAG_TRACED_GUID;
        p.Wnode.ClientContext = 1;                 // 1 = QPC, same clock as Stopwatch
        p.LogFileMode = 0x00000100;                // EVENT_TRACE_REAL_TIME_MODE
        p.LogFileNameOffset = 0;
        p.LoggerNameOffset = (uint)Marshal.OffsetOf(typeof(EVENT_TRACE_PROPERTIES), "LoggerName").ToInt32();
        p.BufferSize = 8;                          // KB per buffer
        p.MinimumBuffers = 8;
        p.MaximumBuffers = 16;
        return p;
    }
}

// ---- the graphics adapters Windows knows (DXGI): used to tell the built-in GPU's counters from the eGPU's ----
static class Dxgi
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DESC1
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint VendorId, DeviceId, SubSysId, Revision;
        public UIntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        public uint LuidLow;
        public int LuidHigh;
        public uint Flags;
    }

    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr factory);
    delegate int EnumAdapters1Fn(IntPtr self, uint index, out IntPtr adapter);
    delegate int GetDesc1Fn(IntPtr self, out DESC1 desc);
    delegate uint ReleaseFn(IntPtr self);

    public class Adapter
    {
        public string Name, Luid;
        public uint Vendor;
        public ulong DedicatedBytes, SharedBytes;
        public bool Software;
    }

    // address of the n-th method in a COM object's method table
    static IntPtr Method(IntPtr obj, int index)
    {
        IntPtr table = Marshal.ReadIntPtr(obj);
        return Marshal.ReadIntPtr(table, index * IntPtr.Size);
    }

    static void Release(IntPtr obj)
    {
        ReleaseFn f = (ReleaseFn)Marshal.GetDelegateForFunctionPointer(Method(obj, 2), typeof(ReleaseFn));
        f(obj);
    }

    public static List<Adapter> Adapters()
    {
        List<Adapter> res = new List<Adapter>();
        Guid iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");      // IDXGIFactory1
        IntPtr factory;
        if (CreateDXGIFactory1(ref iid, out factory) != 0 || factory == IntPtr.Zero) return res;
        try
        {
            EnumAdapters1Fn enumFn = (EnumAdapters1Fn)Marshal.GetDelegateForFunctionPointer(Method(factory, 12), typeof(EnumAdapters1Fn));
            for (uint i = 0; i < 16; i++)
            {
                IntPtr ad;
                if (enumFn(factory, i, out ad) != 0 || ad == IntPtr.Zero) break;
                try
                {
                    GetDesc1Fn getDesc = (GetDesc1Fn)Marshal.GetDelegateForFunctionPointer(Method(ad, 10), typeof(GetDesc1Fn));
                    DESC1 d;
                    if (getDesc(ad, out d) == 0)
                    {
                        Adapter a = new Adapter();
                        a.Name = d.Description;
                        a.Vendor = d.VendorId;
                        a.DedicatedBytes = d.DedicatedVideoMemory.ToUInt64();
                        a.SharedBytes = d.SharedSystemMemory.ToUInt64();
                        a.Software = (d.Flags & 2) != 0;
                        a.Luid = string.Format("luid_0x{0:X8}_0x{1:X8}", (uint)d.LuidHigh, d.LuidLow);
                        res.Add(a);
                    }
                }
                finally { Release(ad); }
            }
        }
        finally { Release(factory); }
        return res;
    }
}

class EgpuOverlay : Form
{
    public const int GraphFrames = 120;           // frames shown in the frame-time graph
    public static readonly string[] CornerKeys = { "0", "1", "2", "3" };
    public static readonly string[] CornerNames = { "\u2196", "\u2197", "\u2199", "\u2198" };      // top left, top right, bottom left, bottom right
    public static readonly string[] SizeKeys = { "50", "75", "100", "150" };
    public static readonly string[] SizeNames = { "50%", "75%", "100%", "150%" };
    public static readonly string[] TransKeys = { "0", "25", "50", "75" };
    public static readonly string[] TransNames = { "Solid", "25%", "50%", "75%" };
    public static readonly string[] ColorKeys = { "0", "1", "2", "3" };
    public static readonly string[] ColorNames = { "Green", "Cyan", "White", "Orange" };
    public static readonly Color[] Palette = {
        Color.FromArgb(255, 0, 255, 80), Color.FromArgb(255, 60, 220, 255),
        Color.FromArgb(255, 235, 235, 235), Color.FromArgb(255, 255, 165, 40) };

    // ---- Win32 ----
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hDC);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hDC);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int cmd);
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    const int WM_HOTKEY = 0x0312, HotkeyId = 0x4547, TestId = 0x4548;
    const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_NOREPEAT = 0x4000;
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [StructLayout(LayoutKind.Sequential)] struct FILETIME { public uint lo, hi; }
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);
    [StructLayout(LayoutKind.Sequential)]
    struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);
    const int SW_HIDE = 0, SW_SHOWNOACTIVATE = 4;
    static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;


    // Programs that are never a game: the FPS counter ignores them (and "Only in games" hides the overlay over them).
    static readonly HashSet<string> DesktopApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "iexplore", "chromium", "librewolf", "arc", "waterfox", "thorium",
        "WindowsTerminal", "conhost", "cmd", "powershell", "pwsh", "discord", "slack", "Teams", "ms-teams", "Spotify", "WhatsApp",
        "Telegram", "Code", "Notion", "obsidian", "zoom", "notepad", "notepad++", "devenv",
        "steam", "steamwebhelper", "EpicGamesLauncher", "Battle.net", "GalaxyClient", "EADesktop", "UbisoftConnect",
        "vlc", "mpv", "wmplayer", "WINWORD", "EXCEL", "POWERPNT", "OUTLOOK", "Acrobat", "AcroRd32", "SumatraPDF",
        "explorer", "ShellExperienceHost", "SearchHost", "StartMenuExperienceHost", "ApplicationFrameHost", "SystemSettings",
        "Taskmgr", "PowerToys.PowerLauncher", "Armoury Crate", "ArmouryCrate.UserSessionHelper", "GHelper" };

    // One run = one enable/disable cycle of the overlay. It owns its worker thread and its FPS counter.
    class Run
    {
        public ManualResetEvent Stop = new ManualResetEvent(false);
        public EtwFps Fps;
        public Thread FpsThread;
        public int LastFgPid, ShownPid, GameTicks, CurFps;
        public bool FgDesktop, GamesVisible;
        public Rectangle Bounds = Rectangle.Empty;
        public float[] LowBuf = new float[EtwFps.RollingWindowSize];
        // CPU sampling (worker thread only)
        public ulong PrevIdle, PrevKernel, PrevUser;
        public bool HavePrev, TempTried, TempLogged, WmiFailed, LayoutLogged;
        public PerformanceCounter[] Zones;
        public string LastTracked = "";
        public int ZeroTicks, Samples, Updates, SlowReads, WmiTick, EgpuState = -1;
        public double LastWmi = -1;
        public volatile bool Dead;
        // built-in GPU (worker thread only)
        public bool IgpuTried, IgpuCountersOpened, EngineBroken, GpuBackoffLogged;
        public Reading LastReading;
        public string IgpuLuid, IgpuName = "";
        public double IgpuVramTotalGb = -1, LastVram = -1;
        public int LastPct = -1, GpuTick, GpuBackoff, GpuSamples;
        public long GpuMsTotal;
        public PerformanceCounter IgpuMem, IgpuShared;
        public bool IgpuCombined;          // small dedicated memory (Intel and some AMD): count dedicated + shared system memory
        public PerformanceCounterCategory EngineCat;
        public Dictionary<string, CounterSample> PrevEng = new Dictionary<string, CounterSample>();
        public DateTime Started = DateTime.Now;
        // other discrete GPUs (worker thread only)
        public List<DGpuInfo> DGpus = new List<DGpuInfo>();
        public bool DTried, DEngineBroken;
        public int DTick, DBackoff;
        public PerformanceCounterCategory DEngineCat;
        public Dictionary<string, CounterSample> DPrevEng = new Dictionary<string, CounterSample>();
        // power (worker thread only)
        public PerformanceCounter PkgPower, GtPower;
        public bool PowerTried, BattWmiFailed, BattLogged;
        public int BattTick;
        public double LastBattW = -1;
    }

    // A discrete GPU the NVIDIA reader does not cover: any vendor (AMD, Intel Arc, an internal NVIDIA card...), read through Windows counters.
    class DGpuInfo
    {
        public string Name = "", Luid = "";
        public uint Vendor;
        public double TotalGb = -1, LastVram = -1;
        public int LastPct = -1;
        public PerformanceCounter Mem;
    }

    // Everything one picture of the overlay needs, taken on the worker thread.
    class Snap
    {
        public Run Owner;
        public bool Show;
        public int Fps;
        public double Low1 = 0;                 // 1% low FPS (0 = not enough frames yet)
        public float[] Frames;                  // frame times in ms, oldest first
        public int FrameCount;
        public Reading R;                       // the eGPU, null when there is none
        public Rectangle Bounds;
        public int CpuPct = -1, CpuTemp = -1;
        public double RamUsedGb = -1, RamTotalGb = -1;
        public bool HaveIgpu;
        public string IgpuName = "";
        public bool IgpuCombined;               // memory = dedicated + shared system memory (Intel and some AMD)
        public int IgpuPct = -1;
        public double IgpuVramUsedGb = -1, IgpuVramTotalGb = -1;
        public List<DGpuInfo> DGpus = new List<DGpuInfo>();     // other discrete GPUs, copies without counters
        public double CpuW = -1, IgpuW = -1;    // watts, -1 = Windows reports none on this machine
        public int BattPct = -1;                // host battery, -1 = no battery (desktop)
        public int BattState;                   // 0 none, 1 on battery, 2 charging, 3 plugged in and not charging
        public double BattW = -1;               // what the battery is giving (state 1) or taking (state 2), -1 = unknown
    }

    readonly OverlayPrefs p;
    readonly Func<bool> canRead;
    readonly Action<string> log;
    Run cur;
    volatile bool gamesOnly;
    Snap last;
    bool visible;
    double drawMs;                               // time spent drawing, for the run summary in log.txt
    int draws;
    float lastSc;
    const bool heavy = true;                     // thicker text shadow for readability on any scene
    Bitmap measBmp;                              // scratch surface for measuring text
    Graphics measG;
    Font font, fpsFont, unitFont, pillFont;
    SolidBrush shadow;
    float cw, unitDy, unitGap;
    Color dcol = Color.FromArgb(255, 255, 165, 40);          // other discrete GPUs
    bool adminKnown, isAdmin;                    // administrator check, done once
    readonly StringFormat sf;
    public event Action OverlayToggled;          // the overlay was switched on or off (menu, Settings or hotkey)

    public EgpuOverlay(string prefsPath, Func<bool> canRead, Action<string> log)
    {
        this.p = OverlayPrefs.Load(prefsPath, log);
        this.prefsFile = prefsPath;
        this.canRead = canRead;
        this.log = log;
        this.gamesOnly = p.GamesOnly;
        EtwFps.Log = log;
        sf = new StringFormat(StringFormat.GenericTypographic);
        sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        IntPtr unused = Handle;       // create the window now (hidden) so the worker can post to it
        ApplyHotkey();
        log("Overlay ready: " + (p.Enabled ? "on" : "off") + ", corner " + p.Corner + ", size " + p.Size + "%, only in games " + (p.GamesOnly ? "yes" : "no") + ", hotkey " + (p.Hotkey ? "on" : "off") + ".");
    }

    bool hotkeyRegistered;
    bool paused;                          // true while the "Set hotkey" window is open: no hotkey is live then
    bool handleSeen;
    PadWatcher pad;                       // gamepad shortcut watcher, created the first time one is needed
    readonly Stopwatch hotkeyClock = Stopwatch.StartNew();
    long lastToggleMs = -100000;
    string lastErr;
    int errCount;
    string prefsFile;
    static readonly int OwnPid = Process.GetCurrentProcess().Id;

    // Logs a problem once, instead of once a second for as long as it keeps happening.
    void Err(string m)
    {
        if (m == lastErr) return;
        lastErr = m;
        int n = Interlocked.Increment(ref errCount);
        if (n > 20)
        {
            if (n == 21) log("Overlay: more than 20 different problems were logged; further ones are not logged until the overlay is switched off and on.");
            return;
        }
        log(m);
    }

    // ---- hotkeys: one keyboard shortcut and one gamepad combination, both optional; either one switches the overlay on and off ----
    // The keyboard shortcut is registered with Windows, so it works while a game has the focus and the window itself never takes focus.
    void ApplyHotkey() { ApplyHotkey(true); }

    void ApplyHotkey(bool announce)
    {
        if (!IsHandleCreated || IsDisposed) return;
        if (hotkeyRegistered) { UnregisterHotKey(Handle, HotkeyId); hotkeyRegistered = false; }
        bool on = p.Hotkey && !paused;
        if (on && p.KeyVk != 0)
        {
            string name = KeyCombo.Describe(p.KeyMods, p.KeyVk);
            if (RegisterHotKey(Handle, HotkeyId, p.KeyMods | MOD_NOREPEAT, p.KeyVk))
            {
                hotkeyRegistered = true;
                if (announce) log("Overlay hotkey " + name + " registered.");
            }
            else
            {
                int err = Marshal.GetLastWin32Error();
                if (announce) log("Overlay hotkey " + name + " could not be registered (" + (err == 1409 ? "another program already uses it" : "Windows error " + err) + ").");
            }
        }
        if (on && p.PadMask != 0)
        {
            if (pad == null) { pad = new PadWatcher(log); pad.Fired += OnPadFired; }
            pad.Start(p.PadMask, p.PadHoldMs);
            if (announce && pad.Running) log("Overlay gamepad hotkey " + PadCombo.Describe(p.PadMask) + " (hold " + p.PadHoldMs + " ms) is active.");
        }
        else if (pad != null) pad.Stop();
    }

    // Called on the gamepad watcher's thread: only hands the work over to the window's own thread.
    void OnPadFired()
    {
        try
        {
            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke(new Action(delegate { HotkeyPressed("gamepad"); }));
        }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }

    // Both kinds of hotkey end up here, on the window's thread.
    void HotkeyPressed(string how)
    {
        if (IsDisposed || paused || !p.Hotkey) return;
        long now = hotkeyClock.ElapsedMilliseconds;
        if (now - lastToggleMs < 400) return;          // the keyboard and the gamepad pressed together count once
        lastToggleMs = now;
        log("Overlay hotkey pressed (" + how + ").");
        try { SetEnabled(!p.Enabled); }
        catch (Exception e) { Err("Overlay hotkey error: " + e.GetType().Name + ": " + e.Message); }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // If Windows Forms ever re-creates the window, the hotkey that belonged to the old one is gone: register it again.
        if (handleSeen) { hotkeyRegistered = false; ApplyHotkey(true); }
        handleSeen = true;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HotkeyId) { HotkeyPressed("keyboard"); return; }
        base.WndProc(ref m);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            // layered | click-through | topmost | tool window (no taskbar/alt-tab entry) | never takes focus
            cp.ExStyle |= 0x80000 | 0x20 | 0x8 | 0x80 | 0x08000000;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    // ---- settings used by the tray menu ----
    public bool IsOn { get { return p.Enabled; } }
    public bool GamesOnly { get { return p.GamesOnly; } }
    public bool HotkeyOn { get { return p.Hotkey; } }

    public void SetHotkey(bool on)
    {
        p.Hotkey = on;
        p.Save();
        ApplyHotkey();
        log("Overlay hotkey (" + HotkeySummary + ") " + (on ? "ON" : "OFF") + ".");
    }

    public bool KeyboardActive { get { return hotkeyRegistered; } }
    public string KeyboardText { get { return KeyCombo.Describe(p.KeyMods, p.KeyVk); } }
    public string PadText { get { return PadCombo.Describe(p.PadMask); } }

    // e.g. "Ctrl + Alt + Shift + E  /  Pad LB + RB", for the menu
    public string HotkeySummary
    {
        get
        {
            List<string> parts = new List<string>();
            if (p.KeyVk != 0) parts.Add(KeyboardText);
            if (p.PadMask != 0) parts.Add("Pad " + PadText);
            return parts.Count == 0 ? "none set" : string.Join("  /  ", parts.ToArray());
        }
    }

    // The "Set hotkey" window pauses every hotkey while it is open: the current shortcut can then be chosen again, and pressing it
    // does not switch the overlay behind the window.
    public void SetHotkeysPaused(bool on)
    {
        if (paused == on) return;
        paused = on;
        ApplyHotkey(!on);
    }

    // null = this keyboard shortcut is fine; otherwise why not. Includes a real try against Windows, which refuses a shortcut
    // that another program has already registered (a program that watches the keyboard with a hook can not be detected this way).
    public string CheckKeyboard(uint mods, uint vk)
    {
        string why = KeyCombo.CheckShape(mods, vk);
        if (why == null) why = KeyCombo.CheckLayout(mods, vk);
        if (why != null) return why;
        if (!IsHandleCreated || IsDisposed) return null;
        if (!paused && hotkeyRegistered && mods == p.KeyMods && vk == p.KeyVk) return null;      // our own, already working
        if (RegisterHotKey(Handle, TestId, mods | MOD_NOREPEAT, vk)) { UnregisterHotKey(Handle, TestId); return null; }
        int err = Marshal.GetLastWin32Error();
        return err == 1409 ? "Another program already uses that shortcut. Pick a different one." : "Windows would not accept that shortcut (error " + err + ").";
    }

    // Applies what the "Set hotkey" window returned. Choosing a shortcut also switches the hotkeys on.
    public void ApplyHotkeyChoice(HotkeyAction a, uint mods, uint vk, uint padMask)
    {
        switch (a)
        {
            case HotkeyAction.SetKeyboard:
                if (KeyCombo.CheckShape(mods, vk) != null) return;
                p.KeyMods = mods; p.KeyVk = vk; p.Hotkey = true;
                log("Overlay keyboard hotkey set to " + KeyCombo.Describe(mods, vk) + ".");
                break;
            case HotkeyAction.SetGamepad:
                if (PadCombo.Validate(padMask) != null) return;
                p.PadMask = padMask; p.Hotkey = true;
                log("Overlay gamepad hotkey set to " + PadCombo.Describe(padMask) + ".");
                break;
            case HotkeyAction.ClearKeyboard:
                p.KeyMods = 0; p.KeyVk = 0;
                log("Overlay keyboard hotkey cleared.");
                break;
            case HotkeyAction.ClearGamepad:
                p.PadMask = 0;
                log("Overlay gamepad hotkey cleared.");
                break;
            case HotkeyAction.Reset:
                p.KeyMods = KeyCombo.DefaultMods; p.KeyVk = KeyCombo.DefaultVk; p.PadMask = 0; p.Hotkey = true;
                log("Overlay hotkeys reset to " + KeyCombo.Describe(KeyCombo.DefaultMods, KeyCombo.DefaultVk) + ".");
                break;
            default:
                return;
        }
        p.Save();
        ApplyHotkey();       // while the window is still open nothing is registered yet; SetHotkeysPaused(false) does that
    }

    string HotkeyStateText()
    {
        if (!p.Hotkey) return "off";
        List<string> parts = new List<string>();
        parts.Add(p.KeyVk == 0 ? "no keyboard shortcut" : KeyboardText + (hotkeyRegistered ? " registered" : " NOT registered (taken by another program?)"));
        parts.Add(p.PadMask == 0 ? "no gamepad shortcut" : "pad " + PadText + (pad != null && pad.Running ? " active" : " NOT active (no XInput?)"));
        return string.Join(", ", parts.ToArray());
    }

    public string Get(string what)
    {
        switch (what)
        {
            case "corner": return p.Corner.ToString();
            case "size": return p.Size.ToString();
            case "trans": return p.Trans.ToString();
            case "color": return p.Color.ToString();
        }
        return "";
    }

    public void Set(string what, string key)
    {
        int n;
        if (!int.TryParse(key, out n)) return;
        switch (what)
        {
            case "corner": p.Corner = n; break;
            case "size": p.Size = n; break;
            case "trans": p.Trans = n; break;
            case "color": p.Color = n; break;
            default: return;
        }
        p.Save();
        Render();
    }

    public void SetEnabled(bool on)
    {
        p.Enabled = on;
        p.Save();
        if (on) StartRun(); else StopRun();
        log("Overlay " + (on ? "ON" : "OFF") + ".");
        Action ch = OverlayToggled;
        if (ch != null) ch();
    }

    public void SetGamesOnly(bool on)
    {
        p.GamesOnly = on;
        gamesOnly = on;
        p.Save();
        log("Overlay \"only in games\" " + (on ? "ON" : "OFF") + ".");
    }

    // One line for the start-up report in log.txt.
    public string StatusText()
    {
        return (p.Enabled ? "on" : "off") + ", corner " + p.Corner + ", size " + p.Size + "%, only in games " + (p.GamesOnly ? "yes" : "no")
            + ", hotkey " + HotkeyStateText()
            + ", overlay.txt " + (File.Exists(prefsFile) ? "found" : "not present (defaults)");
    }

    public void StartIfEnabled() { if (p.Enabled) StartRun(); }

    public void Shutdown()
    {
        paused = true;                  // from here on no hotkey press is acted on
        try { if (pad != null) pad.Stop(); } catch { }
        try { if (hotkeyRegistered) { UnregisterHotKey(Handle, HotkeyId); hotkeyRegistered = false; } } catch { }
        Run run = cur;
        StopRun();
        // Close the FPS trace session right now: a Windows trace session outlives the program if it is left running.
        if (run != null) { try { DropFps(run); } catch { } }
        try { Close(); Dispose(); } catch { }
    }

    static bool IsAdmin()
    {
        try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
        catch { return false; }
    }

    void StartRun()
    {
        if (cur != null) return;
        if (!IsAdmin()) log("Overlay: not running as administrator, so the FPS counter will show \"--\" (the other readings still work).");
        errCount = 0;
        lastErr = null;
        drawMs = 0;
        draws = 0;
        Run run = cur = new Run();
        Thread t = new Thread(delegate () { Loop(run); });
        t.IsBackground = true;
        t.Start();
    }

    void StopRun()
    {
        Run run = cur;
        cur = null;
        if (run != null) { run.Dead = true; run.Stop.Set(); }
        last = null;
        HideNow();
    }

    // ---- worker: once a second, read the eGPU and the foreground game's FPS ----
    void Loop(Run run)
    {
        try
        {
            do
            {
                try { Tick(run); }
                catch (Exception e) { Err("Overlay error: " + e.GetType().Name + ": " + e.Message); }
            }
            while (!run.Stop.WaitOne(1000));
        }
        catch (Exception e) { Err("Overlay worker stopped: " + e.GetType().Name + ": " + e.Message); }
        finally
        {
            try { DropFps(run); } catch { }
            try { if (run.Zones != null) foreach (PerformanceCounter c in run.Zones) c.Dispose(); } catch { }
            run.Zones = null;
            try { if (run.IgpuMem != null) run.IgpuMem.Dispose(); } catch { }
            try { if (run.IgpuShared != null) run.IgpuShared.Dispose(); } catch { }
            run.IgpuMem = null; run.IgpuShared = null;
            try { foreach (DGpuInfo d in run.DGpus) if (d.Mem != null) d.Mem.Dispose(); } catch { }
            run.DGpus.Clear(); run.DPrevEng.Clear();
            try { if (run.PkgPower != null) run.PkgPower.Dispose(); } catch { }
            try { if (run.GtPower != null) run.GtPower.Dispose(); } catch { }
            run.PkgPower = null; run.GtPower = null;
            run.PrevEng.Clear();
            try
            {
                log("Overlay run ended after " + (int)(DateTime.Now - run.Started).TotalSeconds + " s: " + run.Updates + " updates, "
                    + run.SlowReads + " slow eGPU readings (over 3 s), iGPU read " + run.GpuSamples + " times (avg "
                    + (run.GpuSamples > 0 ? (run.GpuMsTotal / run.GpuSamples).ToString() : "0") + " ms), avg draw "
                    + (draws > 0 ? (drawMs / draws).ToString("F1") : "0") + " ms.");
            }
            catch { }
        }
    }

    void Tick(Run run)
    {
        bool can = false;
        try { can = canRead(); } catch { }
        EnsureFps(run);

        IntPtr fg = GetForegroundWindow();
        uint raw;
        GetWindowThreadProcessId(fg, out raw);
        int fgPid = (int)raw;
        bool own = fgPid == 0 || fgPid == OwnPid;

        EtwFps f = run.Fps;
        if (f != null)
        {
            if (!own && fgPid != run.LastFgPid)
            {
                run.LastFgPid = fgPid;
                run.CurFps = 0;
                run.ZeroTicks = 0;
                run.FgDesktop = IsDesktopApp(fgPid);
                f.TargetPid = run.FgDesktop ? 0 : fgPid;
                if (!run.FgDesktop)
                {
                    string nm = ProcName(fgPid);
                    if (nm != run.LastTracked) { run.LastTracked = nm; log("Overlay FPS: counting frames of \"" + nm + "\" (pid " + fgPid + ")."); }
                }
            }
            else
            {
                run.CurFps = (int)Math.Round(f.SampleFps());
                if (!own && !run.FgDesktop)
                {
                    if (run.CurFps > 0) run.ZeroTicks = 0;
                    else if (++run.ZeroTicks == 20)
                        log("Overlay FPS: no frames counted for \"" + ProcName(fgPid) + "\" in 20 s (exclusive fullscreen, a non-DirectX program, or not running as administrator).");
                }
            }
        }

        if (!own)
        {
            try { run.Bounds = Screen.FromHandle(fg).Bounds; } catch { }
            if (gamesOnly)
            {
                run.GameTicks = (run.CurFps >= 6 && !run.FgDesktop) ? run.GameTicks + 1 : 0;
                if (run.GameTicks >= 2) run.ShownPid = fgPid;
                run.GamesVisible = fgPid == run.ShownPid;
            }
        }
        bool show = !gamesOnly || run.GamesVisible;

        // Reads the eGPU (through the existing NVIDIA reader), the frame statistics, the CPU and the built-in GPU, once a second.
        // Nothing is read while the overlay is hidden ("only in games" outside a game).
        Reading r = null;
        if (show && can)
        {
            Stopwatch sw = Stopwatch.StartNew();
            r = Probe.Read();
            if (sw.ElapsedMilliseconds > 3000)
            {
                run.SlowReads++;
                Err("Overlay: reading the eGPU is slow (over 3 s), so the overlay may lag.");
            }
            if (!r.Present) r = null;
        }
        run.LastReading = r;

        if (show)
        {
            int state = r != null ? 1 : 0;
            if (state != run.EgpuState)
            {
                run.EgpuState = state;
                log(state == 1 ? "Overlay: eGPU available." : "Overlay: no eGPU available, the eGPU block is left out.");
            }
        }

        Snap sn = MakeSnap(run, show, run.CurFps, r, run.Bounds);
        if (show)
        {
            if (run.CurFps > 0 && f != null)
            {
                sn.Low1 = f.SampleLow1(run.LowBuf, 10.0);
                float[] fr = new float[GraphFrames];
                sn.FrameCount = f.CopyFrameTimes(fr);
                sn.Frames = fr;
            }
            SampleCpu(run, sn);
            SampleIgpu(run, sn);
            SampleDiscrete(run, sn);
            SamplePower(run, sn);
            SampleBattery(run, sn);
            if (!run.LayoutLogged && run.Updates >= 1)
            {
                run.LayoutLogged = true;
                log("Overlay readings: eGPU " + (r == null ? "n/a (no eGPU)" : (r.TempC > 0 ? "ok" : "temperature unavailable"))
                    + ", iGPU " + (sn.HaveIgpu ? "found" : "none") + ", CPU temp " + (sn.CpuTemp > 0 ? "ok" : "unavailable") + ". All read once a second (iGPU every 2 s).");
            }
        }

        run.Updates++;
        Post(sn);
    }

    static Snap MakeSnap(Run run, bool show, int fps, Reading r, Rectangle bounds)
    {
        Snap s = new Snap();
        s.Owner = run; s.Show = show; s.Fps = fps; s.R = r; s.Bounds = bounds;
        return s;
    }

    // ---- built-in (integrated) GPU: found once per overlay run, then sampled sparingly ----
    // Load: Windows "GPU Engine" counters for that adapter. Memory: "GPU Adapter Memory". Power: the "GPU Power" entry of
    // "Energy Meter" when Windows has one. Everything is optional: whatever is missing shows "--", nothing is guessed.
    // Built-in or discrete? DXGI has no flag for it, so: NVIDIA is always discrete; for Intel and AMD the product name tells
    // (UHD / Iris / Xe / Radeon 780M / Radeon Graphics = built in; Arc A770 / Radeon RX / Radeon Pro = discrete); an unknown AMD name
    // falls back on its memory size.
    static bool IsIntegrated(Dxgi.Adapter a)
    {
        string n = a.Name ?? "";
        if (a.Vendor == 0x8086)
        {
            if (Regex.IsMatch(n, @"Arc\W*(\(TM\)\W*)?(Pro\W*)?[AB]\d{2,3}|Arc\W*Pro|Data Center|Flex|Max \d", RegexOptions.IgnoreCase)) return false;
            return true;
        }
        if (a.Vendor == 0x1002)
        {
            if (Regex.IsMatch(n, @"\bRX\b|Radeon\W*(\(TM\)\W*)?(Pro|VII|R[579]\b|HD\b|Instinct)|FirePro|\bW\d{4}|Frontier|Instinct", RegexOptions.IgnoreCase)) return false;
            if (Regex.IsMatch(n, @"Radeon(\(TM\))?\s+Graphics|\b\d{3,4}[MS]\b|Vega|Ryzen", RegexOptions.IgnoreCase)) return true;
            return a.DedicatedBytes < 4UL * 1073741824UL;
        }
        return a.Vendor == 0x5143;          // Qualcomm Adreno (Windows on Arm): built in
    }

    void FindIgpu(Run run)
    {
        run.IgpuTried = true;
        try
        {
            List<Dxgi.Adapter> list = Dxgi.Adapters();
            Dxgi.Adapter pick = null;
            StringBuilder seen = new StringBuilder();
            foreach (Dxgi.Adapter a in list)
            {
                if (seen.Length > 0) seen.Append(" | ");
                seen.Append(a.Name);
                if (a.Software || !IsIntegrated(a)) continue;      // Intel, AMD or Qualcomm built-in graphics
                if (pick == null || a.DedicatedBytes < pick.DedicatedBytes) pick = a;
            }
            if (pick == null)
            {
                log("Overlay: no built-in GPU found (adapters: " + (seen.Length == 0 ? "none listed" : seen.ToString()) + "); the iGPU is left out.");
                return;
            }
            run.IgpuLuid = pick.Luid;
            run.IgpuName = pick.Name;
            run.IgpuVramTotalGb = pick.DedicatedBytes / 1073741824.0;
            // Intel graphics (and AMD ones with a small carve-out) live mostly in shared system memory: count dedicated + shared, as Task Manager does
            if (pick.DedicatedBytes < 1073741824UL && pick.SharedBytes > 0)
            {
                run.IgpuCombined = true;
                run.IgpuVramTotalGb = (pick.DedicatedBytes + pick.SharedBytes) / 1073741824.0;
            }
            log("Overlay: iGPU = \"" + pick.Name + "\" (" + pick.Luid + ", " + Gb(run.IgpuVramTotalGb) + " GB " + (run.IgpuCombined ? "dedicated + shared" : "dedicated") + ").");
        }
        catch (Exception e) { log("Overlay: built-in GPU detection failed (" + e.Message + "); the iGPU is left out."); run.IgpuLuid = null; }
    }

    // The iGPU's memory counter, opened once per run.
    void OpenIgpuCounters(Run run)
    {
        run.IgpuCountersOpened = true;
        try
        {
            if (PerformanceCounterCategory.Exists("GPU Adapter Memory"))
                foreach (string inst in new PerformanceCounterCategory("GPU Adapter Memory").GetInstanceNames())
                    if (inst.IndexOf(run.IgpuLuid, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        run.IgpuMem = new PerformanceCounter("GPU Adapter Memory", "Dedicated Usage", inst);
                        run.IgpuMem.NextValue();
                        if (run.IgpuCombined) { run.IgpuShared = new PerformanceCounter("GPU Adapter Memory", "Shared Usage", inst); run.IgpuShared.NextValue(); }
                        break;
                    }
        }
        catch (Exception e) { log("Overlay: iGPU memory counter not available (" + e.Message + ")."); run.IgpuMem = null; }
        log("Overlay: iGPU memory counter " + (run.IgpuMem != null ? "ok" : "unavailable") + ". Sampled every 2 s.");
    }

    // Reads the iGPU at most every 2 s and reuses the last values in between, to keep the power cost low.
    // If a reading ever turns out slow, it backs off further on its own.
    void SampleIgpu(Run run, Snap sn)
    {
        if (!run.IgpuTried) FindIgpu(run);
        if (run.IgpuLuid == null) return;
        if (!run.IgpuCountersOpened) OpenIgpuCounters(run);
        sn.HaveIgpu = true;

        int every = Math.Max(2, run.GpuBackoff);
        if (run.GpuTick++ % every == 0)
        {
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                if (run.IgpuMem != null)
                {
                    try
                    {
                        double bytes = run.IgpuMem.NextValue();
                        if (run.IgpuShared != null) bytes += run.IgpuShared.NextValue();
                        if (bytes >= 0) run.LastVram = bytes / 1073741824.0;
                    }
                    catch { run.IgpuMem = null; run.IgpuShared = null; }
                }
                if (!run.EngineBroken)
                {
                    try { double l = SampleIgpuLoad(run); if (l >= 0) run.LastPct = (int)Math.Round(l); }
                    catch (Exception e)
                    {
                        run.EngineBroken = true;
                        log("Overlay: GPU Engine counters could not be read (" + e.Message + "); the iGPU usage shows \"--\".");
                    }
                }
            }
            catch (Exception e) { Err("Overlay iGPU read error: " + e.GetType().Name + ": " + e.Message); }
            long ms = sw.ElapsedMilliseconds;
            run.GpuMsTotal += ms;
            run.GpuSamples++;
            if (ms > 60 && run.GpuBackoff < 10)
            {
                run.GpuBackoff = Math.Min(10, every * 2);
                if (!run.GpuBackoffLogged)
                {
                    run.GpuBackoffLogged = true;
                    log("Overlay: an iGPU reading took " + ms + " ms, so it is read less often now to save power.");
                }
            }
        }
        sn.IgpuName = run.IgpuName;
        sn.IgpuCombined = run.IgpuCombined;
        sn.IgpuPct = run.LastPct;
        sn.IgpuVramUsedGb = run.LastVram;
        sn.IgpuVramTotalGb = run.IgpuVramTotalGb;
    }

    // Task Manager style: add up all processes per engine type (3D, copy, video decode...) and take the busiest engine type.
    double SampleIgpuLoad(Run run)
    {
        if (run.EngineCat == null) run.EngineCat = new PerformanceCounterCategory("GPU Engine");
        InstanceDataCollectionCollection all = run.EngineCat.ReadCategory();
        InstanceDataCollection util = all["Utilization Percentage"];
        if (util == null) return -1;
        Dictionary<string, CounterSample> cur = new Dictionary<string, CounterSample>();
        Dictionary<string, double> perType = new Dictionary<string, double>();
        foreach (InstanceData d in util.Values)
        {
            string name = d.InstanceName;
            if (name.IndexOf(run.IgpuLuid, StringComparison.OrdinalIgnoreCase) < 0) continue;
            CounterSample cs = d.Sample;
            cur[name] = cs;
            CounterSample old;
            if (!run.PrevEng.TryGetValue(name, out old)) continue;
            float v = CounterSample.Calculate(old, cs);
            int e = name.IndexOf("engtype_", StringComparison.OrdinalIgnoreCase);
            string type = e >= 0 ? name.Substring(e + 8) : "?";
            double sum;
            perType.TryGetValue(type, out sum);
            perType[type] = sum + v;
        }
        run.PrevEng = cur;
        double best = -1;
        foreach (KeyValuePair<string, double> kv in perType) if (kv.Value > best) best = kv.Value;
        return best < 0 ? 0 : Math.Min(100, best);          // no running engine instance for this adapter = it is idle
    }

    // ---- every other discrete GPU: found once per run, then read through Windows counters (any vendor) ----
    void FindDiscrete(Run run)
    {
        run.DTried = true;
        try
        {
            if (!run.IgpuTried) FindIgpu(run);
            List<Dxgi.Adapter> list = Dxgi.Adapters();
            list.Sort(delegate (Dxgi.Adapter x, Dxgi.Adapter y) { return y.DedicatedBytes.CompareTo(x.DedicatedBytes); });
            PerformanceCounterCategory memCat = PerformanceCounterCategory.Exists("GPU Adapter Memory") ? new PerformanceCounterCategory("GPU Adapter Memory") : null;
            foreach (Dxgi.Adapter a in list)
            {
                if (run.DGpus.Count >= 3) break;
                if (a.Software || a.Vendor == 0x1414 || a.DedicatedBytes < 256UL * 1048576UL) continue;      // software / virtual adapters
                if (run.IgpuLuid != null && string.Equals(a.Luid, run.IgpuLuid, StringComparison.OrdinalIgnoreCase)) continue;
                if (IsIntegrated(a)) continue;
                DGpuInfo d = new DGpuInfo();
                d.Name = a.Name; d.Luid = a.Luid; d.Vendor = a.Vendor; d.TotalGb = a.DedicatedBytes / 1073741824.0;
                try
                {
                    if (memCat != null)
                        foreach (string inst in memCat.GetInstanceNames())
                            if (inst.IndexOf(a.Luid, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                d.Mem = new PerformanceCounter("GPU Adapter Memory", "Dedicated Usage", inst);
                                d.Mem.NextValue();
                                break;
                            }
                }
                catch (Exception e) { log("Overlay: memory counter for \"" + a.Name + "\" not available (" + e.Message + ")."); d.Mem = null; }
                run.DGpus.Add(d);
                log("Overlay: discrete GPU = \"" + a.Name + "\" (" + a.Luid + ", " + Gb(d.TotalGb) + " GB, memory counter " + (d.Mem != null ? "ok" : "unavailable") + ").");
            }
            if (run.DGpus.Count == 0) log("Overlay: no discrete GPU besides the NVIDIA reader's was found.");
        }
        catch (Exception e) { log("Overlay: discrete GPU detection failed (" + e.Message + ")."); }
    }

    // Reads those GPUs at most every 2 s (backs off if slow) and reuses the last values in between; the snapshot gets copies.
    // The eGPU that the NVIDIA reader already covers is left out, so one card never appears twice.
    void SampleDiscrete(Run run, Snap sn)
    {
        if (!run.DTried) FindDiscrete(run);
        if (run.DGpus.Count == 0) return;
        int every = Math.Max(2, run.DBackoff);
        if (run.DTick++ % every == 0)
        {
            Stopwatch sw = Stopwatch.StartNew();
            foreach (DGpuInfo d in run.DGpus)
                if (d.Mem != null)
                    try { double b = d.Mem.NextValue(); if (b >= 0) d.LastVram = b / 1073741824.0; }
                    catch { d.Mem = null; }
            if (!run.DEngineBroken)
                try { SampleDiscreteLoad(run); }
                catch (Exception e) { run.DEngineBroken = true; log("Overlay: GPU Engine counters could not be read for the discrete GPUs (" + e.Message + ")."); }
            if (sw.ElapsedMilliseconds > 60 && run.DBackoff < 10) run.DBackoff = Math.Min(10, every * 2);
        }

        int skip = -1;
        if (sn.R != null)
        {
            string rn = ShortName(sn.R.Name);
            for (int i = 0; i < run.DGpus.Count && skip < 0; i++)
                if (run.DGpus[i].Vendor == 0x10DE && string.Equals(ShortName(run.DGpus[i].Name), rn, StringComparison.OrdinalIgnoreCase)) skip = i;
            for (int i = 0; i < run.DGpus.Count && skip < 0; i++)
                if (run.DGpus[i].Vendor == 0x10DE) skip = i;
        }
        for (int i = 0; i < run.DGpus.Count; i++)
        {
            if (i == skip) continue;
            DGpuInfo d = run.DGpus[i], c = new DGpuInfo();
            c.Name = d.Name; c.Vendor = d.Vendor; c.TotalGb = d.TotalGb; c.LastVram = d.LastVram; c.LastPct = d.LastPct;
            sn.DGpus.Add(c);
        }
    }

    // like the built-in GPU: add the processes up per engine type and take the busiest one, for every discrete adapter in one pass
    void SampleDiscreteLoad(Run run)
    {
        if (run.DEngineCat == null) run.DEngineCat = new PerformanceCounterCategory("GPU Engine");
        InstanceDataCollectionCollection all = run.DEngineCat.ReadCategory();
        InstanceDataCollection util = all["Utilization Percentage"];
        if (util == null) return;
        Dictionary<string, CounterSample> cur = new Dictionary<string, CounterSample>();
        Dictionary<string, double> perKey = new Dictionary<string, double>();
        foreach (InstanceData d in util.Values)
        {
            string name = d.InstanceName;
            DGpuInfo owner = null;
            foreach (DGpuInfo g in run.DGpus) if (name.IndexOf(g.Luid, StringComparison.OrdinalIgnoreCase) >= 0) { owner = g; break; }
            if (owner == null) continue;
            CounterSample cs = d.Sample;
            cur[name] = cs;
            CounterSample old;
            if (!run.DPrevEng.TryGetValue(name, out old)) continue;
            float v = CounterSample.Calculate(old, cs);
            int e = name.IndexOf("engtype_", StringComparison.OrdinalIgnoreCase);
            string key = owner.Luid + "|" + (e >= 0 ? name.Substring(e + 8) : "?");
            double sum;
            perKey.TryGetValue(key, out sum);
            perKey[key] = sum + v;
        }
        run.DPrevEng = cur;
        foreach (DGpuInfo g in run.DGpus)
        {
            double best = 0;
            foreach (KeyValuePair<string, double> kv in perKey) if (kv.Key.StartsWith(g.Luid + "|", StringComparison.OrdinalIgnoreCase) && kv.Value > best) best = kv.Value;
            g.LastPct = (int)Math.Round(Math.Min(100, best));          // no running engine = idle = 0
        }
    }

    static ulong Ft(FILETIME f) { return ((ulong)f.hi << 32) | f.lo; }

    // CPU load (from the system's busy/idle times), system RAM and CPU temperature.
    void SampleCpu(Run run, Snap sn)
    {
        try
        {
            FILETIME i, k, u;
            if (GetSystemTimes(out i, out k, out u))
            {
                ulong idle = Ft(i), kern = Ft(k), user = Ft(u);          // kernel time includes idle time
                if (run.HavePrev)
                {
                    ulong total = (kern - run.PrevKernel) + (user - run.PrevUser);
                    ulong idl = idle - run.PrevIdle;
                    if (total > 0) sn.CpuPct = (int)Math.Max(0, Math.Min(100, Math.Round(100.0 * (total - idl) / total)));
                }
                run.PrevIdle = idle; run.PrevKernel = kern; run.PrevUser = user; run.HavePrev = true;
            }
            MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
            mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            if (GlobalMemoryStatusEx(ref mem))
            {
                sn.RamTotalGb = mem.ullTotalPhys / 1073741824.0;
                sn.RamUsedGb = (mem.ullTotalPhys - mem.ullAvailPhys) / 1073741824.0;
            }
            sn.CpuTemp = ReadCpuTemp(run);
            run.Samples++;
            if (run.Samples == 3)
                log("Overlay sensors: CPU usage " + (sn.CpuPct >= 0 ? "ok" : "unavailable")
                    + ", CPU temp " + (sn.CpuTemp > 0 ? "ok" : "unavailable")
                    + ", RAM " + (sn.RamTotalGb > 0 ? "ok" : "unavailable") + ".");
        }
        catch (Exception e) { Err("Overlay CPU read error: " + e.GetType().Name + ": " + e.Message); }
    }

    // CPU temperature in Celsius with no driver: the hottest Windows ACPI thermal zone (performance counters first,
    // then WMI). This is the firmware's thermal-zone reading, which can differ from the CPU die temperature other tools show.
    int ReadCpuTemp(Run run)
    {
        if (!run.TempTried)
        {
            run.TempTried = true;
            try
            {
                if (PerformanceCounterCategory.Exists("Thermal Zone Information"))
                {
                    PerformanceCounterCategory cat = new PerformanceCounterCategory("Thermal Zone Information");
                    List<PerformanceCounter> list = new List<PerformanceCounter>();
                    foreach (string name in cat.GetInstanceNames())
                    {
                        try
                        {
                            PerformanceCounter c = new PerformanceCounter("Thermal Zone Information", "Temperature", name);
                            c.NextValue();
                            list.Add(c);
                        }
                        catch { }
                    }
                    run.Zones = list.ToArray();
                }
            }
            catch (Exception e) { log("Overlay: thermal zone counters not available (" + e.Message + ")."); }
        }

        double best = -1;
        if (run.Zones != null)
        {
            foreach (PerformanceCounter c in run.Zones)
            {
                try
                {
                    double kelvin = c.NextValue();
                    double cel = kelvin - 273.15;
                    if (cel > 5 && cel < 130 && cel > best) best = cel;
                }
                catch { }
            }
        }
        string source = best > 0 ? "performance counters" : "";

        if (best <= 0 && !run.WmiFailed && run.WmiTick++ % 10 != 0) best = run.LastWmi;
        else if (best <= 0 && !run.WmiFailed)
        {
            try
            {
                using (ManagementObjectSearcher srch = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature"))
                using (ManagementObjectCollection res = srch.Get())
                {
                    foreach (ManagementBaseObject o in res)
                    {
                        double cel = Convert.ToDouble(o["CurrentTemperature"]) / 10.0 - 273.15;
                        if (cel > 5 && cel < 130 && cel > best) best = cel;
                        o.Dispose();
                    }
                }
                run.LastWmi = best;
                if (best > 0) source = "WMI";
            }
            catch { run.WmiFailed = true; }
        }

        if (!run.TempLogged)
        {
            run.TempLogged = true;
            log(best > 0 ? "Overlay: CPU temperature from the Windows thermal zones (" + source + ")."
                         : "Overlay: no CPU temperature available from Windows thermal zones; the CPU temperature shows \"--\".");
        }
        return best > 0 ? (int)Math.Round(best) : -1;
    }

    // Watts of the CPU package and of the built-in GPU, from the Windows "Energy Meter" counters. Many chips list a package entry
    // (AMD and Intel alike); a chip that lists none shows "--" rather than a guess. The eGPU's watts come from the NVIDIA reader.
    void SamplePower(Run run, Snap sn)
    {
        try
        {
            if (!run.PowerTried)
            {
                run.PowerTried = true;
                try
                {
                    if (PerformanceCounterCategory.Exists("Energy Meter"))
                        foreach (string inst in new PerformanceCounterCategory("Energy Meter").GetInstanceNames())
                        {
                            string u = inst.ToUpperInvariant();
                            bool gpu = u.EndsWith("_PP1") || u.EndsWith("_GT") || u.IndexOf("GPU") >= 0;
                            bool pkg = !gpu && (u.EndsWith("_PKG") || u.EndsWith("PACKAGE"));
                            if ((gpu && run.GtPower != null) || (pkg && run.PkgPower != null) || (!gpu && !pkg)) continue;
                            try
                            {
                                PerformanceCounter c = new PerformanceCounter("Energy Meter", "Power", inst);
                                c.NextValue();
                                if (gpu) run.GtPower = c; else run.PkgPower = c;
                            }
                            catch { }
                        }
                }
                catch (Exception e) { log("Overlay: Energy Meter counters not available (" + e.Message + ")."); }
                log("Overlay power: CPU watts " + (run.PkgPower != null ? "ok" : "unavailable") + ", iGPU watts " + (run.GtPower != null ? "ok" : "unavailable") + " (Windows Energy Meter).");
            }
            if (run.PkgPower != null)
                try { double mw = run.PkgPower.NextValue(); if (mw > 0) sn.CpuW = mw / 1000.0; } catch { run.PkgPower = null; }
            if (run.GtPower != null)
                try { double mw = run.GtPower.NextValue(); if (mw > 0) sn.IgpuW = mw / 1000.0; } catch { run.GtPower = null; }
        }
        catch (Exception e) { Err("Overlay power read error: " + e.GetType().Name + ": " + e.Message); }
    }

    // The host's battery: level and state from Windows, and the watts it is giving or taking from the battery's own rate (every 3 s).
    // A machine without a battery gets no battery tile.
    void SampleBattery(Run run, Snap sn)
    {
        try
        {
            PowerStatus ps = SystemInformation.PowerStatus;
            if ((ps.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) != 0) return;
            float lp = ps.BatteryLifePercent;
            if (lp < 0f || lp > 1f) return;
            bool charging = (ps.BatteryChargeStatus & BatteryChargeStatus.Charging) != 0;
            sn.BattPct = (int)Math.Round(lp * 100f);
            sn.BattState = charging ? 2 : (ps.PowerLineStatus == PowerLineStatus.Online ? 3 : 1);

            if (!run.BattWmiFailed && run.BattTick++ % 3 == 0)
            {
                double w = -1;
                try
                {
                    using (ManagementObjectSearcher srch = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM BatteryStatus"))
                    using (ManagementObjectCollection res = srch.Get())
                    {
                        foreach (ManagementBaseObject o in res)
                        {
                            double rate = 0;
                            if (Convert.ToBoolean(o["Discharging"])) rate = Convert.ToDouble(o["DischargeRate"]);
                            else if (Convert.ToBoolean(o["Charging"])) rate = Convert.ToDouble(o["ChargeRate"]);
                            if (rate > 0 && rate < 300000) w = rate / 1000.0;
                            o.Dispose();
                            break;
                        }
                    }
                }
                catch { run.BattWmiFailed = true; }
                run.LastBattW = w;
                if (!run.BattLogged) { run.BattLogged = true; log("Overlay battery: level ok, watts " + (run.BattWmiFailed ? "unavailable" : "ok") + "."); }
            }
            if (sn.BattState == 1 || sn.BattState == 2) sn.BattW = run.LastBattW;
        }
        catch (Exception e) { Err("Overlay battery read error: " + e.GetType().Name + ": " + e.Message); }
    }

    static string ProcName(int pid)
    {
        try { using (Process pr = Process.GetProcessById(pid)) return pr.ProcessName; }
        catch { return "pid " + pid; }
    }

    static bool IsDesktopApp(int pid)
    {
        try
        {
            using (Process pr = Process.GetProcessById(pid)) return DesktopApps.Contains(pr.ProcessName);
        }
        catch { return false; }
    }

    void EnsureFps(Run run)
    {
        if (run.Fps != null || run.Dead) return;
        EtwFps f = new EtwFps();
        run.Fps = f;
        run.LastFgPid = 0;
        run.CurFps = 0;
        Thread t = new Thread(delegate ()
        {
            try { f.Start(); }
            catch (Exception e) { log("Overlay FPS counter could not start: " + e.Message); }
        });
        t.IsBackground = true;
        run.FpsThread = t;
        t.Start();
    }

    void DropFps(Run run)
    {
        EtwFps f = run.Fps;
        if (f == null) return;
        run.Fps = null;
        Thread t = run.FpsThread;
        run.FpsThread = null;
        run.CurFps = 0;
        try { f.Dispose(); } catch { }
        try { if (t != null) t.Join(2000); } catch { }
    }

    void Post(Snap s)
    {
        try
        {
            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke(new MethodInvoker(delegate { Apply(s); }));
        }
        catch { }
    }

    // ---- UI thread from here on ----
    void Apply(Snap s)
    {
        if (s.Owner != cur) return;                    // a snapshot from an overlay run that was switched off
        last = s;
        if (!s.Show) { HideNow(); return; }
        Render();
    }

    void HideNow()
    {
        if (!visible) return;
        visible = false;
        try { ShowWindow(Handle, SW_HIDE); } catch { }
    }

    void EnsureFonts(float sc)
    {
        if (shadow == null) shadow = new SolidBrush(Color.FromArgb(150, 0, 0, 0));
        if (measG == null) { measBmp = new Bitmap(1, 1); measG = Graphics.FromImage(measBmp); }
        if (font != null && sc == lastSc) return;
        lastSc = sc;
        if (font != null) font.Dispose();
        if (fpsFont != null) fpsFont.Dispose();
        if (unitFont != null) unitFont.Dispose();
        if (pillFont != null) pillFont.Dispose();
        font = new Font("Segoe UI", 14f * sc, FontStyle.Bold, GraphicsUnit.Pixel);
        unitFont = new Font("Segoe UI Semibold", 10.5f * sc, FontStyle.Regular, GraphicsUnit.Pixel);
        pillFont = new Font("Segoe UI", 10.5f * sc, FontStyle.Bold, GraphicsUnit.Pixel);
        fpsFont = new Font("Segoe UI", 30f * sc, FontStyle.Bold, GraphicsUnit.Pixel);
        unitDy = AscentPx(font) - AscentPx(unitFont);       // puts the small unit on the same baseline as the number
        cw = measG.MeasureString("0000000000", font, 10000, sf).Width / 10f;
    }

    static int Px(float sc, int v) { return (int)(v * sc); }
    static int Cells(float chars, float w) { return (int)Math.Ceiling(chars * w); }

    void Render()
    {
        try { RenderCore(); }
        catch (Exception e) { Err("Overlay draw error: " + e.GetType().Name + ": " + e.Message); }
    }

    static string Gb(double v) { return v >= 10 ? v.ToString("F0", CultureInfo.InvariantCulture) : v.ToString("F1", CultureInfo.InvariantCulture); }

    // ---------- look: a glass panel with coloured row badges, small dim units, gradient charts and capsule bars ----------
    static float AscentPx(Font f)
    {
        FontFamily ff = f.FontFamily;
        return f.Size * ff.GetCellAscent(f.Style) / (float)ff.GetEmHeight(f.Style);
    }

    float TextW(Graphics g, string s, Font f) { return g.MeasureString(s, f, 10000, sf).Width; }

    // text with a soft dark shadow, so it stays readable on bright scenes
    void T(Graphics g, string s, Font f, Brush b, float x, float y)
    {
        g.DrawString(s, f, shadow, x + 1f, y + 1f, sf);
        if (heavy)
        {
            g.DrawString(s, f, shadow, x + 1f, y, sf);
            g.DrawString(s, f, shadow, x, y + 1f, sf);
        }
        g.DrawString(s, f, b, x, y, sf);
    }

    // a value with a small dim unit after it; the unit always ends at the column edge so the digits line up row to row
    void Val(Graphics g, string num, string unit, Brush val, Brush dimB, int colX, int colW, float y)
    {
        float right = colX + colW;
        float uw = unit.Length > 0 ? TextW(g, unit, unitFont) : 0f;
        if (uw > 0f) T(g, unit, unitFont, dimB, right - uw, y + unitDy);
        float nw = TextW(g, num, font);
        T(g, num, font, val, right - uw - (uw > 0f ? unitGap : 0f) - nw, y);
    }

    // a small dim caption on the left of the column and the value on the right ("FAN      0%")
    void LabVal(Graphics g, string lab, string num, string unit, Brush val, Brush dimB, int colX, int colW, float y)
    {
        T(g, lab, unitFont, dimB, colX, y + unitDy);
        Val(g, num, unit, val, dimB, colX, colW, y);
    }

    // row badge: tinted rounded pill with the row's name
    void Pill(Graphics g, string text, Color c, int x, int y, int w, int h)
    {
        using (GraphicsPath gp = RoundedRect(new Rectangle(x, y, w, h), Math.Max(2, h / 2 - 1)))
        using (SolidBrush fill = new SolidBrush(Color.FromArgb(48, c)))
        using (Pen edge = new Pen(Color.FromArgb(120, c), 1f))
        using (SolidBrush tb = new SolidBrush(c))
        {
            g.FillPath(fill, gp);
            g.DrawPath(edge, gp);
            float tw = TextW(g, text, pillFont);
            float th = pillFont.GetHeight(96f);
            T(g, text, pillFont, tb, x + (w - tw) / 2f, y + (h - th) / 2f);
        }
    }

    float MW(string s, Font f) { return measG.MeasureString(s, f, 10000, sf).Width; }

    int Alpha(int minAlpha) { return Math.Max((100 - p.Trans) * 255 / 100, minAlpha); }

    void Setup(Graphics g)
    {
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.PageUnit = GraphicsUnit.Pixel;
    }

    // faint halo around big numbers
    void Glow(Graphics g, string s, Font f, Brush b, float x, float y)
    {
        g.DrawString(s, f, b, x - 1.5f, y, sf);
        g.DrawString(s, f, b, x + 1.5f, y, sf);
        g.DrawString(s, f, b, x, y - 1.5f, sf);
        g.DrawString(s, f, b, x, y + 1.5f, sf);
    }

    // a value with its small unit, centred in a cell
    void ValCenter(Graphics g, string num, string unit, Brush val, Brush dimB, int cellX, int cellW, float y)
    {
        float uw = unit.Length > 0 ? MW(unit, unitFont) : 0f;
        float nw = MW(num, font);
        float total = nw + (uw > 0f ? unitGap + uw : 0f);
        float x = cellX + (cellW - total) / 2f;
        T(g, num, font, val, x, y);
        if (uw > 0f) T(g, unit, unitFont, dimB, x + nw + unitGap, y + unitDy);
    }

    // glass panel: soft vertical gradient, hairline border, a strip of the row colours along the top
    void Panel(Graphics g, int w, int h, float sc, Color[] rowColors, int a)
    {
        using (GraphicsPath panel = RoundedRect(new Rectangle(0, 0, w - 1, h - 1), Math.Max(3, Px(sc, 7))))
        {
            using (LinearGradientBrush body = new LinearGradientBrush(new Rectangle(0, 0, w, h),
                Color.FromArgb(Math.Min(255, a + 20), 28, 32, 42), Color.FromArgb(a, 8, 10, 14), 90f))
                g.FillPath(body, panel);

            int n = rowColors.Length;
            int stripH = Math.Max(2, Px(sc, 2));
            Color[] strip = new Color[n];
            float[] pos = new float[n];
            for (int i = 0; i < n; i++) { strip[i] = Color.FromArgb(215, rowColors[i]); pos[i] = n == 1 ? 0f : (float)i / (n - 1); }
            g.SetClip(panel);
            if (n == 1)
                using (SolidBrush one = new SolidBrush(strip[0])) g.FillRectangle(one, 0, 0, w, stripH);
            else
                using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(0, 0, w, stripH), strip[0], strip[n - 1], 0f))
                {
                    ColorBlend cb = new ColorBlend(n);
                    cb.Colors = strip;
                    cb.Positions = pos;
                    lg.InterpolationColors = cb;
                    g.FillRectangle(lg, 0, 0, w, stripH);
                }
            g.ResetClip();

            using (Pen edge = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
                g.DrawPath(edge, panel);
        }
    }

    // ---- hardware model names shown in the Full layout ----
    static string cpuRaw;        // Windows' own processor name, read once

    static string CpuRaw()
    {
        if (cpuRaw == null)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                    cpuRaw = ((k == null ? null : k.GetValue("ProcessorNameString") as string) ?? "").Trim();
            }
            catch (Exception) { cpuRaw = ""; }
        }
        return cpuRaw;
    }

    // Drops the trademark marks, clock speed and filler words so the model fits on one line.
    static string ShortName(string n)
    {
        n = Regex.Replace(n ?? "", @"\((R|TM|C)\)", "", RegexOptions.IgnoreCase);
        n = Regex.Replace(n, @"\s+(w/|with)\s+.*$|\s*@.*$", "", RegexOptions.IgnoreCase);
        n = Regex.Replace(n, @"^\s*\d+(st|nd|rd|th) Gen\s+|^\s*NVIDIA\s+|\b\d+-Core\b|\b(CPU|Processor)\b", "", RegexOptions.IgnoreCase);
        return Regex.Replace(n, @"\s+", " ").Trim();
    }

    // AMD chips often list the built-in GPU only as "AMD Radeon Graphics", while the processor name says which one it is.
    static string IgpuLabel(string adapter, string cpu)
    {
        string n = ShortName(adapter);
        if (string.Equals(n, "AMD Radeon Graphics", StringComparison.OrdinalIgnoreCase))
        {
            Match m = Regex.Match(cpu ?? "", @"(w/|with)\s+(Radeon\s+\d+\w*)", RegexOptions.IgnoreCase);
            if (m.Success) return "AMD " + m.Groups[2].Value;
        }
        return n;
    }

    // cut with "..." when a name is wider than the panel
    string Fit(string text, Font f, float maxW)
    {
        if (MW(text, f) <= maxW) return text;
        while (text.Length > 1 && MW(text + "\u2026", f) > maxW) text = text.Substring(0, text.Length - 1);
        return text.TrimEnd() + "\u2026";
    }

    // one device block of the overlay (CPU, iGPU or eGPU): the same three readings in the same places every time
    class Dev
    {
        public string Name, Model = "", MemCap = "", Use = "--", UseU = "", Tmp = "--", TmpU = "", Pw = "--", PwU = "", Mem = "--", MemU = "";
        public int UsePct = -1, MemPct = -1;
        public Color C;
    }

    // used / total memory in one unit: "6.2 / 12" GB, or "312 / 512" MB when the total is under 1 GB
    static string MemText(double usedGb, double totalGb, out string unit)
    {
        CultureInfo ci = CultureInfo.InvariantCulture;
        if (totalGb >= 1)
        {
            unit = "GB";
            bool whole = totalGb >= 10 || Math.Abs(totalGb - Math.Round(totalGb)) < 0.05;
            return usedGb.ToString("F1", ci) + " / " + totalGb.ToString(whole ? "F0" : "F1", ci);
        }
        unit = "MB";
        return Math.Round(usedGb * 1024).ToString("F0", ci) + " / " + Math.Round(totalGb * 1024).ToString("F0", ci);
    }

    // watts: one decimal under 10 W, whole watts above
    static void SetWatts(Dev d, double w)
    {
        if (w <= 0) return;
        d.Pw = w.ToString(w < 10 ? "F1" : "F0", CultureInfo.InvariantCulture); d.PwU = "W";
    }

    // host battery icon: outline, nub and a fill that follows the level
    static void BattIcon(Graphics g, int x, int y, int w, int h, int pct, Color c)
    {
        int nub = Math.Max(2, h / 4);
        using (GraphicsPath body = RoundedRect(new Rectangle(x, y, w - nub, h), Math.Max(2, h / 4)))
        using (Pen edge = new Pen(Color.FromArgb(190, 235, 235, 235), 1.2f))
        {
            g.DrawPath(edge, body);
            using (SolidBrush nb = new SolidBrush(Color.FromArgb(190, 235, 235, 235)))
                g.FillRectangle(nb, x + w - nub, y + h / 3, nub, Math.Max(2, h / 3));
        }
        int inW = w - nub - 4;
        int fw = Math.Max(2, (int)Math.Round(inW * Math.Max(0, Math.Min(100, pct)) / 100.0));
        using (SolidBrush fb = new SolidBrush(c))
            g.FillRectangle(fb, x + 2, y + 2, fw, h - 3);
    }

    // usage bar: a thin capsule filled from the left (pct < 0 = no reading, only the empty track is drawn)
    static void HBar(Graphics g, int x, int y, int w, int h, int pct, Color c)
    {
        using (GraphicsPath track = RoundedRect(new Rectangle(x, y, w, h), Math.Max(1, h / 2)))
        using (SolidBrush tb = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
            g.FillPath(tb, track);
        if (pct <= 0) return;
        int fw = Math.Max(h, (int)Math.Round(w * Math.Min(100, pct) / 100.0));
        using (GraphicsPath fp = RoundedRect(new Rectangle(x, y, fw, h), Math.Max(1, h / 2)))
        using (LinearGradientBrush gb = new LinearGradientBrush(new Rectangle(x, y, Math.Max(2, w), h), Color.FromArgb(150, c), c, 0f))
            g.FillPath(gb, fp);
    }

    // one reading: small dim caption, the value under it (small unit after the number) and, for usage and memory, a bar
    void Tile(Graphics g, string cap, string num, string unit, int pct, bool bar, Color c, int x, int wCell, float y, float capH, float valH, int barH, int gapPx)
    {
        using (SolidBrush vb = new SolidBrush(c))
        using (SolidBrush ub = new SolidBrush(Color.FromArgb(165, c)))
        {
            T(g, cap, unitFont, ub, x, y);
            float vy = y + capH;
            T(g, num, font, vb, x, vy);
            if (unit.Length > 0) T(g, unit, unitFont, ub, x + MW(num, font) + unitGap, vy + unitDy);
        }
        if (bar) HBar(g, x, (int)Math.Round(y + capH + valH) + gapPx, wCell, barH, pct, c);
    }

    // the last GraphFrames frame times as a line: flat = smooth pacing, spikes = stutter. Newest frame on the right.
    // The dashed line is the average; frames far above it are marked with an orange dot.
    void FrameGraph(Graphics g, int x, int y, int w, int h, float sc, float[] f, int n)
    {
        Color lc = Color.FromArgb(255, 235, 235, 235);
        GraphicsState saved = g.Save();
        using (GraphicsPath box = RoundedRect(new Rectangle(x, y, w, h), Math.Max(2, Px(sc, 3))))
        {
            g.SetClip(box);
            using (SolidBrush plate = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
                g.FillRectangle(plate, x, y, w, h);
            if (f != null && n >= 2)
            {
                double sum = 0;
                float peak = 0f;
                for (int i = 0; i < n; i++) { sum += f[i]; if (f[i] > peak) peak = f[i]; }
                float avg = (float)(sum / n);
                float ymax = Math.Max(Math.Max(10f, avg * 2.5f), Math.Min(peak * 1.1f, 100f));
                float step = (float)w / (GraphFrames - 1);
                float usable = h - 3f;
                PointF[] pts = new PointF[n];
                for (int i = 0; i < n; i++)
                {
                    float v = Math.Min(f[i], ymax);
                    pts[i] = new PointF(x + w - (n - 1 - i) * step, y + h - 1f - (v / ymax) * usable);
                }
                float ay = y + h - 1f - (Math.Min(avg, ymax) / ymax) * usable;
                using (Pen avgLine = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
                {
                    avgLine.DashStyle = DashStyle.Dash;
                    g.DrawLine(avgLine, x, ay, x + w, ay);
                }
                PointF[] poly = new PointF[n + 2];
                for (int i = 0; i < n; i++) poly[i] = pts[i];
                poly[n] = new PointF(pts[n - 1].X, y + h);
                poly[n + 1] = new PointF(pts[0].X, y + h);
                using (LinearGradientBrush fill = new LinearGradientBrush(new Rectangle(x, y, w, h), Color.FromArgb(100, lc), Color.FromArgb(0, lc), 90f))
                    g.FillPolygon(fill, poly);
                using (Pen line = new Pen(lc, Math.Max(1.2f, sc)))
                {
                    line.LineJoin = LineJoin.Round;
                    g.DrawLines(line, pts);
                }
                float spike = Math.Max(avg * 2f, avg + 8f);
                float r = Math.Max(1.5f, sc * 1.6f);
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(255, 255, 140, 40)))
                    for (int i = 0; i < n; i++)
                        if (f[i] >= spike) g.FillEllipse(dot, pts[i].X - r, pts[i].Y - r, r * 2f, r * 2f);
            }
        }
        g.Restore(saved);
    }

    // ---------------- the overlay ----------------
    //   top:    FPS (big), 1% low FPS, and the frame-time graph. These belong to the game, not to one chip, so they appear once.
    //   header: the host's battery sits beside 1% low (left out on a machine without a battery). Everything adapts to the machine:
    //           no game being counted = no FPS header or graph; a reading no device reports = no column for it.
    //   below:  one block each for CPU, iGPU and eGPU, always in that order, always the same four readings:
    //           USAGE, TEMP, WATTS and memory (RAM for the CPU, VRAM for the GPUs).
    //   A block is left out when that device is not there (no built-in GPU, or no eGPU connected).
    Bitmap DrawOverlay(Snap s, float sc, Color col, Color ccol, Color icol)
    {
        CultureInfo ci = CultureInfo.InvariantCulture;
        Reading r = s.R;
        string unit;
        List<Dev> devs = new List<Dev>();

        {
            Dev d = new Dev();
            d.Name = "CPU"; d.C = ccol; d.MemCap = "RAM";
            d.Model = ShortName(CpuRaw());
            if (s.CpuPct >= 0) { d.Use = s.CpuPct.ToString(ci); d.UseU = "%"; d.UsePct = s.CpuPct; }
            if (s.CpuTemp > 0) { d.Tmp = s.CpuTemp.ToString(ci); d.TmpU = "\u00B0C"; }
            SetWatts(d, s.CpuW);
            if (s.RamTotalGb > 0 && s.RamUsedGb >= 0)
            {
                d.Mem = MemText(s.RamUsedGb, s.RamTotalGb, out unit); d.MemU = unit;
                d.MemPct = (int)Math.Round(s.RamUsedGb * 100.0 / s.RamTotalGb);
            }
            devs.Add(d);
        }
        if (s.HaveIgpu)
        {
            Dev d = new Dev();
            d.Name = "iGPU"; d.C = icol; d.MemCap = s.IgpuCombined ? "MEMORY" : "VRAM";
            d.Model = Regex.Replace(IgpuLabel(s.IgpuName, CpuRaw()), @"\s+Graphics$", "", RegexOptions.IgnoreCase);
            if (s.IgpuPct >= 0) { d.Use = s.IgpuPct.ToString(ci); d.UseU = "%"; d.UsePct = s.IgpuPct; }
            if (s.CpuTemp > 0) { d.Tmp = s.CpuTemp.ToString(ci); d.TmpU = "\u00B0C"; }          // the CPU and the built-in GPU are one chip: one temperature
            SetWatts(d, s.IgpuW);
            if (s.IgpuVramUsedGb >= 0 && s.IgpuVramTotalGb > 0)
            {
                d.Mem = MemText(s.IgpuVramUsedGb, s.IgpuVramTotalGb, out unit); d.MemU = unit;
                d.MemPct = (int)Math.Round(s.IgpuVramUsedGb * 100.0 / s.IgpuVramTotalGb);
            }
            devs.Add(d);
        }
        if (r != null)
        {
            Dev d = new Dev();
            d.Name = "eGPU"; d.C = col; d.MemCap = "VRAM";
            d.Model = ShortName(r.Name);
            if (r.LoadPct >= 0) { d.Use = r.LoadPct.ToString(ci); d.UseU = "%"; d.UsePct = r.LoadPct; }
            if (r.TempC > 0) { d.Tmp = r.TempC.ToString(ci); d.TmpU = "\u00B0C"; }
            SetWatts(d, r.PowerW);
            if (r.VramTotalGb > 0 && r.VramUsedGb >= 0)
            {
                d.Mem = MemText(r.VramUsedGb, r.VramTotalGb, out unit); d.MemU = unit;
                d.MemPct = (int)Math.Round(r.VramUsedGb * 100.0 / r.VramTotalGb);
            }
            devs.Add(d);
        }

        foreach (DGpuInfo gi in s.DGpus)
        {
            Dev d = new Dev();
            d.Name = "dGPU"; d.C = dcol; d.MemCap = "VRAM";
            d.Model = Regex.Replace(ShortName(gi.Name), @"\s+Graphics$", "", RegexOptions.IgnoreCase);
            if (gi.LastPct >= 0) { d.Use = gi.LastPct.ToString(ci); d.UseU = "%"; d.UsePct = gi.LastPct; }
            if (gi.LastVram >= 0 && gi.TotalGb > 0)
            {
                d.Mem = MemText(gi.LastVram, gi.TotalGb, out unit); d.MemU = unit;
                d.MemPct = (int)Math.Round(gi.LastVram * 100.0 / gi.TotalGb);
            }
            devs.Add(d);
        }

        int padX = Px(sc, 11), padY = Px(sc, 8), gap = Px(sc, 12), blockGap = Px(sc, 9), lineH = Px(sc, 22);
        int pillH = lineH - Px(sc, 5), barH = Math.Max(3, Px(sc, 4)), barGap = Px(sc, 3), graphH = Px(sc, 36), headGap = Px(sc, 6);
        float fh = fpsFont.GetHeight(96f), capH = unitFont.GetHeight(96f), valH = font.GetHeight(96f);

        // Adaptive: a reading that no device on this machine can report is not drawn at all (no empty "--" columns), the FPS header and
        // graph appear only while a game is being counted, and the battery tile only exists on a machine with a battery.
        // The columns that remain are the same in every block: usage | temperature | watts | memory.
        bool[] has = new bool[4];
        foreach (Dev dv in devs) { has[0] |= dv.Use != "--"; has[1] |= dv.Tmp != "--"; has[2] |= dv.Pw != "--"; has[3] |= dv.Mem != "--"; }
        int[] cellsN = { 5, 5, 5, 11 };
        List<int> cols = new List<int>();
        for (int q = 0; q < 4; q++) if (has[q]) cols.Add(q);
        int capW = Cells(4, cw) + Px(sc, 8);
        int colsW = 0;
        foreach (int q in cols) colsW += Cells(cellsN[q], cw);
        int baseW = padX + (cols.Count > 0 ? colsW + (cols.Count - 1) * gap : Cells(14, cw)) + padX;

        if (!adminKnown) { adminKnown = true; isAdmin = IsAdmin(); }
        bool hasGame = s.Fps > 0 || s.FrameCount > 0;
        string hint = (!hasGame && !isAdmin) ? "FPS needs administrator" : "";
        bool batt = s.BattState != 0 && s.BattPct >= 0;

        // the panel is as wide as the widest thing in it: the columns, the longest model name, or the header
        int wNeed = baseW;
        foreach (Dev dv in devs) wNeed = Math.Max(wNeed, padX + capW + gap + (int)Math.Ceiling(MW(dv.Model, font)) + padX);
        int lw = Cells(7, cw);
        int iconW = Px(sc, 21), iconH = Px(sc, 10);
        string battCap = s.BattState == 2 ? "CHARGING" : (s.BattState == 3 ? "PLUGGED IN" : "BATTERY");
        string battW = s.BattW > 0 ? s.BattW.ToString(s.BattW < 10 ? "F1" : "F0", ci) + " W" : "";
        int bw = 0;
        if (batt)
        {
            float capRow = MW(battCap, unitFont) + (battW.Length > 0 ? Px(sc, 8) + MW(battW, unitFont) : 0f);
            float valRow = iconW + Px(sc, 6) + MW("100", font) + MW("%", unitFont) + unitGap;
            bw = (int)Math.Ceiling(Math.Max(capRow, valRow));
        }
        float fpsBlock = MW("000", fpsFont) + Px(sc, 5) + MW("FPS", unitFont);
        bool headLeft = hasGame || hint.Length > 0;          // something besides the battery in the header
        int headNeed = 0;
        if (hasGame) headNeed = padX + (int)Math.Ceiling(fpsBlock) + gap + lw + (batt ? 2 * gap + bw : 0) + padX;
        else if (headLeft) headNeed = padX + (int)Math.Ceiling(MW(hint, unitFont)) + (batt ? 2 * gap + bw : 0) + padX;
        else if (batt) headNeed = padX + bw + padX;
        int w = Math.Max(wNeed, headNeed), inner = w - 2 * padX;
        int colGap = cols.Count > 1 ? gap + (w - baseW) / (cols.Count - 1) : gap;          // spare width is shared between the columns
        int[] cx = new int[4], cwd = new int[4];
        int xx = padX;
        foreach (int q in cols) { cwd[q] = Cells(cellsN[q], cw); cx[q] = xx; xx += cwd[q] + colGap; }
        if (cols.Count > 0) { int lq = cols[cols.Count - 1]; if (cx[lq] + cwd[lq] + padX > w) cx[lq] = w - padX - cwd[lq]; }

        int headH = hasGame ? (int)Math.Ceiling(Math.Max(fh, capH + valH)) : ((batt || headLeft) ? (int)Math.Ceiling(capH + valH) : 0);
        int rowH = (int)Math.Ceiling(valH);
        int tileH = (int)Math.Ceiling(capH + valH) + barGap + barH;
        int blockH = lineH + tileH;
        int topH = hasGame ? headH + headGap + rowH + Px(sc, 3) + graphH : headH;          // everything above the device blocks
        int devTop = padY + topH + (topH > 0 ? blockGap : 0);
        int h = devTop + devs.Count * blockH + Math.Max(0, devs.Count - 1) * blockGap + padY;

        Color[] rowColors = new Color[devs.Count];
        for (int i = 0; i < devs.Count; i++) rowColors[i] = devs[i].C;
        Color neutral = Color.FromArgb(255, 238, 238, 238);

        Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            Setup(g);
            Panel(g, w, h, sc, rowColors, Alpha(24));      // floor only keeps a 100% setting from vanishing; it used to be 200, which made 25, 50 and 75% look the same

            // ---- header: FPS on the left, 1% low and the host battery on the right ----
            using (SolidBrush fb = new SolidBrush(neutral))
            using (SolidBrush fd = new SolidBrush(Color.FromArgb(170, neutral)))
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(40, neutral)))
            {
                int bx = headLeft ? w - padX - bw : padX;
                float ly = padY + (headH - (capH + valH)) / 2f;
                if (hasGame)
                {
                    string num = s.Fps > 0 ? s.Fps.ToString(ci) : "--";
                    float numY = padY + (headH - fh) / 2f;
                    Glow(g, num, fpsFont, glow, padX, numY);
                    T(g, num, fpsFont, fb, padX, numY);
                    T(g, "FPS", unitFont, fd, padX + MW(num, fpsFont) + Px(sc, 5), numY + AscentPx(fpsFont) - AscentPx(unitFont));

                    int lx = (batt ? bx - 2 * gap : w - padX) - lw;
                    string low = s.Low1 > 0 ? Math.Round(s.Low1).ToString("F0", ci) : "--";
                    T(g, "1% LOW", unitFont, fd, lx + lw - MW("1% LOW", unitFont), ly);
                    Val(g, low, s.Low1 > 0 ? "FPS" : "", fb, fd, lx, lw, ly + capH);
                }
                else if (hint.Length > 0)
                    T(g, hint, unitFont, fd, padX, ly + capH + unitDy);

                // host battery: level and state on the right, watts on the caption line
                if (batt)
                {
                    if (headLeft)
                        using (Pen div = new Pen(Color.FromArgb(40, 255, 255, 255), 1f))
                            g.DrawLine(div, bx - gap, padY + Px(sc, 4), bx - gap, padY + headH - Px(sc, 4));
                    Color bc = s.BattState == 2 ? Color.FromArgb(255, 90, 215, 255)
                             : s.BattPct <= 15 ? Color.FromArgb(255, 255, 90, 80)
                             : s.BattPct <= 35 ? Color.FromArgb(255, 255, 190, 60)
                             : Color.FromArgb(255, 110, 230, 120);
                    using (SolidBrush bb = new SolidBrush(bc))
                    {
                        T(g, battCap, unitFont, fd, bx, ly);
                        if (battW.Length > 0) T(g, battW, unitFont, bb, bx + bw - MW(battW, unitFont), ly);
                        float vy = ly + capH;
                        BattIcon(g, bx, (int)Math.Round(vy + (valH - iconH) / 2f), iconW, iconH, s.BattPct, bc);
                        string bnum = s.BattPct.ToString(ci);
                        T(g, bnum, font, bb, bx + iconW + Px(sc, 6), vy);
                        T(g, "%", unitFont, fd, bx + iconW + Px(sc, 6) + MW(bnum, font) + unitGap, vy + unitDy);
                    }
                }
            }

            // ---- frame time: average in ms, then the graph (only while a game is being counted) ----
            if (hasGame)
            {
                int fy = padY + headH + headGap;
                using (SolidBrush fb = new SolidBrush(neutral))
                using (SolidBrush fd = new SolidBrush(Color.FromArgb(170, neutral)))
                {
                    double sum = 0;
                    for (int i = 0; i < s.FrameCount; i++) sum += s.Frames[i];
                    string ms = s.FrameCount > 0 ? (sum / s.FrameCount).ToString("F1", ci) : "--";
                    LabVal(g, "FRAME TIME", ms, s.FrameCount > 0 ? "ms" : "", fb, fd, padX, inner, fy);
                }
                FrameGraph(g, padX, fy + rowH + Px(sc, 3), inner, graphH, sc, s.Frames, s.FrameCount);
            }

            // ---- one block per device ----
            for (int k = 0; k < devs.Count; k++)
            {
                Dev d = devs[k];
                int top = devTop + k * (blockH + blockGap);
                if (topH > 0 || k > 0)
                    using (Pen sep = new Pen(Color.FromArgb(30, 255, 255, 255), 1f))
                        g.DrawLine(sep, padX, top - blockGap / 2, w - padX, top - blockGap / 2);
                using (SolidBrush vb = new SolidBrush(d.C))
                {
                    Pill(g, d.Name, d.C, padX, top + (lineH - pillH) / 2, capW, pillH);
                    int mx = padX + capW + gap;
                    T(g, Fit(d.Model, font, w - padX - mx), font, vb, mx, top + (lineH - valH) / 2f);
                }
                float ty = top + lineH;
                foreach (int q in cols)
                {
                    if (q == 0) Tile(g, "USAGE", d.Use, d.UseU, d.UsePct, true, d.C, cx[q], cwd[q], ty, capH, valH, barH, barGap);
                    else if (q == 1) Tile(g, "TEMP", d.Tmp, d.TmpU, -1, false, d.C, cx[q], cwd[q], ty, capH, valH, barH, barGap);
                    else if (q == 2) Tile(g, "WATTS", d.Pw, d.PwU, -1, false, d.C, cx[q], cwd[q], ty, capH, valH, barH, barGap);
                    else Tile(g, d.MemCap, d.Mem, d.MemU, d.MemPct, true, d.C, cx[q], cwd[q], ty, capH, valH, barH, barGap);
                }
            }
        }
        return bmp;
    }

    void RenderCore()
    {
        long t0 = Stopwatch.GetTimestamp();
        Snap s = last;
        if (s == null || !s.Show || IsDisposed) return;

        float sc = 1.5f * p.Size / 100f;
        EnsureFonts(sc);
        unitGap = sc;
        int ci0 = Math.Max(0, Math.Min(Palette.Length - 1, p.Color));
        Color col = Palette[ci0];                                  // eGPU
        Color ccol = Palette[(ci0 + 1) % Palette.Length];          // CPU
        Color icol = Palette[(ci0 + 2) % Palette.Length];          // iGPU
        dcol = Palette[(ci0 + 3) % Palette.Length];                // other discrete GPUs

        Bitmap bmp = null;
        try
        {
            bmp = DrawOverlay(s, sc, col, ccol, icol);

            // ---- place it on the screen of the foreground game, in the chosen corner ----
            Rectangle b = s.Bounds.IsEmpty ? Screen.PrimaryScreen.Bounds : s.Bounds;
            int m = Px(sc, 10);
            int px = (p.Corner & 1) != 0 ? b.Right - bmp.Width - m : b.Left + m;
            int py = (p.Corner & 2) != 0 ? b.Bottom - bmp.Height - m : b.Top + m;
            Push(bmp, px, py);
        }
        finally { if (bmp != null) bmp.Dispose(); }

        if (!visible) { visible = true; ShowWindow(Handle, SW_SHOWNOACTIVATE); }
        SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);   // stay above a game that grabbed the top
        drawMs += (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
        draws++;
    }

    void Push(Bitmap bmp, int x, int y)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);
        IntPtr hBmp = IntPtr.Zero, old = IntPtr.Zero;
        try
        {
            hBmp = bmp.GetHbitmap(Color.FromArgb(0));
            old = SelectObject(memDc, hBmp);
            POINT dst = new POINT(); dst.x = x; dst.y = y;
            SIZE size = new SIZE(); size.cx = bmp.Width; size.cy = bmp.Height;
            POINT src = new POINT();
            BLENDFUNCTION bf = new BLENDFUNCTION();
            bf.BlendOp = 0; bf.BlendFlags = 0; bf.SourceConstantAlpha = 255; bf.AlphaFormat = 1;     // AC_SRC_OVER, AC_SRC_ALPHA
            if (!UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref bf, 2))   // ULW_ALPHA
                Err("Overlay: UpdateLayeredWindow failed, Win32 error " + Marshal.GetLastWin32Error() + ".");
        }
        finally
        {
            if (hBmp != IntPtr.Zero) { SelectObject(memDc, old); DeleteObject(hBmp); }
            DeleteDC(memDc);
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        int d = radius * 2;
        GraphicsPath gp = new GraphicsPath();
        gp.AddArc(r.X, r.Y, d, d, 180, 90);
        gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        gp.CloseFigure();
        return gp;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (font != null) font.Dispose();
            if (fpsFont != null) fpsFont.Dispose();
            if (unitFont != null) unitFont.Dispose();
            if (pillFont != null) pillFont.Dispose();
            if (shadow != null) shadow.Dispose();
            if (measG != null) measG.Dispose();
            if (measBmp != null) measBmp.Dispose();
            if (sf != null) sf.Dispose();
        }
        base.Dispose(disposing);
    }
}


// OverlayHotkey.cs - assignable overlay hotkey for eGPU-Status: a keyboard shortcut and/or a gamepad button combination.
// Written for the .NET Framework C# 5 compiler used by build.bat (no newer syntax).
//
//   Keyboard: registered with Windows (RegisterHotKey). No keyboard hook, nothing is injected or watched, and the game never sees
//             the keys. A shortcut that another program already owns is refused when you pick it, instead of silently doing nothing.
//             Shortcuts that would steal normal typing or well-known commands (Ctrl + C, Alt + F4, AltGr characters ...) are refused too.
//   Gamepad:  XInput (Xbox-style controllers, and anything Steam Input / DS4Windows presents as one). A game also sees the buttons,
//             so the combination must be 2 to 4 buttons held together for half a second, and exactly those buttons: it can not
//             fire by accident during play. The controller is only polled while a gamepad shortcut is set.

// ---- keyboard shortcut rules: what may be chosen, how it is written, and the checks that depend on the keyboard layout ----
static class KeyCombo
{
    public const uint ModAlt = 0x1, ModCtrl = 0x2, ModShift = 0x4;          // same values as Windows' MOD_ALT / MOD_CONTROL / MOD_SHIFT
    public const uint DefaultMods = ModCtrl | ModAlt | ModShift, DefaultVk = 0x45;      // Ctrl + Alt + Shift + E, the shortcut before it was assignable

    [DllImport("user32.dll")] static extern int GetKeyboardLayoutList(int nBuff, [Out] IntPtr[] lpList);
    [DllImport("user32.dll")] static extern uint MapVirtualKeyEx(uint uCode, uint uMapType, IntPtr dwhkl);
    [DllImport("user32.dll")]
    static extern int ToUnicodeEx(uint wVirtKey, uint wScanCode, byte[] lpKeyState,
        [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pwszBuff, int cchBuff, uint wFlags, IntPtr dwhkl);

    static int Count(uint mods)
    {
        int n = 0;
        if ((mods & ModCtrl) != 0) n++;
        if ((mods & ModAlt) != 0) n++;
        if ((mods & ModShift) != 0) n++;
        return n;
    }

    // Only keys that make sense for a shortcut. Everything else (Esc, Tab, Enter, Backspace, Caps Lock, media keys ...) is refused.
    public static bool IsAllowedKey(uint vk)
    {
        if (vk >= 0x30 && vk <= 0x39) return true;        // 0-9
        if (vk >= 0x41 && vk <= 0x5A) return true;        // A-Z
        if (vk >= 0x70 && vk <= 0x87) return true;        // F1-F24
        if (vk >= 0x60 && vk <= 0x6F) return true;        // number pad
        if (vk >= 0x21 && vk <= 0x28) return true;        // Page Up/Down, End, Home, arrows
        if (vk >= 0xBA && vk <= 0xC0) return true;        // ; = , - . / `
        if (vk >= 0xDB && vk <= 0xDF) return true;        // [ \ ] ' and the extra key some layouts have
        switch (vk)
        {
            case 0x20: case 0x13: case 0x2C: case 0x2D: case 0x2E: case 0x91: case 0xE2: return true;    // Space, Pause, Print Screen, Insert, Delete, Scroll Lock, < > key
        }
        return false;
    }

    // Rules that do not depend on the keyboard. Returns null when the shortcut is acceptable, else the reason in plain words.
    public static string CheckShape(uint mods, uint vk)
    {
        if (vk == 0) return "No key.";
        if ((mods & ~(ModAlt | ModCtrl | ModShift)) != 0) return "Windows-key shortcuts are reserved by Windows. Use Ctrl, Alt and/or Shift.";
        if (!IsAllowedKey(vk)) return "That key can't be used for a shortcut. Try a letter, a number, an F key or an arrow key.";
        bool rareFKey = vk >= 0x7C && vk <= 0x87;         // F13-F24: no program or game uses them, so they may stand alone
        if (!rareFKey && Count(mods) < 2)
            return "Hold at least two of Ctrl, Alt and Shift together with the key. One modifier alone would take over a shortcut that programs and games use (Ctrl + C, Alt + F4 ...).";
        if (vk == 0x2E && (mods & ModCtrl) != 0 && (mods & ModAlt) != 0) return "Ctrl + Alt + Delete is reserved by Windows.";
        return null;
    }

    // Ctrl + Alt is the same as the AltGr key on many keyboard layouts (German, French, Spanish, US-International ...). A global shortcut
    // on it would stop that character from being typed anywhere, so it is refused on every keyboard layout installed on this PC.
    public static string CheckLayout(uint mods, uint vk)
    {
        if ((mods & ModCtrl) == 0 || (mods & ModAlt) == 0) return null;
        try
        {
            IntPtr[] layouts = new IntPtr[64];
            int count = GetKeyboardLayoutList(layouts.Length, layouts);
            for (int i = 0; i < count; i++)
            {
                byte[] state = new byte[256];
                state[0x11] = 0x80; state[0xA2] = 0x80;       // Ctrl
                state[0x12] = 0x80; state[0xA5] = 0x80;       // Alt (right Alt, as AltGr is)
                if ((mods & ModShift) != 0) { state[0x10] = 0x80; state[0xA0] = 0x80; }
                uint scan = MapVirtualKeyEx(vk, 0, layouts[i]);
                StringBuilder sb = new StringBuilder(8);
                int r = ToUnicodeEx(vk, scan, state, sb, sb.Capacity, 4, layouts[i]);      // flag 4: do not disturb the keyboard's dead-key state
                bool types = r < 0 || (r > 0 && sb.Length > 0 && sb[0] >= ' ' && sb[0] != (char)0x7F);
                if (types)
                    return "On one of your keyboard layouts, Ctrl + Alt is the AltGr key and types a character with this key, so this shortcut would stop it working. Add Shift or pick another key.";
            }
        }
        catch { }
        return null;
    }

    public static string Describe(uint mods, uint vk)
    {
        if (vk == 0) return "none";
        StringBuilder sb = new StringBuilder();
        if ((mods & ModCtrl) != 0) sb.Append("Ctrl + ");
        if ((mods & ModAlt) != 0) sb.Append("Alt + ");
        if ((mods & ModShift) != 0) sb.Append("Shift + ");
        sb.Append(KeyName(vk));
        return sb.ToString();
    }

    public static string KeyName(uint vk)
    {
        if ((vk >= 0x30 && vk <= 0x39) || (vk >= 0x41 && vk <= 0x5A)) return ((char)vk).ToString();
        if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
        if (vk >= 0x60 && vk <= 0x69) return "Num " + (vk - 0x60);
        switch (vk)
        {
            case 0x6A: return "Num *";
            case 0x6B: return "Num +";
            case 0x6C: return "Num ,";
            case 0x6D: return "Num -";
            case 0x6E: return "Num .";
            case 0x6F: return "Num /";
            case 0x20: return "Space";
            case 0x13: return "Pause";
            case 0x21: return "Page Up";
            case 0x22: return "Page Down";
            case 0x23: return "End";
            case 0x24: return "Home";
            case 0x25: return "Left";
            case 0x26: return "Up";
            case 0x27: return "Right";
            case 0x28: return "Down";
            case 0x2C: return "Print Screen";
            case 0x2D: return "Insert";
            case 0x2E: return "Delete";
            case 0x91: return "Scroll Lock";
            case 0xBA: return ";";
            case 0xBB: return "=";
            case 0xBC: return ",";
            case 0xBD: return "-";
            case 0xBE: return ".";
            case 0xBF: return "/";
            case 0xC0: return "`";
            case 0xDB: return "[";
            case 0xDC: return "\\";
            case 0xDD: return "]";
            case 0xDE: return "'";
            case 0xDF: return "OEM 8";
            case 0xE2: return "<";
        }
        return "Key 0x" + vk.ToString("X2");
    }
}

// ---- gamepad combination: a set of XInput buttons (the two triggers count as buttons too) ----
static class PadCombo
{
    public const uint DUp = 0x1, DDown = 0x2, DLeft = 0x4, DRight = 0x8, Start = 0x10, Back = 0x20, L3 = 0x40, R3 = 0x80,
        LB = 0x100, RB = 0x200, A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000, LT = 0x10000, RT = 0x20000;
    public const uint Valid = 0x3F3FF;           // every bit above; the Guide / Xbox button is not readable through XInput
    public const int MinButtons = 2, MaxButtons = 4;
    public const int DefaultHoldMs = 500, MinHoldMs = 200, MaxHoldMs = 3000;

    static readonly uint[] Order = { A, B, X, Y, LB, RB, LT, RT, Back, Start, L3, R3, DUp, DDown, DLeft, DRight };
    static readonly string[] Names = { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "View", "Menu", "L3", "R3", "D-pad Up", "D-pad Down", "D-pad Left", "D-pad Right" };

    public static int Count(uint mask)
    {
        int n = 0;
        for (uint m = mask; m != 0; m &= m - 1) n++;
        return n;
    }

    // null = fine, else the reason in plain words
    public static string Validate(uint mask)
    {
        if ((mask & ~Valid) != 0) return "That button combination is not supported.";
        int n = Count(mask);
        if (n < MinButtons) return "Hold two to four buttons together. A single button would also fire whenever a game uses it.";
        if (n > MaxButtons) return "That is too many buttons. Use two to four.";
        if ((mask & DUp) != 0 && (mask & DDown) != 0) return "Up and Down on the D-pad can't be pressed together.";
        if ((mask & DLeft) != 0 && (mask & DRight) != 0) return "Left and Right on the D-pad can't be pressed together.";
        return null;
    }

    public static string Describe(uint mask)
    {
        if (mask == 0) return "none";
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < Order.Length; i++)
        {
            if ((mask & Order[i]) == 0) continue;
            if (sb.Length > 0) sb.Append(" + ");
            sb.Append(Names[i]);
        }
        return sb.Length == 0 ? "none" : sb.ToString();
    }
}

// ---- XInput, loaded only when first used. xinput1_4 (Windows 8 and later) first, then the older xinput9_1_0. ----
[StructLayout(LayoutKind.Sequential)]
struct XState
{
    public uint Packet;
    public ushort Buttons;
    public byte LeftTrigger, RightTrigger;
    public short LX, LY, RX, RY;
}

static class XInputNative
{
    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern uint Get14(uint index, out XState state);
    [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")] static extern uint Get910(uint index, out XState state);

    static int api = -1;         // -1 not tried yet, 0 not available, 1 xinput1_4, 2 xinput9_1_0
    static readonly object gate = new object();

    static void Detect()
    {
        lock (gate)
        {
            if (api != -1) return;
            XState s;
            try { Get14(0, out s); api = 1; return; }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            catch (BadImageFormatException) { }
            try { Get910(0, out s); api = 2; return; }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            catch (BadImageFormatException) { }
            api = 0;
        }
    }

    public static bool Available { get { Detect(); return api > 0; } }

    // 0 = controller present and state filled in; anything else = no controller in that slot
    public static uint GetState(uint index, out XState state)
    {
        Detect();
        state = new XState();
        try
        {
            if (api == 1) return Get14(index, out state);
            if (api == 2) return Get910(index, out state);
        }
        catch (Exception) { }
        return 1167;     // ERROR_DEVICE_NOT_CONNECTED
    }
}

// ---- reads the four XInput slots. Slots without a controller are only looked at every 2 s (asking an empty slot is slow). ----
sealed class PadPoller
{
    const int Slots = 4, TriggerOn = 120, TriggerOff = 60;       // the triggers need a clear pull to count, and a clear release to stop counting
    readonly bool[] conn = new bool[Slots];
    readonly bool[] lt = new bool[Slots], rt = new bool[Slots];
    readonly long[] nextProbe = new long[Slots];
    readonly Stopwatch clock = Stopwatch.StartNew();

    // false = nothing connected in that slot (or not time to look yet). held = buttons held now (PadCombo bits).
    public bool Poll(int slot, out uint held)
    {
        held = 0;
        if (slot < 0 || slot >= Slots) return false;
        long now = clock.ElapsedMilliseconds;
        if (!conn[slot] && now < nextProbe[slot]) return false;
        XState s;
        if (XInputNative.GetState((uint)slot, out s) != 0)
        {
            conn[slot] = false;
            lt[slot] = false;
            rt[slot] = false;
            nextProbe[slot] = now + 2000;
            return false;
        }
        conn[slot] = true;
        lt[slot] = lt[slot] ? s.LeftTrigger >= TriggerOff : s.LeftTrigger >= TriggerOn;
        rt[slot] = rt[slot] ? s.RightTrigger >= TriggerOff : s.RightTrigger >= TriggerOn;
        uint h = (uint)s.Buttons & 0xF3FF;           // the 14 digital buttons (bit 0x0400, the Guide button, is not reported by this call)
        if (lt[slot]) h |= PadCombo.LT;
        if (rt[slot]) h |= PadCombo.RT;
        held = h;
        return true;
    }
}

// ---- background thread that fires an event when the chosen combination has been held. Runs only while a gamepad shortcut is set. ----
sealed class PadWatcher
{
    public event Action Fired;                         // raised on the worker thread: do not touch the UI directly from it
    readonly Action<string> log;
    readonly object gate = new object();
    Thread thread;
    ManualResetEvent stopEv;
    volatile uint chord;
    volatile int holdMs = PadCombo.DefaultHoldMs;
    bool noXInputLogged;

    public PadWatcher(Action<string> log) { this.log = log; }

    public bool Running { get { lock (gate) { return thread != null && thread.IsAlive; } } }

    public void Start(uint chordMask, int hold)
    {
        lock (gate)
        {
            chord = chordMask;
            holdMs = Math.Max(PadCombo.MinHoldMs, Math.Min(PadCombo.MaxHoldMs, hold));
            if (thread != null && thread.IsAlive) return;          // already running: it picks up the new values by itself
            if (!XInputNative.Available)
            {
                if (!noXInputLogged) { noXInputLogged = true; log("Overlay gamepad hotkey: XInput is not available on this PC, so the gamepad shortcut can't work."); }
                return;
            }
            stopEv = new ManualResetEvent(false);
            ManualResetEvent ev = stopEv;
            thread = new Thread(delegate () { Loop(ev); });
            thread.IsBackground = true;
            thread.Name = "overlay-gamepad-hotkey";
            thread.Start();
        }
    }

    public void Stop()
    {
        Thread t;
        ManualResetEvent ev;
        lock (gate)
        {
            t = thread;
            ev = stopEv;
            thread = null;
            stopEv = null;
            chord = 0;
        }
        if (ev != null) ev.Set();
        // The worker never waits for the UI thread (it only posts to it), so waiting for it here can not deadlock.
        if (t != null && t != Thread.CurrentThread) { try { t.Join(1500); } catch { } }
    }

    void Loop(ManualResetEvent ev)
    {
        try
        {
            PadPoller poll = new PadPoller();
            Stopwatch sw = Stopwatch.StartNew();
            long[] since = new long[4];          // when the exact combination was first seen on this controller (-1 = not held)
            bool[] armed = new bool[4];          // false after firing, until the buttons change: holding it longer fires once, not repeatedly
            for (int i = 0; i < 4; i++) { since[i] = -1; armed[i] = true; }
            int wait = 50;
            while (!ev.WaitOne(wait))
            {
                uint want = chord;
                if (want == 0) { wait = 200; continue; }
                long now = sw.ElapsedMilliseconds;
                bool any = false;
                for (int i = 0; i < 4; i++)
                {
                    uint held;
                    if (!poll.Poll(i, out held)) { since[i] = -1; armed[i] = true; continue; }
                    any = true;
                    if (held != want) { since[i] = -1; armed[i] = true; continue; }        // exactly the chosen buttons, nothing more, nothing less
                    if (!armed[i]) continue;
                    if (since[i] < 0) { since[i] = now; continue; }
                    if (now - since[i] >= holdMs)
                    {
                        armed[i] = false;
                        since[i] = -1;
                        if (ev.WaitOne(0)) return;
                        Action a = Fired;
                        if (a != null) { try { a(); } catch { } }
                    }
                }
                wait = any ? 40 : 500;
            }
        }
        catch (Exception e)
        {
            try { log("Overlay gamepad hotkey stopped: " + e.GetType().Name + ": " + e.Message); } catch { }
        }
    }
}

// What the person chose in the dialog below.
enum HotkeyAction { None, SetKeyboard, SetGamepad, ClearKeyboard, ClearGamepad, Reset }

// ---- the "Set hotkey" window: press a keyboard shortcut or hold a controller combination ----
// While it is open the overlay's real hotkeys are paused (see EgpuOverlay.SetHotkeysPaused), so the current shortcut can be picked
// again and pressing it does not switch the overlay on and off behind this window.
sealed class HotkeyDialog : Form
{
    public HotkeyAction Choice = HotkeyAction.None;
    public uint KeyMods, KeyVk, PadMask;

    const int WM_SYSCOMMAND = 0x0112, SC_KEYMENU = 0xF100;
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);

    readonly EgpuOverlay overlay;
    readonly Label live, status;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly PadPoller poller = new PadPoller();
    readonly uint[] peak = new uint[4];                // the most buttons held together on each controller during the current press
    bool done;

    public HotkeyDialog(EgpuOverlay ov)
    {
        overlay = ov;
        UiTheme.Refresh();
        Text = "Overlay hotkey";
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
        Shown += delegate { Activate(); timer.Start(); };

        int pad = UiTheme.S(24), gap = UiTheme.S(8), btnH = UiTheme.S(32);
        string[] labels = { "Clear keyboard", "Clear gamepad", "Reset to default", "Cancel" };
        HotkeyAction[] actions = { HotkeyAction.ClearKeyboard, HotkeyAction.ClearGamepad, HotkeyAction.Reset, HotkeyAction.None };
        TextFormatFlags mf = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        int[] bw = new int[labels.Length];
        int total = 0;
        for (int i = 0; i < labels.Length; i++)
        {
            bw[i] = Math.Max(UiTheme.S(88), TextRenderer.MeasureText(labels[i], UiTheme.FButton, new Size(int.MaxValue, btnH), mf).Width + UiTheme.S(32));
            total += bw[i] + (i > 0 ? gap : 0);
        }
        int clientW = Math.Max(UiTheme.S(500), total + 2 * pad);
        int cw = clientW - 2 * pad;

        TextFormatFlags wf = TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        string headText = "Set the overlay hotkey";
        string bodyText = "Press the keyboard shortcut you want, or hold two to four controller buttons together and let go.\nEsc cancels.";
        string statusText = "Now: keyboard " + overlay.KeyboardText + ", gamepad " + overlay.PadText + "."
            + (XInputNative.Available ? "" : "\nNo gamepad support (XInput) was found on this PC.");
        int headH = TextRenderer.MeasureText(headText, UiTheme.FHead, new Size(cw, int.MaxValue), wf).Height + UiTheme.S(4);
        int bodyH = TextRenderer.MeasureText(bodyText, UiTheme.FBody, new Size(cw, int.MaxValue), wf).Height + UiTheme.S(6);
        int statusH = Math.Max(UiTheme.S(44), TextRenderer.MeasureText(statusText, UiTheme.FBody, new Size(cw, int.MaxValue), wf).Height + UiTheme.S(8));
        int boxH = UiTheme.S(64), footerH = UiTheme.S(68);
        int y = UiTheme.S(3) + UiTheme.S(22);

        Panel strip = new Panel();
        strip.BackColor = UiTheme.Accent;
        strip.SetBounds(0, 0, clientW, UiTheme.S(3));
        Controls.Add(strip);

        Label head = new Label();
        head.AutoSize = false;
        head.UseMnemonic = false;
        head.Font = UiTheme.FHead;
        head.ForeColor = UiTheme.Text;
        head.BackColor = UiTheme.DialogBg;
        head.Text = headText;
        head.SetBounds(pad, y, cw, headH);
        Controls.Add(head);
        y += headH + UiTheme.S(10);

        Label body = new Label();
        body.AutoSize = false;
        body.UseMnemonic = false;
        body.Font = UiTheme.FBody;
        body.ForeColor = UiTheme.Sub;
        body.BackColor = UiTheme.DialogBg;
        body.Text = bodyText;
        body.SetBounds(pad, y, cw, bodyH);
        Controls.Add(body);
        y += bodyH + UiTheme.S(14);

        Panel box = new Panel();                                    // the live read-out of what is being pressed
        box.BackColor = UiTheme.Field;
        box.SetBounds(pad, y, cw, boxH);
        box.Paint += delegate (object s, PaintEventArgs e)
        {
            using (Pen line = new Pen(UiTheme.Line)) e.Graphics.DrawRectangle(line, 0, 0, box.Width - 1, box.Height - 1);
        };
        live = new Label();
        live.AutoSize = false;
        live.UseMnemonic = false;
        live.Font = UiTheme.FHead;
        live.ForeColor = UiTheme.Text;
        live.BackColor = UiTheme.Field;
        live.TextAlign = ContentAlignment.MiddleCenter;
        live.Text = "Waiting for a key or a button\u2026";
        live.SetBounds(1, 1, cw - 2, boxH - 2);
        box.Controls.Add(live);
        Controls.Add(box);
        y += boxH + UiTheme.S(10);

        status = new Label();
        status.AutoSize = false;
        status.UseMnemonic = false;
        status.Font = UiTheme.FBody;
        status.ForeColor = UiTheme.Sub;
        status.BackColor = UiTheme.DialogBg;
        status.Text = statusText;
        status.SetBounds(pad, y, cw, statusH);
        Controls.Add(status);
        y += statusH + UiTheme.S(14);

        Panel footer = new Panel();
        footer.BackColor = UiTheme.Footer;
        footer.SetBounds(0, y, clientW, footerH);
        Controls.Add(footer);

        int x = clientW - pad;
        for (int i = labels.Length - 1; i >= 0; i--)
        {
            x -= bw[i];
            HotkeyAction act = actions[i];
            Button b = new Button();
            b.Text = labels[i];
            b.Font = UiTheme.FButton;
            b.UseVisualStyleBackColor = false;
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Default;
            b.TabStop = false;                       // keys belong to the capture, not to the buttons
            b.BackColor = UiTheme.Field;
            b.ForeColor = UiTheme.Text;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = UiTheme.Line;
            b.FlatAppearance.MouseOverBackColor = UiTheme.FieldHover;
            b.FlatAppearance.MouseDownBackColor = UiTheme.FieldHover;
            b.SetBounds(x, (footerH - btnH) / 2, bw[i], btnH);
            b.Click += delegate { Choice = act; Finish(); };
            footer.Controls.Add(b);
            x -= gap;
        }
        ClientSize = new Size(clientW, y + footerH);

        timer.Interval = 50;
        timer.Tick += OnTick;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try { timer.Stop(); timer.Dispose(); } catch { }
        }
        base.Dispose(disposing);
    }

    void Finish()
    {
        if (done) return;
        done = true;
        try { timer.Stop(); } catch { }
        Close();
    }

    void SetStatus(string text, bool bad)
    {
        status.ForeColor = bad ? UiTheme.Bad : UiTheme.Sub;
        status.Text = text;
    }

    // Alt on its own would otherwise open the window's system menu and swallow the next key.
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_SYSCOMMAND && (m.WParam.ToInt64() & 0xFFF0) == SC_KEYMENU) return;
        base.WndProc(ref m);
    }

    // Every key press, including Alt combinations, Enter, Space and Tab, comes here first: the dialog records it instead of acting on it.
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (done) return true;
        Keys code = keyData & Keys.KeyCode;
        Keys mods = keyData & Keys.Modifiers;
        uint vk = (uint)code;
        if (code == Keys.Escape && mods == Keys.None) { Choice = HotkeyAction.None; Finish(); return true; }
        if (vk == 0x10 || vk == 0x11 || vk == 0x12 || vk == 0x5B || vk == 0x5C || (vk >= 0xA0 && vk <= 0xA5)) return true;     // a modifier on its own: wait for the key
        try { TryKey(mods, vk); }
        catch (Exception e) { SetStatus("Could not check that shortcut: " + e.Message, true); }
        return true;
    }

    void TryKey(Keys mods, uint vk)
    {
        uint m = 0;
        if ((mods & Keys.Control) != 0) m |= KeyCombo.ModCtrl;
        if ((mods & Keys.Alt) != 0) m |= KeyCombo.ModAlt;
        if ((mods & Keys.Shift) != 0) m |= KeyCombo.ModShift;
        if ((GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0)
        {
            SetStatus("Windows-key shortcuts are reserved by Windows. Use Ctrl, Alt and/or Shift.", true);
            return;
        }
        string why = overlay.CheckKeyboard(m, vk);
        if (why != null) { SetStatus(KeyCombo.Describe(m, vk) + " can't be used.\n" + why, true); return; }
        Choice = HotkeyAction.SetKeyboard;
        KeyMods = m;
        KeyVk = vk;
        Finish();
    }

    void TryPad(uint mask)
    {
        string why = PadCombo.Validate(mask);
        if (why != null) { SetStatus(PadCombo.Describe(mask) + " can't be used.\n" + why, true); return; }
        Choice = HotkeyAction.SetGamepad;
        PadMask = mask;
        Finish();
    }

    void OnTick(object sender, EventArgs e)
    {
        if (done) return;
        try
        {
            string padLive = null;
            for (int i = 0; i < 4; i++)
            {
                uint held;
                if (!poller.Poll(i, out held)) { peak[i] = 0; continue; }
                if (held != 0)
                {
                    if (PadCombo.Count(held) >= PadCombo.Count(peak[i])) peak[i] = held;
                    if (padLive == null) padLive = PadCombo.Describe(peak[i]);
                }
                else if (peak[i] != 0)             // everything let go: the combination is what was held at its largest
                {
                    uint got = peak[i];
                    peak[i] = 0;
                    TryPad(got);
                    if (done) return;
                }
            }
            if (padLive != null) { live.Text = padLive; return; }
            Keys m = Control.ModifierKeys;
            string t = "";
            if ((m & Keys.Control) != 0) t += "Ctrl + ";
            if ((m & Keys.Alt) != 0) t += "Alt + ";
            if ((m & Keys.Shift) != 0) t += "Shift + ";
            string text = t.Length > 0 ? t + "\u2026" : "Waiting for a key or a button\u2026";
            if (live.Text != text) live.Text = text;
        }
        catch (Exception ex) { SetStatus("Error: " + ex.Message, true); }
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
        if (args.Length > 0 && args[0] == "--rebar" && !RebarDrs.Lock()) { Console.Out.WriteLine("state=unknown;changed=0;error=another driver change is still running"); Environment.Exit(2); return; }
        if (args.Length > 0 && args[0] == "--power" && !RebarDrs.Lock()) { Console.Out.WriteLine("state=unknown;value=0;error=another driver change is still running"); Environment.Exit(2); return; }
        if (args.Length > 0 && args[0] == "--rebar") { Environment.Exit(RebarDrs.Run(args.Length > 1 ? args[1] : "status")); return; }      // Resizable BAR helper, see RebarDrs
        if (args.Length > 0 && args[0] == "--power") { Environment.Exit(RebarDrs.RunPstate(args.Length > 1 ? args[1] : "status", args.Length > 2 ? args[2] : "")); return; }      // GPU power mode helper, see RebarDrs.RunPstate
        if (args.Length > 0 && args[0] == "--probe") { Nvml.AnyGpu = Array.IndexOf(args, "--any-gpu") >= 0; ProbeChild.Run(); return; }   // NVIDIA reader helper, see Probe

        AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e) { CrashLog(Convert.ToString(e.ExceptionObject)); };
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e) { CrashLog(e.Exception.ToString()); };

        if (Array.IndexOf(args, "--restart") < 0 && Array.IndexOf(args, "--elevated") < 0 && TrayApp.HandOverToAdmin()) return;      // those two: never hand over twice

        bool created;
        using (Mutex m = new Mutex(true, "eGPU-Status-Tray", out created))
        {
            if (!created)
            {
                if (Array.IndexOf(args, "--restart") < 0 && Array.IndexOf(args, "--elevated") < 0) return;
                try { if (!m.WaitOne(10000)) return; } catch (AbandonedMutexException) { }
            }
            UiTheme.Init();          // DPI awareness, fonts and colours for the new look (before any window exists)
            Application.EnableVisualStyles();
            Application.Run(new TrayApp());
        }
    }
}
