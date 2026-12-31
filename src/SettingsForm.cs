using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

// Settings: first the ones of this app and then the common base of the sibling apps. Every change applies at once.
class SettingsForm : DialogForm
{
    readonly Config cfg;
    readonly Action changed;      // the main window draws itself again
    readonly ToolTip tips = new ToolTip();
    int y;

    public SettingsForm(Config cfg, Action changed)
    {
        this.cfg = cfg; this.changed = changed;
        FormClosed += (s, e) => tips.Dispose();
        Build();
    }

    int Inner { get { return S(428); } }

    void Build()
    {
        SuspendLayout();
        ClearControls();
        BackColor = Theme.Bg;
        Text = T.Get("base.settings");
        var set = Settings.Current;
        y = S(16);

        Check(T.Get("askToKeep"), cfg.AskToKeep, on => { cfg.AskToKeep = on; changed(); });
        Hint(T.Get("askToKeepHint"));

        Line();
        Title(T.Get("base.language"));
        var lang = Theme.Combo(k, 200);
        lang.AccessibleName = T.Get("base.language");
        lang.Items.AddRange(T.Languages.Values.ToArray());
        lang.SelectedItem = T.Languages[set.Lang];
        lang.SelectedIndexChanged += (s, e) => Use(() => set.Language = T.Languages.First(l => l.Value == (string)lang.SelectedItem).Key);
        Put(lang, 4);

        Line();
        Title(T.Get("base.back"));
        Swatches(Palette.Backs, set.Background, true, hex => set.Background = hex);
        Title(T.Get("base.color"));
        Swatches(Palette.Accents, set.Accent, false, hex => set.Accent = hex);
        Hint(T.Get("base.colorHint"));

        Line();
        Check(T.Get("base.updates"), set.Updates, on => { set.Updates = on; set.Save(); changed(); });
        Hint(T.Get("base.updatesHint"));
        var ask = Theme.FlatButton(T.Get("base.check"), k);
        Theme.Fit(ask, k, 110);
        var says = AddLabel("", S(16) + ask.Width + S(12), y + S(7), 9, Theme.Dim);
        ask.Click += (s, e) => CheckNow(ask, says);
        Put(ask, 4);

        Line();
        Title(T.Get("base.help"));
        Hint(T.Get("base.helpText"));
        Link(T.Get("base.report"), "/issues/new/choose");

        Line();
        Title("MonitorSwitch " + Updates.Version);
        Hint(T.Get("base.license"));
        Link(T.Get("base.seeLicense"), "/blob/main/LICENSE");

        // On a small screen it scrolls.
        int room = Screen.FromControl(this).WorkingArea.Height - S(60);
        AutoScroll = y + S(56) > room;
        ClientSize = new Size(S(460) + (AutoScroll ? SystemInformation.VerticalScrollBarWidth : 0), Math.Min(y + S(56), room));
        var close = Theme.MainButton(T.Get("base.close"), k);
        Theme.Fit(close, k, 110);
        close.Location = new Point(S(16) + Inner - close.Width, y + S(10));
        Controls.Add(CloseButton(close, DialogResult.OK));
        AcceptButton = CancelButton = close;
        ResumeLayout();
    }

    // A change that is seen everywhere: save it, and draw this window and the main one again.
    void Use(Action change)
    {
        change();
        Settings.Current.Save();
        Theme.Apply(Settings.Current);
        BeginInvoke((Action)(() => { Build(); changed(); }));
    }

    void Put(Control c, int after)
    {
        c.Location = new Point(S(16), y);
        Controls.Add(c);
        y += c.Height + S(after);
    }

    void Title(string text) { y = AddLabel(text, S(16), y, 9.5f, Theme.Fg, true, Inner).Bottom + S(4); }
    void Hint(string text) { y = AddLabel(text, S(16), y, 9, Theme.Dim, false, Inner).Bottom + S(6); }

