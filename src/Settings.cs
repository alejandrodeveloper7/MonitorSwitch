using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// What the person chose in Settings: settings.json. Same rules as the common base of the sibling apps (D-017).
public class Settings
{
    public const string FileName = "settings.json";

    public string Language = "";      // "en", "es" or "" for the language of Windows
    public string Accent = "";        // "#rrggbb" or "" for the original color
    public string Background = "";    // one of Palette.Backs or "" for the original color
    public bool Updates = true;       // look for new versions
    public DateTime LastCheck;        // UTC
    public string Latest = "";        // newest version seen
    public string Skip = "";          // version the person does not want to hear about

    static Settings current;
    public static Settings Current
    {
        get { return current ?? (current = Load()); }
        set { current = value; }      // tests
    }

    static Settings Load()
    {
        Settings s = null;
        try { s = Store.Read<Settings>(FileName); } catch (Exception ex) { Program.Log(ex); }
        return (s ?? new Settings()).Clean();
    }

    // Anything that is not valid goes back to its default.
    public Settings Clean()
    {
        if (!T.Languages.ContainsKey(Language ?? "")) Language = "";
        if (!Palette.IsColor(Accent)) Accent = "";
        if (!Palette.Backs.Any(b => b.Value == Background)) Background = "";
        if (global::Updates.Parse(Latest) == null) Latest = "";
        if (global::Updates.Parse(Skip) == null) Skip = "";
        return this;
    }

    // Losing a setting is not worth stopping the person: a failure only goes to the log.
    public void Save()
    {
        try { Store.Write(FileName, this); } catch (Exception ex) { Program.Log(ex); }
    }

    public string Lang
    {
        get { return Language != "" ? Language : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es" ? "es" : "en"; }
    }
}
