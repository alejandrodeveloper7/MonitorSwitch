using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// Colors and controls of the app. The greys follow the background color of the person and Accent their accent color.
static class Theme
{
    // Original colors. A new grey goes here and in Apply(), or it ignores the background color.
    const string BG = "#181a1f", CARD = "#262931", HOVER = "#343843", INPUT = "#2e323b", LINE = "#3c404c", DIM = "#969ba8", ACCENT = "#305c96";
    public static Color Bg, Card, CardHover, Input, Line, Dim, Accent, OnAccent;
    public static readonly Color Fg = Color.FromArgb(235, 236, 240);
    public static readonly Color CloseHover = Color.FromArgb(196, 43, 28);

    static Theme() { Apply(Settings.Current); }

    public static void Apply(Settings s)
    {
        Func<string, string> grey = g => s.Background == "" ? g : Palette.Tint(g, s.Background, 0.05);
        Bg = Parse(grey(BG)); Card = Parse(grey(CARD)); CardHover = Parse(grey(HOVER)); Input = Parse(grey(INPUT)); Line = Parse(grey(LINE)); Dim = Parse(grey(DIM));
        string accent = s.Accent == "" ? ACCENT : Palette.Readable(s.Accent, grey(BG));
        Accent = Parse(accent);
        OnAccent = s.Accent == "" ? Fg : Parse(Palette.On(accent));
    }

    public static Color Parse(string hex)
    {
        try { return ColorTranslator.FromHtml(hex); } catch { return Color.FromArgb(88, 166, 255); }
    }
    public static string Hex(Color c) { return string.Format("#{0:x2}{1:x2}{2:x2}", c.R, c.G, c.B); }

    // Extra size on top of the DPI of Windows. Only the README images use it.
    public static float Zoom = 1;

    public static float Scale(Control c)
    {
        using (var g = c.CreateGraphics()) return g.DpiX / 96f * Zoom;
    }

    public static Font Font(float points, bool semibold = false) { return new Font(semibold ? "Segoe UI Semibold" : "Segoe UI", points * Zoom); }

