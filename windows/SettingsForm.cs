
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class SetLn { public static Color C { get { return Theme.Border[SettingsForm.ThemeIdx]; } } }

internal sealed class PxCheck : Control
{
    public bool Checked;
    public event EventHandler Changed;
    public PxCheck(string text)
    {
        Text = text;
        Font = new Font(Px.UiFont, 10f);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
        BackColor = Px.Cream;
        int tw = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        Size = new Size(22 + (text.Length > 0 ? 8 + tw : 0), 22);
        TabStop = false;
    }
    protected override void OnClick(EventArgs e)
    {
        Checked = !Checked;
        Invalidate();
        if (Changed != null) Changed(this, e);
        base.OnClick(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Px.Cream);
        using (var b = new SolidBrush(SetLn.C))
        {
            g.FillRectangle(b, 2, 0, 16, 20);
            g.FillRectangle(b, 0, 2, 20, 16);
        }
        using (var b = new SolidBrush(Checked ? Theme.Soft[SettingsForm.ThemeIdx] : Color.White))
            g.FillRectangle(b, 2, 2, 16, 16);
        if (Checked)
        {
            using (var b = new SolidBrush(SetLn.C))
            {
                // 像素对勾
                g.FillRectangle(b, 5, 10, 2, 2);
                g.FillRectangle(b, 7, 12, 2, 2);
                g.FillRectangle(b, 9, 10, 2, 2);
                g.FillRectangle(b, 11, 8, 2, 2);
                g.FillRectangle(b, 13, 6, 2, 2);
            }
        }
        if (Text.Length > 0)
            TextRenderer.DrawText(g, Text, Font, new Point(28, (Height - Font.Height) / 2), Px.Cocoa, TextFormatFlags.NoPadding);
    }
}

