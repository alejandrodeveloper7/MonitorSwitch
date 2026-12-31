using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

// Opens every window with invented monitors and saves a picture of each one: a test that they open, and the source of the
// README images. Compiled together with src/ into its own program. Use: Shots.exe <folder> [zoom]
static class Shots
{
    static string folder;

    static ScreenSetup On(string id, string position, int w, int h, int hz) { return new ScreenSetup { Monitor = id, Position = position, Width = w, Height = h, Hz = hz }; }

    static Config Sample()
    {
        bool es = Settings.Current.Lang == "es";
        const string big = @"\\?\DISPLAY#ABC4K01#1", left = @"\\?\DISPLAY#ABC2402#1", right = @"\\?\DISPLAY#ABC2403#1";
        var small = new List<string> { "1920x1080@75", "1920x1080@60" };
        var c = new Config
        {
            Monitors = new List<MonitorInfo>
            {
                new MonitorInfo { Id = big, Name = "Desk 27 3840×2160 (ABC4K01)", Modes = new List<string> { "3840x2160@144", "3840x2160@60", "2560x1440@60", "1920x1080@60" } },
                new MonitorInfo { Id = left, Name = "Side 24 1920×1080 (ABC2402)", Modes = small },
                new MonitorInfo { Id = right, Name = "Side 24 1920×1080 (ABC2403)", Modes = small },
            },
            Modes = new List<Mode>
            {
                new Mode { Name = es ? "Trabajo" : "Work", Color = "#58A6FF", Screens = new List<ScreenSetup> { On(big, Position.Main, 2560, 1440, 60), On(left, Position.Left, 1920, 1080, 60), On(right, Position.Right, 1920, 1080, 60) } },
                new Mode { Name = es ? "Juegos" : "Gaming", Color = "#E66E5A", Screens = new List<ScreenSetup> { On(big, Position.Main, 3840, 2160, 144) } },
                new Mode { Name = es ? "Dos pantallas" : "Two screens", Color = "#78C88C", Screens = new List<ScreenSetup> { On(big, Position.Main, 2560, 1440, 60), On(left, Position.Left, 1920, 1080, 60) } },
            }
        };
        return c;
    }

