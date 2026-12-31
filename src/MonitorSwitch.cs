// MonitorSwitch - modos de monitor configurables (se guardan en modos.json al lado del .exe)
// Compilar en Windows: C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /win32icon:MonitorSwitch.ico /win32manifest:app.manifest /r:System.Web.Extensions.dll /out:MonitorSwitch.exe MonitorSwitch.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("MonitorSwitch")]
[assembly: AssemblyProduct("MonitorSwitch")]
[assembly: AssemblyDescription("Cambia entre modos de monitor con un clic")]
[assembly: AssemblyCompany("alejandrodeveloper7")]
[assembly: AssemblyCopyright("Copyright (c) 2026 alejandrodeveloper7")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: ComVisible(false)]

// ───────────────────────────── API de Windows ─────────────────────────────

static class Native
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields;
        public int dmPositionX, dmPositionY;
        public int dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    public const int ATTACHED_TO_DESKTOP = 0x1, PRIMARY_DEVICE = 0x4, MIRRORING_DRIVER = 0x8;
    public const int DISPLAY_DEVICE_ACTIVE = 0x1;   // en un monitor (hijo de la salida): es el que se está usando
    public const int EDD_GET_DEVICE_INTERFACE_NAME = 0x1;
    public const int DM_POSITION = 0x20, DM_BITSPERPEL = 0x40000, DM_PELSWIDTH = 0x80000,
                     DM_PELSHEIGHT = 0x100000, DM_DISPLAYFREQUENCY = 0x400000;
    public const int CDS_UPDATEREGISTRY = 0x1, CDS_SET_PRIMARY = 0x10, CDS_NORESET = 0x10000000;
    public const int ENUM_CURRENT_SETTINGS = -1;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool EnumDisplayDevices(string lpDevice, int iDevNum, ref DISPLAY_DEVICE dd, int flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool EnumDisplaySettings(string name, int mode, ref DEVMODE dm);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int ChangeDisplaySettingsEx(string name, ref DEVMODE dm, IntPtr hwnd, int flags, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int ChangeDisplaySettingsEx(string name, IntPtr dm, IntPtr hwnd, int flags, IntPtr lParam);
    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]
    public static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("dwmapi.dll")]
    public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    // ── API CCD (QueryDisplayConfig / SetDisplayConfig): ve y activa cualquier salida conectada ──
    [StructLayout(LayoutKind.Sequential)] public struct LUID { public uint LowPart; public int HighPart; }
    [StructLayout(LayoutKind.Sequential)] public struct DC_RATIONAL { public uint Numerator, Denominator; }

    [StructLayout(LayoutKind.Sequential)]
    public struct DC_PATH_SOURCE_INFO { public LUID adapterId; public uint id; public uint modeInfoIdx; public uint statusFlags; }

    [StructLayout(LayoutKind.Sequential)]
    public struct DC_PATH_TARGET_INFO
    {
        public LUID adapterId; public uint id; public uint modeInfoIdx;
        public uint outputTechnology, rotation, scaling;
        public DC_RATIONAL refreshRate;
        public uint scanLineOrdering;
        public int targetAvailable;          // BOOL
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DC_PATH_INFO { public DC_PATH_SOURCE_INFO sourceInfo; public DC_PATH_TARGET_INFO targetInfo; public uint flags; }

    // DISPLAYCONFIG_MODE_INFO: 64 bytes. Solo se pasa tal cual a SetDisplayConfig, no se interpreta.
    [StructLayout(LayoutKind.Explicit, Size = 64)]
    public struct DC_MODE_INFO
    {
        [FieldOffset(0)] public uint infoType;
        [FieldOffset(4)] public uint id;
        [FieldOffset(8)] public LUID adapterId;
        [FieldOffset(16)] public ulong raw;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DC_TARGET_DEVICE_NAME
    {
        public uint type, size; public LUID adapterId; public uint id;      // DISPLAYCONFIG_DEVICE_INFO_HEADER
        public uint flags, outputTechnology;
        public ushort edidManufactureId, edidProductCodeId;
        public uint connectorInstance;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string monitorFriendlyDeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string monitorDevicePath;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DC_SOURCE_DEVICE_NAME
    {
        public uint type, size; public LUID adapterId; public uint id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string viewGdiDeviceName;   // \\.\DISPLAY1
    }

    public const uint DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME = 1;
    public const uint QDC_ALL_PATHS = 0x1;
    public const uint DISPLAYCONFIG_PATH_ACTIVE = 0x1;
    public const uint DISPLAYCONFIG_PATH_MODE_IDX_INVALID = 0xFFFFFFFF;
    public const uint DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;
    public const uint SDC_USE_SUPPLIED_DISPLAY_CONFIG = 0x20, SDC_APPLY = 0x80,
                      SDC_SAVE_TO_DATABASE = 0x200, SDC_ALLOW_CHANGES = 0x400;

    [DllImport("user32.dll")]
    public static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPaths, out uint numModes);
    [DllImport("user32.dll")]
    public static extern int QueryDisplayConfig(uint flags, ref uint numPaths, [Out] DC_PATH_INFO[] paths,
        ref uint numModes, [Out] DC_MODE_INFO[] modes, IntPtr currentTopologyId);
    [DllImport("user32.dll")]
    public static extern int SetDisplayConfig(uint numPaths, [In] DC_PATH_INFO[] paths, uint numModes, [In] DC_MODE_INFO[] modes, uint flags);
    [DllImport("user32.dll")]
    public static extern int DisplayConfigGetDeviceInfo(ref DC_TARGET_DEVICE_NAME request);
    [DllImport("user32.dll")]
    public static extern int DisplayConfigGetDeviceInfo(ref DC_SOURCE_DEVICE_NAME request);
}

// ───────────────────────────── Datos (modos.json) ─────────────────────────────

public class MonitorInfo
{
    public string Id;                 // identificador estable de Windows
    public string Nombre;             // nombre que se muestra
    public List<string> Modos;        // "3840x2160@144", lo que admite el monitor
}

public class Pantalla
{
    public string Monitor;            // Id del monitor
    public string Posicion;           // Principal, Izquierda, Derecha, Arriba, Abajo, Apagado
    public int Ancho, Alto, Hz;
}

public class Modo
{
    public string Nombre;
    public string Color;              // "#58A6FF"
    public List<Pantalla> Pantallas;
}

public class Config
{
    public List<MonitorInfo> Monitores;
    public List<Modo> Modos;
    public bool Confirmar = true;     // pedir "¿Mantener?" tras aplicar un modo (se deshace solo si no se contesta)

    public static readonly string[] Posiciones = { "Principal", "Izquierda", "Derecha", "Arriba", "Abajo", "Apagado" };
    public static readonly string[] Colores = { "#58A6FF", "#78C88C", "#E66E5A", "#E6B450", "#B48CF0", "#50C8D2", "#F08CC8", "#A0A5AF" };

    static string path;
    public static string FilePath
    {
        get
        {
            if (path != null) return path;
            string dir = Path.GetDirectoryName(Application.ExecutablePath);
            string p = Path.Combine(dir, "modos.json");
            if (File.Exists(p) || CanWrite(dir)) return path = p;
            string alt = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonitorSwitch");
            Directory.CreateDirectory(alt);
            return path = Path.Combine(alt, "modos.json");
        }
    }

    static bool CanWrite(string dir)
    {
        try
        {
            string t = Path.Combine(dir, ".prueba_escritura");
            File.WriteAllText(t, "");
            File.Delete(t);
            return true;
        }
        catch { return false; }
    }

    public static Config Load()
    {
        if (!File.Exists(FilePath)) return null;
        var c = new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(FilePath, Encoding.UTF8));
        if (c == null) return null;
        c.Normalize();
        return c;
    }

    public void Save()
    {
        string json = new JavaScriptSerializer().Serialize(this);
        File.WriteAllText(FilePath, Pretty(json), new UTF8Encoding(false));
    }

    public void Normalize()
    {
        if (Monitores == null) Monitores = new List<MonitorInfo>();
        if (Modos == null) Modos = new List<Modo>();
        foreach (var m in Monitores) if (m.Modos == null) m.Modos = new List<string>();
        foreach (var m in Modos)
        {
            if (m.Pantallas == null) m.Pantallas = new List<Pantalla>();
            if (string.IsNullOrEmpty(m.Nombre)) m.Nombre = "Modo";
            if (string.IsNullOrEmpty(m.Color)) m.Color = Colores[0];
        }
    }

    public Config Clone()
    {
        var s = new JavaScriptSerializer();
        var c = s.Deserialize<Config>(s.Serialize(this));
        c.Normalize();
        return c;
    }

    public MonitorInfo FindInfo(string id) { return Monitores.FirstOrDefault(m => Display.SameId(m.Id, id)); }

    // Guarda los monitores que se ven ahora, con lo que admiten, para poder editarlos aunque estén apagados.
    public bool Remember(List<Monitor> live)
    {
        bool changed = false;
        foreach (var m in live)
        {
            var info = FindInfo(m.Id);
            if (info == null)
            {
                info = new MonitorInfo { Id = m.Id, Nombre = m.DefaultName(), Modos = new List<string>() };
                Monitores.Add(info);
                changed = true;
            }
            if (m.Modes.Count > 0 && !info.Modos.SequenceEqual(m.Modes)) { info.Modos = new List<string>(m.Modes); changed = true; }
        }
        return changed;
    }

    // Modos de partida, la primera vez que se abre la app. Solo se leen los monitores: no se toca nada.
    //   "Actual": la configuración que hay ahora mismo, para poder volver a ella.
    //   "Solo principal": el monitor principal de Windows, solo y a su resolución máxima.
    public static Config Defaults(List<Monitor> live, List<Monitor> all)
    {
        var c = new Config { Monitores = new List<MonitorInfo>(), Modos = new List<Modo>() };
        c.Remember(all);
        if (live.Count == 0) return c;

        if (live.Count > 1)
            c.Modos.Add(Display.FromCurrent(live, "Actual", Colores[0]));

        var main = Display.PickMain(live);
        var solo = new Modo { Nombre = "Solo principal", Color = Colores[1], Pantallas = new List<Pantalla>() };
        var p = new Pantalla { Monitor = main.Id, Posicion = "Principal", Ancho = main.W, Alto = main.H, Hz = main.Hz };
        if (main.Modes.Count > 0) Monitor.ParseKey(main.Modes[0], out p.Ancho, out p.Alto, out p.Hz);
        solo.Pantallas.Add(p);
        c.Modos.Add(solo);
        return c;
    }

    public static void FitToMonitor(Pantalla p, MonitorInfo info)
    {
        if (info == null || info.Modos.Count == 0) return;
        string want = Monitor.ModeKey(p.Ancho, p.Alto, p.Hz);
        if (info.Modos.Contains(want)) return;
        var sameRes = info.Modos.Where(s => s.StartsWith(p.Ancho + "x" + p.Alto + "@")).ToList();
        string pick = sameRes.Count > 0
            ? sameRes.OrderBy(s => Math.Abs(Monitor.ParseHz(s) - p.Hz)).First()
            : info.Modos[0];
        Monitor.ParseKey(pick, out p.Ancho, out p.Alto, out p.Hz);
    }

    // JSON con sangría, para que se pueda leer y retocar a mano.
    static string Pretty(string json)
    {
        var sb = new StringBuilder();
        int indent = 0; bool inStr = false;
        for (int i = 0; i < json.Length; i++)
        {
            char ch = json[i];
            if (inStr)
            {
                sb.Append(ch);
                if (ch == '\\' && i + 1 < json.Length) { sb.Append(json[++i]); continue; }
                if (ch == '"') inStr = false;
                continue;
            }
            switch (ch)
            {
                case '"': inStr = true; sb.Append(ch); break;
                case '{': case '[':
                    sb.Append(ch);
                    if (i + 1 < json.Length && (json[i + 1] == '}' || json[i + 1] == ']')) { sb.Append(json[++i]); break; }
                    indent++; sb.Append("\r\n").Append(' ', indent * 2); break;
                case '}': case ']':
                    indent--; sb.Append("\r\n").Append(' ', indent * 2).Append(ch); break;
                case ',': sb.Append(ch).Append("\r\n").Append(' ', indent * 2); break;
                case ':': sb.Append(": "); break;
                default: sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }
}

// ───────────────────────────── Monitores ─────────────────────────────

public class Monitor
{
    public string Device;      // \\.\DISPLAY1 (puede cambiar al reiniciar)
    public string Id;          // identificador estable del monitor
    public string Model;       // código de modelo, p. ej. ABC1234
    public string Desc;        // "Generic PnP Monitor"
    public bool Primary;
    public bool Active = true; // false: conectado pero fuera del escritorio (apagado para Windows)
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
    // Monitores que forman parte del escritorio ahora mismo.
    public static List<Monitor> Attached() { return Enumerate(); }


    // Solo las salidas activas. Qué monitor hay en cada una lo dice CCD (fuente → \\.\DISPLAYn):
    // la API antigua puede devolver como "monitor 0" otro monitor que no es el que se ve (L-009).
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
                // Sin CCD: el monitor marcado como activo en esa salida, o el primero si ninguno lo está.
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

    // Los activos y, además, los conectados pero desactivados, que solo se ven con CCD (Device = null, Active = false).
    // Se activan con Ccd.Activate (D-014).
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


    // Texto con todo lo que Windows cuenta de los monitores, para pegarlo en una incidencia.
    public static string Diagnostics()
    {
        var sb = new StringBuilder();
        sb.AppendLine("MonitorSwitch " + Application.ProductVersion + " · " + Environment.OSVersion.VersionString);
        sb.AppendLine();
        sb.AppendLine("== API antigua (EnumDisplayDevices) ==");
        for (int i = 0; ; i++)
        {
            var dd = new Native.DISPLAY_DEVICE(); dd.cb = Marshal.SizeOf(dd);
            if (!Native.EnumDisplayDevices(null, i, ref dd, 0)) break;
            sb.AppendFormat("{0}  \"{1}\"  flags=0x{2:X}", dd.DeviceName, dd.DeviceString, dd.StateFlags).AppendLine();
            var cur = NewMode();
            if (Native.EnumDisplaySettings(dd.DeviceName, Native.ENUM_CURRENT_SETTINGS, ref cur))
                sb.AppendFormat("    ahora: {0}x{1}@{2} en ({3},{4})", cur.dmPelsWidth, cur.dmPelsHeight, cur.dmDisplayFrequency, cur.dmPositionX, cur.dmPositionY).AppendLine();
            var modes = ListModes(dd.DeviceName);
            sb.AppendFormat("    modos: {0}{1}", modes.Count, modes.Count > 0 ? "  (máx. " + modes[0] + ")" : "").AppendLine();
            for (int j = 0; ; j++)
            {
                var mon = new Native.DISPLAY_DEVICE(); mon.cb = Marshal.SizeOf(mon);
                if (!Native.EnumDisplayDevices(dd.DeviceName, j, ref mon, Native.EDD_GET_DEVICE_INTERFACE_NAME)) break;
                sb.AppendFormat("    monitor {0}: \"{1}\" flags=0x{2:X} {3}", j, mon.DeviceString, mon.StateFlags, mon.DeviceID).AppendLine();
            }
        }
        sb.AppendLine();
        sb.AppendLine("== API CCD (QueryDisplayConfig) ==");
        try { sb.Append(Ccd.Dump()); } catch (Exception ex) { sb.AppendLine("error: " + ex.Message); }
        sb.AppendLine();
        sb.AppendLine("== Lo que ve la app (Display.All) ==");
        try
        {
            foreach (var m in All())
                sb.AppendFormat("{0} activo={1} principal={2} device={3} {4}x{5}@{6} máx={7} desc=\"{8}\" id={9}",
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

    // Busca un modo con esa resolución. Tolera 143/144, 59/60, etc.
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

    // Enciende todos los monitores conectados (modo "Extender") hasta que se cumpla la condición.
    public static List<Monitor> TurnAllOn(Func<List<Monitor>, bool> enough, Action<string> log)
    {
        var mons = Attached();
        if (enough(mons)) return mons;
        log("Encendiendo los monitores apagados...");
        DisplaySwitch("/extend");
        if (!WaitFor(enough, 6000))
        {
            DisplaySwitch("3"); // formato numérico que usan algunas versiones de Windows 11
            WaitFor(enough, 6000);
        }
        Thread.Sleep(800);
        return Attached();
    }

    // El principal de un modo nuevo: el que Windows marca como principal ahora.
    public static Monitor PickMain(List<Monitor> mons)
    {
        return mons.FirstOrDefault(m => m.Primary) ?? mons[0];
    }

    // Foto exacta de la configuración actual, para poder deshacer un cambio.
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

    // Vuelve exactamente a la foto: mismos monitores, posiciones, resolución y Hz.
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

    // Empareja el monitor guardado con uno real: por Id exacto, y si no, por modelo.
    // Los Id de la API antigua y de CCD tienen el mismo formato, pero pueden diferir en mayúsculas.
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

    public static void Apply(Modo modo, Config cfg, Action<string> log)
    {
        var active = modo.Pantallas.Where(p => p.Posicion != "Apagado").ToList();
        var mainP = active.FirstOrDefault(p => p.Posicion == "Principal");
        if (mainP == null) throw new Exception("El modo " + modo.Nombre + " no tiene monitor principal. Ponle uno en el editor.");

        // Monitores desactivados:
        //  - si la API antigua los lista (tienen Device), se activan solos al darles posición y resolución;
        //  - si solo los ve CCD (Device null), se activan antes con Ccd.Activate;
        //  - DisplaySwitch queda como último recurso, si ni así aparecen.
        var mons = All();
        var toActivate = active.Select(p => Match(mons, p.Monitor)).Where(m => m != null && m.Device == null).Select(m => m.Id).ToList();
        if (toActivate.Count > 0)
        {
            log("Activando monitores desactivados...");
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
                throw new Exception("No encuentro el monitor " + NameOf(cfg, p.Monitor) + ". ¿Está encendido y conectado?");
        }

        // Un monitor que aún no se había visto activo no tiene resolución elegida: se usa la máxima que admite.
        active = active.Select(p =>
        {
            if (p.Ancho > 0 && p.Alto > 0 && p.Hz > 0) return p;
            var m = Match(mons, p.Monitor);
            var q = new Pantalla { Monitor = p.Monitor, Posicion = p.Posicion };
            if (m.Modes.Count > 0) Monitor.ParseKey(m.Modes[0], out q.Ancho, out q.Alto, out q.Hz);
            return q;
        }).ToList();
        mainP = active.First(p => p.Posicion == "Principal");

        // Calcula la posición de cada monitor respecto al principal, centrado en su lado.
        var main = Match(mons, mainP.Monitor);
        var plan = new List<KeyValuePair<Monitor, Native.DEVMODE>>();
        var used = new HashSet<string>();
        int left = 0, right = mainP.Ancho, top = 0, bottom = mainP.Alto;

        foreach (var p in new[] { mainP }.Concat(active.Where(a => a != mainP)))
        {
            var m = Match(mons, p.Monitor);
            if (!used.Add(m.Device)) continue;
            var found = FindMode(m.Device, p.Ancho, p.Alto, p.Hz);
            if (found == null)
                throw new Exception(string.Format("El monitor {0} no admite {1}×{2} a {3} Hz.", NameOf(cfg, p.Monitor), p.Ancho, p.Alto, p.Hz));
            var dm = found.Value;
            dm.dmFields = Native.DM_PELSWIDTH | Native.DM_PELSHEIGHT | Native.DM_DISPLAYFREQUENCY | Native.DM_BITSPERPEL | Native.DM_POSITION;
            int x = 0, y = 0;
            switch (p.Posicion)
            {
                case "Izquierda": left -= p.Ancho; x = left; y = (mainP.Alto - p.Alto) / 2; break;
                case "Derecha": x = right; right += p.Ancho; y = (mainP.Alto - p.Alto) / 2; break;
                case "Arriba": top -= p.Alto; y = top; x = (mainP.Ancho - p.Ancho) / 2; break;
                case "Abajo": y = bottom; bottom += p.Alto; x = (mainP.Ancho - p.Ancho) / 2; break;
            }
            dm.dmPositionX = x; dm.dmPositionY = y;
            plan.Add(new KeyValuePair<Monitor, Native.DEVMODE>(m, dm));
        }

        log("Aplicando modo " + modo.Nombre + "...");
        foreach (var step in plan)
        {
            int r = Set(step.Key.Device, step.Value, step.Key == main ? Native.CDS_SET_PRIMARY : 0);
            if (r != 0) throw new Exception("Windows rechazó el cambio en " + step.Key.Device + " (código " + r + ").");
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
            // Plan B: "Solo pantalla de PC" de Windows (usa el monitor principal).
            DisplaySwitch("/internal");
            if (!WaitFor(l => l.Count == 1, 5000)) { DisplaySwitch("1"); WaitFor(l => l.Count == 1, 5000); }
            var now = Attached();
            if (now.Count == 1 && now[0].Device == main.Device && (now[0].W != mainP.Ancho || now[0].H != mainP.Alto))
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
        return info != null ? info.Nombre : id;
    }

    // Crea un modo a partir de cómo están los monitores ahora mismo.
    public static Modo FromCurrent(List<Monitor> live, string name, string color)
    {
        var modo = new Modo { Nombre = name, Color = color, Pantallas = new List<Pantalla>() };
        var main = live.FirstOrDefault(m => m.Primary) ?? live[0];
        foreach (var m in live)
        {
            string pos = "Principal";
            if (m != main)
            {
                if (m.X + m.W <= main.X) pos = "Izquierda";
                else if (m.X >= main.X + main.W) pos = "Derecha";
                else if (m.Y + m.H <= main.Y) pos = "Arriba";
                else pos = "Abajo";
            }
            modo.Pantallas.Add(new Pantalla { Monitor = m.Id, Posicion = pos, Ancho = m.W, Alto = m.H, Hz = m.Hz });
        }
        return modo;
    }
}

// Salidas de vídeo vistas con la API CCD. Solo se usa para lo que la API antigua no puede:
// ver monitores conectados pero desactivados y activarlos (D-014).
static class Ccd
{
    public class Target
    {
        public string Path;           // \\?\DISPLAY#ABC1234#...#{e6f07b5f-...}, igual que Monitor.Id
        public string FriendlyName;   // nombre del EDID, p. ej. "Desk 27"
        public bool Active;
        public string GdiName;        // \\.\DISPLAYn de la fuente, solo si está activo
        public Native.LUID Adapter;
        public uint TargetId;
    }

    static void Query(out Native.DC_PATH_INFO[] paths, out Native.DC_MODE_INFO[] modes)
    {
        for (int attempt = 0; ; attempt++)
        {
            uint np, nm;
            int r = Native.GetDisplayConfigBufferSizes(Native.QDC_ALL_PATHS, out np, out nm);
            if (r != 0) throw new Exception("GetDisplayConfigBufferSizes falló (código " + r + ").");
            paths = new Native.DC_PATH_INFO[np];
            modes = new Native.DC_MODE_INFO[nm];
            r = Native.QueryDisplayConfig(Native.QDC_ALL_PATHS, ref np, paths, ref nm, modes, IntPtr.Zero);
            if (r == 122 && attempt < 3) continue;            // ERROR_INSUFFICIENT_BUFFER: cambió algo, repetir
            if (r != 0) throw new Exception("QueryDisplayConfig falló (código " + r + ").");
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

    // Todas las rutas, también las de salidas sin monitor, para el diagnóstico.
    public static string Dump()
    {
        Native.DC_PATH_INFO[] paths; Native.DC_MODE_INFO[] modes;
        Query(out paths, out modes);
        var sb = new StringBuilder();
        sb.AppendLine("rutas: " + paths.Length + ", modos: " + modes.Length);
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
            sb.AppendFormat("target {0} fuente {1} activa={2} disponible={3} tech={4} nombre=\"{5}\" ruta={6}{7}",
                key, p.sourceInfo.id, active, p.targetInfo.targetAvailable != 0, p.targetInfo.outputTechnology,
                r == 0 ? name.monitorFriendlyDeviceName : "", r == 0 ? name.monitorDevicePath : "", r == 0 ? "" : " (error " + r + ")").AppendLine();
        }
        return sb.ToString();
    }

    // Cada monitor conectado una sola vez, esté activo o no.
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

    // Activa esos monitores sin tocar los que ya están activos. Windows les da una resolución y una
    // posición provisionales; después Display.Apply las cambia por las del modo.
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
            // Una ruta libre hacia ese monitor: misma salida, y una fuente de la gráfica que nadie use.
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
        if (result.Count == paths.Count(p => (p.flags & Native.DISPLAYCONFIG_PATH_ACTIVE) != 0)) return;   // nada que activar

        int r = Native.SetDisplayConfig((uint)result.Count, result.ToArray(), (uint)modes.Length, modes,
            Native.SDC_APPLY | Native.SDC_USE_SUPPLIED_DISPLAY_CONFIG | Native.SDC_ALLOW_CHANGES | Native.SDC_SAVE_TO_DATABASE);
        if (r != 0) throw new Exception("Windows no ha dejado activar el monitor (SetDisplayConfig, código " + r + ").");
    }
}

// ───────────────────────────── Estilo ─────────────────────────────

static class Theme
{
    public static readonly Color Bg = Color.FromArgb(24, 26, 31);
    public static readonly Color Card = Color.FromArgb(38, 41, 49);
    public static readonly Color CardHover = Color.FromArgb(52, 56, 67);
    public static readonly Color Fg = Color.FromArgb(235, 236, 240);
    public static readonly Color Dim = Color.FromArgb(150, 155, 168);
    public static readonly Color Input = Color.FromArgb(46, 50, 59);

    public static Color Parse(string hex)
    {
        try { return ColorTranslator.FromHtml(hex); } catch { return Color.FromArgb(88, 166, 255); }
    }
    public static string Hex(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }

    public static float Scale(Control c)
    {
        using (var g = c.CreateGraphics()) return g.DpiX / 96f;
    }

    public static Button FlatButton(string text, float k)
    {
        var b = new Button
        {
            Text = text, FlatStyle = FlatStyle.Flat, BackColor = Card, ForeColor = Fg,
            Cursor = Cursors.Hand, Height = (int)(30 * k), AutoSize = false
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = CardHover;
        b.FlatAppearance.MouseDownBackColor = CardHover;
        return b;
    }

    public static ComboBox Combo(float k, int w)
    {
        return new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
            BackColor = Input, ForeColor = Fg, Width = (int)(w * k)
        };
    }
}

// ───────────────────────────── Ventana principal ─────────────────────────────

// Ventana sin borde de Windows con el estilo de la app. Base de MainForm y ConfirmForm.
class BorderlessForm : Form
{
    protected float k;
    protected int S(int v) { return (int)(v * k); }

    public BorderlessForm()
    {
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        BackColor = Theme.Bg; ForeColor = Theme.Fg;
        Font = new Font("Segoe UI", 10F);
        DoubleBuffered = true;
        MouseDown += Drag;
        k = Theme.Scale(this);
    }

    // Sin borde de Windows: sombra, esquinas redondeadas (Windows 11) y se puede minimizar desde la barra de tareas.
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000;   // CS_DROPSHADOW
            cp.Style |= 0x20000;        // WS_MINIMIZEBOX
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { int round = 2; Native.DwmSetWindowAttribute(Handle, 33, ref round, 4); } catch { }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var pen = new Pen(Color.FromArgb(60, 64, 76)))
            e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    // Arrastrar la ventana pinchando en cualquier zona vacía o en el título.
    protected void Drag(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        Native.ReleaseCapture();
        Native.SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);   // WM_NCLBUTTONDOWN, HTCAPTION
    }

    protected Button TitleButton(string text, int x, int y, Color hover, EventHandler click)
    {
        var b = Theme.FlatButton(text, k);
        b.BackColor = Theme.Bg;
        b.FlatAppearance.MouseOverBackColor = hover;
        b.FlatAppearance.MouseDownBackColor = hover;
        b.Font = new Font("Segoe UI", 10F);
        b.Size = new Size(S(34), S(30));
        b.Location = new Point(x, y);
        b.TabStop = false;
        b.Click += click;
        Controls.Add(b);
        return b;
    }

}

class MainForm : BorderlessForm
{
    Config cfg;
    Label status;
    Button gear;
    List<Button> buttons = new List<Button>();
    bool busy;

    public MainForm()
    {
        Text = "MonitorSwitch";
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        // La ventana sale enseguida; los monitores se detectan después, sin bloquearla.
        cfg = new Config { Monitores = new List<MonitorInfo>(), Modos = new List<Modo>() };
        Build();
        gear.Enabled = false;
        status.Text = "Detectando monitores...";
        Shown += (s, e) =>
        {
            var t = new Thread(() =>
            {
                Config loaded = null; string error = null;
                try { loaded = LoadOrCreate(); }
                catch (Exception ex) { error = ex.ToString(); Program.Log(ex); }
                BeginInvoke((Action)(() =>
                {
                    if (loaded != null) { cfg = loaded; Build(); CenterToScreen(); }
                    else status.Text = "✗ Error al arrancar:\n" + error + "\n\n(guardado en " + Program.LogPath + ")";
                    FitHeight();
                }));
            });
            t.IsBackground = true;
            t.Start();
        };
    }

    static Config LoadOrCreate()
    {
        Config c = null;
        try { c = Config.Load(); }
        catch (Exception ex)
        {
            MessageBox.Show("No he podido leer " + Config.FilePath + ":\n" + ex.Message +
                "\n\nVoy a empezar con los modos iniciales. El archivo viejo se guarda como modos.json.roto.",
                "MonitorSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            try { File.Copy(Config.FilePath, Config.FilePath + ".roto", true); } catch { }
        }
        if (c == null)
        {
            // Primera vez: solo se leen los monitores, no se cambia nada de la pantalla.
            c = Config.Defaults(Display.Attached(), Display.All());
            TrySave(c);
        }
        else if (c.Remember(Display.All())) TrySave(c);
        return c;
    }

    static void TrySave(Config c)
    {
        try { c.Save(); }
        catch (Exception ex)
        {
            MessageBox.Show("No he podido guardar " + Config.FilePath + ":\n" + ex.Message,
                "MonitorSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    void Build()
    {
        SuspendLayout();
        Controls.Clear();
        buttons.Clear();
        int width = S(380), x = S(20), y = S(16);

        var title = new Label { Text = "Elige un modo", Font = new Font("Segoe UI Semibold", 15F),
            AutoSize = true, Location = new Point(x, y), ForeColor = Theme.Fg };
        title.MouseDown += Drag;
        Controls.Add(title);

        var close = TitleButton("✕", x + width - S(34), y + S(4), Color.FromArgb(196, 43, 28), (s, e) => Close());
        var min = TitleButton("—", close.Left - S(36), y + S(4), Theme.CardHover, (s, e) => WindowState = FormWindowState.Minimized);

        gear = Theme.FlatButton("⚙  Editar", k);
        gear.Font = new Font("Segoe UI", 9.5F);
        gear.Width = S(90);
        gear.Location = new Point(min.Left - S(8) - gear.Width, y + S(4));
        gear.Click += (s, e) => OpenEditor();
        Controls.Add(gear);

        y += S(50);
        if (cfg.Modos.Count == 0)
        {
            Controls.Add(new Label { Text = "No hay modos. Pulsa Editar para crear uno.", ForeColor = Theme.Dim,
                AutoSize = true, Location = new Point(x, y) });
            y += S(36);
        }
        foreach (var modo in cfg.Modos)
        {
            AddButton(modo, x, y, width);
            y += S(64);
        }

        status = new Label
        {
            Location = new Point(x, y + S(6)), AutoSize = true, MaximumSize = new Size(width, 0),
            ForeColor = Theme.Dim, Font = new Font("Segoe UI", 8.5F)
        };
        status.MouseDown += Drag;
        Controls.Add(status);
        ShowCurrent();
        ResumeLayout();
        FitHeight();
    }

    void FitHeight()
    {
        ClientSize = new Size(S(420), status.Bottom + S(16));
        Invalidate();
    }

    void AddButton(Modo modo, int x, int y, int width)
    {
        Color accent = Theme.Parse(modo.Color);
        string name = modo.Nombre;
        var b = Theme.FlatButton("", k);
        b.Location = new Point(x, y);
        b.Size = new Size(width, S(54));
        b.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var br = new SolidBrush(b.Enabled ? accent : Theme.Dim))
                g.FillRectangle(br, 0, 0, S(5), b.Height);
            using (var f = new Font("Segoe UI Semibold", 13F))
            using (var c = new SolidBrush(b.Enabled ? Theme.Fg : Theme.Dim))
            {
                var sz = g.MeasureString(name, f);
                g.DrawString(name, f, c, S(18), (b.Height - sz.Height) / 2);
            }
        };
        b.Click += (s, e) => Run(modo);
        buttons.Add(b);
        Controls.Add(b);
    }

    void SetBusy(bool on)
    {
        busy = on;
        foreach (var b in buttons) { b.Enabled = !on; b.Invalidate(); }
        gear.Enabled = !on;
    }

    void Run(Modo modo)
    {
        if (busy) return;
        SetBusy(true);
        Action<string> log = msg => BeginInvoke((Action)(() => { status.Text = msg; FitHeight(); }));
        var current = cfg;
        RunInBackground(() =>
        {
            var before = Display.TakeSnapshot();
            Display.Apply(modo, current, log);
            Thread.Sleep(1000);
            return before;
        }, before =>
        {
            if (!current.Confirmar) { Done("✓ Modo " + modo.Nombre + " aplicado.\n" + Summary(current)); return; }
            bool keep, dontAskAgain;
            using (var dlg = new ConfirmForm(15))
            {
                dlg.Icon = Icon;
                keep = dlg.ShowDialog() == DialogResult.OK;
                dontAskAgain = dlg.DontAskAgain;
            }
            if (dontAskAgain) { current.Confirmar = false; TrySave(current); }
            if (keep) { Done("✓ Modo " + modo.Nombre + " aplicado.\n" + Summary(current)); return; }
            status.Text = "Deshaciendo el cambio...";
            RunInBackground(() => { Display.Restore(before); Thread.Sleep(800); return before; },
                b => Done("↺ Cambio deshecho. Todo está como antes.\n" + Summary(current)));
        });
    }

    // Trabajo en segundo plano: work() corre en otro hilo; then() o el error, en el de la ventana.
    void RunInBackground(Func<Display.Snapshot> work, Action<Display.Snapshot> then)
    {
        var t = new Thread(() =>
        {
            Display.Snapshot result = null; Exception error = null;
            try { result = work(); }
            catch (Exception ex) { error = ex; }
            BeginInvoke((Action)(() =>
            {
                if (error != null) Done("✗ " + error.Message);
                else then(result);
            }));
        });
        t.IsBackground = true;
        t.Start();
    }

    void Done(string text)
    {
        status.Text = text;
        SetBusy(false);
        FitHeight();
        CenterToScreen();
    }

    void OpenEditor()
    {
        var live = Display.Attached();
        if (cfg.Remember(Display.All())) TrySave(cfg);
        using (var ed = new EditorForm(cfg.Clone(), live))
        {
            ed.Icon = Icon;
            if (ed.ShowDialog(this) == DialogResult.OK)
            {
                cfg = ed.Result;
                TrySave(cfg);
                Build();
                CenterToScreen();
            }
        }
    }

    static string Summary(Config cfg)
    {
        try
        {
            return string.Join("\n", Display.Attached().Select(m =>
            {
                var info = cfg.FindInfo(m.Id);
                string n = info != null ? info.Nombre : m.DefaultName();
                return string.Format("{0}: {1}×{2} · {3} Hz{4}", n, m.W, m.H, m.Hz, m.Primary ? " · principal" : "");
            }));
        }
        catch { return ""; }
    }

    void ShowCurrent() { status.Text = "Ahora mismo:\n" + Summary(cfg); }
}

// ───────────────────────────── Confirmar el cambio ─────────────────────────────

// "¿Mantener esta configuración?" con cuenta atrás. Si nadie contesta, se deshace (como hace Windows).
class ConfirmForm : BorderlessForm
{
    public bool DontAskAgain { get { return dontAsk.Checked; } }
    CheckBox dontAsk;
    Label countdown;
    int left;
    System.Windows.Forms.Timer timer;

    public ConfirmForm(int seconds)
    {
        Text = "MonitorSwitch";
        StartPosition = FormStartPosition.CenterScreen;   // en el monitor principal nuevo
        TopMost = true;
        ShowInTaskbar = false;
        left = seconds;
        ClientSize = new Size(S(380), S(170));

        var title = new Label { Text = "¿Mantener esta configuración?", Font = new Font("Segoe UI Semibold", 13F),
            AutoSize = true, Location = new Point(S(20), S(18)), ForeColor = Theme.Fg };
        title.MouseDown += Drag;
        Controls.Add(title);

        countdown = new Label { AutoSize = true, Location = new Point(S(20), S(52)), ForeColor = Theme.Dim };
        Controls.Add(countdown);

        dontAsk = new CheckBox { Text = "No volver a preguntar", AutoSize = true, ForeColor = Theme.Dim,
            Location = new Point(S(20), S(84)), Font = new Font("Segoe UI", 9F) };
        Controls.Add(dontAsk);

        var keep = Theme.FlatButton("Mantener", k);
        keep.BackColor = Color.FromArgb(48, 92, 150);
        keep.Width = S(110); keep.Location = new Point(ClientSize.Width - S(20) - S(110), ClientSize.Height - S(48));
        keep.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
        Controls.Add(keep);

        var undo = Theme.FlatButton("Deshacer", k);
        undo.Width = S(110); undo.Location = new Point(keep.Left - S(8) - S(110), keep.Top);
        undo.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.Add(undo);
        AcceptButton = keep;
        CancelButton = undo;

        UpdateText();
        timer = new System.Windows.Forms.Timer { Interval = 1000 };
        timer.Tick += (s, e) =>
        {
            left--;
            if (left <= 0) { timer.Stop(); DialogResult = DialogResult.Cancel; Close(); return; }
            UpdateText();
        };
        Shown += (s, e) => { Activate(); timer.Start(); };
        FormClosed += (s, e) => timer.Dispose();
    }

    void UpdateText() { countdown.Text = "Si no contestas, se deshace en " + left + " s."; }
}

// ───────────────────────────── Editor de modos ─────────────────────────────

class EditorForm : Form
{
    public Config Result { get { return cfg; } }
    Config cfg;
    List<Monitor> live;
    float k;

    ListBox list;
    TextBox nameBox;
    Button colorBtn;
    Panel rowsPanel;
    Panel detail;
    bool loading;

    int S(int v) { return (int)(v * k); }

    public EditorForm(Config c, List<Monitor> liveMonitors)
    {
        cfg = c; live = liveMonitors;
        Text = "Editar modos";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Bg; ForeColor = Theme.Fg;
        Font = new Font("Segoe UI", 9.5F);
        k = Theme.Scale(this);
        ClientSize = new Size(S(760), S(480));

        // Columna izquierda: lista de modos
        list = new ListBox
        {
            Location = new Point(S(16), S(16)), Size = new Size(S(200), S(300)),
            BackColor = Theme.Card, ForeColor = Theme.Fg, BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 11F), IntegralHeight = false
        };
        list.SelectedIndexChanged += (s, e) => ShowSelected();
        Controls.Add(list);

        int bx = S(16), by = S(324), bw = S(98), gap = S(4);
        AddSmall("+ Añadir", bx, by, bw, AddMode);
        AddSmall("Borrar", bx + bw + gap, by, bw, DeleteMode);
        AddSmall("▲ Subir", bx, by + S(34), bw, () => MoveMode(-1));
        AddSmall("▼ Bajar", bx + bw + gap, by + S(34), bw, () => MoveMode(1));
        AddSmall("Copiar lo que tengo ahora", bx, by + S(68), bw * 2 + gap, CopyCurrent);

        // Columna derecha: detalle del modo
        detail = new Panel { Location = new Point(S(236), S(16)), Size = new Size(S(508), S(360)) };
        Controls.Add(detail);

        detail.Controls.Add(new Label { Text = "Nombre", ForeColor = Theme.Dim, AutoSize = true, Location = new Point(0, S(4)) });
        nameBox = new TextBox
        {
            Location = new Point(S(70), 0), Width = S(250), BackColor = Theme.Input, ForeColor = Theme.Fg,
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10.5F)
        };
        nameBox.TextChanged += (s, e) =>
        {
            if (loading || Current == null) return;
            Current.Nombre = nameBox.Text;
            int i = list.SelectedIndex;
            loading = true; list.Items[i] = DisplayName(Current); loading = false;
        };
        detail.Controls.Add(nameBox);

        colorBtn = Theme.FlatButton("Color", k);
        colorBtn.Location = new Point(S(336), 0); colorBtn.Width = S(100);
        colorBtn.Click += (s, e) => PickColor();
        detail.Controls.Add(colorBtn);

        string[] heads = { "Monitor", "Posición", "Resolución", "Hz" };
        int[] headX = { 0, 180, 290, 408 };
        for (int i = 0; i < heads.Length; i++)
            detail.Controls.Add(new Label
            {
                Text = heads[i], ForeColor = Theme.Dim, AutoSize = true,
                Location = new Point(S(headX[i]), S(48)), Font = new Font("Segoe UI", 8.5F)
            });
        rowsPanel = new Panel { Location = new Point(0, S(70)), Size = new Size(S(508), S(220)), AutoScroll = true };
        detail.Controls.Add(rowsPanel);

        detail.Controls.Add(new Label
        {
            Text = "Los monitores que no sean el principal se colocan centrados en el lado que elijas.\n" +
                   "Si un modo usa un monitor desactivado, la app lo vuelve a activar.",
            ForeColor = Theme.Dim, AutoSize = true, MaximumSize = new Size(S(508), 0),
            Location = new Point(0, S(300)), Font = new Font("Segoe UI", 8.5F)
        });

        // Abajo: guardar / cancelar
        var save = Theme.FlatButton("Guardar", k);
        save.BackColor = Color.FromArgb(48, 92, 150);
        save.Width = S(110); save.Location = new Point(ClientSize.Width - S(16) - S(110), ClientSize.Height - S(46));
        save.Click += (s, e) => TrySave();
        Controls.Add(save);

        var confirm = new CheckBox
        {
            Text = "Pedir confirmación al cambiar de modo", AutoSize = true, ForeColor = Theme.Dim,
            Checked = cfg.Confirmar, Font = new Font("Segoe UI", 9F),
            Location = new Point(S(16), ClientSize.Height - S(40))
        };
        confirm.CheckedChanged += (s, e) => cfg.Confirmar = confirm.Checked;
        Controls.Add(confirm);

        var diag = Theme.FlatButton("Copiar diagnóstico", k);
        diag.Font = new Font("Segoe UI", 9F);
        diag.Width = S(150); diag.Location = new Point(S(330), ClientSize.Height - S(46));
        diag.Click += (s, e) =>
        {
            try
            {
                Clipboard.SetText(Display.Diagnostics());
                MessageBox.Show(this, "Copiado. Pégalo donde te lo pidan, por ejemplo en una incidencia de GitHub.", "MonitorSwitch",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "MonitorSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        };
        Controls.Add(diag);

        var cancel = Theme.FlatButton("Cancelar", k);
        cancel.Width = S(110); cancel.Location = new Point(save.Left - S(8) - S(110), save.Top);
        cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.Add(cancel);
        CancelButton = cancel;

        foreach (var m in cfg.Modos) list.Items.Add(DisplayName(m));
        if (list.Items.Count > 0) list.SelectedIndex = 0; else ShowSelected();
    }

    static string DisplayName(Modo m) { return string.IsNullOrEmpty(m.Nombre) ? "(sin nombre)" : m.Nombre; }

    Modo Current { get { return list.SelectedIndex >= 0 && list.SelectedIndex < cfg.Modos.Count ? cfg.Modos[list.SelectedIndex] : null; } }

    void AddSmall(string text, int x, int y, int w, Action a)
    {
        var b = Theme.FlatButton(text, k);
        b.Location = new Point(x, y); b.Width = w;
        b.Font = new Font("Segoe UI", 9F);
        b.Click += (s, e) => a();
        Controls.Add(b);
    }

    string NextColor() { return Config.Colores[cfg.Modos.Count % Config.Colores.Length]; }

    void AddMode()
    {
        var modo = new Modo { Nombre = "Modo nuevo", Color = NextColor(), Pantallas = new List<Pantalla>() };
        var main = live.Count > 0 ? Display.PickMain(live) : null;
        if (main != null)
            modo.Pantallas.Add(new Pantalla { Monitor = main.Id, Posicion = "Principal", Ancho = main.W, Alto = main.H, Hz = main.Hz });
        Insert(modo);
        nameBox.Focus(); nameBox.SelectAll();
    }

    void CopyCurrent()
    {
        live = Display.Attached();
        cfg.Remember(live);
        if (live.Count == 0) return;
        Insert(Display.FromCurrent(live, "Modo actual", NextColor()));
        nameBox.Focus(); nameBox.SelectAll();
    }

    void Insert(Modo modo)
    {
        cfg.Modos.Add(modo);
        list.Items.Add(DisplayName(modo));
        list.SelectedIndex = list.Items.Count - 1;
    }

    void DeleteMode()
    {
        var m = Current;
        if (m == null) return;
        if (MessageBox.Show(this, "¿Borrar el modo \"" + m.Nombre + "\"?", "Editar modos",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        int i = list.SelectedIndex;
        cfg.Modos.RemoveAt(i);
        list.Items.RemoveAt(i);
        if (list.Items.Count > 0) list.SelectedIndex = Math.Min(i, list.Items.Count - 1); else ShowSelected();
    }

    void MoveMode(int dir)
    {
        int i = list.SelectedIndex, j = i + dir;
        if (i < 0 || j < 0 || j >= cfg.Modos.Count) return;
        var m = cfg.Modos[i];
        cfg.Modos.RemoveAt(i); cfg.Modos.Insert(j, m);
        loading = true;
        list.Items.RemoveAt(i); list.Items.Insert(j, DisplayName(m));
        loading = false;
        list.SelectedIndex = j;
    }

    void PickColor()
    {
        if (Current == null) return;
        using (var d = new ColorDialog { Color = Theme.Parse(Current.Color), FullOpen = true })
        {
            if (d.ShowDialog(this) == DialogResult.OK)
            {
                Current.Color = Theme.Hex(d.Color);
                colorBtn.ForeColor = d.Color;
            }
        }
    }

    void ShowSelected()
    {
        if (loading) return;
        var m = Current;
        detail.Enabled = m != null;
        loading = true;
        nameBox.Text = m != null ? m.Nombre : "";
        colorBtn.ForeColor = m != null ? Theme.Parse(m.Color) : Theme.Dim;
        colorBtn.Text = "■  Color";
        loading = false;
        BuildRows(m);
    }

    // Una fila por monitor conocido: posición, resolución y Hz.
    void BuildRows(Modo modo)
    {
        rowsPanel.Controls.Clear();
        if (modo == null) return;
        int y = 0;
        foreach (var info in cfg.Monitores)
        {
            var mi = info;
            var p = modo.Pantallas.FirstOrDefault(x => x.Monitor == mi.Id);
            bool on = live.Any(l => l.Id == mi.Id);

            var name = new Label
            {
                // Dos líneas como mucho: el nombre largo se parte solo y los apagados van en gris.
                Text = mi.Nombre + (on ? "" : " (apagado)"), AutoSize = false,
                Size = new Size(S(176), S(44)), Location = new Point(0, y - S(2)), ForeColor = on ? Theme.Fg : Theme.Dim,
                TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9F)
            };
            rowsPanel.Controls.Add(name);

            var pos = Theme.Combo(k, 104); pos.Location = new Point(S(180), y + S(8));
            pos.Items.AddRange(Config.Posiciones);
            var res = Theme.Combo(k, 112); res.Location = new Point(S(290), y + S(8));
            var hz = Theme.Combo(k, 70); hz.Location = new Point(S(408), y + S(8));

            var resList = mi.Modos.Select(s => s.Split(new[] { '@' })[0]).Distinct().ToList();
            foreach (var r in resList) res.Items.Add(r.Replace("x", "×"));

            Action fillHz = () =>
            {
                hz.Items.Clear();
                if (res.SelectedIndex < 0 || res.SelectedIndex >= resList.Count) return;
                string r = resList[res.SelectedIndex];
                foreach (var s in mi.Modos.Where(s => s.Split(new[] { '@' })[0] == r)) hz.Items.Add(s.Split(new[] { '@' })[1]);
            };

            Action save = () =>
            {
                if (loading) return;
                string ps = (string)pos.SelectedItem ?? "Apagado";
                var cur = modo.Pantallas.FirstOrDefault(x => x.Monitor == mi.Id);
                if (cur == null) { cur = new Pantalla { Monitor = mi.Id }; modo.Pantallas.Add(cur); }
                cur.Posicion = ps;
                if (res.SelectedIndex >= 0 && res.SelectedIndex < resList.Count)
                {
                    var wh = resList[res.SelectedIndex].Split(new[] { 'x' });
                    cur.Ancho = int.Parse(wh[0]); cur.Alto = int.Parse(wh[1]);
                }
                int h;
                if (hz.SelectedItem != null && int.TryParse((string)hz.SelectedItem, out h)) cur.Hz = h;
                // Solo puede haber un principal: el anterior pasa a la izquierda.
                if (ps == "Principal")
                    foreach (var o in modo.Pantallas.Where(x => x != cur && x.Posicion == "Principal")) o.Posicion = "Izquierda";
                bool active = ps != "Apagado";
                res.Enabled = hz.Enabled = active && resList.Count > 0;
            };

            loading = true;
            pos.SelectedItem = p != null && Config.Posiciones.Contains(p.Posicion) ? p.Posicion : "Apagado";
            int w0 = p != null ? p.Ancho : 0, h0 = p != null ? p.Alto : 0, hz0 = p != null ? p.Hz : 0;
            if (p == null && mi.Modos.Count > 0) Monitor.ParseKey(mi.Modos[0], out w0, out h0, out hz0);
            int ri = resList.IndexOf(w0 + "x" + h0);
            res.SelectedIndex = ri >= 0 ? ri : (resList.Count > 0 ? 0 : -1);
            fillHz();
            int hi = hz.Items.IndexOf(hz0.ToString());
            if (hi < 0 && hz.Items.Count > 0) hi = 0;
            hz.SelectedIndex = hi;
            // Monitor que nunca se ha visto activo: no se saben sus resoluciones, se usará la máxima.
            if (resList.Count == 0) { res.Items.Add("La máxima"); res.SelectedIndex = 0; }
            res.Enabled = hz.Enabled = (string)pos.SelectedItem != "Apagado" && resList.Count > 0;
            loading = false;

            pos.SelectedIndexChanged += (s, e) =>
            {
                save();
                if (!loading && (string)pos.SelectedItem == "Principal") { BeginInvoke((Action)(() => BuildRows(modo))); }
            };
            res.SelectedIndexChanged += (s, e) =>
            {
                if (loading) return;
                string keep = (string)hz.SelectedItem;
                loading = true;
                fillHz();
                int idx = keep != null ? hz.Items.IndexOf(keep) : -1;
                hz.SelectedIndex = idx >= 0 ? idx : (hz.Items.Count > 0 ? 0 : -1);
                loading = false;
                save();
            };
            hz.SelectedIndexChanged += (s, e) => save();

            rowsPanel.Controls.Add(pos);
            rowsPanel.Controls.Add(res);
            rowsPanel.Controls.Add(hz);
            y += S(46);
        }
        if (cfg.Monitores.Count == 0)
            rowsPanel.Controls.Add(new Label { Text = "No se ha detectado ningún monitor.", ForeColor = Theme.Dim, AutoSize = true });
    }

    void TrySave()
    {
        for (int i = 0; i < cfg.Modos.Count; i++)
        {
            var m = cfg.Modos[i];
            m.Nombre = (m.Nombre ?? "").Trim();
            string problem = null;
            if (m.Nombre.Length == 0) problem = "Hay un modo sin nombre.";
            else if (m.Pantallas.Count(p => p.Posicion == "Principal") != 1)
                problem = "El modo \"" + m.Nombre + "\" necesita un monitor como Principal.";
            if (problem != null)
            {
                list.SelectedIndex = i;
                MessageBox.Show(this, problem, "Editar modos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            m.Pantallas.RemoveAll(p => p.Posicion == "Apagado");
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}

static class Program
{
    public static string LogPath
    {
        get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "MonitorSwitch-error.txt"); }
    }

    public static void Log(Exception ex)
    {
        try { File.AppendAllText(LogPath, DateTime.Now + "\r\n" + ex + "\r\n\r\n"); } catch { }
    }

    static void Fatal(Exception ex)
    {
        Log(ex);
        MessageBox.Show("La app ha fallado:\n\n" + ex.Message + "\n\nDetalles en " + LogPath + "\n\n" + ex,
            "MonitorSwitch", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    [STAThread]
    static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (s, e) => Fatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (s, e) => { var ex = e.ExceptionObject as Exception; if (ex != null) Fatal(ex); };
        try { Run(); } catch (Exception ex) { Fatal(ex); }
    }

    static void Run()
    {
        try { Native.SetProcessDPIAware(); } catch { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
