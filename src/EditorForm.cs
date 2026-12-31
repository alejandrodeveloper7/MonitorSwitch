using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// Editor of the modes. It works on a copy: nothing changes until Save.
class EditorForm : DialogForm
{
    public Config Result { get { return cfg; } }
    Config cfg;
    List<Monitor> live;

    ListBox list;
    TextBox nameBox;
    Button colorBtn;
    Panel rowsPanel;
    Panel detail;
    Label empty;                  // instead of `detail` while there is no mode
    readonly ToolTip tips = new ToolTip();
    bool loading;
    // Windows sends several messages for one change: the monitors are read once, when they stop coming.
    readonly System.Windows.Forms.Timer settle = new System.Windows.Forms.Timer { Interval = 800 };

    public EditorForm(Config c, List<Monitor> liveMonitors)
    {
        cfg = c; live = liveMonitors;
        Text = T.Get("editModes");
        ClientSize = new Size(S(760), S(480));

        // Left column: list of modes
        list = new ListBox
        {
            Location = new Point(S(16), S(16)), Size = new Size(S(200), S(300)),
            BackColor = Theme.Card, ForeColor = Theme.Fg, BorderStyle = BorderStyle.None,
            Font = Theme.Font(11), IntegralHeight = false, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = S(28)
        };
        list.DrawItem += DrawItem;
        list.SelectedIndexChanged += (s, e) => ShowSelected();
        Controls.Add(list);

        int bx = S(16), by = S(324), bw = S(98), gap = S(4);
        AddSmall(T.Get("add"), bx, by, bw, AddMode);
        AddSmall(T.Get("delete"), bx + bw + gap, by, bw, DeleteMode);
        AddSmall(T.Get("up"), bx, by + S(34), bw, () => MoveMode(-1));
        AddSmall(T.Get("down"), bx + bw + gap, by + S(34), bw, () => MoveMode(1));
        AddSmall(T.Get("copyNow"), bx, by + S(68), bw * 2 + gap, CopyCurrent);

        // Right column: the chosen mode
        detail = new Panel { Location = new Point(S(236), S(16)), Size = new Size(S(508), S(360)) };
        Controls.Add(detail);
        empty = AddLabel(T.Get("noModeYet"), S(236), S(20), 10, Theme.Dim, false, S(500));

        detail.Controls.Add(new Label { Text = T.Get("name"), ForeColor = Theme.Dim, AutoSize = true, Location = new Point(0, S(4)) });
        nameBox = new TextBox
        {
            Location = new Point(S(70), 0), Width = S(250), BackColor = Theme.Input, ForeColor = Theme.Fg,
            BorderStyle = BorderStyle.FixedSingle, Font = Theme.Font(10.5f)
        };
        nameBox.TextChanged += (s, e) =>
        {
            if (loading || Current == null) return;
            Current.Name = nameBox.Text;
            int i = list.SelectedIndex;
            loading = true; list.Items[i] = DisplayName(Current); loading = false;
        };
        detail.Controls.Add(nameBox);

        colorBtn = Theme.FlatButton("■  " + T.Get("color"), k);
        colorBtn.Location = new Point(S(336), 0); colorBtn.Width = S(100);
        colorBtn.Click += (s, e) => PickColor();
        detail.Controls.Add(colorBtn);

        string[] heads = { T.Get("monitor"), T.Get("position"), T.Get("resolution"), "Hz" };
        int[] headX = { 0, 180, 290, 408 };
        for (int i = 0; i < heads.Length; i++)
            detail.Controls.Add(new Label
            {
                Text = heads[i], ForeColor = Theme.Dim, AutoSize = true,
                Location = new Point(S(headX[i]), S(48)), Font = Theme.Font(8.5f)
            });
        rowsPanel = new Panel { Location = new Point(0, S(70)), Size = new Size(S(508), S(220)), AutoScroll = true };
        detail.Controls.Add(rowsPanel);

        detail.Controls.Add(new Label
        {
            Text = T.Get("rowsHelp"),
            ForeColor = Theme.Dim, AutoSize = true, MaximumSize = new Size(S(508), 0),
            Location = new Point(0, S(300)), Font = Theme.Font(8.5f)
        });

        // Bottom right: diagnostics, cancel and save.
        var save = Theme.MainButton(T.Get("save"), k);
        save.Width = S(110);
        save.Click += (s, e) => TrySave();
        var cancel = Theme.FlatButton(T.Get("cancel"), k);
        cancel.Width = S(110);
        var diag = Theme.FlatButton(T.Get("diagnostics"), k);
        Theme.Fit(diag, k, 150);
        tips.SetToolTip(diag, T.Get("diagnosticsTip"));
        diag.Click += (s, e) => CopyDiagnostics();
        Foot(ClientSize.Height - S(46), save, CloseButton(cancel, DialogResult.Cancel), diag);
        CancelButton = cancel;
        settle.Tick += (s, e) => { settle.Stop(); UpdateMonitors(Display.Attached(), Display.All()); };
        FormClosed += (s, e) => { settle.Dispose(); tips.Dispose(); };

        foreach (var m in cfg.Modes) list.Items.Add(DisplayName(m));
        if (list.Items.Count > 0) list.SelectedIndex = 0; else ShowSelected();
    }

