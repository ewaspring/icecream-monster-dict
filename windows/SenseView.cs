using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// 右栏：按词性分组的释义，词性做成马卡龙像素小徽章，每条释义前一个彩色像素点
internal sealed class SenseView : Control
{
    sealed class Group { public string Pos; public List<string> Items = new List<string>(); public string Head; }
    readonly List<Group> groups = new List<Group>();
    readonly Font itemFont, posFont, headFont;
    readonly int theme;
    public readonly int LeftW;
    const int PillW = 46, PillH = 22, Gap = 10;

    static readonly Color[] Dots = {
        Color.FromArgb(0xFF, 0x8F, 0xB1), Color.FromArgb(0x7E, 0xD3, 0xB2), Color.FromArgb(0xF6, 0xC9, 0x5C),
        Color.FromArgb(0x8C, 0xC4, 0xF0), Color.FromArgb(0xBE, 0xA4, 0xEE)
    };
    public static readonly Color TextMain = Color.FromArgb(0x6B, 0x4A, 0x3F);   // 暖可可
    public static readonly Color TextSoft = Color.FromArgb(0x9A, 0x74, 0x62);   // 焦糖

    public SenseView(string body, float pt, int theme, int width, int leftW)
    {
        this.theme = theme;
        LeftW = leftW;
        itemFont = new Font(Px.UiFont, pt + 0.5f);
        posFont = new Font(Px.UiFont, 9f, FontStyle.Bold);
        headFont = new Font(Px.UiFont, pt + 1.5f, FontStyle.Bold);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Px.Cream;
        Parse(body ?? "");
        Width = width;
        TabStop = false;
    }

    static readonly Regex PosRx = new Regex(@"^(n|v|vt|vi|adj|adv|prep|conj|pron|art|num|int|interj|aux|abbr|pl|phr)\.\s*", RegexOptions.IgnoreCase);

    void Parse(string body)
    {
        Group cur = null;
        foreach (string raw in body.Replace("\r", "").Split('\n'))
        {
            string line = raw.Replace(Lookup.Mark.ToString(), "").Trim();
            if (line.Length == 0) continue;
            var m = PosRx.Match(line);
            if (m.Success)
            {
                cur = new Group { Pos = m.Groups[1].Value.ToLowerInvariant() + "." };
                groups.Add(cur);
                line = line.Substring(m.Length).Trim();
                if (line.Length > 0) cur.Items.Add(line);
                continue;
            }
            int sp = line.IndexOf('\u3000');
            if (sp > 0 && sp < 40 && !Sound.IsChinese(line.Substring(0, sp)))
            {
                // 中文查英文：英文说法 + 中文说明
                cur = new Group { Head = line.Substring(0, sp).Trim() };
                groups.Add(cur);
                string rest = line.Substring(sp).Trim();
                if (rest.Length > 0) cur.Items.Add(rest);
                continue;
            }
            if (cur == null) { cur = new Group(); groups.Add(cur); }
            cur.Items.Add(line);
        }
    }

    int ItemX(Group g) { return (g.Pos != null) ? PillW + Gap + 14 : 14; }

    int MeasureItem(Graphics g, string s, int w)
    {
        Size sz = TextRenderer.MeasureText(g, s, itemFont, new Size(w, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        return Math.Max(itemFont.Height + 6, sz.Height + 7);
    }

    public int Measure(Graphics g)
    {
        int y = 0;
        int textW = Width - 4;
        for (int gi = 0; gi < groups.Count; gi++)
        {
            Group gr = groups[gi];
            if (gi > 0) y += 10;
            if (gr.Head != null) y += headFont.Height + 6;
            int ix = ItemX(gr);
            int gh = 0;
            foreach (string it in gr.Items) gh += MeasureItem(g, it, textW - ix);
            if (gr.Pos != null) gh = Math.Max(gh, PillH + 2);
            y += gh;
        }
        return y;
    }

    static void Pill(Graphics g, Rectangle r, Color fill)
    {
        using (var b = new SolidBrush(Px.Cocoa))
        {
            g.FillRectangle(b, r.X + 2, r.Y, r.Width - 4, r.Height);
            g.FillRectangle(b, r.X, r.Y + 2, r.Width, r.Height - 4);
        }
        using (var b = new SolidBrush(fill))
        {
            g.FillRectangle(b, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
        }
    }

    static void Dot(Graphics g, int x, int y, Color c)
    {
        using (var b = new SolidBrush(Px.Cocoa))
        {
            g.FillRectangle(b, x + 1, y, 4, 6);
            g.FillRectangle(b, x, y + 1, 6, 4);
        }
        using (var b = new SolidBrush(c)) g.FillRectangle(b, x + 1, y + 1, 4, 4);
        using (var b = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.FillRectangle(b, x + 2, y + 2, 1, 1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Px.Cream);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
        int y = 0;
        int textW = Width - 4;
        int dotIdx = 0;
        for (int gi = 0; gi < groups.Count; gi++)
        {
            Group gr = groups[gi];
            if (gi > 0) y += 10;
            if (gr.Head != null)
            {
                TextRenderer.DrawText(g, gr.Head, headFont, new Point(0, y), Px.Cocoa, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                y += headFont.Height + 6;
            }
            int ix = ItemX(gr);
            int gy = y;
            if (gr.Pos != null)
            {
                Color fill = (gi % 2 == 0) ? Theme.Header[theme] : Theme.Accent[theme];
                Pill(g, new Rectangle(0, gy + 1, PillW, PillH), fill);
                TextRenderer.DrawText(g, gr.Pos, posFont, new Rectangle(0, gy + 1, PillW, PillH), Px.Cocoa,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            foreach (string it in gr.Items)
            {
                int h = MeasureItem(g, it, textW - ix);
                Dot(g, ix - 12, y + (itemFont.Height + 7 - 6) / 2, Dots[dotIdx++ % Dots.Length]);
                TextRenderer.DrawText(g, it, itemFont, new Rectangle(ix, y + 1, textW - ix, h), TextMain,
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                y += h;
            }
            if (gr.Pos != null && y - gy < PillH + 2) y = gy + PillH + 2;
        }
    }
}