internal sealed class PxButton : Control
{
    readonly Color fill;
    bool hover, pressed;
    public PxButton(string text, Color fill)
    {
        Text = text; this.fill = fill;
        Font = new Font(Px.UiFont, 10f, FontStyle.Bold);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
        BackColor = Px.Cream;
        int tw = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        Size = new Size(Math.Max(64, tw + 28), 30);
        TabStop = false;
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Px.Cream);
        Px.DrawPill(g, new Rectangle(0, 0, Width, Height), hover ? Px.Hover : fill, hover, pressed, SetLn.C);
        int dx = pressed ? 2 : 0;
        TextRenderer.DrawText(g, Text, Font, new Rectangle(dx, dx, Width - 2, Height - 2), Px.Cocoa,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

internal sealed class PxChoice : Control
{
    public readonly string[] Items;
    public int Selected;
    public event EventHandler Changed;
    public PxChoice(string[] items, int w, int h)
    {
        Items = items;
        Font = new Font(Px.UiFont, 9.5f, FontStyle.Bold);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
        BackColor = Px.Cream;
        Size = new Size(w, h);
        TabStop = false;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        int i = e.X * Items.Length / Width;
        if (i >= 0 && i < Items.Length && i != Selected)
        {
            Selected = i; Invalidate();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Px.Cream);
        int n = Items.Length;
        int cw = (Width - 2) / n;
        for (int i = 0; i < n; i++)
        {
            int x = i * cw;
            Rectangle r = new Rectangle(x, 0, cw - 4, Height);
            bool sel = i == Selected;
            using (var b = new SolidBrush(SetLn.C))
            {
                g.FillRectangle(b, r.X + 2, r.Y, r.Width - 4, r.Height - 2);
                g.FillRectangle(b, r.X, r.Y + 2, r.Width, r.Height - 6);
            }
            using (var b = new SolidBrush(sel ? Theme.Header[SettingsForm.ThemeIdx] : Color.White))
                g.FillRectangle(b, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 6);
            if (sel)
                using (var b = new SolidBrush(Theme.Accent[SettingsForm.ThemeIdx]))
                    g.FillRectangle(b, r.X + 2, r.Bottom - 6, r.Width - 4, 2);
            TextRenderer.DrawText(g, Items[i], Font, new Rectangle(r.X, r.Y, r.Width, r.Height - 2), Px.Cocoa,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}

internal sealed class ThemeSwatches : Control
{
    public int Selected;
    public event EventHandler Changed;
    public ThemeSwatches()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
        BackColor = Px.Cream;
        Size = new Size(5 * 44, 54);
        Font = new Font(Px.UiFont, 8.5f);
        TabStop = false;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        int i = e.X / 44;
        if (i >= 0 && i < 5 && e.Y < 34) { Selected = i; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Px.Cream);
        for (int i = 0; i < 5; i++)
        {
            int x = i * 44 + 2;
            using (var b = new SolidBrush(SetLn.C))
            {
                g.FillRectangle(b, x + 2, 0, 28, 32);
                g.FillRectangle(b, x, 2, 32, 28);
            }
            using (var b = new SolidBrush(Theme.Header[i]))
                g.FillRectangle(b, x + 2, 2, 28, 28);
            using (var b = new SolidBrush(Theme.Accent[i]))
                g.FillRectangle(b, x + 2, 24, 28, 6);
            using (var b = new SolidBrush(Color.White))
                g.FillRectangle(b, x + 4, 4, 8, 2);
            if (i == Selected)
            {
                using (var p = new SolidBrush(SetLn.C))
                {
                    g.FillRectangle(p, x - 2, 0, 2, 32);
                    g.FillRectangle(p, x + 32, 0, 2, 32);
                    g.FillRectangle(p, x, 0, 32, 2);
                    g.FillRectangle(p, x, 30, 32, 2);
                }
                using (var b = new SolidBrush(SetLn.C))
                {
                    // 选中外框
                    g.FillRectangle(b, x - 2, -0, 0, 0);
                }
                using (var b = new SolidBrush(SetLn.C))
                {
                    g.FillRectangle(b, x + 2, 34 - 2, 28, 0);
                }
            }
            TextRenderer.DrawText(g, Theme.Names[i], Font, new Rectangle(i * 44 - 4, 38, 44, 18), i == Selected ? Px.Cocoa : Px.CocoaSoft,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
        }
    }
}


internal sealed class PxSlider : Control
{
    public int Value = 80;
    public PxSlider()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
        BackColor = Px.Cream;
        Size = new Size(200, 28);
        TabStop = false;
    }
    void SetFromX(int mx)
    {
        int v = (int)Math.Round((mx - 6) * 100.0 / (Width - 14));
        Value = Math.Max(0, Math.Min(100, v));
        Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Capture = true; SetFromX(e.X); } }
    protected override void OnMouseMove(MouseEventArgs e) { if (Capture && e.Button == MouseButtons.Left) SetFromX(e.X); }
    protected override void OnMouseUp(MouseEventArgs e) { Capture = false; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Px.Cream);
        int x0 = 6, x1 = Width - 8, ty = 11;
        int kx = x0 + (int)Math.Round((x1 - x0) * Value / 100.0);
        using (var b = new SolidBrush(SetLn.C))
        {
            g.FillRectangle(b, x0, ty, x1 - x0, 8);
        }
        using (var b = new SolidBrush(Color.White)) g.FillRectangle(b, x0 + 2, ty + 2, x1 - x0 - 4, 4);
        using (var b = new SolidBrush(Theme.Accent[SettingsForm.ThemeIdx])) g.FillRectangle(b, x0 + 2, ty + 2, Math.Max(0, kx - x0 - 2), 4);
        using (var b = new SolidBrush(SetLn.C))
        {
            g.FillRectangle(b, kx - 5, 3, 12, 22);
            g.FillRectangle(b, kx - 7, 5, 16, 18);
        }
        using (var b = new SolidBrush(Theme.Header[SettingsForm.ThemeIdx])) g.FillRectangle(b, kx - 5, 5, 12, 18);
        using (var b = new SolidBrush(Color.White)) g.FillRectangle(b, kx - 3, 7, 3, 2);
    }
}

internal sealed class SettingsForm : Form
{
    public static int ThemeIdx = 0;
    readonly AppSettings orig;
    readonly AppSettings work;
    readonly ThemeSwatches swatches;
    readonly TextBox hotkeyBox;
    readonly PxCheck autoStart, autoSpeak, autoPopup, topMost;
    readonly PxChoice accent, source, fontSize;
    readonly PxSlider volume;
    public bool Saved;
    const int TopOver = 50;      // 与查词卡一致：3 倍吉祥物探出一半
    const int HeaderH = 62;
    const int CardW = 440;

    public SettingsForm(AppSettings current)
    {
        orig = current;
        work = current.Clone();
        ThemeIdx = Theme.Index(work.theme);
        Text = "设置";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        BackColor = Px.Key;
        TransparencyKey = Px.Key;
        DoubleBuffered = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.None;
        try { Icon = Px.TrayIcon(); } catch { }
        Font = new Font(Px.UiFont, 10f);

        int cardH = 470;
        ClientSize = new Size(CardW + Px.ShadowPad, TopOver + cardH + Px.ShadowPad);
        // Region disabled: transparency key handles corners

        var lblFont = new Font(Px.UiFont, 10f, FontStyle.Bold);
        int lx = 32, vx = 126;   // 左右内边距 ≥22px（内卡奶油区从 x=10 起）
        int y = TopOver + HeaderH + 32;   // 内卡顶部内边距 ≥20px（原 14 → 32）

        // 主题色
        AddLabel("主题色", lx, y + 4, lblFont);
        swatches = new ThemeSwatches { Location = new Point(vx, y), BackColor = Px.Cream };
        swatches.Selected = ThemeIdx;
        swatches.Changed += delegate { ThemeIdx = swatches.Selected; work.theme = Theme.Keys[ThemeIdx]; Invalidate(true); Refresh2(); };
        Controls.Add(swatches);
        y += 70;

        // 查词快捷键
        AddLabel("查词快捷键", lx, y + 5, lblFont);
        hotkeyBox = new TextBox
        {
            ReadOnly = true, BorderStyle = BorderStyle.None, Text = work.hotkey, Font = new Font(Px.UiFont, 10.5f, FontStyle.Bold),
            ForeColor = Px.Cocoa, BackColor = Color.White, TextAlign = HorizontalAlignment.Center, ShortcutsEnabled = false
        };
        var hkWrap = new PxFrame { Location = new Point(vx, y), Size = new Size(150, 32) };
        hotkeyBox.Location = new Point(8, 6); hotkeyBox.Width = 134;
        hkWrap.Controls.Add(hotkeyBox);
        Controls.Add(hkWrap);
        hotkeyBox.KeyDown += HotkeyKeyDown;
        hotkeyBox.TabStop = false;
        hotkeyBox.MouseUp += delegate { hotkeyBox.SelectionLength = 0; };
        hotkeyBox.GotFocus += delegate { BeginInvoke((Action)delegate { hotkeyBox.SelectionLength = 0; }); };
        var reset = new PxButton("恢复默认", Color.White) { Location = new Point(vx + 160, y + 1) };
        reset.Click += delegate { work.hotkey = "Ctrl+Alt+Q"; hotkeyBox.Text = work.hotkey; };
        Controls.Add(reset);
        y += 48;

        // 开机自启
        AddLabel("开机自启", lx, y, lblFont);
        autoStart = new PxCheck("") { Location = new Point(vx, y - 1), Checked = work.autostart };
        Controls.Add(autoStart);
        y += 40;

        // 发音设置
        AddLabel("默认发音", lx, y + 3, lblFont);
        accent = new PxChoice(new string[] { "英音", "美音" }, 150, 30) { Location = new Point(vx, y) };
        accent.Selected = work.accent == "us" ? 1 : 0;
        Controls.Add(accent);
        autoSpeak = new PxCheck("查词自动朗读") { Location = new Point(vx + 166, y + 4), Checked = work.autoSpeak };
        Controls.Add(autoSpeak);
        y += 44;

        AddLabel("声音来源", lx, y + 3, lblFont);
        source = new PxChoice(new string[] { "有道在线", "系统语音" }, 190, 30) { Location = new Point(vx, y) };
        source.Selected = work.source == "system" ? 1 : 0;
        Controls.Add(source);
        y += 44;

        AddLabel("音量", lx, y + 2, lblFont);
        volume = new PxSlider { Value = Math.Max(0, Math.Min(100, work.volume)), Location = new Point(vx - 6, y) };
        Controls.Add(volume);
        y += 44;

        // 卡片行为
        AddLabel("划词自动弹出", lx, y, lblFont);
        autoPopup = new PxCheck("") { Location = new Point(vx, y - 1), Checked = work.autoPopup };
        Controls.Add(autoPopup);
        AddLabel("总是置顶", vx + 80, y, lblFont);
        topMost = new PxCheck("") { Location = new Point(vx + 160, y - 1), Checked = work.topMost };
        Controls.Add(topMost);
        y += 40;

        AddLabel("字体大小", lx, y + 3, lblFont);
        fontSize = new PxChoice(new string[] { "小", "中", "大" }, 190, 30) { Location = new Point(vx, y) };
        fontSize.Selected = work.fontSize == "small" ? 0 : work.fontSize == "large" ? 2 : 1;
        Controls.Add(fontSize);
        y += 52;

        var save = new PxButton("保存", Theme.Header[0]) { Location = new Point(CardW - 34 - 80 - 10 - 80, y) };
        var cancel = new PxButton("取消", Color.White) { Location = new Point(CardW - 34 - 80, y) };
        save.Size = new Size(80, 32); cancel.Size = new Size(80, 32);
        save.Click += delegate { DoSave(); };
        cancel.Click += delegate { Close(); };
        Controls.Add(save);
        Controls.Add(cancel);

        // 按「保存 / 取消」的实际底部算窗口高度，按钮下方留足 ≥22px 内边距 + 内层卡片边框 + 外框
        int cardH2 = (cancel.Bottom + 24 + 8 + 2) - TopOver;
        ClientSize = new Size(CardW + Px.ShadowPad, TopOver + cardH2 + Px.ShadowPad);

        Paint += PaintChrome;
        MouseDown += DragWindow;
        KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); };
    }