    // A monitor plugged in, or awake, while the editor is open.
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if ((m.Msg == 0x007E || m.Msg == 0x0219) && !IsDisposed) { settle.Stop(); settle.Start(); }   // WM_DISPLAYCHANGE, WM_DEVICECHANGE
    }

    // Draws the rows again only when something changed: a list that is open would close.
    public void UpdateMonitors(List<Monitor> attached, List<Monitor> all)
    {
        Func<List<Monitor>, string> ids = l => string.Join("|", l.Select(m => m.Id).OrderBy(x => x));
        bool changed = cfg.Remember(all) | ids(attached) != ids(live);
        live = attached;
        if (changed) BuildRows(Current);
    }

    void DrawItem(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        bool on = (e.State & DrawItemState.Selected) != 0;
        using (var br = new SolidBrush(on ? Theme.Accent : Theme.Card)) e.Graphics.FillRectangle(br, e.Bounds);
        var text = new Rectangle(e.Bounds.X + S(8), e.Bounds.Y, e.Bounds.Width - S(8), e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, (string)list.Items[e.Index], list.Font, text, on ? Theme.OnAccent : Theme.Fg,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    void CopyDiagnostics()
    {
        try
        {
            Clipboard.SetText(Display.Diagnostics());
            MessageBox.Show(this, T.Get("diagnosticsDone"), "MonitorSwitch", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "MonitorSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    static string DisplayName(Mode m) { return string.IsNullOrEmpty(m.Name) ? T.Get("unnamed") : m.Name; }

    Mode Current { get { return list.SelectedIndex >= 0 && list.SelectedIndex < cfg.Modes.Count ? cfg.Modes[list.SelectedIndex] : null; } }

    void AddSmall(string text, int x, int y, int w, Action a)
    {
        var b = Theme.FlatButton(text, k);
        b.Location = new Point(x, y); b.Width = w;
        b.Font = Theme.Font(9);
        b.Click += (s, e) => a();
        Controls.Add(b);
    }

    string NextColor() { return Config.Colors[cfg.Modes.Count % Config.Colors.Length]; }

    void AddMode()
    {
        var mode = new Mode { Name = T.Get("newMode"), Color = NextColor(), Screens = new List<ScreenSetup>() };
        var main = live.Count > 0 ? Display.PickMain(live) : null;
        if (main != null)
            mode.Screens.Add(new ScreenSetup { Monitor = main.Id, Position = Position.Main, Width = main.W, Height = main.H, Hz = main.Hz });
        Insert(mode);
        nameBox.Focus(); nameBox.SelectAll();
    }

    void CopyCurrent()
    {
        live = Display.Attached();
        cfg.Remember(live);
        if (live.Count == 0) return;
        Insert(Display.FromCurrent(live, T.Get("currentMode"), NextColor()));
        nameBox.Focus(); nameBox.SelectAll();
    }

    void Insert(Mode mode)
    {
        cfg.Modes.Add(mode);
        list.Items.Add(DisplayName(mode));
        list.SelectedIndex = list.Items.Count - 1;
    }

    void DeleteMode()
    {
        var m = Current;
        if (m == null) return;
        if (MessageBox.Show(this, T.Get("deleteIt", m.Name), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        int i = list.SelectedIndex;
        cfg.Modes.RemoveAt(i);
        list.Items.RemoveAt(i);
        if (list.Items.Count > 0) list.SelectedIndex = Math.Min(i, list.Items.Count - 1); else ShowSelected();
    }

    void MoveMode(int dir)
    {
        int i = list.SelectedIndex, j = i + dir;
        if (i < 0 || j < 0 || j >= cfg.Modes.Count) return;
        var m = cfg.Modes[i];
        cfg.Modes.RemoveAt(i); cfg.Modes.Insert(j, m);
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
        detail.Visible = m != null;
        empty.Visible = m == null;
        loading = true;
        nameBox.Text = m != null ? m.Name : "";
        colorBtn.ForeColor = m != null ? Theme.Parse(m.Color) : Theme.Dim;
        loading = false;
        BuildRows(m);
    }

    // One row per known monitor: position, resolution and Hz.
    void BuildRows(Mode mode)
    {
        rowsPanel.Controls.Clear();
        if (mode == null) return;
        int y = 0;
        foreach (var info in cfg.Monitors)
        {
            var mi = info;
            var p = mode.Screens.FirstOrDefault(x => x.Monitor == mi.Id);
            bool on = live.Any(l => l.Id == mi.Id);

            var name = new Label
            {
                // Two lines at most: a long name wraps, and the ones that are off are grey.
                Text = mi.Name + (on ? "" : " " + T.Get("isOff")), AutoSize = false,
                Size = new Size(S(176), S(44)), Location = new Point(0, y - S(2)), ForeColor = on ? Theme.Fg : Theme.Dim,
                TextAlign = ContentAlignment.MiddleLeft, Font = Theme.Font(9)
            };
            rowsPanel.Controls.Add(name);

            var pos = Theme.Combo(k, 104); pos.Location = new Point(S(180), y + S(8));
            pos.Items.AddRange(Position.All.Select(v => T.Get("pos." + v)).ToArray());
            Func<string> posNow = () => pos.SelectedIndex >= 0 ? Position.All[pos.SelectedIndex] : Position.Off;
            var res = Theme.Combo(k, 112); res.Location = new Point(S(290), y + S(8));
            var hz = Theme.Combo(k, 70); hz.Location = new Point(S(408), y + S(8));

            var resList = mi.Modes.Select(s => s.Split(new[] { '@' })[0]).Distinct().ToList();
            foreach (var r in resList) res.Items.Add(r.Replace("x", "×"));

            Action fillHz = () =>
            {
                hz.Items.Clear();
                if (res.SelectedIndex < 0 || res.SelectedIndex >= resList.Count) return;
                string r = resList[res.SelectedIndex];
                foreach (var s in mi.Modes.Where(s => s.Split(new[] { '@' })[0] == r)) hz.Items.Add(s.Split(new[] { '@' })[1]);
            };

            Action save = () =>
            {
                if (loading) return;
                string ps = posNow();
                var cur = mode.Screens.FirstOrDefault(x => x.Monitor == mi.Id);
                if (cur == null) { cur = new ScreenSetup { Monitor = mi.Id }; mode.Screens.Add(cur); }
                cur.Position = ps;
                if (res.SelectedIndex >= 0 && res.SelectedIndex < resList.Count)
                {
                    var wh = resList[res.SelectedIndex].Split(new[] { 'x' });
                    cur.Width = int.Parse(wh[0]); cur.Height = int.Parse(wh[1]);
                }
                int h;
                if (hz.SelectedItem != null && int.TryParse((string)hz.SelectedItem, out h)) cur.Hz = h;
                // Only one can be the main one: the previous one goes to the left.
                if (ps == Position.Main)
                    foreach (var o in mode.Screens.Where(x => x != cur && x.Position == Position.Main)) o.Position = Position.Left;
                bool active = ps != Position.Off;
                res.Enabled = hz.Enabled = active && resList.Count > 0;
            };

            loading = true;
            pos.SelectedIndex = Array.IndexOf(Position.All, p != null && Position.All.Contains(p.Position) ? p.Position : Position.Off);
            int w0 = p != null ? p.Width : 0, h0 = p != null ? p.Height : 0, hz0 = p != null ? p.Hz : 0;
            if (p == null && mi.Modes.Count > 0) Monitor.ParseKey(mi.Modes[0], out w0, out h0, out hz0);
            int ri = resList.IndexOf(w0 + "x" + h0);
            res.SelectedIndex = ri >= 0 ? ri : (resList.Count > 0 ? 0 : -1);
            fillHz();
            int hi = hz.Items.IndexOf(hz0.ToString());
            if (hi < 0 && hz.Items.Count > 0) hi = 0;
            hz.SelectedIndex = hi;
            // A monitor never seen active: its resolutions are unknown, so it will use the highest one.
            if (resList.Count == 0) { res.Items.Add(T.Get("highest")); res.SelectedIndex = 0; }
            res.Enabled = hz.Enabled = posNow() != Position.Off && resList.Count > 0;
            loading = false;

            pos.SelectedIndexChanged += (s, e) =>
            {
                save();
                if (!loading && posNow() == Position.Main) { BeginInvoke((Action)(() => BuildRows(mode))); }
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
        if (cfg.Monitors.Count == 0)
            rowsPanel.Controls.Add(new Label { Text = T.Get("noMonitors"), ForeColor = Theme.Dim, AutoSize = true });
    }

    void TrySave()
    {
        for (int i = 0; i < cfg.Modes.Count; i++)
        {
            var m = cfg.Modes[i];
            m.Name = (m.Name ?? "").Trim();
            string problem = null;
            if (m.Name.Length == 0) problem = T.Get("needsName");
            else if (m.Screens.Count(p => p.Position == Position.Main) != 1)
                problem = T.Get("needsMain", m.Name);
            if (problem != null)
            {
                list.SelectedIndex = i;
                MessageBox.Show(this, problem, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            m.Screens.RemoveAll(p => p.Position == Position.Off);
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
