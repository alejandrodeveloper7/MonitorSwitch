using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// Where the files of the app live: next to the .exe or, when that folder cannot be written, in %APPDATA%\MonitorSwitch.
public static class Store
{
    static string dir;
    public static string Dir
    {
        get { return dir ?? (dir = Find(Path.GetDirectoryName(Application.ExecutablePath))); }
        set { dir = value; }   // tests
    }

    public static string PathOf(string name) { return Path.Combine(Dir, name); }

    static string Find(string exeDir)
    {
        if (File.Exists(Path.Combine(exeDir, Config.FileName)) || File.Exists(Path.Combine(exeDir, OldConfig.FileName)) || CanWrite(exeDir)) return exeDir;
        string alt = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonitorSwitch");
        Directory.CreateDirectory(alt);
        return alt;
    }

    static bool CanWrite(string dir)
    {
        try
        {
            string t = Path.Combine(dir, ".write_test");
            File.WriteAllText(t, "");
            File.Delete(t);
            return true;
        }
        catch { return false; }
    }

    public static bool Exists(string name) { return File.Exists(PathOf(name)); }

    // Copies a file as `copy`, or with a number after it when there is one already: a copy never replaces another. Returns its name.
    public static string Backup(string name, string copy)
    {
        string free = copy;
        for (int i = 2; Exists(free); i++) free = copy + i;
        File.Copy(PathOf(name), PathOf(free));
        return free;
    }

    public static TData Read<TData>(string name) where TData : class
    {
        string p = PathOf(name);
        return File.Exists(p) ? new JavaScriptSerializer().Deserialize<TData>(File.ReadAllText(p, Encoding.UTF8)) : null;
    }

    public static void Write(string name, object data)
    {
        File.WriteAllText(PathOf(name), Pretty(new JavaScriptSerializer().Serialize(data)), new UTF8Encoding(false));
    }

    // JSON with line breaks, so that it can be read and changed by hand.
    public static string Pretty(string json)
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

// Where a monitor goes in a mode. These are the values of the file; the texts are "pos.<value>".
public static class Position
{
    public const string Main = "Main", Left = "Left", Right = "Right", Above = "Above", Below = "Below", Off = "Off";
    public static readonly string[] All = { Main, Left, Right, Above, Below, Off };
}

public class MonitorInfo
{
    public string Id;                 // stable identifier of Windows
    public string Name;               // name shown
    public List<string> Modes;        // "3840x2160@144", what the monitor supports
}

public class ScreenSetup
{
    public string Monitor;            // Id of the monitor
    public string Position;           // one of Position.All
    public int Width, Height, Hz;
}

public class Mode
{
    public string Name;
    public string Color;              // "#58A6FF"
    public List<ScreenSetup> Screens;
}

// The modes of the person: modes.json.
public class Config
{
    public const string FileName = "modes.json";

    public List<MonitorInfo> Monitors;
    public List<Mode> Modes;
    public bool AskToKeep = true;     // ask after applying a mode; without an answer it is undone

    public static readonly string[] Colors = { "#58A6FF", "#78C88C", "#E66E5A", "#E6B450", "#B48CF0", "#50C8D2", "#F08CC8", "#A0A5AF" };

    // The saved modes, or null the first time. A file of version 1.0 is converted, whatever its name: some people rename it to modes.json.
    // A file that is neither format is an error, never an empty list: the caller would save over it (M-011).
    public static Config Load()
    {
        string name = Store.Exists(FileName) ? FileName : OldConfig.FileName;
        var fields = Store.Read<Dictionary<string, object>>(name);
        if (fields == null && !Store.Exists(name)) return null;
        if (fields != null && (fields.ContainsKey("Modes") || fields.ContainsKey("Monitors")))
        {
            var c = Store.Read<Config>(name);
            c.Normalize();
            if (name != FileName) c.Save();
            return c;
        }
        if (fields == null || !fields.ContainsKey("Modos") && !fields.ContainsKey("Monitores")) throw new Exception(T.Get("notModes", name));

        var converted = Store.Read<OldConfig>(name).Convert();
        converted.Normalize();
        Store.Backup(name, OldConfig.FileName + ".old");      // first the copy, then the new file
        converted.Save();
        if (name != FileName) try { File.Delete(Store.PathOf(name)); } catch { }   // deleting modes.json must not bring it back
        return converted;
    }

