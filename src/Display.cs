using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

public class Monitor
{
    public string Device;      // \\.\DISPLAY1 (can change after a restart)
    public string Id;          // stable identifier of the monitor
    public string Model;       // model code, for example ABC1234
    public string Desc;        // "Generic PnP Monitor"
    public bool Primary;
    public bool Active = true; // false: connected but not part of the desktop (disabled in Windows)
    public int X, Y, W, H, Hz;
    public List<string> Modes = new List<string>();


    public static string ModeKey(int w, int h, int hz) { return w + "x" + h + "@" + hz; }
    public static int ParseHz(string key) { int w, h, hz; ParseKey(key, out w, out h, out hz); return hz; }
    public static bool ParseKey(string key, out int w, out int h, out int hz)
    {
        w = h = hz = 0;
        var a = key.Split('x', '@');
        return a.Length == 3 && int.TryParse(a[0], out w) && int.TryParse(a[1], out h) && int.TryParse(a[2], out hz);
    }

    public string DefaultName()
    {
        string max = Modes.Count > 0 ? Modes[0].Split(new[] { '@' })[0].Replace("x", "×") : (W > 0 ? W + "×" + H : null);
        string d = string.IsNullOrEmpty(Desc) || Desc.StartsWith("Generic") ? "Monitor" : Desc;
        return d + (max != null ? " " + max : "") + (string.IsNullOrEmpty(Model) ? "" : " (" + Model + ")");
    }
}

static class Display
{
    // Monitors that are part of the desktop now.
    public static List<Monitor> Attached() { return Enumerate(); }


    // Only the active outputs. CCD tells which monitor each one has (source → \\.\DISPLAYn):
    // the old API can give as "monitor 0" one that is not the one in use (M-009).
    static List<Monitor> Enumerate()
    {
        var byGdi = new Dictionary<string, Ccd.Target>(StringComparer.OrdinalIgnoreCase);
        try { foreach (var t in Ccd.Targets()) if (t.Active && t.GdiName != null) byGdi[t.GdiName] = t; }
        catch (Exception ex) { Program.Log(ex); }

        var list = new List<Monitor>();
        for (int i = 0; ; i++)
        {
            var dd = new Native.DISPLAY_DEVICE(); dd.cb = Marshal.SizeOf(dd);
            if (!Native.EnumDisplayDevices(null, i, ref dd, 0)) break;
            if ((dd.StateFlags & Native.MIRRORING_DRIVER) != 0) continue;
            if ((dd.StateFlags & Native.ATTACHED_TO_DESKTOP) == 0) continue;

            var dm = NewMode();
            if (!Native.EnumDisplaySettings(dd.DeviceName, Native.ENUM_CURRENT_SETTINGS, ref dm)) continue;
            var m = new Monitor
            {
                Device = dd.DeviceName, Active = true,
                Primary = (dd.StateFlags & Native.PRIMARY_DEVICE) != 0,
                X = dm.dmPositionX, Y = dm.dmPositionY, W = dm.dmPelsWidth, H = dm.dmPelsHeight, Hz = dm.dmDisplayFrequency,
                Modes = ListModes(dd.DeviceName)
            };

            Ccd.Target ct;
            if (byGdi.TryGetValue(dd.DeviceName, out ct))
            {
                m.Id = ct.Path; m.Desc = ct.FriendlyName;
            }
            else
            {
                // Without CCD: the monitor marked as active on that output, or the first one if none is.
                Native.DISPLAY_DEVICE? pick = null;
                for (int j = 0; ; j++)
                {
                    var mon = new Native.DISPLAY_DEVICE(); mon.cb = Marshal.SizeOf(mon);
                    if (!Native.EnumDisplayDevices(dd.DeviceName, j, ref mon, Native.EDD_GET_DEVICE_INTERFACE_NAME)) break;
                    if (string.IsNullOrEmpty(mon.DeviceID)) continue;
                    if (pick == null || (mon.StateFlags & Native.DISPLAY_DEVICE_ACTIVE) != 0 && (pick.Value.StateFlags & Native.DISPLAY_DEVICE_ACTIVE) == 0)
                        pick = mon;
                }
                if (pick != null) { m.Id = pick.Value.DeviceID; m.Desc = pick.Value.DeviceString; }
            }
            if (string.IsNullOrEmpty(m.Id)) m.Id = dd.DeviceName;
            var parts = m.Id.Split(new[] { '#' });
            if (parts.Length > 1) m.Model = parts[1];
            list.Add(m);
        }
        return list;
    }

