using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

// Main window: one button per mode.
class MainForm : BorderlessForm
{
    Config cfg;
    Label status;
    Button edit, gear;
    readonly List<Button> buttons = new List<Button>();
    readonly ToolTip tips = new ToolTip();
    bool busy;

    // `sample` and `sampleStatus` show invented modes without reading the monitors: images of the README and tests.
    public MainForm(Config sample = null, string sampleStatus = "")
    {
        Text = "MonitorSwitch";
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        FormClosed += (s, e) => tips.Dispose();
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        cfg = sample ?? new Config();
        cfg.Normalize();
        Build(sampleStatus);
        if (sample != null) return;

        // The window shows up at once; the monitors are found later, without blocking it.
        SetBusy(true);
        SetStatus(T.Get("detecting"));
        Shown += (s, e) => InBackground(LoadOrCreate, loaded =>
        {
            cfg = loaded;
            busy = false;
            Build(Now());
            CenterToScreen();
            InBackground(() => { Updates.CheckDaily(Settings.Current); return ""; }, x => { if (!busy) Build(status.Text); }, ex => Program.Log(ex));
        }, ex =>
        {
            Program.Log(ex);
            SetStatus("✗ " + T.Get("startFailed") + "\n" + ex.Message + "\n\n" + T.Get("savedIn", Program.LogPath));
        });
    }

