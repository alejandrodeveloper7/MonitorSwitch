using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

// Tests of everything that does not need a screen. Compiled together with src/ into a console program.
static class Tests
{
    static int failed, passed;

    static void Equal(object expected, object got, string what)
    {
        if (Equals(expected, got)) { passed++; return; }
        failed++;
        Console.WriteLine("FAIL " + what + "\n  expected: " + expected + "\n  got:      " + got);
    }

    static void Test(string name, Action body)
    {
        string dir = Path.Combine(Path.GetTempPath(), "monitorswitch-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        Store.Dir = dir;
        Settings.Current = new Settings { Language = "en" };
        try { body(); }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL " + name + "\n  " + ex); }
        Directory.Delete(dir, true);
    }

    // The file of version 1.0, with invented monitors.
    const string OldFile = @"{ ""Monitores"": [ { ""Id"": ""\\\\?\\DISPLAY#AAA0001#1"", ""Nombre"": ""Grande"", ""Modos"": [""3840x2160@144"", ""1920x1080@60""] },
        { ""Id"": ""\\\\?\\DISPLAY#BBB0002#2"", ""Nombre"": ""Peque\u00f1o"", ""Modos"": [""1920x1080@60""] } ],
      ""Modos"": [ { ""Nombre"": ""Doble"", ""Color"": ""#112233"", ""Pantallas"": [
        { ""Monitor"": ""\\\\?\\DISPLAY#AAA0001#1"", ""Posicion"": ""Principal"", ""Ancho"": 3840, ""Alto"": 2160, ""Hz"": 144 },
        { ""Monitor"": ""\\\\?\\DISPLAY#BBB0002#2"", ""Posicion"": ""Izquierda"", ""Ancho"": 1920, ""Alto"": 1080, ""Hz"": 60 } ] },
        { ""Nombre"": ""Raro"", ""Color"": null, ""Pantallas"": [ { ""Monitor"": ""x"", ""Posicion"": ""?"" }, { ""Monitor"": ""a"", ""Posicion"": ""Derecha"" }, { ""Monitor"": ""b"", ""Posicion"": ""Arriba"" }, { ""Monitor"": ""c"", ""Posicion"": ""Abajo"" }, { ""Monitor"": ""d"", ""Posicion"": ""Apagado"" } ] } ],
      ""Confirmar"": false }";

    static Monitor Mon(string model, bool primary, int x, int y, int w, int h, params string[] modes)
    {
        return new Monitor { Id = @"\\?\DISPLAY#" + model + "#1", Model = model, Desc = model, Primary = primary, X = x, Y = y, W = w, H = h, Hz = 60, Modes = modes.ToList() };
    }

    static int Main()
    {
        Test("first time", () => Equal(null, Config.Load(), "nothing saved yet"));

        Test("file of 1.0", () =>
        {
            File.WriteAllText(Store.PathOf("modos.json"), OldFile);
            var c = Config.Load();
            Equal("Doble,Raro", string.Join(",", c.Modes.Select(m => m.Name)), "modes are kept");
            Equal("Grande,Pequeño", string.Join(",", c.Monitors.Select(m => m.Name)), "monitors are kept");
            Equal("3840x2160@144", c.Monitors[0].Modes[0], "what each monitor supports is kept");
            Equal("Main 3840 2160 144;Left 1920 1080 60", string.Join(";", c.Modes[0].Screens.Select(p => p.Position + " " + p.Width + " " + p.Height + " " + p.Hz)), "screens");
            Equal("Off,Right,Above,Below,Off", string.Join(",", c.Modes[1].Screens.Select(p => p.Position)), "positions");
            Equal("#112233", c.Modes[0].Color, "color");
            Equal(Config.Colors[0], c.Modes[1].Color, "missing color");
            Equal(false, c.AskToKeep, "the question stays off");
            Equal(false, File.Exists(Store.PathOf("modos.json")), "old file moved");
            Equal(OldFile, File.ReadAllText(Store.PathOf("modos.json.old")), "copy of the old file");
            var again = Config.Load();
            Equal("Doble,Raro", string.Join(",", again.Modes.Select(m => m.Name)), "read from the new file");
            Equal(false, Regex.IsMatch(File.ReadAllText(Store.PathOf("modes.json")), "Nombre|Pantallas|Principal|Confirmar"), "new file in English");
        });

        Test("file of 1.0 renamed by hand", () =>
        {
            File.WriteAllText(Store.PathOf("modos.json.old"), "earlier copy");
            File.WriteAllText(Store.PathOf("modes.json"), OldFile);
            var c = Config.Load();
            Equal("Doble,Raro", string.Join(",", c.Modes.Select(m => m.Name)), "modes are kept");
            Equal("earlier copy", File.ReadAllText(Store.PathOf("modos.json.old")), "a copy never replaces another");
            Equal(OldFile, File.ReadAllText(Store.PathOf("modos.json.old2")), "copy of the renamed file");
            Equal("Doble,Raro", string.Join(",", Config.Load().Modes.Select(m => m.Name)), "saved in the new format");
        });

        Test("something else", () =>
        {
            foreach (string text in new[] { "{ \"Other\": 1 }", "{}", "" })
            {
                File.WriteAllText(Store.PathOf("modes.json"), text);
                bool threw = false;
                try { Config.Load(); } catch { threw = true; }
                Equal(true, threw, "not a list of modes: " + text);
                Equal(text, File.ReadAllText(Store.PathOf("modes.json")), "and it is not touched");
            }
            File.WriteAllText(Store.PathOf("modes.json"), "{ \"Modes\": [], \"Monitors\": [] }");
            Equal(0, Config.Load().Modes.Count, "no modes is valid");
        });

        Test("both files", () =>
        {
            File.WriteAllText(Store.PathOf("modos.json"), OldFile);
            File.WriteAllText(Store.PathOf("modes.json"), "{ \"Modes\": [ { \"Name\": \"New\" } ] }");
            var c = Config.Load();
            Equal("New", c.Modes.Single().Name, "the new file wins");
            Equal(true, c.AskToKeep, "asks unless told not to");
        });

        Test("broken file", () =>
        {
            File.WriteAllText(Store.PathOf("modes.json"), "{ nope");
            bool threw = false;
            try { Config.Load(); } catch { threw = true; }
            Equal(true, threw, "a broken file is an error, not an empty list");
        });

        Test("first modes", () =>
        {
            var big = Mon("AAA0001", true, 0, 0, 1920, 1080, "3840x2160@144", "1920x1080@60");
            var side = Mon("BBB0002", false, -1920, 0, 1920, 1080, "1920x1080@60");
            var off = new Monitor { Id = "off", Active = false };
            var c = Config.Defaults(new List<Monitor> { big, side }, new List<Monitor> { big, side, off });
            Equal("Current,Main only", string.Join(",", c.Modes.Select(m => m.Name)), "names");
            Equal("Main,Left", string.Join(",", c.Modes[0].Screens.Select(p => p.Position)), "current setup");
            Equal("3840 2160 144", c.Modes[1].Screens[0].Width + " " + c.Modes[1].Screens[0].Height + " " + c.Modes[1].Screens[0].Hz, "main only at its highest");
            Equal(3, c.Monitors.Count, "also remembers the disabled one");
            Equal(1, Config.Defaults(new List<Monitor> { big }, new List<Monitor> { big }).Modes.Count, "one screen, one mode");
            Equal(false, c.Remember(new List<Monitor> { big, side, off }), "nothing new to remember");
            var copy = c.Clone(); copy.Modes[0].Name = "x";
            Equal("Current", c.Modes[0].Name, "Clone is a copy");
        });

        Test("settings", () =>
        {
            Settings.Current = null;
            Equal("", Settings.Current.Accent, "defaults");
            Settings.Current.Accent = "#8b98ff"; Settings.Current.Background = "#41594c"; Settings.Current.Language = "es"; Settings.Current.Skip = "9.0.0";
            Settings.Current.Save();
            Settings.Current = null;
            Equal("#8b98ff #41594c es 9.0.0 True", Settings.Current.Accent + " " + Settings.Current.Background + " " + Settings.Current.Lang + " " + Settings.Current.Skip + " " + Settings.Current.Updates, "saved and read");
            var bad = new Settings { Language = "xx", Accent = "red", Background = "#123456", Latest = "?", Skip = null }.Clean();
            Equal("||||", bad.Language + "|" + bad.Accent + "|" + bad.Background + "|" + bad.Latest + "|" + bad.Skip, "not valid → default");
        });

        Test("versions", () =>
        {
            Equal(true, Updates.IsNewer("v1.10.0", "1.9.9"), "numbers, not text");
            Equal(false, Updates.IsNewer("1.1.0", "1.1.0"), "same");
            Equal(false, Updates.IsNewer("nightly", "1.1.0"), "not a version");
            Equal("2.0.1", Updates.VersionOf("{\"tag_name\":\"v2.0.1\",\"draft\":false,\"prerelease\":false}"), "answer of GitHub");
            Equal("", Updates.VersionOf("{\"tag_name\":\"v2.0.1\",\"prerelease\":true}"), "a trial version does not count");
            var now = new DateTime(2026, 1, 2);
            Equal(true, Updates.IsDue(default(DateTime), now), "first time");
            Equal(false, Updates.IsDue(now.AddHours(-23), now), "once a day");
            Equal(true, Updates.IsDue(now.AddDays(3), now), "clock moved back");
            var s = new Settings { Latest = "99.0.0" };
            Equal("99.0.0", Updates.Found(s), "found");
            s.Skip = "99.0.0"; Equal(null, Updates.Found(s), "skipped");
            s.Skip = ""; s.Updates = false; Equal(null, Updates.Found(s), "turned off");
        });

        Test("colors", () =>
        {
            foreach (var c in Palette.Accents) Equal(true, Palette.Contrast(Palette.Readable(c.Value, "#181a1f"), "#181a1f") >= 4.5, c.Key + " stands out");
            Equal("#ffffff", Palette.On("#305c96"), "text on a dark color");
            Equal("#14161a", Palette.On("#f1bd4e"), "text on a light color");
            // The same value as core.js of the sibling apps gives.
            Equal("#1d2731", Palette.Tint("#1d1f20", "#4a5560", 0.03), "tint of a dark grey");
            Equal("#b6a7a0", Palette.Tint("#969ba8", "#61524a", 0.05), "tint of a light grey");
            Equal("#7a84a1", Palette.Readable("#203060", "#181a1f"), "readable");
        });

        Test("texts", () =>
        {
            foreach (var t in T.All)
            {
                Equal(true, t.Value.All(x => !string.IsNullOrEmpty(x)), t.Key + " in both languages");
                Func<string, string> holes = x => string.Join("", Regex.Matches(x, @"\{\d\}").Cast<Match>().Select(m => m.Value).Distinct().OrderBy(m => m));
                Equal(holes(t.Value[0]), holes(t.Value[1]), t.Key + " has the same gaps");
            }
            foreach (var p in Position.All) Equal(true, T.All.ContainsKey("pos." + p), "text of " + p);
            Equal("Modo Doble aplicado.", T.In("es", "applied", "Doble"), "Spanish");
        });

        Console.WriteLine(passed + " checks passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