    void Refresh2()
    {
        foreach (Control c in Controls) c.Invalidate();
        Invalidate();
    }

    void AddLabel(string text, int x, int y, Font f)
    {
        var l = new Label { Text = text, AutoSize = true, Font = f, ForeColor = Px.Cocoa, BackColor = Px.Cream, Location = new Point(x, y) };
        Controls.Add(l);
    }

    void HotkeyKeyDown(object s, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;
        Keys k = e.KeyCode;
        if (k == Keys.ControlKey || k == Keys.Menu || k == Keys.ShiftKey || k == Keys.LWin || k == Keys.RWin) return;
        if (k == Keys.Escape) return;
        if (!e.Control && !e.Alt && !e.Shift) return;
        string name = "";
        if (e.Control) name += "Ctrl+";
        if (e.Alt) name += "Alt+";
        if (e.Shift) name += "Shift+";
        string kn = (k >= Keys.A && k <= Keys.Z) || (k >= Keys.D0 && k <= Keys.D9) ? k.ToString().Replace("D", "") : k.ToString();
        if (k >= Keys.F1 && k <= Keys.F12) kn = k.ToString();
        work.hotkey = name + kn;
        hotkeyBox.Text = work.hotkey;
    }

    void DoSave()
    {
        work.theme = Theme.Keys[swatches.Selected];
        work.autostart = autoStart.Checked;
        work.accent = accent.Selected == 1 ? "us" : "uk";
        work.autoSpeak = autoSpeak.Checked;
        work.source = source.Selected == 1 ? "system" : "youdao";
        work.volume = volume.Value;
        work.autoPopup = autoPopup.Checked;
        work.topMost = topMost.Checked;
        work.fontSize = fontSize.Selected == 0 ? "small" : fontSize.Selected == 2 ? "large" : "medium";
        try { work.Save(); AppSettings.ApplyAutostart(work.autostart); Saved = true; } catch { }
        Close();
    }