    // The active ones and also those connected but disabled, which only CCD sees (Device = null, Active = false).
    // Ccd.Activate turns them on (D-014).
    public static List<Monitor> All()
    {
        var list = Enumerate();
        List<Ccd.Target> targets;
        try { targets = Ccd.Targets(); } catch (Exception ex) { Program.Log(ex); return list; }
        foreach (var t in targets)
        {
            if (t.Active || list.Any(m => SameId(m.Id, t.Path))) continue;
            var parts = t.Path.Split(new[] { '#' });
            list.Add(new Monitor
            {
                Device = null, Active = false, Id = t.Path, Desc = t.FriendlyName,
                Model = parts.Length > 1 ? parts[1] : null
            });
        }
        return list;
    }


    // Everything Windows tells about the monitors, as text to paste in an issue. Always in English.
    public static string Diagnostics()
    {
        var sb = new StringBuilder();
        sb.AppendLine("MonitorSwitch " + Application.ProductVersion + " · " + Environment.OSVersion.VersionString);
        sb.AppendLine();
        sb.AppendLine("== Old API (EnumDisplayDevices) ==");
        for (int i = 0; ; i++)
        {
            var dd = new Native.DISPLAY_DEVICE(); dd.cb = Marshal.SizeOf(dd);
            if (!Native.EnumDisplayDevices(null, i, ref dd, 0)) break;
            sb.AppendFormat("{0}  \"{1}\"  flags=0x{2:X}", dd.DeviceName, dd.DeviceString, dd.StateFlags).AppendLine();
            var cur = NewMode();
            if (Native.EnumDisplaySettings(dd.DeviceName, Native.ENUM_CURRENT_SETTINGS, ref cur))
                sb.AppendFormat("    now: {0}x{1}@{2} at ({3},{4})", cur.dmPelsWidth, cur.dmPelsHeight, cur.dmDisplayFrequency, cur.dmPositionX, cur.dmPositionY).AppendLine();
            var modes = ListModes(dd.DeviceName);
            sb.AppendFormat("    modes: {0}{1}", modes.Count, modes.Count > 0 ? "  (max. " + modes[0] + ")" : "").AppendLine();
            for (int j = 0; ; j++)
            {
                var mon = new Native.DISPLAY_DEVICE(); mon.cb = Marshal.SizeOf(mon);
                if (!Native.EnumDisplayDevices(dd.DeviceName, j, ref mon, Native.EDD_GET_DEVICE_INTERFACE_NAME)) break;
                sb.AppendFormat("    monitor {0}: \"{1}\" flags=0x{2:X} {3}", j, mon.DeviceString, mon.StateFlags, mon.DeviceID).AppendLine();
            }
        }
        sb.AppendLine();
        sb.AppendLine("== CCD API (QueryDisplayConfig) ==");
        try { sb.Append(Ccd.Dump()); } catch (Exception ex) { sb.AppendLine("error: " + ex.Message); }
        sb.AppendLine();
        sb.AppendLine("== What the app sees (Display.All) ==");
        try
        {
            foreach (var m in All())
                sb.AppendFormat("{0} active={1} main={2} device={3} {4}x{5}@{6} max={7} desc=\"{8}\" id={9}",
                    m.Model, m.Active, m.Primary, m.Device ?? "-", m.W, m.H, m.Hz,
                    m.Modes.Count > 0 ? m.Modes[0] : "-", m.Desc, m.Id).AppendLine();
        }
        catch (Exception ex) { sb.AppendLine("error: " + ex.Message); }
        return sb.ToString();
    }