    public static Button FlatButton(string text, float k)
    {
        var b = new Button
        {
            Text = text, FlatStyle = FlatStyle.Flat, BackColor = Card, ForeColor = Fg,
            Cursor = Cursors.Hand, Height = (int)(30 * k), AutoSize = false, UseMnemonic = false, Font = Font(9.5f)
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.BorderColor = Card;   // otherwise the default button of a dialog gets a white line
        b.FlatAppearance.MouseOverBackColor = CardHover;
        b.FlatAppearance.MouseDownBackColor = CardHover;
        return b;
    }

    // The main action of a window, in the accent color.
    public static Button MainButton(string text, float k)
    {
        var b = FlatButton(text, k);
        b.BackColor = b.FlatAppearance.BorderColor = Accent; b.ForeColor = OnAccent;
        b.FlatAppearance.MouseOverBackColor = b.FlatAppearance.MouseDownBackColor = ControlPaint.Light(Accent, 0.2f);
        return b;
    }

    // Width of a button that fits its text, `min` at least.
    public static void Fit(Button b, float k, int min)
    {
        b.Width = Math.Max((int)(min * k), TextRenderer.MeasureText(b.Text, b.Font).Width + (int)(20 * k));
    }

    public static ComboBox Combo(float k, int w)
    {
        return new DarkCombo { BackColor = Input, ForeColor = Fg, Width = (int)(w * k), Font = Font(9.5f) };
    }

    // The icon of Settings, the same as in the sibling apps: two sliders, drawn on a grid of 18 × 18.
    public static void PaintSliders(object sender, PaintEventArgs e)
    {
        var b = (Button)sender;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float u = b.Height / 30f;
        g.TranslateTransform(b.Width / 2f - 9 * u, b.Height / 2f - 9 * u);
        g.ScaleTransform(u, u);
        using (var pen = new Pen(b.Enabled ? Fg : Dim, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(pen, 2f, 5f, 9f, 5f); g.DrawLine(pen, 13.5f, 5f, 16f, 5f); g.DrawEllipse(pen, 9f, 2.8f, 4.4f, 4.4f);
            g.DrawLine(pen, 2f, 13f, 4.5f, 13f); g.DrawLine(pen, 9f, 13f, 16f, 13f); g.DrawEllipse(pen, 4.5f, 10.8f, 4.4f, 4.4f);
        }
        g.ResetTransform();
    }
}

// Drop-down list that draws itself: the one of Windows keeps a white frame and arrow on a dark window.
class DarkCombo : ComboBox
{
    public DarkCombo() { DropDownStyle = ComboBoxStyle.DropDownList; FlatStyle = FlatStyle.Flat; }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x000F) return;   // WM_PAINT
        using (var g = Graphics.FromHwnd(Handle))
        {
            float u = Height / 24f;
            var ink = Enabled ? Theme.Fg : Theme.Line;
            using (var br = new SolidBrush(Enabled ? Theme.Input : Theme.Card)) g.FillRectangle(br, 0, 0, Width, Height);
            using (var pen = new Pen(Focused ? Theme.Dim : Theme.Line)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            TextRenderer.DrawText(g, Text, Font, new Rectangle((int)(3 * u), 0, Width - (int)(20 * u), Height), Enabled ? ink : Theme.Dim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = Width - 14 * u, y = Height / 2f - 2 * u;
            using (var pen = new Pen(ink, 1.5f * u)) g.DrawLines(pen, new[] { new PointF(x, y), new PointF(x + 4 * u, y + 4 * u), new PointF(x + 8 * u, y) });
        }
    }
}

// A round color to choose. `fill` "" is the original color, and null the button for another one.
class Swatch : Button
{
    readonly string fill;
    readonly bool brighter;
    public bool Selected;

    public Swatch(string fill, string name, bool selected, bool brighter, float k)
    {
        this.fill = fill; this.brighter = brighter; Selected = selected;
        AccessibleName = name;
        Size = new Size((int)(32 * k), (int)(32 * k));
        Cursor = Cursors.Hand;
    }

    // The dark backgrounds are shown lighter, to tell them apart.
    Color Shown(string hex)
    {
        var c = Theme.Parse(hex);
        return brighter ? Color.FromArgb(Math.Min(255, c.R * 3 / 2), Math.Min(255, c.G * 3 / 2), Math.Min(255, c.B * 3 / 2)) : c;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float w = Width / 32f;
        var circle = new RectangleF(5 * w, 5 * w, 22 * w, 22 * w);
        if (fill == null)
        {
            string[] all = { "#ff6b6b", "#f1bd4e", "#79d488", "#5fb0ff", "#8b98ff", "#bd94ff" };
            for (int i = 0; i < all.Length; i++)
                using (var br = new SolidBrush(Theme.Parse(all[i]))) g.FillPie(br, circle.X, circle.Y, circle.Width, circle.Height, i * 60 - 90, 61);
        }
        else if (fill == "")
        {
            using (var br = new SolidBrush(Color.FromArgb(243, 243, 240))) g.FillPie(br, circle.X, circle.Y, circle.Width, circle.Height, 135, 180);
            using (var br = new SolidBrush(Color.FromArgb(123, 127, 128))) g.FillPie(br, circle.X, circle.Y, circle.Width, circle.Height, 315, 180);
        }
        else using (var br = new SolidBrush(Shown(fill))) g.FillEllipse(br, circle);
        if (Selected || Focused)
            using (var pen = new Pen(Selected ? Theme.Fg : Theme.Dim, 2 * w)) g.DrawEllipse(pen, 1.5f * w, 1.5f * w, 29 * w, 29 * w);
    }
}

// Common to every window: scale, colors and dark title bar.
class AppForm : Form
{
    protected float k;
    protected int S(int v) { return (int)(v * k); }

    protected AppForm()
    {
        AutoScaleMode = AutoScaleMode.None;
        MaximizeBox = false;
        BackColor = Theme.Bg; ForeColor = Theme.Fg;
        k = Theme.Scale(this);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { int on = 1; Native.DwmSetWindowAttribute(Handle, 20, ref on, 4); } catch { }   // DWMWA_USE_IMMERSIVE_DARK_MODE
    }

    // Removes and frees every control, to draw the window again.
    protected void ClearControls()
    {
        var all = Controls.Cast<Control>().ToList();
        Controls.Clear();
        foreach (var c in all) c.Dispose();
    }

    protected Label AddLabel(string text, int x, int y, float points, Color color, bool semibold = false, int maxWidth = 0)
    {
        var l = new Label { Text = text, Font = Theme.Font(points, semibold), ForeColor = color, AutoSize = true, Location = new Point(x - S(3), y), UseMnemonic = false };   // 3: what a Label leaves before its text
        if (maxWidth > 0)
        {
            // Measured here: with the layout suspended, AutoSize would give its size too late.
            l.AutoSize = false;
            l.Size = new Size(maxWidth, TextRenderer.MeasureText(text, l.Font, new Size(maxWidth - S(6), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + S(2));
        }
        Controls.Add(l);
        return l;
    }
}

// Window without the frame of Windows. Base of MainForm and ConfirmForm.
class BorderlessForm : AppForm
{
    protected BorderlessForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        Font = Theme.Font(10);
        DoubleBuffered = true;
        MouseDown += Drag;
    }

    // What the frame gives: shadow, round corners (Windows 11) and minimizing from the taskbar.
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
        using (var pen = new Pen(Theme.Line))
            e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    // Move the window from any empty spot or from a title.
    protected void Drag(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        Native.ReleaseCapture();
        Native.SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);   // WM_NCLBUTTONDOWN, HTCAPTION
    }

    protected Button TitleButton(string text, string name, int x, int y, Color hover, EventHandler click)
    {
        var b = Theme.FlatButton(text, k);
        b.AccessibleName = name;
        b.BackColor = Theme.Bg;
        b.FlatAppearance.MouseOverBackColor = hover;
        b.FlatAppearance.MouseDownBackColor = hover;
        b.Font = Theme.Font(10);
        b.Size = new Size(S(34), S(30));
        b.Location = new Point(x, y);
        b.TabStop = false;
        b.Click += click;
        Controls.Add(b);
        return b;
    }
}

// Dialog with the frame of Windows. Base of the editor, Settings and the notice of a new version.
class DialogForm : AppForm
{
    protected DialogForm()
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = Theme.Font(9.5f);
    }

    // Buttons at the bottom right, given from right to left.
    protected void Foot(int y, params Button[] fromRight)
    {
        int x = ClientSize.Width - S(16);
        foreach (var b in fromRight)
        {
            b.Location = new Point(x - b.Width, y);
            x = b.Left - S(8);
            Controls.Add(b);
        }
    }

    protected Button CloseButton(Button b, DialogResult result) { b.Click += (s, e) => { DialogResult = result; Close(); }; return b; }
}