    void Line()
    {
        y += S(8);
        Controls.Add(new Panel { BackColor = Theme.Line, Location = new Point(S(16), y), Size = new Size(Inner, 1) });
        y += S(12);
    }

    void Check(string text, bool on, Action<bool> set)
    {
        var c = new CheckBox { Text = text, AutoSize = true, Checked = on, ForeColor = Theme.Fg, Font = Theme.Font(9.5f, true), UseMnemonic = false };
        c.CheckedChanged += (s, e) => set(c.Checked);
        Put(c, 2);
    }

    void Link(string text, string path)
    {
        var b = Theme.FlatButton(text, k);
        Theme.Fit(b, k, 110);
        b.Click += (s, e) => { if (!Updates.Open(path)) b.Text = T.Get("base.openFailed"); };
        Put(b, 4);
    }

    // Row of round colors: the original one, the given ones and, for the accent, any other.
    void Swatches(KeyValuePair<string, string>[] all, string now, bool back, Action<string> set)
    {
        int x = S(13);
        Action<string, string, bool> add = (hex, name, selected) =>
        {
            var b = new Swatch(hex, name, selected, back, k) { Location = new Point(x, y) };
            tips.SetToolTip(b, name);
            b.Click += (s, e) =>
            {
                string pick = hex ?? Other(now);
                if (pick != null) Use(() => set(pick));
            };
            Controls.Add(b);
            x += b.Width + S(6);
        };
        add("", T.Get("base.default"), now == "");
        foreach (var c in all) add(c.Value, char.ToUpperInvariant(c.Key[0]) + c.Key.Substring(1), now == c.Value);
        if (!back) add(null, T.Get("base.custom"), now != "" && !all.Any(c => c.Value == now));
        y += S(32) + S(10);
    }

    string Other(string now)
    {
        using (var d = new ColorDialog { Color = Theme.Parse(now == "" ? "#8b98ff" : now), FullOpen = true })
            return d.ShowDialog(this) == DialogResult.OK ? Theme.Hex(d.Color) : null;
    }

    void CheckNow(Button ask, Label says)
    {
        ask.Enabled = false;
        says.Text = T.Get("base.checking");
        var t = new Thread(() =>
        {
            string text;
            try { string v = Updates.CheckNow(Settings.Current); text = v != null ? T.Get("base.found", v) : T.Get("base.upToDate"); }
            catch { text = T.Get("base.checkFailed"); }
            try { BeginInvoke((Action)(() => { says.Text = text; ask.Enabled = true; changed(); })); } catch (InvalidOperationException) { }   // closed meanwhile
        });
        t.IsBackground = true;
        t.Start();
    }
}

// What to do with a new version.
class UpdateForm : DialogForm
{
    public UpdateForm(string version)
    {
        Text = T.Get("base.found", version);
        int w = S(428), y = S(16);
        ClientSize = new Size(S(460), S(200));
        y = AddLabel(T.Get("base.keepTitle"), S(16), y, 10.5f, Theme.Fg, true, w).Bottom + S(8);
        y = AddLabel(T.Get("base.keep"), S(16), y, 9.5f, Theme.Fg, false, w).Bottom + S(10);
        y = AddLabel(T.Get("base.keepData"), S(16), y, 9, Theme.Dim, false, w).Bottom + S(18);

        var get = Theme.MainButton(T.Get("base.download"), k);
        var skip = Theme.FlatButton(T.Get("base.skip"), k);
        var later = Theme.FlatButton(T.Get("base.later"), k);
        foreach (var b in new[] { get, skip, later }) { b.Font = Theme.Font(9); Theme.Fit(b, k, 80); }
        get.Click += (s, e) => { if (Updates.Open("/releases/latest")) Close(); else get.Text = T.Get("base.openFailed"); };
        skip.Click += (s, e) => { Settings.Current.Skip = version; Settings.Current.Save(); Close(); };
        Foot(y, get, skip, CloseButton(later, DialogResult.Cancel));
        ClientSize = new Size(S(460), y + S(46));
        CancelButton = later;
    }
}