    static List<string> ListModes(string device)
    {
        var set = new HashSet<string>();
        var raw = new List<int[]>();
        for (int i = 0; ; i++)
        {
            var dm = NewMode();
            if (!Native.EnumDisplaySettings(device, i, ref dm)) break;
            if (dm.dmBitsPerPel != 32 || dm.dmDisplayFrequency <= 1) continue;
            if (set.Add(Monitor.ModeKey(dm.dmPelsWidth, dm.dmPelsHeight, dm.dmDisplayFrequency)))
                raw.Add(new[] { dm.dmPelsWidth, dm.dmPelsHeight, dm.dmDisplayFrequency });
        }
        return raw.OrderByDescending(r => r[0] * r[1]).ThenByDescending(r => r[0]).ThenByDescending(r => r[2])
                  .Select(r => Monitor.ModeKey(r[0], r[1], r[2])).ToList();
    }

    public static Native.DEVMODE NewMode()
    {
        var dm = new Native.DEVMODE();
        dm.dmDeviceName = ""; dm.dmFormName = "";
        dm.dmSize = (short)Marshal.SizeOf(typeof(Native.DEVMODE));
        return dm;
    }

    // Finds a mode with that resolution. 143/144, 59/60 and the like count as the same.
    static Native.DEVMODE? FindMode(string device, int w, int h, int hz)
    {
        Native.DEVMODE? best = null; int bestDiff = int.MaxValue;
        for (int i = 0; ; i++)
        {
            var dm = NewMode();
            if (!Native.EnumDisplaySettings(device, i, ref dm)) break;
            if (dm.dmPelsWidth != w || dm.dmPelsHeight != h || dm.dmBitsPerPel != 32) continue;
            int diff = Math.Abs(dm.dmDisplayFrequency - hz);
            if (diff <= 1 && diff < bestDiff) { best = dm; bestDiff = diff; }
        }
        return best;
    }

    static int Set(string device, Native.DEVMODE dm, int extraFlags)
    {
        return Native.ChangeDisplaySettingsEx(device, ref dm, IntPtr.Zero,
            Native.CDS_UPDATEREGISTRY | Native.CDS_NORESET | extraFlags, IntPtr.Zero);
    }

    static void ApplyAll() { Native.ChangeDisplaySettingsEx(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero); }

    static void DisplaySwitch(string arg)
    {
        try
        {
            var p = Process.Start(new ProcessStartInfo(
                Environment.ExpandEnvironmentVariables(@"%SystemRoot%\System32\DisplaySwitch.exe"), arg)
                { UseShellExecute = false, CreateNoWindow = true });
            if (p != null) p.WaitForExit(5000);
        }
        catch { }
    }

