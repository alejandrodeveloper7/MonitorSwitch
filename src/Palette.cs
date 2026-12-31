using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// Color rules of the common base, the same as core.js in the sibling apps. Pure: "#rrggbb" in, "#rrggbb" out.
public static class Palette
{
    static KeyValuePair<string, string> P(string name, string hex) { return new KeyValuePair<string, string>(name, hex); }
    public static readonly KeyValuePair<string, string>[] Accents = { P("indigo", "#8b98ff"), P("blue", "#5fb0ff"), P("teal", "#45cdb9"), P("green", "#79d488"),
        P("amber", "#f1bd4e"), P("orange", "#ff9c66"), P("rose", "#ff86ac"), P("violet", "#bd94ff") };
    // Backgrounds: only the hue and how strong it is are used, see Tint.
    public static readonly KeyValuePair<string, string>[] Backs = { P("graphite", "#555555"), P("slate", "#4a5560"), P("blue", "#3f5578"),
        P("forest", "#41594c"), P("plum", "#5d4a63"), P("coffee", "#61524a") };

    public static bool IsColor(string v)
    {
        int n;
        return v != null && v.Length == 7 && v[0] == '#' && v.Skip(1).All(Uri.IsHexDigit) && int.TryParse(v.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n);
    }

    static double[] Rgb(string hex) { return new[] { 1, 3, 5 }.Select(i => (double)System.Convert.ToInt32(hex.Substring(i, 2), 16)).ToArray(); }
    static string Hex(double[] c) { return "#" + string.Concat(c.Select(v => ((int)Math.Floor(v + 0.5)).ToString("x2"))); }
    static double[] Linear(string hex) { return Rgb(hex).Select(v => { double x = v / 255; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }).ToArray(); }
    static double Cbrt(double x) { return x < 0 ? -Math.Pow(-x, 1 / 3.0) : Math.Pow(x, 1 / 3.0); }

    static double Light(string hex) { var c = Linear(hex); return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]; }
    public static double Contrast(string a, string b)
    {
        double x = Light(a), y = Light(b);
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    // The color, lightened until it stands out on the dark background `back`.
    public static string Readable(string hex, string back)
    {
        var c = Rgb(hex);
        while (Contrast(Hex(c), back) < 4.5) c = c.Select(v => Math.Min(255, v + (255 - v) * 0.08 + 0.5)).ToArray();
        return Hex(c);
    }

    // Color of the text on top of `hex`.
    public static string On(string hex) { return Contrast(hex, "#14161a") >= Contrast(hex, "#ffffff") ? "#14161a" : "#ffffff"; }

    // OKLab: equal steps of its first value look like equal steps of light.
    static double[] ToLab(string hex)
    {
        var c = Linear(hex);
        double l = Cbrt(0.4122214708 * c[0] + 0.5363325363 * c[1] + 0.0514459284 * c[2]), m = Cbrt(0.2119034982 * c[0] + 0.6806995451 * c[1] + 0.1073969566 * c[2]),
               s = Cbrt(0.0883024619 * c[0] + 0.2817188376 * c[1] + 0.6299787005 * c[2]);
        return new[] { 0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s, 1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s, 0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s };
    }
    static string FromLab(double L, double a, double b)
    {
        double l = Math.Pow(L + 0.3963377774 * a + 0.2158037573 * b, 3), m = Math.Pow(L - 0.1055613458 * a - 0.0638541728 * b, 3), s = Math.Pow(L - 0.0894841775 * a - 1.291485548 * b, 3);
        return Hex(new[] { 4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s, -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s, -0.0041960863 * l - 0.7034186147 * m + 1.707614701 * s }
            .Select(x => 255 * Math.Min(1, Math.Max(0, x <= 0.0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - 0.055))).ToArray());
    }

    // A grey of the app with the hue of the background `back`, and `lift` lighter so that the hue is seen.
    public static string Tint(string grey, string back, double lift)
    {
        var k = ToLab(back);
        double L = Math.Min(0.97, ToLab(grey)[0] + lift), strong = Math.Sqrt(k[1] * k[1] + k[2] * k[2]);
        double f = Math.Min(1, (L > 0.6 ? 0.02 : 0.045) / (strong > 0 ? strong : 1));
        return FromLab(L, k[1] * f, k[2] * f);
    }
}