    public void Save() { Store.Write(FileName, this); }

    public void Normalize()
    {
        if (Monitors == null) Monitors = new List<MonitorInfo>();
        if (Modes == null) Modes = new List<Mode>();
        foreach (var m in Monitors) if (m.Modes == null) m.Modes = new List<string>();
        foreach (var m in Modes)
        {
            if (m.Screens == null) m.Screens = new List<ScreenSetup>();
            if (string.IsNullOrEmpty(m.Name)) m.Name = T.Get("mode");
            if (string.IsNullOrEmpty(m.Color)) m.Color = Colors[0];
        }
    }

    public Config Clone()
    {
        var s = new JavaScriptSerializer();
        var c = s.Deserialize<Config>(s.Serialize(this));
        c.Normalize();
        return c;
    }

    public MonitorInfo FindInfo(string id) { return Monitors.FirstOrDefault(m => Display.SameId(m.Id, id)); }

    // Keeps the monitors seen now, with what they support, to be able to edit them while they are off.
    public bool Remember(List<Monitor> live)
    {
        bool changed = false;
        foreach (var m in live)
        {
            var info = FindInfo(m.Id);
            if (info == null)
            {
                info = new MonitorInfo { Id = m.Id, Name = m.DefaultName(), Modes = new List<string>() };
                Monitors.Add(info);
                changed = true;
            }
            if (m.Modes.Count > 0 && !info.Modes.SequenceEqual(m.Modes)) { info.Modes = new List<string>(m.Modes); changed = true; }
        }
        return changed;
    }

    // First modes, the first time the app opens. The monitors are only read, nothing changes.
    //   "Current": the setup of this moment, to be able to go back to it.
    //   "Main only": the main monitor of Windows, alone and at its highest resolution.
    public static Config Defaults(List<Monitor> live, List<Monitor> all)
    {
        var c = new Config { Monitors = new List<MonitorInfo>(), Modes = new List<Mode>() };
        c.Remember(all);
        if (live.Count == 0) return c;

        if (live.Count > 1)
            c.Modes.Add(Display.FromCurrent(live, T.Get("current"), Colors[0]));

        var main = Display.PickMain(live);
        var alone = new Mode { Name = T.Get("mainOnly"), Color = Colors[1], Screens = new List<ScreenSetup>() };
        var p = new ScreenSetup { Monitor = main.Id, Position = global::Position.Main, Width = main.W, Height = main.H, Hz = main.Hz };
        if (main.Modes.Count > 0) Monitor.ParseKey(main.Modes[0], out p.Width, out p.Height, out p.Hz);
        alone.Screens.Add(p);
        c.Modes.Add(alone);
        return c;
    }
}

// The file of the versions 1.0.x, with its names in Spanish. Only read, to convert it (D-016).
public class OldConfig
{
    public const string FileName = "modos.json";

    public class Info { public string Id, Nombre; public List<string> Modos; }
    public class Pantalla { public string Monitor, Posicion; public int Ancho, Alto, Hz; }
    public class Modo { public string Nombre, Color; public List<Pantalla> Pantallas; }

    public List<Info> Monitores;
    public List<Modo> Modos;
    public bool Confirmar = true;

    static readonly string[] Names = { "Principal", "Izquierda", "Derecha", "Arriba", "Abajo", "Apagado" };   // same order as Position.All

    static string NewPosition(string old)
    {
        int i = Array.IndexOf(Names, old);
        return i >= 0 ? Position.All[i] : Position.Off;
    }

    public Config Convert()
    {
        return new Config
        {
            Monitors = (Monitores ?? new List<Info>()).Select(m => new MonitorInfo { Id = m.Id, Name = m.Nombre, Modes = m.Modos }).ToList(),
            Modes = (Modos ?? new List<Modo>()).Select(m => new Mode
            {
                Name = m.Nombre, Color = m.Color,
                Screens = (m.Pantallas ?? new List<Pantalla>()).Select(p => new ScreenSetup
                {
                    Monitor = p.Monitor, Position = NewPosition(p.Posicion), Width = p.Ancho, Height = p.Alto, Hz = p.Hz
                }).ToList()
            }).ToList(),
            AskToKeep = Confirmar
        };
    }
}