    public AppSettings Result { get { return work; } }

    void PaintChrome(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Px.Key);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
        int t = ThemeIdx;
        int cardBottom = Height - Px.ShadowPad;
        Px.DrawCard(g, new Rectangle(0, TopOver, Width, Height - TopOver), t);
        using (var hl = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
            g.FillRectangle(hl, 6, TopOver + 4, CardW - 12, 2);
        Rectangle inner = new Rectangle(8, TopOver + HeaderH, CardW - 16, cardBottom - (TopOver + HeaderH) - 8);
        Px.DrawInner(g, inner, t);
        using (var f = new Font(Px.UiFont, 12f, FontStyle.Bold))
        {
            Size ts = TextRenderer.MeasureText(g, "设置", f, Size.Empty, TextFormatFlags.NoPadding);
            int tx = 18 + 96 + 14;
            int cy = TopOver + (HeaderH + 2) / 2 + 2;
            TextRenderer.DrawText(g, "设置", f, new Point(tx, cy - ts.Height / 2), Theme.Ink[t], TextFormatFlags.NoPadding);
            Px.Draw(g, Px.HeartIcon, tx + ts.Width + 8, cy - Px.HeartIcon.Height / 2, 1);
        }
        // 探头冰淇淋怪兽（3 倍，与查词卡同尺寸同位置）
        Px.Draw(g, Px.Mascot32, 18, TopOver - 48, 3);
    }

    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Px.Key); }

    void DragWindow(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        ReleaseCapture();
        SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
    }
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ActiveControl = null;
        hotkeyBox.SelectionLength = 0;
    }
}

internal sealed class PxFrame : Panel
{
    public PxFrame()
    {
        BackColor = Px.Cream;
        DoubleBuffered = true;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Px.Cream);
        using (var b = new SolidBrush(SetLn.C))
        {
            g.FillRectangle(b, 2, 0, Width - 4, Height - 2);
            g.FillRectangle(b, 0, 2, Width, Height - 6);
        }
        using (var b = new SolidBrush(Color.White))
            g.FillRectangle(b, 2, 2, Width - 4, Height - 6);
    }
}