    static bool WaitFor(Func<List<Monitor>, bool> cond, int ms)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms)
        {
            if (cond(Attached())) return true;
            Thread.Sleep(400);
        }
        return cond(Attached());
    }

    // Turns on every connected monitor ("Extend") until the condition is met.
    public static List<Monitor> TurnAllOn(Func<List<Monitor>, bool> enough, Action<string> log)
    {
        var mons = Attached();
        if (enough(mons)) return mons;
        log(T.Get("turningOn"));
        DisplaySwitch("/extend");
        if (!WaitFor(enough, 6000))
        {
            DisplaySwitch("3"); // numeric form, used by some versions of Windows 11
            WaitFor(enough, 6000);
        }
        Thread.Sleep(800);
        return Attached();
    }

    // The main one of a new mode: the one Windows has as main now.
    public static Monitor PickMain(List<Monitor> mons)
    {
        return mons.FirstOrDefault(m => m.Primary) ?? mons[0];
    }

    // Exact picture of the current setup, to be able to undo a change.
    public class Snapshot
    {
        public List<KeyValuePair<string, Native.DEVMODE>> Monitors = new List<KeyValuePair<string, Native.DEVMODE>>();
        public string PrimaryDevice;
    }

    public static Snapshot TakeSnapshot()
    {
        var snap = new Snapshot();
        foreach (var m in Attached())
        {
            var dm = NewMode();
            if (!Native.EnumDisplaySettings(m.Device, Native.ENUM_CURRENT_SETTINGS, ref dm)) continue;
            dm.dmFields = Native.DM_PELSWIDTH | Native.DM_PELSHEIGHT | Native.DM_DISPLAYFREQUENCY | Native.DM_BITSPERPEL | Native.DM_POSITION;
            snap.Monitors.Add(new KeyValuePair<string, Native.DEVMODE>(m.Device, dm));
            if (m.Primary) snap.PrimaryDevice = m.Device;
        }
        return snap;
    }

    // Goes back to that exact picture: same monitors, positions, resolution and Hz.
    public static void Restore(Snapshot snap)
    {
        if (snap == null || snap.Monitors.Count == 0) return;
        var saved = snap.Monitors.OrderByDescending(kv => kv.Key == snap.PrimaryDevice).ToList();
        foreach (var kv in saved)
            Set(kv.Key, kv.Value, kv.Key == snap.PrimaryDevice ? Native.CDS_SET_PRIMARY : 0);
        foreach (var m in Attached().Where(a => !saved.Any(kv => kv.Key == a.Device)))
        {
            var off = NewMode();
            off.dmFields = Native.DM_POSITION | Native.DM_PELSWIDTH | Native.DM_PELSHEIGHT;
            Set(m.Device, off, 0);
        }
        ApplyAll();
        int expected = saved.Count;
        WaitFor(l => l.Count == expected, 3000);
    }

    // Pairs a saved monitor with a real one: by exact Id or, failing that, by model.
    // The Ids of the old API and of CCD have the same format, but upper and lower case can differ.
    public static bool SameId(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

    static Monitor Match(List<Monitor> live, string id)
    {
        var exact = live.FirstOrDefault(m => SameId(m.Id, id));
        if (exact != null) return exact;
        var parts = (id ?? "").Split(new[] { '#' });
        if (parts.Length < 2) return null;
        var byModel = live.Where(m => m.Model == parts[1]).ToList();
        return byModel.Count == 1 ? byModel[0] : null;
    }

    public static void Apply(Mode mode, Config cfg, Action<string> log)
    {
        var active = mode.Screens.Where(p => p.Position != Position.Off).ToList();
        var mainP = active.FirstOrDefault(p => p.Position == Position.Main);
        if (mainP == null) throw new Exception(T.Get("noMain", mode.Name));

        // Disabled monitors:
        //  - if the old API lists them (they have a Device), giving them a position and a resolution turns them on;
        //  - if only CCD sees them (Device null), Ccd.Activate turns them on first;
        //  - DisplaySwitch is the last resort, if they still do not appear.
        var mons = All();
        var toActivate = active.Select(p => Match(mons, p.Monitor)).Where(m => m != null && m.Device == null).Select(m => m.Id).ToList();
        if (toActivate.Count > 0)
        {
            log(T.Get("turningOn"));
            try { Ccd.Activate(toActivate); } catch (Exception ex) { Program.Log(ex); }
            WaitFor(l => toActivate.All(id => Match(l, id) != null), 5000);
            Thread.Sleep(500);
            mons = All();
        }
        Func<List<Monitor>, bool> allThere = l => active.All(p => { var m = Match(l, p.Monitor); return m != null && m.Device != null; });
        if (!allThere(mons))
        {
            TurnAllOn(allThere, log);
            mons = All();
        }
        foreach (var p in active)
        {
            var m = Match(mons, p.Monitor);
            if (m == null || m.Device == null)
                throw new Exception(T.Get("notFound", NameOf(cfg, p.Monitor)));
        }

        // A monitor never seen active has no resolution chosen: it gets the highest one it supports.
        active = active.Select(p =>
        {
            if (p.Width > 0 && p.Height > 0 && p.Hz > 0) return p;
            var m = Match(mons, p.Monitor);
            var q = new ScreenSetup { Monitor = p.Monitor, Position = p.Position };
            if (m.Modes.Count > 0) Monitor.ParseKey(m.Modes[0], out q.Width, out q.Height, out q.Hz);
            return q;
        }).ToList();
        mainP = active.First(p => p.Position == Position.Main);

        // Position of each monitor around the main one, centered on its side.
        var main = Match(mons, mainP.Monitor);
        var plan = new List<KeyValuePair<Monitor, Native.DEVMODE>>();
        var used = new HashSet<string>();
        int left = 0, right = mainP.Width, top = 0, bottom = mainP.Height;

        foreach (var p in new[] { mainP }.Concat(active.Where(a => a != mainP)))
        {
            var m = Match(mons, p.Monitor);
            if (!used.Add(m.Device)) continue;
            var found = FindMode(m.Device, p.Width, p.Height, p.Hz);
            if (found == null)
                throw new Exception(T.Get("notSupported", NameOf(cfg, p.Monitor), p.Width, p.Height, p.Hz));
            var dm = found.Value;
            dm.dmFields = Native.DM_PELSWIDTH | Native.DM_PELSHEIGHT | Native.DM_DISPLAYFREQUENCY | Native.DM_BITSPERPEL | Native.DM_POSITION;
            int x = 0, y = 0;
            switch (p.Position)
            {
                case Position.Left: left -= p.Width; x = left; y = (mainP.Height - p.Height) / 2; break;
                case Position.Right: x = right; right += p.Width; y = (mainP.Height - p.Height) / 2; break;
                case Position.Above: top -= p.Height; y = top; x = (mainP.Width - p.Width) / 2; break;
                case Position.Below: y = bottom; bottom += p.Height; x = (mainP.Width - p.Width) / 2; break;
            }
            dm.dmPositionX = x; dm.dmPositionY = y;
            plan.Add(new KeyValuePair<Monitor, Native.DEVMODE>(m, dm));
        }

        log(T.Get("applying", mode.Name));
        foreach (var step in plan)
        {
            int r = Set(step.Key.Device, step.Value, step.Key == main ? Native.CDS_SET_PRIMARY : 0);
            if (r != 0) throw new Exception(T.Get("rejected", step.Key.Device, r));
        }
        foreach (var other in mons.Where(m => m.Active && !used.Contains(m.Device)))
        {
            var off = NewMode();
            off.dmFields = Native.DM_POSITION | Native.DM_PELSWIDTH | Native.DM_PELSHEIGHT;
            Set(other.Device, off, 0);
        }
        ApplyAll();

        int expected = plan.Count;
        if (!WaitFor(l => l.Count == expected, 3000) && expected == 1)
        {
            // Plan B: "PC screen only" of Windows (it uses the main monitor).
            DisplaySwitch("/internal");
            if (!WaitFor(l => l.Count == 1, 5000)) { DisplaySwitch("1"); WaitFor(l => l.Count == 1, 5000); }
            var now = Attached();
            if (now.Count == 1 && now[0].Device == main.Device && (now[0].W != mainP.Width || now[0].H != mainP.Height))
            {
                var dm2 = plan[0].Value;
                dm2.dmPositionX = 0; dm2.dmPositionY = 0;
                Set(now[0].Device, dm2, Native.CDS_SET_PRIMARY);
                ApplyAll();
            }
        }
    }

    static string NameOf(Config cfg, string id)
    {
        var info = cfg.FindInfo(id);
        return info != null ? info.Name : id;
    }

    // A mode made from how the monitors are right now.
    public static Mode FromCurrent(List<Monitor> live, string name, string color)
    {
        var mode = new Mode { Name = name, Color = color, Screens = new List<ScreenSetup>() };
        var main = live.FirstOrDefault(m => m.Primary) ?? live[0];
        foreach (var m in live)
        {
            string pos = Position.Main;
            if (m != main)
            {
                if (m.X + m.W <= main.X) pos = Position.Left;
                else if (m.X >= main.X + main.W) pos = Position.Right;
                else if (m.Y + m.H <= main.Y) pos = Position.Above;
                else pos = Position.Below;
            }
            mode.Screens.Add(new ScreenSetup { Monitor = m.Id, Position = pos, Width = m.W, Height = m.H, Hz = m.Hz });
        }
        return mode;
    }
}
