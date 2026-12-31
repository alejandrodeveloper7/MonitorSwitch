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

// Video outputs seen with the CCD API. Used only for what the old API cannot do:
// seeing monitors that are connected but disabled, and turning them on (D-014).
static class Ccd
{
    public class Target
    {
        public string Path;           // \\?\DISPLAY#ABC1234#...#{...}, same as Monitor.Id
        public string FriendlyName;   // name in the EDID
        public bool Active;
        public string GdiName;        // \\.\DISPLAYn of the source, only when active
        public Native.LUID Adapter;
        public uint TargetId;
    }

    static void Query(out Native.DC_PATH_INFO[] paths, out Native.DC_MODE_INFO[] modes)
    {
        for (int attempt = 0; ; attempt++)
        {
            uint np, nm;
            int r = Native.GetDisplayConfigBufferSizes(Native.QDC_ALL_PATHS, out np, out nm);
            if (r != 0) throw new Exception("GetDisplayConfigBufferSizes failed (code " + r + ").");
            paths = new Native.DC_PATH_INFO[np];
            modes = new Native.DC_MODE_INFO[nm];
            r = Native.QueryDisplayConfig(Native.QDC_ALL_PATHS, ref np, paths, ref nm, modes, IntPtr.Zero);
            if (r == 122 && attempt < 3) continue;            // ERROR_INSUFFICIENT_BUFFER: something changed, try again
            if (r != 0) throw new Exception("QueryDisplayConfig failed (code " + r + ").");
            Array.Resize(ref paths, (int)np);
            Array.Resize(ref modes, (int)nm);
            return;
        }
    }

    static string SourceName(Native.DC_PATH_SOURCE_INFO src)
    {
        var n = new Native.DC_SOURCE_DEVICE_NAME();
        n.type = Native.DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME;
        n.size = (uint)Marshal.SizeOf(typeof(Native.DC_SOURCE_DEVICE_NAME));
        n.adapterId = src.adapterId;
        n.id = src.id;
        return Native.DisplayConfigGetDeviceInfo(ref n) == 0 ? n.viewGdiDeviceName : null;
    }

    static bool SameTarget(Native.DC_PATH_TARGET_INFO a, Native.LUID adapter, uint id)
    {
        return a.adapterId.LowPart == adapter.LowPart && a.adapterId.HighPart == adapter.HighPart && a.id == id;
    }

    static string Key(Native.LUID adapter, uint id) { return adapter.HighPart + ":" + adapter.LowPart + ":" + id; }

    // Every path, also of outputs without a monitor, for the diagnostics.
    public static string Dump()
    {
        Native.DC_PATH_INFO[] paths; Native.DC_MODE_INFO[] modes;
        Query(out paths, out modes);
        var sb = new StringBuilder();
        sb.AppendLine("paths: " + paths.Length + ", modes: " + modes.Length);
        var seen = new HashSet<string>();
        foreach (var p in paths)
        {
            string key = Key(p.targetInfo.adapterId, p.targetInfo.id);
            bool active = (p.flags & Native.DISPLAYCONFIG_PATH_ACTIVE) != 0;
            if (!active && !seen.Add(key)) continue;
            if (active) seen.Add(key);
            var name = new Native.DC_TARGET_DEVICE_NAME();
            name.type = Native.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
            name.size = (uint)Marshal.SizeOf(typeof(Native.DC_TARGET_DEVICE_NAME));
            name.adapterId = p.targetInfo.adapterId;
            name.id = p.targetInfo.id;
            int r = Native.DisplayConfigGetDeviceInfo(ref name);
            sb.AppendFormat("target {0} source {1} active={2} available={3} tech={4} name=\"{5}\" path={6}{7}",
                key, p.sourceInfo.id, active, p.targetInfo.targetAvailable != 0, p.targetInfo.outputTechnology,
                r == 0 ? name.monitorFriendlyDeviceName : "", r == 0 ? name.monitorDevicePath : "", r == 0 ? "" : " (error " + r + ")").AppendLine();
        }
        return sb.ToString();
    }

