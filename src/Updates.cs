using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Web.Script.Serialization;

// New versions and the links to GitHub. The only connection of the app, and it can be turned off (D-017).
public static class Updates
{
    const string Repo = "alejandrodeveloper7/MonitorSwitch";
    public const string Site = "https://github.com/" + Repo;
    static readonly TimeSpan Day = TimeSpan.FromDays(1);

    public static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }

    // "v1.2.3" or "1.2.3" → its numbers. Anything else → null.
    public static Version Parse(string v)
    {
        v = (v ?? "").Trim();
        if (v.StartsWith("v")) v = v.Substring(1);
        Version r;
        return v.Split('.').Length == 3 && System.Version.TryParse(v, out r) ? r : null;
    }

    public static bool IsNewer(string a, string b)
    {
        Version x = Parse(a), y = Parse(b);
        return x != null && y != null && x > y;
    }

    // Once a day at most. A clock that was moved back does not stop the checks.
    public static bool IsDue(DateTime last, DateTime now) { return !(last <= now && now - last < Day); }

    // Answer of GitHub → version "X.Y.Z", or "" when it is not a published version.
    public static string VersionOf(string json)
    {
        var o = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
        object tag, draft, pre;
        if (o == null || !o.TryGetValue("tag_name", out tag) || Parse(tag as string) == null) return "";
        if (o.TryGetValue("draft", out draft) && true.Equals(draft) || o.TryGetValue("prerelease", out pre) && true.Equals(pre)) return "";
        return Parse((string)tag).ToString(3);
    }

    // The newer version to tell about, or null.
    public static string Found(Settings s)
    {
        return s.Updates && IsNewer(s.Latest, Version) && s.Latest != s.Skip ? s.Latest : null;
    }

    // The daily check. Slow: call it from another thread. Without a connection it does not insist until the next day.
    public static void CheckDaily(Settings s)
    {
        if (!s.Updates || !IsDue(s.LastCheck, DateTime.UtcNow)) return;
        try { s.Latest = Ask(); } catch { }
        s.LastCheck = DateTime.UtcNow;
        s.Save();
    }

    // "Check now": the newer version, or null when this is the latest. Slow, and fails when it could not ask.
    public static string CheckNow(Settings s)
    {
        s.Latest = Ask();
        s.LastCheck = DateTime.UtcNow;
        bool newer = IsNewer(s.Latest, Version);
        if (newer) s.Skip = "";
        s.Save();
        return newer ? s.Latest : null;
    }

    static string Ask()
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2, not the default for this kind of .exe
        var r = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/" + Repo + "/releases/latest");
        r.UserAgent = "MonitorSwitch";       // GitHub asks for one
        r.Accept = "application/vnd.github+json";
        r.Timeout = r.ReadWriteTimeout = 10000;
        using (var answer = r.GetResponse())
        using (var reader = new StreamReader(answer.GetResponseStream()))
            return VersionOf(reader.ReadToEnd());
    }

    // Opens a page of the repository in the browser, and no other.
    public static bool Open(string path)
    {
        try { Process.Start(new ProcessStartInfo(Site + path) { UseShellExecute = true }); return true; }
        catch (Exception ex) { Program.Log(ex); return false; }
    }
}
