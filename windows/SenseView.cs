using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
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
        InitSelection();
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
        DrawSelection(g);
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

    sealed class SelBlock
    {
        public string Text;
        public Font Font;
        public int X, Y, W, Offset;
        public bool Wrap;
    }
    sealed class SelLine
    {
        public SelBlock Block;
        public int Start, End, Y, Height;
        public int[] Xs;
    }

    List<SelLine> selLines;
    readonly List<SelBlock> selBlocks = new List<SelBlock>();
    string selText = "";
    int anchor, caret;
    bool selecting, dragWords;
    int dragWordStart, dragWordEnd;
    int layoutWidth = -1;
    internal event EventHandler SelectionStarting;

    [StructLayout(LayoutKind.Sequential)]
    struct SIZE { public int cx, cy; }
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetTextExtentExPointW(IntPtr hdc, string text, int count, int maxExtent, out int fit, [Out] int[] dx, out SIZE size);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);

    void InitSelection()
    {
        SetStyle(ControlStyles.Selectable | ControlStyles.StandardDoubleClick, true);
        Cursor = Cursors.Default;
    }

    internal int SelStart { get { return Math.Min(anchor, caret); } }
    internal int SelEnd { get { return Math.Max(anchor, caret); } }
    internal string SelectedText
    {
        get
        {
            EnsureLayout();
            return selText.Substring(SelStart, SelEnd - SelStart);
        }
    }
    internal void ClearSelection()
    {
        if (anchor == caret) return;
        anchor = caret = 0;
        Invalidate();
    }
    internal void SelectAllText()
    {
        EnsureLayout();
        anchor = 0;
        caret = selText.Length;
        Invalidate();
    }

    static bool IsCjk(char c)
    {
        return (c >= '\u2e80' && c <= '\u9fff') || (c >= '\uf900' && c <= '\ufaff') ||
               (c >= '\uff00' && c <= '\uffef') || (c >= '\u3000' && c <= '\u303f') ||
               char.IsSurrogate(c);
    }

    static int[] Extents(Graphics g, string text, Font font)
    {
        var result = new int[text.Length + 1];
        if (text.Length == 0) return result;
        IntPtr hdc = g.GetHdc();
        IntPtr hf = IntPtr.Zero, old = IntPtr.Zero;
        bool ok = false;
        try
        {
            hf = font.ToHfont();
            old = SelectObject(hdc, hf);
            int fit;
            SIZE size;
            var dx = new int[text.Length];
            ok = GetTextExtentExPointW(hdc, text, text.Length, int.MaxValue, out fit, dx, out size);
            if (ok)
            {
                for (int i = 0; i < text.Length; i++) result[i + 1] = dx[i];
                result[text.Length] = size.cx;
            }
        }
        finally
        {
            if (old != IntPtr.Zero) SelectObject(hdc, old);
            if (hf != IntPtr.Zero) DeleteObject(hf);
            g.ReleaseHdc(hdc);
        }
        if (!ok)
        {
            for (int i = 1; i <= text.Length; i++)
                result[i] = TextRenderer.MeasureText(g, text.Substring(0, i) + "|", font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width
                    - TextRenderer.MeasureText(g, "|", font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
        }
        return result;
    }

    static bool CanBreak(string s, int i)
    {
        if (i <= 0 || i >= s.Length) return true;
        char a = s[i - 1], b = s[i];
        if (char.IsLowSurrogate(b) && char.IsHighSurrogate(a)) return false;
        if (CharUnicodeInfo.GetUnicodeCategory(b) == UnicodeCategory.NonSpacingMark) return false;
        if (b == ' ') return false;
        if (a == ' ' || a == '\t' || b == '\t') return true;
        if (a == '-' || a == '/' || a == '\u2014') return true;
        if ("，。！？；：、）》」』】,.!?;:)".IndexOf(b) >= 0) return false;
        if ("（《「『【(".IndexOf(a) >= 0) return false;
        return IsCjk(a) || IsCjk(b);
    }

    void AddBlock(StringBuilder sb, string text, Font font, int x, int y, int w, bool wrap)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (sb.Length > 0) sb.Append("\r\n");
        selBlocks.Add(new SelBlock { Text = text, Font = font, X = x, Y = y, W = w, Offset = sb.Length, Wrap = wrap });
        sb.Append(text);
    }

    void EnsureLayout()
    {
        if (selLines != null && layoutWidth == Width) return;
        layoutWidth = Width;
        selBlocks.Clear();
        selLines = new List<SelLine>();
        var sb = new StringBuilder();
        using (Graphics g = CreateGraphics())
        {
            int y = 0, textW = Width - 4;
            for (int gi = 0; gi < groups.Count; gi++)
            {
                Group gr = groups[gi];
                if (gi > 0) y += 10;
                if (gr.Head != null)
                {
                    AddBlock(sb, gr.Head, headFont, 0, y, textW, false);
                    y += headFont.Height + 6;
                }
                int ix = ItemX(gr), gy = y;
                foreach (string it in gr.Items)
                {
                    int h = MeasureItem(g, it, textW - ix);
                    AddBlock(sb, it, itemFont, ix, y + 1, textW - ix, true);
                    y += h;
                }
                if (gr.Pos != null && y - gy < PillH + 2) y = gy + PillH + 2;
            }
            selText = sb.ToString();
            foreach (SelBlock b in selBlocks)
            {
                int lh = TextRenderer.MeasureText(g, "国Ag", b.Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height;
                string s = b.Text;
                int start = 0, lineNo = 0;
                while (start < s.Length)
                {
                    int end = s.Length;
                    if (b.Wrap && b.W > 0)
                    {
                        int[] rest = Extents(g, s.Substring(start), b.Font);
                        int over = -1;
                        for (int i = start; i < s.Length; i++)
                        {
                            if (s[i] != ' ' && rest[i + 1 - start] > b.W) { over = i; break; }
                        }
                        if (over >= 0)
                        {
                            int cut = -1;
                            for (int i = over; i > start; i--)
                            {
                                if (CanBreak(s, i)) { cut = i; break; }
                            }
                            if (cut > start) end = cut;
                            else
                            {
                                // GDI 不会拆开单个超长单词
                                end = over;
                                while (end < s.Length && !CanBreak(s, end)) end++;
                            }
                            if (end <= start)
                            {
                                end = start + 1;
                                if (end < s.Length && char.IsHighSurrogate(s[start])) end++;
                            }
                        }
                    }
                    selLines.Add(new SelLine { Block = b, Start = start, End = end, Y = b.Y + lineNo * lh, Height = lh,
                        Xs = Extents(g, s.Substring(start, end - start), b.Font) });
                    start = end;
                    lineNo++;
                }
            }
        }
        anchor = Math.Min(anchor, selText.Length);
        caret = Math.Min(caret, selText.Length);
    }

    static bool Boundary(string s, int i)
    {
        if (i <= 0 || i >= s.Length) return true;
        if (char.IsHighSurrogate(s[i - 1]) && char.IsLowSurrogate(s[i])) return false;
        return CharUnicodeInfo.GetUnicodeCategory(s[i]) != UnicodeCategory.NonSpacingMark;
    }

    SelLine NearestLine(Point p, out double distance)
    {
        SelLine best = null;
        distance = double.MaxValue;
        foreach (SelLine l in selLines)
        {
            double dy = p.Y < l.Y ? l.Y - p.Y : p.Y >= l.Y + l.Height ? p.Y - (l.Y + l.Height) + 1 : 0;
            // 同一视觉行优先按垂直位置选择
            double d = dy * 10000.0;
            int right = l.Block.X + l.Xs[l.Xs.Length - 1];
            if (p.X < l.Block.X) d += l.Block.X - p.X;
            else if (p.X > right) d += p.X - right;
            if (d < distance) { distance = d; best = l; }
        }
        return best;
    }

    internal int HitText(Point p)
    {
        EnsureLayout();
        double d;
        SelLine l = NearestLine(p, out d);
        if (l == null) return 0;
        int x = p.X - l.Block.X;
        int n = l.End - l.Start;
        int chosen = 0;
        int best = Math.Abs(x);
        for (int i = 1; i <= n; i++)
        {
            if (!Boundary(l.Block.Text, l.Start + i)) continue;
            int diff = Math.Abs(x - l.Xs[i]);
            if (diff < best) { best = diff; chosen = i; }
        }
        return l.Block.Offset + l.Start + chosen;
    }

    static int Kind(char c)
    {
        if (char.IsWhiteSpace(c)) return 0;
        if (IsCjk(c))
        {
            if (char.IsPunctuation(c)) return 3;
            return 2;
        }
        if (char.IsLetterOrDigit(c) || c == '_' || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) return 1;
        return 3;
    }

    void WordAt(Point p, out int start, out int end)
    {
        EnsureLayout();
        start = end = 0;
        double d;
        SelLine l = NearestLine(p, out d);
        if (l == null) return;
        string s = l.Block.Text;
        int n = l.End - l.Start;
        int k = n - 1;
        int x = p.X - l.Block.X;
        for (int i = 0; i < n; i++)
        {
            if (x < l.Xs[i + 1]) { k = i; break; }
        }
        int at = l.Start + Math.Max(0, k);
        int kind = Kind(s[at]);
        int a = at, b = at + 1;
        Func<int, bool> joins = delegate(int i)
        {
            if (Kind(s[i]) == kind) return true;
            if (kind == 1 && (s[i] == '\'' || s[i] == '\u2019') && i > 0 && i + 1 < s.Length)
                return Kind(s[i - 1]) == 1 && Kind(s[i + 1]) == 1;
            return false;
        };
        while (a > 0 && joins(a - 1)) a--;
        while (b < s.Length && joins(b)) b++;
        while (!Boundary(s, a)) a--;
        while (!Boundary(s, b)) b++;
        start = l.Block.Offset + a;
        end = l.Block.Offset + b;
    }

    internal void SelectEntryAt(Point p)
    {
        EnsureLayout();
        double d;
        SelLine l = NearestLine(p, out d);
        if (l == null) return;
        anchor = l.Block.Offset;
        caret = anchor + l.Block.Text.Length;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (SelectionStarting != null) SelectionStarting(this, EventArgs.Empty);
        if (e.Button == MouseButtons.Right)
        {
            int hit = HitText(e.Location);
            if (SelStart == SelEnd) SelectEntryAt(e.Location);
            else if (hit < SelStart || hit > SelEnd) SelectEntryAt(e.Location);
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        EnsureLayout();
        if (e.Clicks >= 2)
        {
            WordAt(e.Location, out dragWordStart, out dragWordEnd);
            anchor = dragWordStart;
            caret = dragWordEnd;
            dragWords = true;
        }
        else if ((ModifierKeys & Keys.Shift) != 0)
        {
            caret = HitText(e.Location);
            dragWords = false;
        }
        else
        {
            anchor = caret = HitText(e.Location);
            dragWords = false;
        }
        selecting = true;
        Capture = true;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (selecting)
        {
            int hit = HitText(e.Location);
            if (dragWords)
            {
                if (hit >= dragWordStart && hit <= dragWordEnd)
                {
                    anchor = dragWordStart;
                    caret = dragWordEnd;
                }
                else
                {
                    int a, b;
                    WordAt(e.Location, out a, out b);
                    if (hit < dragWordStart) { anchor = dragWordEnd; caret = Math.Min(a, hit); }
                    else { anchor = dragWordStart; caret = Math.Max(b, hit); }
                }
            }
            else caret = hit;
            Invalidate();
        }
        EnsureLayout();
        bool over = false;
        foreach (SelLine l in selLines)
        {
            if (e.Y >= l.Y && e.Y < l.Y + l.Height && e.X >= l.Block.X - 2 &&
                e.X <= l.Block.X + l.Xs[l.Xs.Length - 1] + 2) { over = true; break; }
        }
        Cursor desired = (over || selecting) ? Cursors.IBeam : Cursors.Default;
        if (Cursor != desired) Cursor = desired;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && selecting)
        {
            selecting = false;
            Capture = false;
        }
    }
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture) selecting = false;
    }
    protected override void OnResize(EventArgs e)
    {
        selLines = null;
        base.OnResize(e);
    }

    bool PaintSelection()
    {
        return SelEnd > SelStart;
    }

    void DrawSelection(Graphics g)
    {
        if (!PaintSelection()) return;
        EnsureLayout();
        Color accent = Theme.Accent[theme];
        Color fill = Color.FromArgb((accent.R + Px.Cream.R) / 2, (accent.G + Px.Cream.G) / 2, (accent.B + Px.Cream.B) / 2);
        using (var brush = new SolidBrush(fill))
        {
            foreach (SelLine l in selLines)
            {
                int a = Math.Max(SelStart, l.Block.Offset + l.Start);
                int b = Math.Min(SelEnd, l.Block.Offset + l.End);
                bool newline = SelEnd > l.Block.Offset + l.Block.Text.Length &&
                    SelStart <= l.Block.Offset + l.Block.Text.Length && l.End == l.Block.Text.Length;
                if (b <= a && !newline) continue;
                int x1 = l.Xs[Math.Max(0, Math.Min(l.End - l.Start, a - l.Block.Offset - l.Start))];
                int x2 = l.Xs[Math.Max(0, Math.Min(l.End - l.Start, b - l.Block.Offset - l.Start))];
                if (newline) x2 += 4;
                if (x2 > x1) g.FillRectangle(brush, l.Block.X + x1, l.Y, x2 - x1, l.Height);
            }
        }
    }
}
