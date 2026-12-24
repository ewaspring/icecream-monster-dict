// 冰淇淋怪兽查词机 · 奶油像素风素材（配色与「咔嚓拍立得」同一套）
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class Px
{
    public static readonly Color Cocoa = Color.FromArgb(0x4A, 0x32, 0x38);
    public static readonly Color CocoaSoft = Color.FromArgb(0x74, 0x54, 0x5C);
    public static readonly Color Cream = Color.FromArgb(0xFF, 0xF8, 0xF2);
    public static readonly Color CreamShade = Color.FromArgb(0xF2, 0xE0, 0xDA);
    public static readonly Color SakuraLight = Color.FromArgb(0xFF, 0xD9, 0xE3);
    public static readonly Color Sakura = Color.FromArgb(0xFF, 0xB7, 0xC8);
    public static readonly Color SakuraDeep = Color.FromArgb(0xFF, 0x7F, 0xA3);
    public static readonly Color MintLight = Color.FromArgb(0xB9, 0xEB, 0xD6);
    public static readonly Color Butter = Color.FromArgb(0xFF, 0xE9, 0xA8);
    public static readonly Color Hover = Color.FromArgb(0xFF, 0xEC, 0xF1);
    public static readonly Color Shadow = Color.FromArgb(0xD8, 0xBE, 0xC4);
    public static readonly Color Key = Color.FromArgb(0x01, 0x02, 0x03); // 透明色键
    public const int ShadowPad = 5;

    static readonly Dictionary<char, Color> Pal = new Dictionary<char, Color>
    {
        { 'O', Color.FromArgb(74, 50, 56) },
        { 'P', Color.FromArgb(255, 183, 200) },
        { 'p', Color.FromArgb(255, 217, 227) },
        { 'd', Color.FromArgb(240, 141, 166) },
        { 'C', Color.FromArgb(255, 248, 242) },
        { 'c', Color.FromArgb(240, 221, 212) },
        { 'W', Color.FromArgb(255, 255, 255) },
        { 'Y', Color.FromArgb(255, 224, 125) },
        { 'M', Color.FromArgb(132, 224, 186) },
        { 'B', Color.FromArgb(138, 200, 255) },
        { 'E', Color.FromArgb(56, 36, 44) },
        { 'K', Color.FromArgb(255, 156, 182) },
        { 'T', Color.FromArgb(244, 205, 150) },
        { 't', Color.FromArgb(222, 172, 112) },
        { 'u', Color.FromArgb(198, 146, 90) },
        { 'S', Color.FromArgb(255, 127, 163) },
        { 'R', Color.FromArgb(255, 93, 143) },
    };

    // 32x32 像素冰淇淋怪兽
        static readonly string[] Mascot32Grid = new string[]
        {
            "................................",
            "................................",
            "..........OOOOOOOOOO............",
            "........OOppPPPPPPPPO...........",
            ".......OpPPPPPPPPPPPPO..........",
            "......OpPPPWPPPPPPPPPPO.........",
            ".....OpPPPPWPPPPPPPPPPPO........",
            ".....OPPPPPPPPPPPPPPPPdO........",
            "....OPPPPPPPPPPPPPPPPPPdO.......",
            "....OPPPPPPPPPPPPPPPPPPPdO......",
            "...OdPPPPPPPPPPPPPPPPPPPPdO.....",
            "...OdPPEPPEPPPPPPPPEPPEPPdO.....",
            "...OdPPEWPEPPPPPPPPEWPEPPdO.....",
            "...OdPPPPPPOOPPPPOOPPPPPPdO.....",
            "...OdPKKPPPOOPPPPOOPPKKPPdO.....",
            "...OddPPPPPPPOOOOPPPPPPPddO.....",
            "..OdMMMPPPPPPPPPPPPPPPPBBBdO....",
            ".OdMMMMMMPPPPPPPPPPPPBBBBBBdO...",
            ".OdMMMMMMMMMMMMMMBBBBBBBBBBdO...",
            "..OdMMMMMMMMMMMMMBBBBBBBBBdO....",
            "...OOOOOOOOOOOOOOOOOOOOOOOO.....",
            "....OTTTTTTTTTTTTTTTTTTTTO......",
            "....OtTTuTTTTuTTTTuTTTTTtO......",
            ".....OtTTTuTTTTuTTTTuTTTtO......",
            ".....OuTTtTTTuTTTTuTTTtTuO......",
            "......OtTTtTTTuTTTTuTTTtO.......",
            ".......OtTtTTTuTTTTuTTtO........",
            ".......OuTTtTTTuTTTTuTuO........",
            "........OtTtTTTuTTTtTtO.........",
            ".........OtTtTTTuTTtTO..........",
            "..........OuTtTTuTtTO...........",
            "...........OOOOOOOOO............",
        };

    // 16x16 像素冰淇淋怪兽（托盘小图标专用手绘）
        static readonly string[] Mascot16Grid = new string[]
        {
            "................",
            "....OOOOOOO.....",
            "...OpPPPPPPO....",
            "..OpPPWPPPPPO...",
            "..OPPPPPPPPPdO..",
            ".OdPEPEPPPEPEdO.",
            ".OdPKPPPPPPKPdO.",
            ".OdPPPPPPPPPPdO.",
            "OdMMMMPPPPBBBBdO",
            ".OdMMMMMBBBBBBO.",
            "..OOOOOOOOOOOO..",
            "..OTTTTTTTTTTO..",
            "...OtTuTTuTTtO..",
            "....OtTuTuTtO...",
            ".....OtTuTtO....",
            "......OOOOO.....",
        };

    // 像素小喇叭
    static readonly string[] Speaker = new string[]
    {
        ".....OO....",
        "....OSO..O.",
        "OOOOSSO.O.O",
        "OSSSSSS.O.O",
        "OSSSSSS.O.O",
        "OOOOSSO.O.O",
        "....OSO..O.",
        ".....OO....",
    };

    // 像素小爱心
    static readonly string[] Heart = new string[]
    {
        "..OOO...OOO..",
        ".ORRRO.ORRRO.",
        "ORWRRROORRRRO",
        "ORWRRRRRRRRRO",
        "ORRRRRRRRRRRO",
        ".ORRRRRRRRRO.",
        "..ORRRRRRRO..",
        "...ORRRRRO...",
        "....ORRRO....",
        ".....ORO.....",
        "......O......",
    };

    static Bitmap mascot32, mascot16, speaker, heart;
    static readonly string[] Gear = new string[]
    {
        ".....OOOO.....",
        "..O..OYYO..O..",
        ".OYO.OYYO.OYO.",
        ".OYYOOYYOOYYO.",
        "..OYYYYYYYYO..",
        "OOYYYOOOYYYYOO",
        "OYYYYOYYOYYYYO",
        "OOYYYOOOYYYYOO",
        "..OYYYYYYYYO..",
        ".OYYOOYYOOYYO.",
        ".OYO.OYYO.OYO.",
        "..O..OYYO..O..",
        ".....OOOO.....",
    };
    static Bitmap gear;
    public static Bitmap GearIcon { get { if (gear == null) gear = Render(Gear); return gear; } }


    public static Bitmap Render(string[] grid)
    {
        int h = grid.Length, w = 0;
        foreach (string r in grid) if (r.Length > w) w = r.Length;
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < grid[y].Length; x++)
            {
                Color c;
                if (Pal.TryGetValue(grid[y][x], out c)) bmp.SetPixel(x, y, c);
            }
        return bmp;
    }

    static Bitmap FromB64(string s) { return new Bitmap(new MemoryStream(Convert.FromBase64String(s))); }
    const string Mascot32Png = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAADpElEQVR4nMWXXWgcVRiGn3NmFWlRFBRCjaSWbGHA3AwoE2Ii/mDD6l2xNiIxAW8UqxdapFB/ULEg6UULhWAL1RYsKpHSdlMFLyQ12FYotQhDY2VbLNK47pJkk8aE2fm8mNndrLuzO7Mr9MDAOTNnvvf5Xr4zcw602VKWLSnLlnbj3DJx3S5EeuRdbokDKcsWGT8p8ulJkYMnWnZCtSqe3rELlPgeKgEtPLP3EyYvnI0VM9bkUpZj21/AfKCzBiBbWGBk/0GAyCCRAVKWLekD+4KqEZzzPwG+MArQgtm1gWxhHpQwsudIJIhEVAAAsld9QS2Y/Y/4masAIJvB+eMaKCFfWIwcMpIDKcuW9J7XyuJ+1uH97PwCaGFk50RTFyI74MxeWwMA5oMdIQDAihc1bHQAs8+u2K0E5+KZoB9M0GB2d/jj24hcXdFrYPlyRVCB+fCjFREFLF3B+f1GsCogP78UKWxTzpRly9iHT1eyU5RFGl3Z/CIzmVk+fn+6YR00BEhZtqQnPwAFzqUfqyw3N3fUgLhoimhc0bhoZnNLuGh2Dh8NhQgFSFm2pI8PVwTWdZffEAW/XprGReOhcVEU0WxKduKuAXDRZHOLuGjGXhqvC1EXIGXZkj7li3tKlYO5EmSIJnHHJjwURfHF5/65zsxvfwYO+Pc6k124aHK5Aq5ojo6O1UCEFuH5KzmKgaVFFI/1v01vsofPp97xYZb/qsrUZR13dm/miQ2D9CZ72PXDPn65fB0RTWHuJp7U//GGAnQ99CRFFF4A0JvsAeDnmTxFFPcnN1YBiBh4YpTnrazew31d9yKS4Pb183hixAPILP+NfewmAN8P3c34uS/KQCKa1+3n2D6+OxDWfP3qe7xx+kt2TE4gYrCyavDiqXMAfDb4OAv5uXgAWVnP8efvQsRAXIO5wjIiCcQzEDHYe+Zb3uwfLM9/5cRpMk4mADTA0xx66lk8MZBVg5XV+tuFmiJMWbaMfrM/EEr4AYLL8xKVvhhVQOWxGHieAShuZJyq2EsLeZwDb1UVovqveJgj/3crQYQuw4nDwwB8d+wrtgxtKz9rZ7x1tHaPUHdtTF44q7aOHsGZnmLL0Dac6SmAtsb1xEMdWOvERy9vxOwbKN9zpqdij3cfuhr6KW66LTf7BqoyamXcqEX6G04cHm4pc7NvINT6UmvqQKkeWsm8mTjE3BXHcSKKOMQ8msWtgSgt9sGk9H1o5ETU7GMDrAUJexb3aPYvTrFEW+TY1YgAAAAASUVORK5CYII=";
    const string Mascot16Png = "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAABEUlEQVR4nGNgoDXwMrL472Vk8Z9szf+n7fr//8g1nIYw4tO8NaUJRcx7Th3DtnMnUPSw4NKMrhFZDtkQrAYwMDAwbO3JYWBgeAVhT5rHwPDrHMSwkiko6piwOr0nB1UQqhkbQPEPKaEN8waGF7auiUNwBDQYGD7cwNDsHbII0wVeRhb/UTQTAN4hixi2nTvBiOKCrWwaDN7SjgyWqroMx3dlMWxl00DVBJWrOTAJLoYRiFuf7sdpK7pmrAZ4r3jFUHNgEtz2aX5VDNP8qhgYGBgYag5MYvBe8QpFPUYsBM05zsDAwMAgIYbpkhevHBkYGBgY1qVY4o6FdSmWOL1AFPAysvh/blrE/+8Xp2Gl0dMKAAK1c+bphQ2gAAAAAElFTkSuQmCC";
    public static Bitmap Mascot32 { get { if (mascot32 == null) mascot32 = FromB64(Mascot32Png); return mascot32; } }
    public static Bitmap Mascot16 { get { if (mascot16 == null) mascot16 = FromB64(Mascot16Png); return mascot16; } }
    static Bitmap melt;
    const string MeltPng = "iVBORw0KGgoAAAANSUhEUgAAADAAAAAaCAYAAADxNd/XAAACCklEQVR4nO1WsU4cMRB9RhTkB9JTwnVOClcUFFfYBRRIJ51QiitQqgghCsQHRBQIISp0BQWgk4Io0niLKyhOFFtE24UPoEL8QOgmxcbGu/i49Z43gMRrvDuznnnPM/YaeEc1SC5IckEvzSMYhjhdXBNdXL8tEWXiTQiYiRnMheSC9M5+wab2tpFkKYuZpzEBPsQmDzQgwPR8efWNL3a+aCtiyPmIu1B72wDiVSNKEMkF6aOtoDnq20EtEXSzTmzx3M6buoXqkAcAfbQV3FJ0s05YOMvHf5iqApIL0j+/ThMCavU4qBLlCtQWEIO8QagIF4VJRESMsYmBJBe0Ozysk28svrc3a4mwe4CIyB3HoQnyALA7PKx1zAZVQHJBG5dXdfhVRn9tOagShVOoSvuMw8r8B/TXlqf+buPyylsJYyv7ZqsSlFyQHg0A3Hn96lM3J/jR7w/5ru/L3epAAXY0Var0H/jfV2A9GhRWXLc6wOkmdKuT+1sd66904uQr78Hpr3z88rlgVktd6NEAaqlrCRlblflunCRLmRVh7L9/2H3yrIBnyU+AS9hLPiCOK8IlD3gEuO1SN2lsmEoCTy+B9sXeJocnj965ucbJVcLDg31U7R4AFFtIckEF4mUYIU6gxjEhp2r3kGQpYxPJv2Kodg8zSZYyUxaDP/e3r/bZJZ9kKXuyB94KzB74C2tRLYUoD8dYAAAAAElFTkSuQmCC";
    public static Bitmap MeltIcon { get { if (melt == null) melt = FromB64(MeltPng); return melt; } }

    public static Bitmap SpeakerIcon { get { if (speaker == null) speaker = Render(Speaker); return speaker; } }
    public static Bitmap HeartIcon { get { if (heart == null) heart = Render(Heart); return heart; } }

    // 2026-12-23：「怎么这么虚啊」——不用 DrawImage 缩放（缩放会被插值糊掉），
    // 改成逐像素复制：每个原图像素 = 正好 scale×scale 个屏幕像素，透明像素不画，绝不产生半透明毛边。
    public static void Draw(Graphics g, Bitmap src, int x, int y, int scale)
    {
        if (src == null) return;
        for (int sy = 0; sy < src.Height; sy++)
            for (int sx = 0; sx < src.Width; sx++)
            {
                Color c = src.GetPixel(sx, sy);
                if (c.A < 128) continue;
                int dx = x + sx * scale, dy = y + sy * scale;
                using (var b = new SolidBrush(Color.FromArgb(255, c.R, c.G, c.B)))
                    g.FillRectangle(b, dx, dy, scale, scale);
            }
    }

    // 阶梯圆角像素矩形：外圈
    static void FillStepped(Graphics g, Brush b, Rectangle r, int cut)
    {
        g.FillRectangle(b, r.X + cut, r.Y, r.Width - 2 * cut, r.Height);
        g.FillRectangle(b, r.X, r.Y + cut, r.Width, r.Height - 2 * cut);
    }

    // 奶油卡片：像素投影 + 2px 可可描边 + 阶梯圆角 + 顶部高光
    public static void DrawCard(Graphics g, Rectangle full) { DrawCard(g, full, 0); }

    // 双层像素窗：外层马卡龙边框 + 主题色外框，内层奶油卡片由调用方画
    public static void DrawCard(Graphics g, Rectangle full, int t)
    {
        g.SmoothingMode = SmoothingMode.None;
        Rectangle r = new Rectangle(full.X, full.Y, full.Width - ShadowPad, full.Height - ShadowPad);
        using (var sh = new SolidBrush(Theme.ShadowTint[t]))
            FillStepped(g, sh, new Rectangle(r.X + ShadowPad, r.Y + ShadowPad, r.Width, r.Height), 4);
        using (var bd = new SolidBrush(Theme.Border[t]))
            FillStepped(g, bd, r, 4);
        Rectangle inner = new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
        using (var bg = new SolidBrush(Theme.Header[t]))
            FillStepped(g, bg, inner, 2);
        using (var hi = new SolidBrush(Color.FromArgb(150, 255, 255, 255)))
        {
            g.FillRectangle(hi, inner.X + 2, inner.Y, inner.Width - 4, 2);
            g.FillRectangle(hi, inner.X, inner.Y + 2, 2, inner.Height - 4);
        }
        // 四个阶梯圆角补上 2x2 的连接台阶
        using (var bd = new SolidBrush(Theme.Border[t]))
        {
            int R = r.Right, B = r.Bottom;
            g.FillRectangle(bd, r.X + 2, r.Y + 2, 2, 2);
            g.FillRectangle(bd, R - 4, r.Y + 2, 2, 2);
            g.FillRectangle(bd, r.X + 2, B - 4, 2, 2);
            g.FillRectangle(bd, R - 4, B - 4, 2, 2);
        }
    }

    // 内层奶油卡片：2px 主题色描边 + 阶梯圆角
    public static void DrawInner(Graphics g, Rectangle r, int t)
    {
        g.SmoothingMode = SmoothingMode.None;
        using (var bd = new SolidBrush(Theme.Border[t]))
        {
            FillStepped(g, bd, r, 4);
            g.FillRectangle(bd, r.X + 2, r.Y + 2, 2, 2);
            g.FillRectangle(bd, r.Right - 4, r.Y + 2, 2, 2);
            g.FillRectangle(bd, r.X + 2, r.Bottom - 4, 2, 2);
            g.FillRectangle(bd, r.Right - 4, r.Bottom - 4, 2, 2);
        }
        using (var bg = new SolidBrush(Cream))
            FillStepped(g, bg, new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), 2);
    }

    // 像素小胶囊
    public static void PixelPill(Graphics g, Rectangle r, Color border, Color fill)
    {
        using (var b = new SolidBrush(border))
        {
            g.FillRectangle(b, r.X + 2, r.Y, r.Width - 4, r.Height);
            g.FillRectangle(b, r.X, r.Y + 2, r.Width, r.Height - 4);
        }
        using (var b = new SolidBrush(fill))
            g.FillRectangle(b, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
    }

    static string uiFont;
    public static string UiFont
    {
        get
        {
            if (uiFont == null)
            {
                uiFont = "Microsoft YaHei UI";
                try
                {
                    using (var f = new Font("Microsoft YaHei UI", 10f))
                        if (!string.Equals(f.Name, "Microsoft YaHei UI", StringComparison.OrdinalIgnoreCase))
                            using (var f2 = new Font("Resource Han Rounded CN", 10f))
                                if (string.Equals(f2.Name, "Resource Han Rounded CN", StringComparison.OrdinalIgnoreCase)) uiFont = "Resource Han Rounded CN";
                }
                catch { }
            }
            return uiFont;
        }
    }

    public static Region CardRegion(Size size)
    {
        int w = size.Width - ShadowPad, h = size.Height - ShadowPad;
        var p = new GraphicsPath();
        p.FillMode = FillMode.Winding; // 重叠矩形要合并，否则 Alternate 会把中间挖空（空框 bug）
        p.AddRectangle(new Rectangle(4, 0, w - 8, h));
        p.AddRectangle(new Rectangle(2, 2, w - 4, h - 4));
        p.AddRectangle(new Rectangle(0, 4, w, h - 8));
        p.AddRectangle(new Rectangle(ShadowPad + 4, ShadowPad + 4, w - 8, h - 8));
        p.AddRectangle(new Rectangle(ShadowPad + 2, ShadowPad + 2, w - 4, h - 4));
        p.AddRectangle(new Rectangle(ShadowPad, ShadowPad + 4, w, h - 8));
        var reg = new Region(p);
        p.Dispose();
        return reg;
    }

    // 带顶部透明探头条的卡片区域：卡片形状整体下移 top，再并上探出的吉祥物矩形
    public static Region CardRegionWithTop(Size size, int top, int mx, int mw)
    {
        Region reg = CardRegion(new Size(size.Width, size.Height - top));
        reg.Translate(0, top);
        reg.Union(new Rectangle(mx, 0, mw, top + 8));
        return reg;
    }

    // 像素小按钮底：奶油底、2px 可可描边、右下 2px 像素投影
    public static void DrawPill(Graphics g, Rectangle b, Color fill, bool hover, bool pressed) { DrawPill(g, b, fill, hover, pressed, Cocoa); }
    public static void DrawPill(Graphics g, Rectangle b, Color fill, bool hover, bool pressed, Color border)
    {
        g.SmoothingMode = SmoothingMode.None;
        using (var sh = new SolidBrush(border))
            g.FillRectangle(sh, b.X + 3, b.Y + 3, b.Width - 2, b.Height - 2);
        int dx = pressed ? 2 : 0;
        Rectangle r = new Rectangle(b.X + dx, b.Y + dx, b.Width - 2, b.Height - 2);
        using (var bd = new SolidBrush(border))
        {
            g.FillRectangle(bd, r.X + 2, r.Y, r.Width - 4, r.Height);
            g.FillRectangle(bd, r.X, r.Y + 2, r.Width, r.Height - 4);
        }
        using (var f = new SolidBrush(hover ? Px.Hover : fill))
        {
            g.FillRectangle(f, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
        }
        using (var hi = new SolidBrush(Color.White))
            g.FillRectangle(hi, r.X + 2, r.Y + 2, r.Width - 4, 1);
    }

    static byte[] Png(Bitmap b)
    {
        using (var ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); return ms.ToArray(); }
    }

    public static void WriteIco(Stream output, params Bitmap[] bmps)
    {
        var pngs = new List<byte[]>();
        foreach (var b in bmps) pngs.Add(Png(b));
        using (var bw = new BinaryWriter(output, System.Text.Encoding.UTF8, true))
        {
            bw.Write((ushort)0); bw.Write((ushort)1); bw.Write((ushort)bmps.Length);
            int off = 6 + 16 * bmps.Length;
            for (int i = 0; i < bmps.Length; i++)
            {
                bw.Write((byte)(bmps[i].Width >= 256 ? 0 : bmps[i].Width));
                bw.Write((byte)(bmps[i].Height >= 256 ? 0 : bmps[i].Height));
                bw.Write((byte)0); bw.Write((byte)0);
                bw.Write((ushort)1); bw.Write((ushort)32);
                bw.Write((uint)pngs[i].Length); bw.Write((uint)off);
                off += pngs[i].Length;
            }
            foreach (var p in pngs) bw.Write(p);
        }
    }

    public static Icon TrayIcon()
    {
        using (var ms = new MemoryStream())
        {
            WriteIco(ms, Mascot16, Mascot32);
            ms.Position = 0;
            return new Icon(ms);
        }
    }
}