    // Each connected monitor once, active or not.
    public static List<Target> Targets()
    {
        Native.DC_PATH_INFO[] paths; Native.DC_MODE_INFO[] modes;
        Query(out paths, out modes);
        var byKey = new Dictionary<string, Target>();
        foreach (var p in paths)
        {
            if (p.targetInfo.targetAvailable == 0) continue;
            string key = Key(p.targetInfo.adapterId, p.targetInfo.id);
            bool active = (p.flags & Native.DISPLAYCONFIG_PATH_ACTIVE) != 0;
            Target t;
            if (byKey.TryGetValue(key, out t))
            {
                if (active && !t.Active) { t.Active = true; t.GdiName = SourceName(p.sourceInfo); }
                continue;
            }
            var name = new Native.DC_TARGET_DEVICE_NAME();
            name.type = Native.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
            name.size = (uint)Marshal.SizeOf(typeof(Native.DC_TARGET_DEVICE_NAME));
            name.adapterId = p.targetInfo.adapterId;
            name.id = p.targetInfo.id;
            if (Native.DisplayConfigGetDeviceInfo(ref name) != 0 || string.IsNullOrEmpty(name.monitorDevicePath)) continue;
            byKey[key] = new Target
            {
                Path = name.monitorDevicePath, FriendlyName = name.monitorFriendlyDeviceName,
                Active = active, GdiName = active ? SourceName(p.sourceInfo) : null,
                Adapter = p.targetInfo.adapterId, TargetId = p.targetInfo.id
            };
        }
        return byKey.Values.ToList();
    }

    // Turns on those monitors without touching the active ones. Windows gives them a provisional resolution
    // and position; Display.Apply then changes them to those of the mode.
    public static void Activate(List<string> ids)
    {
        Native.DC_PATH_INFO[] paths; Native.DC_MODE_INFO[] modes;
        Query(out paths, out modes);
        var targets = Targets();
        var result = paths.Where(p => (p.flags & Native.DISPLAYCONFIG_PATH_ACTIVE) != 0).ToList();
        var usedSources = new HashSet<string>(result.Select(p => Key(p.sourceInfo.adapterId, p.sourceInfo.id)));
        var usedTargets = new HashSet<string>(result.Select(p => Key(p.targetInfo.adapterId, p.targetInfo.id)));

        foreach (var id in ids)
        {
            var t = targets.FirstOrDefault(x => Display.SameId(x.Path, id));
            if (t == null || usedTargets.Contains(Key(t.Adapter, t.TargetId))) continue;
            // A free path to that monitor: same output, and a source of the graphics card that nobody uses.
            foreach (var p in paths)
            {
                if (!SameTarget(p.targetInfo, t.Adapter, t.TargetId) || p.targetInfo.targetAvailable == 0) continue;
                string src = Key(p.sourceInfo.adapterId, p.sourceInfo.id);
                if (usedSources.Contains(src)) continue;
                var np = p;
                np.flags |= Native.DISPLAYCONFIG_PATH_ACTIVE;
                np.sourceInfo.modeInfoIdx = Native.DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
                np.targetInfo.modeInfoIdx = Native.DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
                result.Add(np);
                usedSources.Add(src);
                usedTargets.Add(Key(t.Adapter, t.TargetId));
                break;
            }
        }
        if (result.Count == paths.Count(p => (p.flags & Native.DISPLAYCONFIG_PATH_ACTIVE) != 0)) return;   // nothing to turn on

        int r = Native.SetDisplayConfig((uint)result.Count, result.ToArray(), (uint)modes.Length, modes,
            Native.SDC_APPLY | Native.SDC_USE_SUPPLIED_DISPLAY_CONFIG | Native.SDC_ALLOW_CHANGES | Native.SDC_SAVE_TO_DATABASE);
        if (r != 0) throw new Exception("SetDisplayConfig failed (code " + r + ").");
    }
}