    static Config LoadOrCreate()
    {
        Config c = null;
        try { c = Config.Load(); }
        catch (Exception ex)
        {
            string file = Store.PathOf(File.Exists(Store.PathOf(Config.FileName)) ? Config.FileName : OldConfig.FileName);
            Program.Log(ex);
            MessageBox.Show(T.Get("cannotRead", ex.Message, Path.GetFileName(file) + ".broken"), "MonitorSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            try { File.Copy(file, file + ".broken", true); } catch { }
        }
        if (c == null)
        {
            // First time: the monitors are only read, nothing changes on the screen.
            c = Config.Defaults(Display.Attached(), Display.All());
            TrySave(c);
        }
        else if (c.Remember(Display.All())) TrySave(c);
        return c;
    }

    static void TrySave(Config c)
    {
        try { c.Save(); }
        catch (Exception ex) { MessageBox.Show(T.Get("cannotSave", Store.PathOf(Config.FileName), ex.Message), "MonitorSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    // Draws the whole window. It runs again when the modes, the language, a color or the notice change.
    void Build(string statusText)
    {
        SuspendLayout();
        ClearControls();
        buttons.Clear();
        BackColor = Theme.Bg;
        int width = S(380), x = S(20), y = S(16);

        AddLabel(T.Get("pick"), x, y, 15, Theme.Fg, true).MouseDown += Drag;

        // Top bar, from the right corner: close, minimize, Settings and Edit.
        var close = TitleButton("✕", T.Get("base.close"), x + width - S(34), y + S(4), Theme.CloseHover, (s, e) => Close());
        var min = TitleButton("—", T.Get("minimize"), close.Left - S(34), y + S(4), Theme.CardHover, (s, e) => WindowState = FormWindowState.Minimized);
        gear = Theme.FlatButton("", k);
        gear.AccessibleName = T.Get("base.settings");
        tips.SetToolTip(gear, T.Get("base.settings"));
        gear.Size = new Size(S(30), S(30));
        gear.Location = new Point(min.Left - S(6) - gear.Width, y + S(4));
        gear.Paint += Theme.PaintSliders;
        gear.Click += (s, e) => Later(() => { using (var f = new SettingsForm(cfg, OnSettings)) f.ShowDialog(this); });
        Controls.Add(gear);
        edit = Theme.FlatButton(T.Get("edit"), k);
        edit.Font = Theme.Font(9.5f);
        Theme.Fit(edit, k, 66);
        edit.Location = new Point(gear.Left - S(6) - edit.Width, y + S(4));
        edit.Click += (s, e) => Later(OpenEditor);
        Controls.Add(edit);
        y += S(50);

        string found = Updates.Found(Settings.Current);
        if (found != null)
        {
            var update = Theme.MainButton(T.Get("base.foundShort", found), k);
            update.Font = Theme.Font(9.5f, true);
            update.Location = new Point(x, y); update.Width = width;
            update.Click += (s, e) => Later(() => { using (var f = new UpdateForm(found)) f.ShowDialog(this); Build(status.Text); });
            Controls.Add(update);
            y += S(40);
        }

        if (cfg.Modes.Count == 0 && !busy) y = AddLabel(T.Get("noModes"), x, y, 10, Theme.Dim, false, width).Bottom + S(12);
        foreach (var mode in cfg.Modes)
        {
            AddButton(mode, x, y, width);
            y += S(64);
        }

        status = AddLabel("", x, y + S(6), 8.5f, Theme.Dim);
        status.MaximumSize = new Size(width, 0);
        status.MouseDown += Drag;
        SetBusy(busy);
        ResumeLayout();
        SetStatus(statusText);
    }

    // Once the click is over: Build() frees the button that was clicked.
    void Later(Action open) { BeginInvoke(open); }

    // Something changed in Settings: save what belongs to the modes, and draw again with the new language and colors.
    void OnSettings()
    {
        TrySave(cfg);
        Build(cfg.Modes.Count > 0 ? Now() : "");
    }

    void SetStatus(string text)
    {
        status.Text = text;
        ClientSize = new Size(S(420), status.Bottom + S(16));
        Invalidate();
    }

    void AddButton(Mode mode, int x, int y, int width)
    {
        Color color = Theme.Parse(mode.Color);
        var b = Theme.FlatButton("", k);
        b.AccessibleName = mode.Name;
        b.Location = new Point(x, y);
        b.Size = new Size(width, S(54));
        b.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var br = new SolidBrush(b.Enabled ? color : Theme.Dim))
                g.FillRectangle(br, 0, 0, S(5), b.Height);
            using (var f = Theme.Font(13, true))
            using (var c = new SolidBrush(b.Enabled ? Theme.Fg : Theme.Dim))
            {
                var sz = g.MeasureString(mode.Name, f);
                g.DrawString(mode.Name, f, c, S(18), (b.Height - sz.Height) / 2);
            }
        };
        b.Click += (s, e) => Run(mode);
        buttons.Add(b);
        Controls.Add(b);
    }

    void SetBusy(bool on)
    {
        busy = on;
        foreach (var b in buttons) { b.Enabled = !on; b.Invalidate(); }
        edit.Enabled = gear.Enabled = !on;
    }

    void Run(Mode mode)
    {
        if (busy) return;
        SetBusy(true);
        Action<string> log = msg => BeginInvoke((Action)(() => SetStatus(msg)));
        var current = cfg;
        InBackground(() =>
        {
            var before = Display.TakeSnapshot();
            Display.Apply(mode, current, log);
            Thread.Sleep(1000);
            return before;
        }, before =>
        {
            string done = "✓ " + T.Get("applied", mode.Name);
            if (!current.AskToKeep) { Done(done); return; }
            bool keep, dontAskAgain;
            using (var dlg = new ConfirmForm(15))
            {
                dlg.Icon = Icon;
                keep = dlg.ShowDialog() == DialogResult.OK;
                dontAskAgain = dlg.DontAskAgain;
            }
            if (dontAskAgain) { current.AskToKeep = false; TrySave(current); }
            if (keep) { Done(done); return; }
            SetStatus(T.Get("undoing"));
            InBackground(() => { Display.Restore(before); Thread.Sleep(800); return before; }, b => Done("↺ " + T.Get("undone")), Failed);
        }, Failed);
    }

    // work() runs in another thread; then() or failed(), in the one of the window.
    void InBackground<TResult>(Func<TResult> work, Action<TResult> then, Action<Exception> failed)
    {
        var t = new Thread(() =>
        {
            TResult result = default(TResult); Exception error = null;
            try { result = work(); }
            catch (Exception ex) { error = ex; }
            try { BeginInvoke((Action)(() => { if (error != null) failed(error); else then(result); })); }
            catch (InvalidOperationException) { }   // the window was closed meanwhile
        });
        t.IsBackground = true;
        t.Start();
    }

    void Failed(Exception ex) { Finish("✗ " + ex.Message); }
    void Done(string text) { Finish(text + "\n" + Summary()); }
    void Finish(string text)
    {
        SetStatus(text);
        SetBusy(false);
        CenterToScreen();
    }

    void OpenEditor()
    {
        var live = Display.Attached();
        if (cfg.Remember(Display.All())) TrySave(cfg);
        using (var ed = new EditorForm(cfg.Clone(), live))
        {
            ed.Icon = Icon;
            if (ed.ShowDialog(this) != DialogResult.OK) return;
            cfg = ed.Result;
            TrySave(cfg);
            Build(Now());
            CenterToScreen();
        }
    }

    string Now() { return T.Get("now") + "\n" + Summary(); }

    string Summary()
    {
        try
        {
            return string.Join("\n", Display.Attached().Select(m =>
            {
                var info = cfg.FindInfo(m.Id);
                string n = info != null ? info.Name : m.DefaultName();
                return string.Format("{0}: {1}×{2} · {3} Hz{4}", n, m.W, m.H, m.Hz, m.Primary ? " · " + T.Get("isMain") : "");
            }));
        }
        catch { return ""; }
    }
}

// "Keep this setup?" with a countdown. Without an answer it is undone, as Windows does.
class ConfirmForm : BorderlessForm
{
    public bool DontAskAgain { get { return dontAsk.Checked; } }
    readonly CheckBox dontAsk;
    readonly Label countdown;
    readonly System.Windows.Forms.Timer timer;
    int left;

    public ConfirmForm(int seconds)
    {
        Text = "MonitorSwitch";
        StartPosition = FormStartPosition.CenterScreen;   // on the new main monitor
        TopMost = true;
        ShowInTaskbar = false;
        left = seconds;
        ClientSize = new Size(S(380), S(170));

        AddLabel(T.Get("keepIt"), S(20), S(18), 13, Theme.Fg, true).MouseDown += Drag;
        countdown = AddLabel(T.Get("undoIn", left), S(20), S(52), 10, Theme.Dim);
        dontAsk = new CheckBox { Text = T.Get("dontAsk"), AutoSize = true, ForeColor = Theme.Dim, Location = new Point(S(20), S(84)), Font = Theme.Font(9) };
        Controls.Add(dontAsk);

        var keep = Theme.MainButton(T.Get("keep"), k);
        keep.Width = S(110); keep.Location = new Point(ClientSize.Width - S(20) - S(110), ClientSize.Height - S(48));
        keep.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
        Controls.Add(keep);

        var undo = Theme.FlatButton(T.Get("undo"), k);
        undo.Width = S(110); undo.Location = new Point(keep.Left - S(8) - S(110), keep.Top);
        undo.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.Add(undo);
        AcceptButton = keep;
        CancelButton = undo;

        timer = new System.Windows.Forms.Timer { Interval = 1000 };
        timer.Tick += (s, e) =>
        {
            left--;
            if (left <= 0) { timer.Stop(); DialogResult = DialogResult.Cancel; Close(); return; }
            countdown.Text = T.Get("undoIn", left);
        };
        Shown += (s, e) => { Activate(); timer.Start(); };
        FormClosed += (s, e) => timer.Dispose();
    }
}