    static void Shot(string name, Func<Form> make, Action<Form> before = null)
    {
        using (var f = make())
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(0, 0);
            f.TopMost = true;
            f.Show();
            if (before != null) before(f);
            for (int i = 0; i < 10; i++) { Application.DoEvents(); Thread.Sleep(30); }
            // Only what the app draws: the frame of Windows changes with each system.
            var origin = f.PointToScreen(Point.Empty);
            using (var client = new Bitmap(f.ClientSize.Width, f.ClientSize.Height))
            {
                using (var g = Graphics.FromImage(client)) g.CopyFromScreen(origin, Point.Empty, client.Size);
                client.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
                Console.WriteLine(name + " " + client.Width + "x" + client.Height);
            }
            f.Close();
        }
    }

    // The real app with the real monitors of this PC, only read: first start, Settings open and a change of language and color.
    // Dialogs block, so each step runs from a timer when its condition is met.
    // A monitor that appears with the editor open gets its row, and what was chosen stays.
    static void NewMonitor()
    {
        Look("en", "", "");
        var c = Sample();
        var all = c.Monitors.Select(i => new Monitor { Id = i.Id, Modes = i.Modes }).ToList();
        c.Monitors.RemoveAt(2);
        using (var f = new EditorForm(c, all.Take(2).ToList()))
        {
            Func<int> rows = () => Combos(f).Count() / 3;
            var first = Combos(f).First();
            f.UpdateMonitors(all.Take(2).ToList(), all.Take(2).ToList());
            if (rows() != 2 || Combos(f).First() != first) throw new Exception("The rows changed without a new monitor");
            Combos(f).Skip(1).First().SelectedIndex = 1;
            f.UpdateMonitors(all.Take(2).ToList(), all);
            if (rows() != 3) throw new Exception("The new monitor has no row");
            if (Combos(f).Skip(1).First().SelectedIndex != 1) throw new Exception("The resolution chosen was lost");
        }
        Console.WriteLine("A new monitor appears in the open editor");
    }

    static IEnumerable<ComboBox> Combos(Control c) { return c.Controls.Cast<Control>().SelectMany(x => x is ComboBox ? new[] { (ComboBox)x } : Combos(x)); }

    static void Smoke()
    {
        Look("en", "", "");
        Settings.Current.Updates = false;
        var main = new MainForm();
        Func<Control, string, Button> find = (f, name) => f.Controls.OfType<Button>().FirstOrDefault(b => b.AccessibleName == name || b.Text == name);
        Func<SettingsForm> open = () => Application.OpenForms.OfType<SettingsForm>().FirstOrDefault();
        var steps = new[]
        {
            Tuple.Create<Func<bool>, Action>(() => File.Exists(Store.PathOf(Config.FileName)) && find(main, "Main only") != null, () => find(main, "Settings").PerformClick()),
            Tuple.Create<Func<bool>, Action>(() => open() != null, () => open().Controls.OfType<ComboBox>().First().SelectedItem = "Español"),
            Tuple.Create<Func<bool>, Action>(() => open().Text == "Ajustes" && find(main, "Editar") != null, () => find(open(), "Forest").PerformClick()),
            Tuple.Create<Func<bool>, Action>(() => Settings.Current.Background == "#41594c" && main.BackColor == Theme.Bg && find(open(), "Forest") != null, () => find(open(), "Cerrar").PerformClick()),
            Tuple.Create<Func<bool>, Action>(() => open() == null, () => find(main, "Editar").PerformClick()),
            Tuple.Create<Func<bool>, Action>(() => Application.OpenForms.OfType<EditorForm>().Any(), () => find(Application.OpenForms.OfType<EditorForm>().First(), "Guardar").PerformClick()),
            Tuple.Create<Func<bool>, Action>(() => !Application.OpenForms.OfType<EditorForm>().Any(), () => main.Close()),
        };
        int step = 0, waited = 0;
        var timer = new System.Windows.Forms.Timer { Interval = 100 };
        timer.Tick += (s, e) =>
        {
            if (step == steps.Length) return;
            if (steps[step].Item1()) { waited = 0; steps[step++].Item2(); }
            else if (++waited > 200) { Console.WriteLine("FAIL: step " + (step + 1) + " never happened"); Environment.Exit(1); }
        };
        timer.Start();
        Application.Run(main);
        if (step != steps.Length) throw new Exception("The app closed at step " + (step + 1));
        Console.WriteLine("The app starts, and Settings and the editor work");
    }

    static void Look(string lang, string accent, string back)
    {
        Settings.Current = new Settings { Language = lang, Accent = accent, Background = back };
        Theme.Apply(Settings.Current);
    }

    static string Status()
    {
        return "✓ " + T.Get("applied", Sample().Modes[1].Name) + "\nDesk 27 3840×2160 (ABC4K01): 3840×2160 · 144 Hz · " + T.Get("isMain");
    }

    // The editor with the second mode chosen.
    static Form Editor()
    {
        var c = Sample();
        var f = new EditorForm(c, new List<Monitor> { new Monitor { Id = c.Monitors[0].Id, W = 3840, H = 2160, Hz = 144, Primary = true } });
        f.Controls.OfType<ListBox>().First().SelectedIndex = 1;
        return f;
    }

    [STAThread]
    static int Main(string[] args)
    {
        folder = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(folder);
        Store.Dir = Path.Combine(Path.GetTempPath(), "monitorswitch-shots");
        if (Directory.Exists(Store.Dir)) Directory.Delete(Store.Dir, true);
        Directory.CreateDirectory(Store.Dir);
        try { Native.SetProcessDPIAware(); } catch { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length > 1) Theme.Zoom = float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture);

        foreach (string lang in new[] { "en", "es" })
        {
            Look(lang, "", "");
            Shot("main-" + lang, () => new MainForm(Sample(), Status()));
            Shot("editor-" + lang, Editor);
            Shot("settings-" + lang, () => new SettingsForm(Sample(), () => { }));
            Shot("confirm-" + lang, () => new ConfirmForm(15));
            Shot("update-" + lang, () => new UpdateForm("9.9.9"));
        }
        Look("es", "", "");
        Shot("editor-empty", () => new EditorForm(new Config { Monitors = new List<MonitorInfo>(), Modes = new List<Mode>() }, new List<Monitor>()));
        Look("en", "#f1bd4e", "#41594c");
        Settings.Current.Latest = "9.9.9";
        Shot("main-colors", () => new MainForm(Sample(), Status()));
        Shot("editor-colors", Editor);
        Shot("settings-colors", () => new SettingsForm(Sample(), () => { }));
        NewMonitor();
        if (Environment.OSVersion.Platform == PlatformID.Win32NT) Smoke();
        return 0;
    }
}
