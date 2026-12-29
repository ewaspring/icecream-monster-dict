// 冰淇淋怪兽查词机 · Windows 版
// 选中英文或中文，按 Ctrl+Alt+Y：英文弹中文意思，中文弹英文说法。
// Esc 或点别处关闭。来源：有道词典网页接口。与 yexian 上 ~/.local/bin/yexian-cidian 同一套逻辑和配色。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;

internal static class Program
{
    const int HotkeyId = 0x59C1;
    const uint MOD_ALT = 0x0001;
    const uint MOD_CONTROL = 0x0002;
    const uint MOD_SHIFT = 0x0004;
    const uint VK_Y = 0x59;
    const int WM_HOTKEY = 0x0312;
    const int WM_CLIPBOARDUPDATE = 0x031D;

    static Mutex mutex;
    static NotifyIcon tray;
    static HotkeyForm hidden;
    static PopupForm popup;
    static string outPath;

    static string HotkeyName = "Ctrl+Alt+Q";
    internal static AppSettings Cfg = new AppSettings();
    static ContextMenuStrip trayMenu;

    [STAThread]
    static int Main(string[] args)
    {
        bool cli = false;
        bool grab = false;
        try
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
            ServicePointManager.Expect100Continue = false;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Cfg = AppSettings.Load();
            Sound.Volume = Program.Cfg.volume;
            Sound.PreferSystem = Program.Cfg.source == "system";

            string once = null;
            string speakTest = null;
            string speakAccent = "us";
            bool stay = false;
            bool settingsOnly = false;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "--cli") cli = true;
                else if (a == "--grab") grab = true;
                else if (a == "--stay") stay = true;
                else if (a == "--theme" && i + 1 < args.Length) Program.Cfg.theme = args[++i];
                else if (a == "--settings") { settingsOnly = true; }
                else if (a == "--shot" && i + 1 < args.Length) shotPath = Path.GetFullPath(args[++i]);
                else if (a == "--hwnd" && i + 1 < args.Length)
                {
                    long hv;
                    if (long.TryParse(args[++i], out hv)) Selection.ForcedHwnd = new IntPtr(hv);
                }
                else if (a == "--out" && i + 1 < args.Length) outPath = args[++i];
                else if (a == "--once" && i + 1 < args.Length) once = args[++i];
                else if (a == "--probe" && i + 1 < args.Length) speakTest = args[++i];
                else if (a == "--accent" && i + 1 < args.Length) speakAccent = args[++i];
                else if (a == "--help" || a == "-h") { Help(); return 0; }
                else if (once == null && !a.StartsWith("-")) once = string.Join(" ", Slice(args, i));
            }

            if (speakTest != null)
            {
                string res = Sound.ProbeSilent(speakTest, speakAccent);
                WriteOut("speak " + speakTest, res);
                TryWriteConsole(res);
                return res.StartsWith("fail") ? 3 : 0;
            }

            if (grab)
            {
                string s = Selection.Get() ?? "";
                WriteOut("grab", s);
                TryWriteConsole(s);
                return 0;
            }

            if (cli)
            {
                string q = once ?? "";
                string body = LookupSafe(q);
                WriteOut(string.IsNullOrEmpty(q) ? "(empty)" : q, body);
                TryWriteConsole(body);
                return 0;
            }

            if (settingsOnly)
            {
                OpenSettings();
                if (settingsForm != null && shotPath != null)
                {
                    var tm = new System.Windows.Forms.Timer { Interval = 1500 };
                    tm.Tick += delegate { tm.Stop(); ShotForm(settingsForm, shotPath); settingsForm.Close(); };
                    tm.Start();
                }
                Application.Run();
                return 0;
            }

            if (once != null)
            {
                ShowPopup(once, LookupSafe(once), stay);
                Application.Run();
                return 0;
            }

            bool created;
            mutex = new Mutex(true, @"Local\XingXiaCidianMonster", out created);
            if (!created)
            {
                MessageBox.Show("冰淇淋怪兽查词机已经在运行了。\n选中文字，再按 Ctrl+Alt+Y 就可以查。",
                    "冰淇淋怪兽查词机", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            hidden = new HotkeyForm();
            if (!BindFirstFreeHotkey(hidden.Handle))
            {
                try { File.AppendAllText(LogPath(), DateTime.Now + " no free hotkey in candidate list" + Environment.NewLine, Encoding.UTF8); } catch { }
                try { File.WriteAllText(HotkeyFile(), "NONE", new UTF8Encoding(true)); } catch { }
                if (mutex != null) try { mutex.ReleaseMutex(); } catch { }
                return 2;
            }
            try { File.WriteAllText(HotkeyFile(), HotkeyName, new UTF8Encoding(true)); } catch { }

            tray = new NotifyIcon();
            tray.Icon = MakeIcon();
            tray.Text = "冰淇淋怪兽查词机  " + HotkeyName;
            tray.Visible = true;
            var menu = new ContextMenuStrip();
            menu.Items.Add("先选中文字，再按 " + HotkeyName + " 查词").Enabled = false;
            menu.Items.Add("试查「hello」", null, delegate { ShowPopup("hello", LookupSafe("hello")); });
            menu.Items.Add("设置", null, delegate { OpenSettings(); });
            menu.Items.Add("退出", null, delegate { Quit(); });
            trayMenu = menu;
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowPopup("查词", EmptyHint()); };

            Application.ApplicationExit += delegate { Cleanup(); };
            Application.Run(hidden);
            return 0;
        }
        catch (Exception ex)
        {
            try { File.AppendAllText(LogPath(), DateTime.Now + " " + ex + Environment.NewLine, Encoding.UTF8); } catch { }
            // winexe has no console; never pop a dialog for --cli or when the failure is just a missing handle
            if (!cli && !grab && Environment.UserInteractive)
            {
                try { MessageBox.Show("启动失败：" + ex.Message, "冰淇淋怪兽查词机"); } catch { }
            }
            return 1;
        }
    }

    static void Help()
    {
        TryWriteConsole("冰淇淋怪兽查词机");
        TryWriteConsole("  （无参数）常驻托盘，热键默认 Ctrl+Alt+Q（若被占用会自动换空闲键）");
        TryWriteConsole("  --once 词语   只弹一次结果");
        TryWriteConsole("  --cli 词语    只在终端打印，不弹窗");
        TryWriteConsole("  --out 文件    把结果也写到文件");
    }

    [DllImport("kernel32.dll")]
    static extern IntPtr GetConsoleWindow();

    static bool HasConsole()
    {
        try { return GetConsoleWindow() != IntPtr.Zero; }
        catch { return false; }
    }

    static void TryWriteConsole(string line)
    {
        if (!HasConsole()) return;
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine(line);
        }
        catch { }
    }


    static string EmptyHint()
    {
        return "先选中一个英文或中文的词、一句话，再按 " + HotkeyName;
    }

    static string HotkeyFile()
    {
        try { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hotkey.txt"); }
        catch { return Path.Combine(Path.GetTempPath(), "cidian-hotkey.txt"); }
    }

    struct HotkeyChoice
    {
        public uint Mod;
        public uint Vk;
        public string Name;
        public HotkeyChoice(uint mod, uint vk, string name) { Mod = mod; Vk = vk; Name = name; }
    }

    // Ctrl+Alt+Y / Ctrl+Alt+D / Ctrl+Shift+Y are already taken on this PC (error 1409).
    // Ctrl+Alt+L is reserved in the YexianHome design (not installed yet). Ctrl+F1 is Snipaste.
    static readonly HotkeyChoice[] Candidates = new HotkeyChoice[]
    {
        new HotkeyChoice(MOD_CONTROL | MOD_ALT, 0x51, "Ctrl+Alt+Q"),
        new HotkeyChoice(MOD_CONTROL | MOD_ALT, 0x55, "Ctrl+Alt+U"),
        new HotkeyChoice(MOD_CONTROL | MOD_ALT, 0x4A, "Ctrl+Alt+J"),
        new HotkeyChoice(MOD_CONTROL | MOD_ALT, 0x4B, "Ctrl+Alt+K"),
        new HotkeyChoice(MOD_CONTROL | MOD_ALT, 0x49, "Ctrl+Alt+I"),
        new HotkeyChoice(MOD_CONTROL | MOD_ALT, 0x4D, "Ctrl+Alt+M"),
        new HotkeyChoice(MOD_CONTROL | MOD_ALT | MOD_SHIFT, 0x59, "Ctrl+Alt+Shift+Y"),
    };

    static bool BindFirstFreeHotkey(IntPtr hwnd)
    {
        uint pm, pv; string pn;
        if (ParseHotkey(Program.Cfg.hotkey, out pm, out pv, out pn) && RegisterHotKey(hwnd, HotkeyId, pm, pv))
        {
            HotkeyName = pn;
            return true;
        }
        for (int i = 0; i < Candidates.Length; i++)
        {
            HotkeyChoice hk = Candidates[i];
            if (RegisterHotKey(hwnd, HotkeyId, hk.Mod, hk.Vk))
            {
                HotkeyName = hk.Name;
                return true;
            }
        }
        return false;
    }

    static string[] Slice(string[] a, int i)
    {
        var r = new string[a.Length - i];
        Array.Copy(a, i, r, 0, r.Length);
        return r;
    }

    static string LookupSafe(string s)
    {
        s = s ?? "";
        if (s.Length == 0) return EmptyHint();
        try
        {
            if (s.Length > 2000) s = s.Substring(0, 2000);
            return Lookup.Run(s);
        }
        catch (Exception e) { return "查词失败：" + e.Message; }
    }

    static void WriteOut(string q, string body)
    {
        if (string.IsNullOrEmpty(outPath)) return;
        File.WriteAllText(outPath, q + Environment.NewLine + "----" + Environment.NewLine + (body ?? "").Replace(Lookup.Mark.ToString(), "") + Environment.NewLine, new UTF8Encoding(true));
    }

    static void OnHotkey()
    {
        string s = Selection.Get();
        string body = LookupSafe(s);
        ShowPopup(string.IsNullOrEmpty(s) ? "查词" : s, body, false);
    }

    static string shotPath;

    internal static SettingsForm settingsForm;
    internal static void OpenSettings()
    {
        if (settingsForm != null && !settingsForm.IsDisposed) { settingsForm.Activate(); return; }
        settingsForm = new SettingsForm(Cfg);
        settingsForm.FormClosed += delegate
        {
            bool saved = settingsForm.Saved;
            var res = settingsForm.Result;
            settingsForm = null;
            if (saved)
            {
                string oldKey = Program.Cfg.hotkey;
                Cfg = res;
                Sound.Volume = Program.Cfg.volume;
                Sound.PreferSystem = Program.Cfg.source == "system";
                if (hidden != null && !hidden.IsDisposed && oldKey != Program.Cfg.hotkey)
                {
                    UnregisterHotKey(hidden.Handle, HotkeyId);
                    BindFirstFreeHotkey(hidden.Handle);
                    try { File.WriteAllText(HotkeyFile(), HotkeyName, new UTF8Encoding(true)); } catch { }
                    if (tray != null) tray.Text = "冰淇淋怪兽查词机  " + HotkeyName;
                }
            }
            if (hidden == null || hidden.IsDisposed) Application.Exit();
        };
        settingsForm.Show();
        if (shotPath == null) settingsForm.Activate();
    }

    static void ShotForm(Form f, string path)
    {
        try
        {
            f.Refresh();
            using (var bmp = new Bitmap(f.Width, f.Height))
            {
                f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        catch (Exception ex) { try { File.AppendAllText(LogPath(), ex.ToString()); } catch { } }
    }

    public static bool ParseHotkey(string text, out uint mod, out uint vk, out string name)
    {
        mod = 0; vk = 0; name = "";
        if (string.IsNullOrEmpty(text)) return false;
        string[] parts = text.Split('+');
        string key = "";
        foreach (string raw in parts)
        {
            string p = raw.Trim();
            string u = p.ToUpperInvariant();
            if (u == "CTRL" || u == "CONTROL") mod |= MOD_CONTROL;
            else if (u == "ALT") mod |= MOD_ALT;
            else if (u == "SHIFT") mod |= MOD_SHIFT;
            else key = p;
        }
        if (mod == 0 || key.Length == 0) return false;
        Keys k;
        if (key.Length == 1 && char.IsDigit(key[0])) k = (Keys)((int)Keys.D0 + (key[0] - '0'));
        else if (!Enum.TryParse<Keys>(key, true, out k)) return false;
        vk = (uint)k;
        name = text;
        return true;
    }

    static void ShowPopup(string word, string body, bool stay = false)
    {
        if (popup != null && !popup.IsDisposed)
        {
            try { popup.Deactivate -= PopupDeactivate; } catch { }
            try { popup.Close(); popup.Dispose(); } catch { }
            popup = null;
        }
        popup = new PopupForm(word, body);
        if (!stay) popup.Deactivate += PopupDeactivate;
        popup.FormClosed += delegate { if (popup != null) { popup = null; if (hidden == null || hidden.IsDisposed) Application.Exit(); } };
        WriteOut(word, body);
        if (shotPath != null)
        {
            popup.StartPosition = FormStartPosition.Manual;
            popup.Location = new Point(-6000, -6000);
            popup.ShowInTaskbar = false;
        }
        popup.Show();
        if (Program.Cfg.autoSpeak && shotPath == null)
        {
            string sw = Sound.CleanWord(word);
            if (sw.Length > 0 && sw != "查词") Sound.PlayAsync(sw, Sound.IsChinese(sw) ? "zh" : Program.Cfg.accent);
        }
        if (shotPath != null)
        {
            var tm = new System.Windows.Forms.Timer { Interval = 2500 };
            tm.Tick += delegate
            {
                tm.Stop();
                try
                {
                    popup.Refresh();
                    using (var bmp = new Bitmap(popup.Width, popup.Height))
                    {
                        popup.DrawToBitmap(bmp, new Rectangle(0, 0, popup.Width, popup.Height));
                        bmp.Save(shotPath, System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
                catch (Exception ex) { try { File.AppendAllText(LogPath(), ex.ToString()); } catch { } }
                popup.Close();
            };
            tm.Start();
            return;
        }
        popup.Activate();
        popup.BringToFront();
    }

    static void PopupDeactivate(object sender, EventArgs e)
    {
        var f = sender as Form;
        if (f != null && !f.IsDisposed) f.Close();
    }

    static void Quit()
    {
        Cleanup();
        Application.Exit();
    }

    static void Cleanup()
    {
        try { if (hidden != null && hidden.Handle != IntPtr.Zero) UnregisterHotKey(hidden.Handle, HotkeyId); } catch { }
        try { if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; } } catch { }
        try { if (mutex != null) { mutex.ReleaseMutex(); mutex.Dispose(); mutex = null; } } catch { }
    }

    static string LogPath()
    {
        try { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cidian.log"); }
        catch { return Path.Combine(Path.GetTempPath(), "cidian.log"); }
    }

    static Icon MakeIcon()
    {
        return Px.TrayIcon();
    }

    sealed class HotkeyForm : Form
    {
        public HotkeyForm()
        {
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            Opacity = 0;
            Size = new Size(1, 1);
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-4000, -4000);
        }
        protected override void SetVisibleCore(bool value) { base.SetVisibleCore(false); }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                try { OnHotkey(); }
                catch (Exception ex)
                {
                    try { File.AppendAllText(LogPath(), DateTime.Now + " hotkey " + ex + Environment.NewLine, Encoding.UTF8); } catch { }
                }
            }
            base.WndProc(ref m);
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try { UnregisterHotKey(Handle, HotkeyId); } catch { }
            base.OnFormClosing(e);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    static extern bool DestroyIcon(IntPtr handle);
}

internal static class Palette
{
    public static readonly Color Bg = Px.Cream;
    public static readonly Color Header = Theme.Header[0];
    public static readonly Color Title = Px.Cocoa;
    public static readonly Color Word = Px.Cocoa;
    public static readonly Color Body = Px.CocoaSoft;
    public static readonly Color Gold = Px.SakuraDeep;
    public static readonly Color Mint = Px.MintLight;
}

internal sealed class PopupForm : Form
{
    // ---- v3.1 紧凑版：默认宽 400，按内容自动贴合高度；可直接拖边框/右下角调整大小（不放设置里） ----
    const int DefaultCardW = 400;
    const int MinCardW = 320;
    const int MinWinH = 160;
    const int MaxAutoH = 420;     // 自动高度上限，超出就滚动
    const int HeaderH = 44;
    const int TopOver = 34;       // 顶部透明探头条，2 倍吉祥物（64×64）探出一半
    const int MascotScale = 2;
    const int BottomH = 54;       // 底部虚线 + 融化冰淇淋怪兽（2 倍，靠右放，不压字）
    const int BottomTight = 26;   // 短释义时底部最多向上收的像素（内容裁在虚线上方）
    int tight;
    const int PadX = 20;
    const int Grip = 7;           // 边缘拖拽判定宽度

    int cardW = DefaultCardW;
    bool userSizedH;
    int scrollY, maxScroll;
    readonly Panel wrap;
    readonly Panel view;
    readonly Panel bottomCover;
    readonly Panel dotLine;   // 底部虚线（左侧），只占虚线那两三行，不遮释义
    TextBox wordBox;
    Panel soundRowRef;
    SenseView senses;
    Label ukPhone, usPhone;
    readonly string speakWord;
    readonly bool showSound;
    readonly bool english;

    int TI { get { return Theme.Index(Program.Cfg.theme); } }
    int CardRight { get { return Width - Px.ShadowPad; } }
    int CardBottom { get { return Height - Px.ShadowPad; } }

    public PopupForm(string word, string body)
    {
        Text = "冰淇淋怪兽查词机";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = Program.Cfg.topMost;
        ShowInTaskbar = false;
        BackColor = Px.Key;
        TransparencyKey = Px.Key;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        Font = new Font(Px.UiFont, 11f);
        try { Icon = Px.TrayIcon(); } catch { }

        wrap = new Panel { Dock = DockStyle.Fill, BackColor = Px.Key };
        wrap.Paint += delegate(object s, PaintEventArgs e) { PaintChrome(e.Graphics); };
        view = new Panel { BackColor = Px.Cream };
        view.Paint += delegate(object s, PaintEventArgs e) { PaintView(e.Graphics); };

        string w = word ?? "";
        if (w.Length > 200) w = w.Substring(0, 200);
        w = w.Replace("\r", " ").Replace("\n", " ");

        float bigPt = Program.Cfg.fontSize == "small" ? 16f : Program.Cfg.fontSize == "large" ? 22f : 19f;
        wordBox = MakeSelectable(string.IsNullOrEmpty(w) ? "查词" : w,
            new Font(Px.UiFont, bigPt, FontStyle.Bold), Color.FromArgb(0x6B, 0x4A, 0x3F), 200);
        view.Controls.Add(wordBox);

        speakWord = Sound.CleanWord(word);
        showSound = speakWord.Length > 0 && speakWord != "查词";
        english = showSound && !Sound.IsChinese(speakWord);
        senses = new SenseView(body, Program.Cfg.BodyPt, TI, 200, 0);
        view.Controls.Add(senses);

        if (showSound)
        {
            soundRowRef = new Panel { BackColor = Px.Cream, Height = 28, Width = 200 };
            BuildSoundRow(soundRowRef, speakWord);
            view.Controls.Add(soundRowRef);
        }
        wrap.Controls.Add(view);
        // 底部装饰条盖在内容之上：内容超长滚动时也不会画到底部融化小怪兽上
        bottomCover = new Panel { BackColor = Px.Cream };   // 只盖右侧融化小怪兽那一块
        dotLine = new Panel { BackColor = Px.Cream };
        dotLine.Paint += delegate(object s, PaintEventArgs e) { PaintDots(e.Graphics); };
        bottomCover.Paint += delegate(object s, PaintEventArgs e) { PaintBottom(e.Graphics); };
        wrap.Controls.Add(bottomCover);
        bottomCover.BringToFront();
        wrap.Controls.Add(dotLine);
        dotLine.BringToFront();

        Controls.Add(wrap);
        LayoutAll(true);
        PlaceNearMouse();

        wrap.MouseDown += WrapMouseDown;
        wrap.MouseMove += WrapMouseMove;
        wrap.MouseUp += delegate { resizing = 0; wrap.Capture = false; };
        wrap.MouseDoubleClick += WrapDoubleClick;
        foreach (Control c in view.Controls)
        {
            c.MouseWheel += ViewWheel;
        }
        InitTextSelection();
        view.MouseWheel += ViewWheel;
        wrap.MouseWheel += ViewWheel;
        MouseWheel += ViewWheel;

        KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); };
        FormClosed += delegate { Sound.StopAll(); };
    }

    // ---------- 布局 ----------
    int ContentW { get { return cardW - 2 * PadX; } }

    int MeasureView()
    {
        int cw = ContentW;
        wordBox.Width = cw;
        wordBox.Height = Math.Max(wordBox.Font.Height + 4, FitHeight(wordBox, wordBox.Font));   // 变窄时能回缩，按内容重新贴合
        wordBox.Location = new Point(0, 10);
        int y = wordBox.Bottom;

        using (var mg = view.CreateGraphics()) senses.Height = senses.Measure(mg) + 4;

        if (showSound && english)
        {
            // 词不长时：词在左，英/美小喇叭紧跟在词右边同一行
            int oneLine = TextRenderer.MeasureText(wordBox.Text, wordBox.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            int sndW = SoundRowWidth();
            bool sameRow = oneLine + 14 + sndW <= cw && FitHeight(wordBox, wordBox.Font) <= wordBox.Font.Height + 16;
            if (sameRow)
            {
                wordBox.Width = oneLine + 8;
                soundRowRef.Width = sndW;
                soundRowRef.Location = new Point(oneLine + 14, wordBox.Top + Math.Max(0, (wordBox.Height - soundRowRef.Height) / 2) - 1);
                y = Math.Max(wordBox.Bottom, soundRowRef.Bottom);
            }
            else
            {
                soundRowRef.Width = cw;
                soundRowRef.Location = new Point(0, y + 6);
                y = soundRowRef.Bottom;
            }
        }
        else if (showSound)
        {
            soundRowRef.Width = cw;
            soundRowRef.Location = new Point(0, y + 6);
            y = soundRowRef.Bottom;
        }
        senses.Width = cw;
        senses.Location = new Point(0, y + 10);
        return senses.Bottom + 8;
    }

    int SoundRowWidth()
    {
        int w = 0;
        foreach (Control c in soundRowRef.Controls) w = Math.Max(w, c.Right);
        return w + 2;
    }

    void LayoutAll(bool autoH)
    {
        int viewH = MeasureView();
        int chrome = TopOver + HeaderH + BottomH;
        tight = 0;
        if (autoH && !userSizedH)
        {
            int want = chrome + viewH + Px.ShadowPad;
            // 短释义：底部装饰区往上收（融化小怪兽在右侧，和左侧释义并排），最多收 BottomTight
            tight = Math.Max(0, Math.Min(BottomTight, MaxAutoH - want + BottomTight));
            want -= tight;
            if (want > MaxAutoH) want = MaxAutoH;
            if (want < MinWinH) want = MinWinH;
            ClientSize = new Size(cardW + Px.ShadowPad, want);
        }
        int viewTop = TopOver + HeaderH;
        // 内容一律裁在底部虚线上方（虚线约在 CardBottom - 24）
        int viewBottom = CardBottom - 26;
        int vh = Math.Max(10, viewBottom - viewTop);
        view.Location = new Point(PadX, viewTop);
        view.Size = new Size(ContentW, vh);
        maxScroll = Math.Max(0, viewH - vh);
        if (maxScroll > 0 && tight > 0)
        {
            // 需要滚动时不收底部
            ClientSize = new Size(ClientSize.Width, Math.Min(MaxAutoH, ClientSize.Height + tight));
            tight = 0;
            viewBottom = CardBottom - 26;
            vh = Math.Max(10, viewBottom - viewTop);
            view.Size = new Size(ContentW, vh);
            maxScroll = Math.Max(0, viewH - vh);
        }
        if (scrollY > maxScroll) scrollY = maxScroll;
        ApplyScroll();
        int decoTop = CardBottom - 10 - BottomH;
        int meltW = Px.MeltIcon.Width * 2;
        int monsterLeft = 10 + (CardRight - 20) - 20 - meltW - 6;
        bottomCover.Location = new Point(monsterLeft, decoTop);
        bottomCover.Size = new Size(CardRight - 10 - monsterLeft, BottomH);
        bottomCover.BringToFront();
        bottomCover.Invalidate();
        int dotY = decoTop + BottomH - 2 - Px.MeltIcon.Height * 2 + Px.MeltIcon.Height * 2 - 12;
        dotLine.Location = new Point(10, dotY - 1);
        dotLine.Size = new Size(Math.Max(1, monsterLeft - 10), 4);
        dotLine.BringToFront();
        dotLine.Invalidate();
        wrap.Invalidate();
    }

    void ApplyScroll()
    {
        // MeasureView 刚按内容重新摆好，此时的 Top 就是基准位置
        foreach (Control c in view.Controls)
        {
            scrollBase[c] = c.Top;
            c.Top = c.Top - scrollY;
        }
        view.Invalidate();
    }
    readonly Dictionary<Control, int> scrollBase = new Dictionary<Control, int>();

    void ViewWheel(object sender, MouseEventArgs e)
    {
        if (maxScroll <= 0) return;
        scrollY = Math.Max(0, Math.Min(maxScroll, scrollY - Math.Sign(e.Delta) * 40));
        ApplyScroll();
    }

    // ---------- 绘制 ----------
    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Px.Key); }

    void PaintView(Graphics g)
    {
        g.Clear(Px.Cream);
        if (maxScroll > 0)
        {
            // 右侧像素滚动条
            int trackH = view.Height - 8;
            int thumbH = Math.Max(16, trackH * view.Height / (view.Height + maxScroll));
            int ty = 4 + (trackH - thumbH) * scrollY / Math.Max(1, maxScroll);
            using (var b = new SolidBrush(Theme.Accent[TI])) g.FillRectangle(b, view.Width - 4, ty, 3, thumbH);
        }
    }

    void PaintChrome(Graphics g)
    {
        int t = TI;
        g.Clear(Px.Key);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;

        int cw = CardRight, cb = CardBottom;
        Px.DrawCard(g, new Rectangle(0, TopOver, Width, Height - TopOver), t);
        using (var hl = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
            g.FillRectangle(hl, 6, TopOver + 4, cw - 12, 2);
        Rectangle inner = new Rectangle(8, TopOver + HeaderH, cw - 16, cb - (TopOver + HeaderH) - 8);
        Px.DrawInner(g, inner, t);

        // 2 倍像素冰淇淋怪兽，探出顶边一半
        Px.Draw(g, Px.Mascot32, 14, TopOver - 32, MascotScale);
        using (var f = new Font(Px.UiFont, 11f, FontStyle.Bold))
        {
            string title = "冰淇淋怪兽查词机";
            Size ts = TextRenderer.MeasureText(g, title, f, Size.Empty, TextFormatFlags.NoPadding);
            int tx = 14 + 32 * MascotScale + 10;
            int cy = TopOver + HeaderH / 2 + 1;
            TextRenderer.DrawText(g, title, f, new Point(tx, cy - ts.Height / 2), Theme.Ink[t], TextFormatFlags.NoPadding);
            Px.Draw(g, Px.HeartIcon, tx + ts.Width + 8, cy - Px.HeartIcon.Height / 2, 1);
        }
        Px.Draw(g, Px.GearIcon, cw - 30, TopOver + (HeaderH - 13) / 2 + 2, 1);

        // 右下角像素缩放手柄：三颗斜排小点
        using (var b = new SolidBrush(Theme.Border[t]))
        {
            int gx = cw - 8, gy = cb - 8;
            g.FillRectangle(b, gx - 3, gy - 3, 3, 3);
            g.FillRectangle(b, gx - 8, gy - 3, 3, 3);
            g.FillRectangle(b, gx - 3, gy - 8, 3, 3);
            g.FillRectangle(b, gx - 13, gy - 3, 3, 3);
            g.FillRectangle(b, gx - 8, gy - 8, 3, 3);
            g.FillRectangle(b, gx - 3, gy - 13, 3, 3);
        }
    }

    void PaintDots(Graphics g)
    {
        g.Clear(Px.Cream);
        // 与融化小怪兽底部虚线对齐：整条虚线在 dotLine 里的 y = 1
        int coverW = CardRight - 20;
        int meltW = Px.MeltIcon.Width * 2;
        int mxFull = coverW - 20 - meltW;
        using (var b = new SolidBrush(Theme.Accent[TI]))
            for (int x = 14; x < mxFull - 8; x += 6)
                if (x - 4 >= 0 && x - 4 + 3 <= dotLine.Width) g.FillRectangle(b, x - 4, 1, 3, 2);
    }

    void PaintBottom(Graphics g)
    {

        int cw = bottomCover.Width, cb = bottomCover.Height;
        // 底部：像素虚线 + 靠右趴着融化的冰淇淋怪兽（给右下角缩放手柄留位置）
        {
            Bitmap m = Px.MeltIcon;
            int mw = m.Width * 2, mh = m.Height * 2;
            int mx = 6;
            int my = cb - 2 - mh;
            Px.Draw(g, m, mx, my, 2);
        }

    }

    Rectangle GearRect { get { return new Rectangle(CardRight - 38, TopOver + (HeaderH - 13) / 2 - 6, 30, 28); } }

    // ---------- 拖边框调整大小 / 拖动窗口 ----------
    int resizing;           // 位标记：1 左 2 右 4 上 8 下
    Point resizeStart, startLoc;
    Size startSize;

    int HitEdge(Point p)
    {
        int e = 0;
        int cw = CardRight, cb = CardBottom;
        if (p.X > cw + Px.ShadowPad || p.Y > cb + Px.ShadowPad) return 0;
        if (p.X <= Grip) e |= 1;
        if (p.X >= cw - Grip) e |= 2;
        if (p.Y >= TopOver - 2 && p.Y <= TopOver + Grip) e |= 4;
        if (p.Y >= cb - Grip) e |= 8;
        // 右下角加大判定区（手柄）
        if (p.X >= cw - 20 && p.Y >= cb - 20 && p.X <= cw + Px.ShadowPad && p.Y <= cb + Px.ShadowPad) e = 2 | 8;
        return e;
    }

    static Cursor CursorFor(int e)
    {
        if (e == (2 | 8) || e == (1 | 4)) return Cursors.SizeNWSE;
        if (e == (1 | 8) || e == (2 | 4)) return Cursors.SizeNESW;
        if ((e & 3) != 0) return Cursors.SizeWE;
        if ((e & 12) != 0) return Cursors.SizeNS;
        return Cursors.Default;
    }

    void WrapMouseMove(object sender, MouseEventArgs e)
    {
        if (resizing != 0)
        {
            Point now = Cursor.Position;
            int dx = now.X - resizeStart.X, dy = now.Y - resizeStart.Y;
            int nx = startLoc.X, ny = startLoc.Y, nw = startSize.Width, nh = startSize.Height;
            if ((resizing & 2) != 0) nw = startSize.Width + dx;
            if ((resizing & 1) != 0) { nw = startSize.Width - dx; nx = startLoc.X + dx; }
            if ((resizing & 8) != 0) nh = startSize.Height + dy;
            if ((resizing & 4) != 0) { nh = startSize.Height - dy; ny = startLoc.Y + dy; }
            int minW = MinCardW + Px.ShadowPad;
            if (nw < minW) { if ((resizing & 1) != 0) nx -= minW - nw; nw = minW; }
            if (nh < MinWinH) { if ((resizing & 4) != 0) ny -= MinWinH - nh; nh = MinWinH; }
            var wa = Screen.FromControl(this).WorkingArea;
            if (nw > wa.Width) nw = wa.Width;
            if (nh > wa.Height) nh = wa.Height;
            bool hChanged = nh != Height;
            if (hChanged || (resizing & 12) != 0) userSizedH = true;
            cardW = nw - Px.ShadowPad;
            Bounds = new Rectangle(nx, ny, nw, nh);
            LayoutAll(false);
            return;
        }
        wrap.Cursor = CursorFor(HitEdge(e.Location));
    }

    void WrapMouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        int edge = HitEdge(e.Location);
        if (edge != 0)
        {
            resizing = edge;
            resizeStart = Cursor.Position;
            startLoc = Location;
            startSize = Size;
            wrap.Capture = true;
            return;
        }
        if (GearRect.Contains(e.Location)) { Program.OpenSettings(); return; }
        if (e.Y < TopOver + HeaderH && e.X >= 0 && e.X <= CardRight) DragWindowStart();
    }

    void WrapDoubleClick(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        // 双击边角手柄或标题栏：恢复默认宽度 + 自动高度
        bool onGrip = e.X >= CardRight - 20 && e.Y >= CardBottom - 20;
        bool onTitle = e.Y >= TopOver && e.Y < TopOver + HeaderH;
        if (!onGrip && !onTitle) return;
        cardW = DefaultCardW;
        userSizedH = false;
        scrollY = 0;
        LayoutAll(true);
        PlaceNearMouse();
    }

    void DragWindowStart()
    {
        ReleaseCapture();
        SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
    }

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    // ---------- 选取和复制查词结果 ----------
    ContextMenuStrip copyMenu;

    void InitTextSelection()
    {
        wordBox.HideSelection = false;
        senses.SelectionStarting += delegate { wordBox.Select(wordBox.SelectionStart, 0); };
        wordBox.MouseDown += delegate
        {
            senses.ClearSelection();
        };
        wordBox.Enter += delegate { senses.ClearSelection(); };

        copyMenu = new ContextMenuStrip();
        copyMenu.ShowImageMargin = false;
        copyMenu.BackColor = Px.Cream;
        copyMenu.ForeColor = SenseView.TextMain;
        copyMenu.Font = new Font(Px.UiFont, 10.5f);
        copyMenu.Renderer = new CopyMenuRenderer(this);
        var copy = new ToolStripMenuItem("复制");
        copy.Click += delegate { CopySelection(); };
        copyMenu.Items.Add(copy);
        wordBox.ContextMenuStrip = copyMenu;
        senses.ContextMenuStrip = copyMenu;

        wordBox.MouseDown += delegate(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && wordBox.SelectionLength == 0) wordBox.SelectAll();
        };
        copyMenu.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (copyMenu.SourceControl == wordBox && wordBox.SelectionLength == 0) wordBox.SelectAll();
            if (CurrentSelection().Length == 0) e.Cancel = true;
        };
        FormClosed += delegate { if (copyMenu != null) copyMenu.Dispose(); };
    }

    string CurrentSelection()
    {
        string translated = senses.SelectedText;
        string originalWord = wordBox.SelectedText;
        if (originalWord.Length > 0 && translated.Length > 0) return originalWord + "\r\n" + translated;
        return translated.Length > 0 ? translated : originalWord;
    }

    void CopySelection()
    {
        string text = CurrentSelection();
        if (string.IsNullOrEmpty(text)) return;
        try { Clipboard.SetDataObject(text, true, 5, 40); }
        catch (ExternalException) { }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (HandleSelectionKey(keyData)) return true;
        return base.ProcessCmdKey(ref msg, keyData);
    }

    bool HandleSelectionKey(Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.A))
        {
            if (senses.Focused)
            {
                wordBox.Select(0, 0);
                senses.SelectAllText();
            }
            else if (wordBox.Focused)
            {
                senses.ClearSelection();
                wordBox.SelectAll();
            }
            else
            {
                senses.Focus();
                wordBox.SelectAll();
                senses.SelectAllText();
            }
            return true;
        }
        if (keyData == (Keys.Control | Keys.C) || keyData == (Keys.Control | Keys.Insert))
        {
            CopySelection();
            return true;
        }
        return false;
    }

    sealed class CopyMenuColors : ProfessionalColorTable
    {
        readonly PopupForm owner;
        public CopyMenuColors(PopupForm owner) { this.owner = owner; UseSystemColors = false; }
        public override Color ToolStripDropDownBackground { get { return Px.Cream; } }
        public override Color MenuBorder { get { return Theme.Border[owner.TI]; } }
        public override Color MenuItemBorder { get { return Theme.Header[owner.TI]; } }
        public override Color MenuItemSelected { get { return Theme.Header[owner.TI]; } }
    }

    sealed class CopyMenuRenderer : ToolStripProfessionalRenderer
    {
        public CopyMenuRenderer(PopupForm owner) : base(new CopyMenuColors(owner)) { RoundedEdges = false; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = SenseView.TextMain;
            base.OnRenderItemText(e);
        }
    }

    // ---------- 发音行 ----------
    void BuildSoundRow(Panel row, string speakWord)
    {
        var phoneFont = new Font("Segoe UI", 9.5f);
        if (Sound.IsChinese(speakWord))
        {
            var b = new SpeakerButton("");
            b.Location = new Point(0, 0);
            b.Click += delegate { Sound.PlayAsync(speakWord, "zh"); };
            row.Controls.Add(b);
            return;
        }
        ukPhone = new Label { AutoSize = true, Font = phoneFont, ForeColor = Px.CocoaSoft, BackColor = Px.Cream, Text = "" };
        usPhone = new Label { AutoSize = true, Font = phoneFont, ForeColor = Px.CocoaSoft, BackColor = Px.Cream, Text = "" };
        var ukBtn = new SpeakerButton("英");
        var usBtn = new SpeakerButton("美");
        ukBtn.Click += delegate { Sound.PlayAsync(speakWord, "uk"); };
        usBtn.Click += delegate { Sound.PlayAsync(speakWord, "us"); };
        row.Controls.Add(ukBtn);
        row.Controls.Add(ukPhone);
        row.Controls.Add(usBtn);
        row.Controls.Add(usPhone);

        Action layout = delegate
        {
            int cx = 0;
            ukBtn.Location = new Point(cx, 0);
            cx += ukBtn.Width + 6;
            ukPhone.Location = new Point(cx, (row.Height - ukPhone.Height) / 2);
            if (ukPhone.Text.Length > 0) cx += ukPhone.Width + 12;
            usBtn.Location = new Point(cx, 0);
            cx += usBtn.Width + 6;
            usPhone.Location = new Point(cx, (row.Height - usPhone.Height) / 2);
        };
        layout();

        Sound.FetchPhonesAsync(speakWord, delegate(string uk, string us)
        {
            try
            {
                if (row.IsDisposed || !row.IsHandleCreated) return;
                row.BeginInvoke((Action)delegate
                {
                    if (row.IsDisposed) return;
                    if (!string.IsNullOrEmpty(uk)) ukPhone.Text = "/" + uk + "/";
                    if (!string.IsNullOrEmpty(us)) usPhone.Text = "/" + us + "/";
                    layout();
                    LayoutAll(true);
                });
            }
            catch { }
        });
    }

    const int EM_GETLINECOUNT = 0x00BA;
    [DllImport("user32.dll")] static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    // 用控件自己的换行结果数行数，高度永远够放下全部文字
    static int FitHeight(TextBoxBase t, Font font)
    {
        IntPtr h = t.Handle; // 强制创建句柄
        int lines = SendMessageW(h, EM_GETLINECOUNT, IntPtr.Zero, IntPtr.Zero).ToInt32();
        if (lines < 1) lines = 1;
        int lineH = TextRenderer.MeasureText("国Ag", font, Size.Empty, TextFormatFlags.NoPadding).Height;
        try
        {
            Point p0 = t.GetPositionFromCharIndex(0);
            if (t.TextLength > 0)
            {
                // 用相邻两行的 y 差估计真实行高
                for (int i = 1; i < t.TextLength; i++)
                {
                    Point pi = t.GetPositionFromCharIndex(i);
                    if (pi.Y > p0.Y) { lineH = Math.Max(lineH, pi.Y - p0.Y); break; }
                }
            }
        }
        catch { }
        int byLines = lines * lineH + 8;
        // 再用 GDI 按控件宽度量一遍整段文字，取较大值，保证最后一行不被切掉
        int byMeasure = 0;
        try
        {
            string txt = t.Text ?? "";
            if (txt.EndsWith("\n")) txt += " ";
            var sz = TextRenderer.MeasureText(txt.Length == 0 ? " " : txt, font, new Size(Math.Max(10, t.ClientSize.Width - 2), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);
            int n = Math.Max(1, txt.Replace("\r", "").Split('\n').Length);
            byMeasure = sz.Height + 8 + (t is RichTextBox ? 4 * n : 0);
        }
        catch { }
        return Math.Max(byLines, byMeasure) + 4;
    }

    static RichTextBox MakeRich(string body, Font font, Color color, int width)
    {
        var t = new RichTextBox
        {
            Font = font,
            ForeColor = color,
            BackColor = Px.Cream,
            BorderStyle = BorderStyle.None,
            ReadOnly = true,
            Multiline = true,
            WordWrap = true,
            TabStop = false,
            ScrollBars = RichTextBoxScrollBars.None,
            DetectUrls = false,
            Width = width
        };
        var bold = new Font(font, FontStyle.Bold);
        string[] lines = (body ?? "").Replace("\r", "").Split('\n');
        bool first = true;
        bool prevHead = false;
        foreach (string raw in lines)
        {
            string line = raw;
            bool head = line.Length >= 2 && line[0] == Lookup.Mark;
            if (head) line = line.Replace(Lookup.Mark.ToString(), "");
            if (!first)
            {
                t.AppendText("\r\n");
                if (head && !prevHead) t.AppendText("\r\n");
            }
            first = false;
            t.SelectionStart = t.TextLength;
            t.SelectionLength = 0;
            t.SelectionFont = head ? bold : font;
            t.SelectionColor = head ? Px.SakuraDeep : color;
            t.AppendText(line.Replace("\n", "\r\n"));
            prevHead = head;
        }
        t.Height = Math.Max(font.Height + 6, FitHeight(t, font) + (bold.Height - font.Height > 0 ? 0 : 0));
        // 粗体标题行可能略高，多留一点
        t.Height += 4;
        return t;
    }

    static string Crlf(string text)
    {
        return (text ?? "").Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
    }

    static TextBox MakeSelectable(string text, Font font, Color color, int width)
    {
        text = Crlf(text);
        var t = new TextBox
        {
            Text = text,
            Font = font,
            ForeColor = color,
            BackColor = Px.Cream,
            BorderStyle = BorderStyle.None,
            ReadOnly = true,
            Multiline = true,
            WordWrap = true,
            TabStop = false,
            Width = width
        };
        t.Height = Math.Max(font.Height + 6, FitHeight(t, font));
        return t;
    }

    void PlaceNearMouse()
    {
        var pt = Cursor.Position;
        var wa = Screen.FromPoint(pt).WorkingArea;
        int x = pt.X + 12;
        int y = pt.Y + 12;
        if (x + Width > wa.Right) x = wa.Right - Width - 8;
        if (y + Height > wa.Bottom) y = wa.Bottom - Height - 8;
        if (x < wa.Left) x = wa.Left + 8;
        if (y < wa.Top) y = wa.Top + 8;
        Location = new Point(x, y);
    }
}

internal static class Selection
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern IntPtr GetFocus();
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    const int INPUT_KEYBOARD = 1;
    const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    const uint KEYEVENTF_KEYUP = 0x0002;
    const int WM_COPY = 0x0301;
    const int VK_SHIFT = 0x10;
    const int VK_CONTROL = 0x11;
    const int VK_MENU = 0x12;
    const int VK_LWIN = 0x5B;
    const int VK_RWIN = 0x5C;
    const int VK_LSHIFT = 0xA0;
    const int VK_RSHIFT = 0xA1;
    const int VK_LCONTROL = 0xA2;
    const int VK_RCONTROL = 0xA3;
    const int VK_LMENU = 0xA4;
    const int VK_RMENU = 0xA5;
    const int VK_C = 0x43;
    const int VK_Q = 0x51;

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT
    {
        public int type;
        public InputUnion u;
    }
    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    public static IntPtr ForcedHwnd = IntPtr.Zero;

    public static string Get()
    {
        IntPtr fg = ForcedHwnd != IntPtr.Zero ? ForcedHwnd : GetForegroundWindow();
        uint pid;
        uint fgTid = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out pid) : 0;
        uint myTid = GetCurrentThreadId();
        bool attached = false;
        if (fgTid != 0 && fgTid != myTid)
            attached = AttachThreadInput(myTid, fgTid, true);
        try
        {
            if (fg != IntPtr.Zero) SetForegroundWindow(fg);
            string uia = TryUia();
            if (!string.IsNullOrWhiteSpace(uia)) return TrimLimit(uia);

            IDataObject saved = null;
            try { saved = CloneClipboard(); } catch { }
            uint seq = GetClipboardSequenceNumber();
            try
            {
                WaitModifiersUp(300);
                ReleaseModifiers();
                Thread.Sleep(80);

                IntPtr focus = IntPtr.Zero;
                try { focus = GetFocus(); } catch { }
                if (focus != IntPtr.Zero)
                {
                    try { SendMessage(focus, WM_COPY, IntPtr.Zero, IntPtr.Zero); } catch { }
                }
                else if (fg != IntPtr.Zero)
                {
                    try { SendMessage(fg, WM_COPY, IntPtr.Zero, IntPtr.Zero); } catch { }
                }
                if (WaitSeq(seq, 200))
                {
                    string t = ReadClipboardText(seq);
                    if (t != null) return t;
                }

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    seq = GetClipboardSequenceNumber();
                    SendCtrlC();
                    if (WaitSeq(seq, 500))
                    {
                        string t = ReadClipboardText(seq);
                        if (t != null) return t;
                    }
                    Thread.Sleep(60);
                }
                return "";
            }
            finally
            {
                try { RestoreClipboard(saved); } catch { }
            }
        }
        finally
        {
            if (attached) try { AttachThreadInput(myTid, fgTid, false); } catch { }
        }
    }

    static string TrimLimit(string text)
    {
        text = (text ?? "").Trim();
        if (text.Length > 2000) text = text.Substring(0, 2000);
        return text;
    }

    // Only accept clipboard text if the sequence number changed (do not use stale clipboard as the query).
    static string ReadClipboardText(uint seqBefore)
    {
        if (GetClipboardSequenceNumber() == seqBefore) return null;
        try
        {
            if (!Clipboard.ContainsText()) return null;
            return TrimLimit(Clipboard.GetText() ?? "");
        }
        catch { return null; }
    }

    static bool WaitSeq(uint seq, int timeoutMs)
    {
        int slept = 0;
        while (slept < timeoutMs)
        {
            if (GetClipboardSequenceNumber() != seq) return true;
            Thread.Sleep(20);
            slept += 20;
        }
        return GetClipboardSequenceNumber() != seq;
    }

    static bool IsDown(int vk)
    {
        return (GetAsyncKeyState(vk) & 0x8000) != 0;
    }

    static void WaitModifiersUp(int timeoutMs)
    {
        int slept = 0;
        while (slept < timeoutMs)
        {
            if (!IsDown(VK_MENU) && !IsDown(VK_LMENU) && !IsDown(VK_RMENU)
                && !IsDown(VK_SHIFT) && !IsDown(VK_LSHIFT) && !IsDown(VK_RSHIFT)
                && !IsDown(VK_LWIN) && !IsDown(VK_RWIN)
                && !IsDown(VK_CONTROL) && !IsDown(VK_LCONTROL) && !IsDown(VK_RCONTROL)
                && !IsDown(VK_Q))
                return;
            Thread.Sleep(20);
            slept += 20;
        }
    }

    static void ReleaseModifiers()
    {
        // Inject key-up so a still-held Ctrl+Alt+Q is not seen as Ctrl+Alt+C.
        Key(VK_MENU, true, false);
        Key(VK_LMENU, true, false);
        Key(VK_RMENU, true, true);
        Key(VK_SHIFT, true, false);
        Key(VK_LSHIFT, true, false);
        Key(VK_RSHIFT, true, false);
        Key(VK_LWIN, true, true);
        Key(VK_RWIN, true, true);
        Key(VK_CONTROL, true, false);
        Key(VK_LCONTROL, true, false);
        Key(VK_RCONTROL, true, true);
        Key(VK_Q, true, false);
    }

    static void SendCtrlC()
    {
        Key(VK_CONTROL, false, false);
        Key(VK_C, false, false);
        Key(VK_C, true, false);
        Key(VK_CONTROL, true, false);
    }

    static void Key(int vk, bool up, bool extended)
    {
        var inp = new INPUT();
        inp.type = INPUT_KEYBOARD;
        inp.u.ki.wVk = (ushort)vk;
        inp.u.ki.wScan = 0;
        uint flags = 0;
        if (up) flags |= KEYEVENTF_KEYUP;
        if (extended) flags |= KEYEVENTF_EXTENDEDKEY;
        inp.u.ki.dwFlags = flags;
        SendInput(1, new INPUT[] { inp }, Marshal.SizeOf(typeof(INPUT)));
    }

    static string TryUia()
    {
        try
        {
            AutomationElement focused = AutomationElement.FocusedElement;
            string t = TextFrom(focused);
            if (!string.IsNullOrWhiteSpace(t)) return t;
            IntPtr fg = GetForegroundWindow();
            if (fg != IntPtr.Zero)
            {
                t = TextFrom(AutomationElement.FromHandle(fg));
                if (!string.IsNullOrWhiteSpace(t)) return t;
            }
        }
        catch { }
        return null;
    }

    static string TextFrom(AutomationElement el)
    {
        if (el == null) return null;
        try
        {
            object pat;
            if (el.TryGetCurrentPattern(TextPattern.Pattern, out pat))
            {
                TextPattern tp = (TextPattern)pat;
                TextPatternRange[] ranges = tp.GetSelection();
                if (ranges != null && ranges.Length > 0)
                {
                    string s = ranges[0].GetText(2000);
                    if (!string.IsNullOrWhiteSpace(s)) return s;
                }
            }
        }
        catch { }
        return null;
    }

    static IDataObject CloneClipboard()
    {
        IDataObject src = null;
        try { src = Clipboard.GetDataObject(); } catch { return null; }
        if (src == null) return null;
        var clone = new DataObject();
        string[] fmts;
        try { fmts = src.GetFormats(); } catch { return null; }
        if (fmts == null) return null;
        foreach (string f in fmts)
        {
            try
            {
                object d = src.GetData(f, false);
                if (d != null) clone.SetData(f, d);
            }
            catch { }
        }
        return clone;
    }

    static void RestoreClipboard(IDataObject saved)
    {
        if (saved == null)
        {
            try { Clipboard.Clear(); } catch { }
            return;
        }
        try { Clipboard.SetDataObject(saved, true, 5, 50); } catch { }
    }
}

internal static class Lookup
{
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };
    static readonly Regex Zh = new Regex(@"[\u3400-\u9fff\uf900-\ufaff]");

    public static string Run(string s)
    {
        s = (s ?? "").Trim();
        if (s.Length == 0) return "没查到";
        if (Zh.IsMatch(s)) return LookupZh(s);
        string body = LookupEn(s);
        if (!IsMiss(body, s)) return body;
        if (!SplitRe.IsMatch(s)) return body;
        // 带连字符、破折号、斜杠或空格：先把分隔符换成空格，整段再查一次
        string spaced = Spaces.Replace(SplitRe.Replace(s, " "), " ").Trim();
        if (spaced.Length > 0 && !string.Equals(spaced, s, StringComparison.Ordinal))
        {
            string whole = LookupEn(spaced);
            if (!IsMiss(whole, spaced)) return whole;
        }
        // 还是没有：拆成几部分，每部分各查一次
        var parts = new List<string>();
        foreach (string p in SplitRe.Split(s))
        {
            string q = p.Trim().Trim(',', '.', ';', ':', '!', '?', '(', ')', '[', ']', '"');
            if (q.Length > 0 && !parts.Contains(q)) parts.Add(q);
        }
        if (parts.Count < 2) return body;
        var sb = new StringBuilder();
        int found = 0;
        foreach (string p in parts)
        {
            string d = Zh.IsMatch(p) ? LookupZh(p) : LookupEn(p);
            bool miss = IsMiss(d, p);
            if (!miss) found++;
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(Mark).Append(p).Append(Mark).Append('\n').Append(miss ? "没查到" : d.Trim());
        }
        if (found == 0) return "没查到";
        return sb.ToString();
    }

    public const char Mark = '\u0002';
    static readonly Regex SplitRe = new Regex(@"[\s\-\u2010-\u2015\u2212/\uFF0F\uFF0D]+");
    static readonly Regex Spaces = new Regex(@"\s+");

    static bool IsMiss(string body, string q)
    {
        if (string.IsNullOrWhiteSpace(body)) return true;
        string b = body.Trim();
        if (b == "没查到" || b.StartsWith("查词失败")) return true;
        // 只原样返回了查询本身，也算没查到
        string norm = SplitRe.Replace(b, "-").ToLowerInvariant();
        string qn = SplitRe.Replace((q ?? "").Trim(), "-").ToLowerInvariant();
        if (norm == qn) return true;
        return false;
    }

    static string LookupEn(string s)
    {
        bool shortQ = s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length <= 6 && s.Length < 60;
        ArrayList ents = null;
        if (shortQ)
        {
            object a = Get("https://dict.youdao.com/suggest?" + Enc(new Dictionary<string, string> { { "q", s }, { "num", "5" }, { "doctype", "json" } }));
            ents = GetList(GetPath(a, "data", "entries"));
            var hit = HitEntry(ents, s, true);
            if (hit != null)
            {
                string ex = ((string)DictGet(hit, "explain") ?? "").Replace("; ", "\n");
                // 2026-12-23：suggest 的释义会被截成「…亦用于 go 加介词/副词...」，
                // 被截断时改用 jsonapi 的完整 ec 释义。
                if (IsCut(ex))
                {
                    string full = FullEc(s);
                    if (!string.IsNullOrEmpty(full)) return full;
                }
                return ex;
            }
            if (!s.Contains(" ") && ents != null && ents.Count > 0) return JoinEntries(ents, 3);
        }
        byte[] data = Encoding.UTF8.GetBytes(Enc(new Dictionary<string, string> {
            {"q", s}, {"le", "en"}, {"t", "1"}, {"client", "web"}, {"keyfrom", "webdict"}
        }));
        for (int i = 0; i < 3; i++)
        {
            object a = Post("https://dict.youdao.com/jsonapi_s?doctype=json&jsonversion=4", data);
            object f = DictGet(a, "fanyi") ?? new Dictionary<string, object>();
            string tran = Str(DictGet(f, "tran"));
            string input = Str(DictGet(f, "input")).Trim();
            if (!string.IsNullOrEmpty(tran) && input == s) return tran;
            object ec = DictGet(a, "ec") ?? new Dictionary<string, object>();
            if (Str(DictGet(a, "input")).Trim().ToLowerInvariant() == s.ToLowerInvariant())
            {
                var trs = GetList(GetPath(ec, "word", "trs"));
                var lines = new List<string>();
                if (trs != null)
                {
                    foreach (object x in trs)
                    {
                        string t = Str(DictGet(x, "tran"));
                        if (!string.IsNullOrEmpty(t)) lines.Add(t);
                    }
                }
                if (lines.Count > 0) return string.Join("\n", lines.ToArray());
                var web = GetList(DictGet(ec, "web_trans"));
                if (web != null && web.Count > 0)
                {
                    var parts = new List<string>();
                    foreach (object w in web) parts.Add(Str(w));
                    return string.Join("；", parts.ToArray());
                }
            }
        }
        if (ents != null && ents.Count > 0) return JoinEntries(ents, 3);
        return "没查到";
    }

    static string LookupZh(string s)
    {
        byte[] data = Encoding.UTF8.GetBytes(Enc(new Dictionary<string, string> {
            {"q", s}, {"le", "en"}, {"t", "1"}, {"client", "web"}, {"keyfrom", "webdict"}
        }));
        string fanyiSeen = null;
        for (int i = 0; i < 3; i++)
        {
            object a = Post("https://dict.youdao.com/jsonapi_s?doctype=json&jsonversion=4", data);
            string got = CeLines(a);
            if (got != null) return got;
            object f = DictGet(a, "fanyi") ?? new Dictionary<string, object>();
            string fanyi = Str(DictGet(f, "tran"));
            if (!string.IsNullOrEmpty(fanyi) && fanyiSeen == null) fanyiSeen = fanyi;
        }
        // 2026-12-20：「多余的」这类词，jsonapi_s 的 POST 经常返回别的词、没有 ce；
        // 改用 GET jsonapi（ce.word 是数组，英文在 tr[].l.i[] 里），拿到完整的英文说法，
        // 不再退到 suggest 那条被截成「spar...」的简写。
        try
        {
            object g = Get("https://dict.youdao.com/jsonapi?q=" + Uri.EscapeDataString(s));
            string got = CeLines(g);
            if (got != null) return got;
        }
        catch { }
        if (!string.IsNullOrEmpty(fanyiSeen)) return fanyiSeen;
        object sug = Get("https://dict.youdao.com/suggest?" + Enc(new Dictionary<string, string> {
            {"q", s}, {"num", "5"}, {"doctype", "json"}, {"le", "en"}
        }));
        var ents = GetList(GetPath(sug, "data", "entries"));
        var hit = HitEntry(ents, s, false);
        if (hit != null) return ((string)DictGet(hit, "explain") ?? "").Replace("; ", "\n");
        if (ents != null && ents.Count > 0) return JoinEntries(ents, 3);
        return "没查到";
    }

    static bool IsCut(string s)
    {
        s = (s ?? "").TrimEnd();
        return s.EndsWith("...") || s.EndsWith("…");
    }

    // jsonapi GET 的 ec.word[].trs[].tr[].l.i[] 里是完整释义
    static string FullEc(string s)
    {
        try
        {
            object g = Get("https://dict.youdao.com/jsonapi?q=" + Uri.EscapeDataString(s));
            var words = GetList(GetPath(g, "ec", "word"));
            if (words == null) return null;
            var lines = new List<string>();
            foreach (object w in words)
            {
                var trs = GetList(DictGet(w, "trs"));
                if (trs == null) continue;
                foreach (object t in trs)
                {
                    var tr = GetList(DictGet(t, "tr"));
                    if (tr == null) continue;
                    foreach (object x in tr)
                    {
                        string line = JoinText(DictGet(DictGet(x, "l"), "i")).Trim();
                        if (line.Length > 0 && !lines.Contains(line)) lines.Add(line);
                    }
                }
            }
            if (lines.Count > 0) return string.Join("\n", lines.ToArray());
        }
        catch { }
        return null;
    }

    // 读 ce 里的英文说法，两种格式都认：
    //  jsonapi_s：ce.word.trs[] 里每项 { "#text": "pretty", "#tran": "..." }
    //  jsonapi GET：ce.word 是数组，trs[] 里每项 { "tr": [ { "l": { "i": [ "", { "#text": "redundant" } ], "#tran": "..." } } ] }
    static string CeLines(object a)
    {
        object word = GetPath(a, "ce", "word");
        var words = GetList(word);
        var trs = words != null ? null : GetList(DictGet(word, "trs"));
        if (words != null)
        {
            trs = new ArrayList();
            foreach (object w in words)
            {
                var t = GetList(DictGet(w, "trs"));
                if (t != null) trs.AddRange(t);
            }
        }
        var outLines = new List<string>();
        if (trs == null) return null;
        int n = 0;
        foreach (object x in trs)
        {
            if (n >= 6) break;
            string en = null, zhm = null;
            if (DictGet(x, "#text") != null)
            {
                en = JoinText(DictGet(x, "#text"));
                zhm = Str(DictGet(x, "#tran"));
            }
            else
            {
                var tr = GetList(DictGet(x, "tr"));
                if (tr == null) continue;
                var ens = new List<string>();
                foreach (object t in tr)
                {
                    object l = DictGet(t, "l");
                    string e1 = JoinText(DictGet(l, "i")).Trim();
                    if (e1.Length > 0) ens.Add(e1);
                    if (zhm == null) zhm = Str(DictGet(l, "#tran"));
                }
                en = string.Join("; ", ens.ToArray());
            }
            en = (en ?? "").Trim();
            if (en.Length == 0) continue;
            n++;
            zhm = (zhm ?? "").Trim().Trim('；', ';', ' ');
            if (zhm.Length > 0)
            {
                var parts = new List<string>();
                foreach (string t in Regex.Split(zhm, "[；;]"))
                {
                    if (t.Trim().Length > 0) parts.Add(t.Trim());
                    if (parts.Count >= 2) break;
                }
                zhm = string.Join("；", parts.ToArray());
                outLines.Add(en + "　" + zhm);
            }
            else outLines.Add(en);
        }
        if (outLines.Count > 0) return string.Join("\n", outLines.ToArray());
        return null;
    }

    // 把字符串、数组、带 #text 的对象拼成文字
    static string JoinText(object o)
    {
        if (o == null) return "";
        var list = GetList(o);
        if (list != null)
        {
            var sb = new StringBuilder();
            foreach (object x in list) sb.Append(JoinText(x));
            return sb.ToString();
        }
        var d = o as Dictionary<string, object>;
        if (d != null) return JoinText(DictGet(d, "#text"));
        return Convert.ToString(o) ?? "";
    }

    static object HitEntry(ArrayList ents, string s, bool ignoreCase)
    {
        if (ents == null) return null;
        foreach (object e in ents)
        {
            string entry = Str(DictGet(e, "entry"));
            if (ignoreCase)
            {
                if (string.Equals(entry, s, StringComparison.OrdinalIgnoreCase)) return e;
            }
            else if (entry == s) return e;
        }
        return null;
    }

    static string JoinEntries(ArrayList ents, int n)
    {
        var lines = new List<string>();
        int i = 0;
        foreach (object e in ents)
        {
            if (i++ >= n) break;
            lines.Add(Str(DictGet(e, "entry")) + "：" + Str(DictGet(e, "explain")));
        }
        return string.Join("\n", lines.ToArray());
    }

    static string Enc(Dictionary<string, string> kv)
    {
        var sb = new StringBuilder();
        foreach (var p in kv)
        {
            if (sb.Length > 0) sb.Append('&');
            sb.Append(Uri.EscapeDataString(p.Key));
            sb.Append('=');
            sb.Append(Uri.EscapeDataString(p.Value ?? ""));
        }
        return sb.ToString();
    }

    static object Get(string url) { return Parse(Fetch(url, null)); }
    static object Post(string url, byte[] data) { return Parse(Fetch(url, data)); }

    static string Fetch(string url, byte[] data)
    {
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "Mozilla/5.0";
        req.Timeout = 6000;
        req.ReadWriteTimeout = 6000;
        req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
        if (data != null)
        {
            req.Method = "POST";
            req.ContentType = "application/x-www-form-urlencoded";
            req.ContentLength = data.Length;
            using (var st = req.GetRequestStream()) st.Write(data, 0, data.Length);
        }
        using (var resp = (HttpWebResponse)req.GetResponse())
        using (var st = resp.GetResponseStream())
        using (var sr = new StreamReader(st, Encoding.UTF8))
            return sr.ReadToEnd();
    }

    static object Parse(string json)
    {
        if (string.IsNullOrEmpty(json)) return new Dictionary<string, object>();
        return Json.DeserializeObject(json);
    }

    static object DictGet(object o, string key)
    {
        var d = o as Dictionary<string, object>;
        if (d == null || key == null || !d.ContainsKey(key)) return null;
        return d[key];
    }

    static object GetPath(object o, params string[] keys)
    {
        object cur = o;
        foreach (string k in keys)
        {
            cur = DictGet(cur, k);
            if (cur == null) return null;
        }
        return cur;
    }

    static ArrayList GetList(object o)
    {
        if (o == null) return null;
        var al = o as ArrayList;
        if (al != null) return al;
        var arr = o as object[];
        if (arr != null) return new ArrayList(arr);
        return null;
    }

    static string Str(object o)
    {
        if (o == null) return "";
        return Convert.ToString(o) ?? "";
    }
}

// ---- 发音（2026-12-16）----
// 小喇叭：只念查到的那个词本身，一次点击只念一遍。
// 英 / 美 用有道 dictvoice（type=1 英音，type=2 美音）；中文先试有道 le=zh，不行就用系统语音 Huihui。
// 正在念的时候再点：先停掉正在念的，再从头念一遍，不会排队连着念。
// 下载和播放都在后台线程，界面不卡；点喇叭不会关掉小窗。音频缓存在本文件夹的 cache\ 里。
internal static class Sound
{
    static readonly object gate = new object();
    static int gen;
    static string alias;
    static System.Speech.Synthesis.SpeechSynthesizer synth;
    static System.Speech.Synthesis.Prompt prompt;
    static readonly Regex Zh = new Regex(@"[\u3400-\u9fff\uf900-\ufaff]");
    static readonly Regex Spaces = new Regex(@"\s+");

    public static bool IsChinese(string s) { return Zh.IsMatch(s ?? ""); }

    public static string CacheDir()
    {
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cache");
    }

    // 只取词本身：去掉首尾空白，把中间的换行和多余空格合成一个空格。不带释义。
    public static string CleanWord(string s)
    {
        s = (s ?? "").Trim();
        s = Spaces.Replace(s, " ");
        if (s.Length > 120) s = s.Substring(0, 120);
        return s;
    }

    // accent: "uk" | "us" | "zh"。每次点击调用一次：先停掉正在念的，再从头念这一遍。
    public static void PlayAsync(string word, string accent)
    {
        word = CleanWord(word);
        if (word.Length == 0) return;
        int my;
        lock (gate)
        {
            my = ++gen;
            StopCurrentLocked();
        }
        string w = word;
        string acc = accent;
        var t = new Thread(delegate()
        {
            try { PlayCore(w, acc, my); }
            catch (Exception ex) { Log("sound " + ex.Message); }
        });
        t.IsBackground = true;
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    public static void StopAll()
    {
        lock (gate) { gen++; StopCurrentLocked(); }
    }

    // 静音测试：只下载并读出音频长度，不出声。整段拿不到时，按单词逐个列出。
    public static string ProbeSilent(string word, string accent)
    {
        word = CleanWord(word);
        try
        {
            int bytes;
            string file = FetchToCache(word, accent, out bytes);
            int ms = MciLengthMs(file);
            return "youdao:" + bytes + ":" + ms + "ms:sha256=" + Sha(file);
        }
        catch (Exception ex)
        {
            string[] words = SplitWords(word);
            if (accent != "zh" && !IsChinese(word) && words.Length > 1)
            {
                var sb = new StringBuilder();
                sb.Append("phrase-failed(" + ex.Message + ")");
                foreach (string w in words)
                {
                    sb.Append("\n  ");
                    try
                    {
                        int bytes;
                        string file = FetchToCache(w, accent, out bytes);
                        sb.Append(w + ": youdao:" + bytes + ":" + MciLengthMs(file) + "ms:sha256=" + Sha(file));
                    }
                    catch (Exception e2)
                    {
                        sb.Append(w + ": download-failed(" + e2.Message + ");fallback:" + (FallbackVoiceName(w, accent) ?? "none"));
                    }
                }
                return sb.ToString();
            }
            string v = FallbackVoiceName(word, accent);
            return "download-failed(" + ex.Message + ");fallback:" + (v ?? "none");
        }
    }

    static string Sha(string file)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
        {
            byte[] h = sha.ComputeHash(File.ReadAllBytes(file));
            var sb = new StringBuilder();
            for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
            return sb.ToString();
        }
    }

    // 把短语拆成单词；去掉每个词首尾的标点。
    static string[] SplitWords(string s)
    {
        var list = new List<string>();
        foreach (string raw in System.Text.RegularExpressions.Regex.Split(s ?? "", @"[\s\-\u2010-\u2015\u2212/\uFF0F\uFF0D]+"))
        {
            string w = raw.Trim(' ', ',', '.', ';', ':', '!', '?', '"', '\u201c', '\u201d', '(', ')', '[', ']', '\u3002', '\uff0c');
            if (w.Length > 0) list.Add(w);
        }
        return list.ToArray();
    }

    public static int Volume = 80;
    public static bool PreferSystem = false;

    static void PlayCore(string word, string accent, int my)
    {
        if (PreferSystem)
        {
            SpeakFallback(word, accent, my);
            return;
        }
        int bytes;
        string file = null;
        try { file = FetchToCache(word, accent, out bytes); }
        catch (Exception ex) { Log("sound download " + word + " " + accent + ": " + ex.Message); file = null; }
        if (my != Current()) return;
        if (file != null)
        {
            string err;
            int r = PlayMp3(file, my, out err);
            if (r >= 0) return;
            Log("sound mci " + err);
            if (my != Current()) return;
        }
        string[] words = SplitWords(word);
        if (file == null && accent != "zh" && !IsChinese(word) && words.Length > 1)
        {
            // 整段短语有道没有：逐个单词取同一口音的有道发音，按顺序连成一遍。
            foreach (string w in words)
            {
                if (my != Current()) return;
                string wf = null;
                try { wf = FetchToCache(w, accent, out bytes); }
                catch (Exception ex) { Log("sound download " + w + " " + accent + ": " + ex.Message); wf = null; }
                if (my != Current()) return;
                bool played = false;
                if (wf != null)
                {
                    string err;
                    int r = PlayMp3(wf, my, out err);
                    if (r >= 0) played = true;
                    else Log("sound mci " + err);
                }
                if (my != Current()) return;
                if (!played) SpeakFallback(w, accent, my);
            }
            return;
        }
        if (my != Current()) return;
        SpeakFallback(word, accent, my);
    }

    static int Current() { lock (gate) return gen; }

    static string FetchToCache(string word, string accent, out int bytes)
    {
        bytes = 0;
        string dir = CacheDir();
        Directory.CreateDirectory(dir);
        string key = word.ToLowerInvariant() + "|" + accent;
        string name;
        using (var sha = System.Security.Cryptography.SHA1.Create())
        {
            byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(key));
            var sb = new StringBuilder();
            for (int i = 0; i < 10; i++) sb.Append(h[i].ToString("x2"));
            name = sb.ToString() + "-" + accent;
        }
        string path = Path.Combine(dir, name + ".mp3");
        string pathWav = Path.Combine(dir, name + ".wav");
        if (File.Exists(path) && new FileInfo(path).Length > 200)
        {
            bytes = (int)new FileInfo(path).Length;
            return path;
        }
        if (File.Exists(pathWav) && new FileInfo(pathWav).Length > 200)
        {
            bytes = (int)new FileInfo(pathWav).Length;
            return pathWav;
        }
        string url = "https://dict.youdao.com/dictvoice?audio=" + Uri.EscapeDataString(word);
        if (accent == "uk") url += "&type=1";
        else if (accent == "us") url += "&type=2";
        else url += "&le=zh";
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "Mozilla/5.0";
        req.Timeout = 5000;
        req.ReadWriteTimeout = 5000;
        byte[] data;
        using (var resp = (HttpWebResponse)req.GetResponse())
        using (var st = resp.GetResponseStream())
        using (var ms = new MemoryStream())
        {
            st.CopyTo(ms);
            data = ms.ToArray();
        }
        if (!LooksLikeMp3(data)) throw new Exception("not audio (" + data.Length + " bytes)");
        // MCI 按扩展名判断格式：WAV 内容存成 .mp3 会打不开，所以 WAV 存成 .wav
        if (IsWav(data)) path = pathWav;
        string tmp = path + ".tmp";
        File.WriteAllBytes(tmp, data);
        if (File.Exists(path)) File.Delete(path);
        File.Move(tmp, path);
        bytes = data.Length;
        TrimCache(dir);
        return path;
    }

    static bool IsWav(byte[] d)
    {
        return d != null && d.Length > 12 && d[0] == 'R' && d[1] == 'I' && d[2] == 'F' && d[3] == 'F' && d[8] == 'W' && d[9] == 'A' && d[10] == 'V' && d[11] == 'E';
    }

    static bool LooksLikeMp3(byte[] d)
    {
        if (d == null || d.Length < 200) return false;
        if (d[0] == 'I' && d[1] == 'D' && d[2] == '3') return true;
        if (d[0] == 0xFF && (d[1] & 0xE0) == 0xE0) return true;
        // 有道有时返回 WAV（RIFF....WAVE），虽然标成 audio/mpeg，但确实是录音
        if (d.Length > 12 && d[0] == 'R' && d[1] == 'I' && d[2] == 'F' && d[3] == 'F' && d[8] == 'W' && d[9] == 'A' && d[10] == 'V' && d[11] == 'E') return true;
        return false;
    }

    static void TrimCache(string dir)
    {
        try
        {
            var files = new DirectoryInfo(dir).GetFiles("*.*");
            files = Array.FindAll(files, delegate(FileInfo f) { return f.Extension == ".mp3" || f.Extension == ".wav"; });
            if (files.Length <= 400) return;
            Array.Sort(files, delegate(FileInfo a, FileInfo b) { return a.LastWriteTimeUtc.CompareTo(b.LastWriteTimeUtc); });
            for (int i = 0; i < files.Length - 300; i++) { try { files[i].Delete(); } catch { } }
        }
        catch { }
    }

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    static extern int mciSendString(string command, StringBuilder ret, int retLen, IntPtr hwnd);
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    static extern bool mciGetErrorString(int err, StringBuilder buf, int len);

    static string Mci(string cmd)
    {
        var sb = new StringBuilder(256);
        int rc = mciSendString(cmd, sb, sb.Capacity, IntPtr.Zero);
        if (rc != 0)
        {
            var err = new StringBuilder(256);
            mciGetErrorString(rc, err, err.Capacity);
            throw new Exception("mci " + rc + " " + err + " [" + cmd + "]");
        }
        return sb.ToString();
    }

    static int aliasSeq;

    // 静音：打开文件，只问长度，然后关闭。不 play。
    static int MciLengthMs(string file)
    {
        string a = "cidianprobe" + Interlocked.Increment(ref aliasSeq);
        Mci("open \"" + file + "\" type mpegvideo alias " + a);
        try
        {
            Mci("set " + a + " time format milliseconds");
            string len = Mci("status " + a + " length");
            int ms;
            return int.TryParse(len.Trim(), out ms) ? ms : -1;
        }
        finally { try { mciSendString("close " + a, null, 0, IntPtr.Zero); } catch { } }
    }

    // 0 = 播完或被新的点击停掉；-1 = 没能开始播放（调用方再走系统语音）
    static int PlayMp3(string file, int my, out string err)
    {
        err = null;
        string a = "cidiansnd" + Interlocked.Increment(ref aliasSeq);
        try { Mci("open \"" + file + "\" type mpegvideo alias " + a); }
        catch (Exception ex) { err = ex.Message; return -1; }
        bool started = false;
        try
        {
            lock (gate)
            {
                if (my != gen) return 0;
                StopCurrentLocked();
                try { Mci("setaudio " + a + " volume to " + (Math.Max(0, Math.Min(100, Volume)) * 10)); } catch { }
                Mci("play " + a);
                alias = a;
                started = true;
            }
            int guard = 0;
            while (guard++ < 400)
            {
                if (my != Current()) break;
                string mode;
                try { mode = Mci("status " + a + " mode"); }
                catch { break; }
                if (mode != "playing") break;
                Thread.Sleep(50);
            }
            return 0;
        }
        catch (Exception ex)
        {
            err = ex.Message;
            return started ? 0 : -1;
        }
        finally
        {
            try { mciSendString("close " + a, null, 0, IntPtr.Zero); } catch { }
            lock (gate) { if (alias == a) alias = null; }
        }
    }

    static void StopCurrentLocked()
    {
        string a = alias;
        if (a != null)
        {
            try { mciSendString("stop " + a, null, 0, IntPtr.Zero); } catch { }
            alias = null;
        }
        if (synth != null && prompt != null)
        {
            try { synth.SpeakAsyncCancel(prompt); } catch { }
            prompt = null;
        }
    }

    static string FallbackVoiceName(string word, string accent)
    {
        try
        {
            string want = accent == "zh" || IsChinese(word) ? "zh" : "en";
            string chosen = null;
            using (var s = new System.Speech.Synthesis.SpeechSynthesizer())
            {
                foreach (var v in s.GetInstalledVoices())
                {
                    if (!v.Enabled) continue;
                    if (v.VoiceInfo.Culture.TwoLetterISOLanguageName != want) continue;
                    if (chosen == null || (want == "en" && v.VoiceInfo.Name.Contains("Zira"))) chosen = v.VoiceInfo.Name;
                }
            }
            return chosen;
        }
        catch { return null; }
    }

    static void SpeakFallback(string word, string accent, int my)
    {
        try
        {
            string chosen = FallbackVoiceName(word, accent);
            if (chosen == null) return;
            System.Speech.Synthesis.Prompt p;
            lock (gate)
            {
                if (my != gen) return;
                if (synth == null) synth = new System.Speech.Synthesis.SpeechSynthesizer();
                StopCurrentLocked();
                synth.SelectVoice(chosen);
                try { synth.Volume = Math.Max(0, Math.Min(100, Volume)); } catch { }
                p = synth.SpeakAsync(word);
                prompt = p;
            }
            int guard = 0;
            while (!p.IsCompleted && guard++ < 400)
            {
                if (my != Current()) { try { synth.SpeakAsyncCancel(p); } catch { } break; }
                Thread.Sleep(50);
            }
            lock (gate) { if (prompt == p) prompt = null; }
        }
        catch (Exception ex) { Log("sound speech " + ex.Message); }
    }

    // 音标：ukphone / usphone
    public static void FetchPhonesAsync(string word, Action<string, string> done)
    {
        string w = CleanWord(word);
        if (w.Length == 0 || IsChinese(w) || w.Length > 60) return;
        var t = new Thread(delegate()
        {
            string uk = "", us = "";
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                string body = "q=" + Uri.EscapeDataString(w) + "&le=en&t=1&client=web&keyfrom=webdict";
                byte[] data = Encoding.UTF8.GetBytes(body);
                var req = (HttpWebRequest)WebRequest.Create("https://dict.youdao.com/jsonapi_s?doctype=json&jsonversion=4");
                req.UserAgent = "Mozilla/5.0";
                req.Timeout = 5000;
                req.ReadWriteTimeout = 5000;
                req.Method = "POST";
                req.ContentType = "application/x-www-form-urlencoded";
                req.ContentLength = data.Length;
                using (var st = req.GetRequestStream()) st.Write(data, 0, data.Length);
                string json;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    json = sr.ReadToEnd();
                var js = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };
                var root = js.DeserializeObject(json) as Dictionary<string, object>;
                object ec = root != null && root.ContainsKey("ec") ? root["ec"] : null;
                var ecd = ec as Dictionary<string, object>;
                object wordObj = ecd != null && ecd.ContainsKey("word") ? ecd["word"] : null;
                object first = null;
                var arr = wordObj as object[];
                var al = wordObj as ArrayList;
                if (arr != null && arr.Length > 0) first = arr[0];
                else if (al != null && al.Count > 0) first = al[0];
                else first = wordObj;
                var fd = first as Dictionary<string, object>;
                if (fd != null)
                {
                    if (fd.ContainsKey("ukphone")) uk = Convert.ToString(fd["ukphone"]) ?? "";
                    if (fd.ContainsKey("usphone")) us = Convert.ToString(fd["usphone"]) ?? "";
                }
            }
            catch (Exception ex) { Log("sound phone " + ex.Message); }
            try { done(uk.Trim(), us.Trim()); } catch { }
        });
        t.IsBackground = true;
        t.Start();
    }

    static void Log(string msg)
    {
        try { File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cidian.log"), DateTime.Now + " " + msg + Environment.NewLine, Encoding.UTF8); } catch { }
    }
}

// 小喇叭按钮：自己画一个小喇叭，旁边可带「英」「美」小字。不抢焦点，点它不会让小窗失焦关闭。
internal sealed class SpeakerButton : Control
{
    readonly string label;
    bool hover;
    bool pressed;
    public SpeakerButton(string label)
    {
        this.label = label ?? "";
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        SetStyle(ControlStyles.Selectable, false);
        SetStyle(ControlStyles.StandardClick, false);
        SetStyle(ControlStyles.StandardDoubleClick, false);
        TabStop = false;
        Cursor = Cursors.Hand;
        BackColor = Px.Cream;
        Font = new Font(Px.UiFont, 9.5f, FontStyle.Bold);
        int lw = this.label.Length == 0 ? 0 : TextRenderer.MeasureText(this.label, Font, Size.Empty, TextFormatFlags.NoPadding).Width + 3;
        // 2026-12-23 千夏：小喇叭和「英/美」字太近，间距 4 → 10，按钮随之加宽
        Size = label.Length == 0 ? new Size(32, 28) : new Size(8 + 11 + 10 + lw + 10 + 2, 28);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        bool fire = pressed && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
        pressed = false;
        Invalidate();
        if (fire) OnClick(EventArgs.Empty);
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Px.Cream);
        Px.DrawPill(g, new Rectangle(0, 0, Width, Height), label == "美" ? Px.MintLight : Px.SakuraLight, hover, pressed);
        int dx = pressed ? 2 : 0;
        if (label.Length == 0)
        {
            // 中文：只有小喇叭，居中
            Px.Draw(g, Px.SpeakerIcon, (Width - 2 - 11) / 2 + dx, (Height - 2 - 8) / 2 + dx, 1);
        }
        else
        {
            int iconX = 8 + dx;
            Px.Draw(g, Px.SpeakerIcon, iconX, (Height - 2 - 8) / 2 + dx, 1);
            TextRenderer.DrawText(g, label, Font, new Point(iconX + 11 + 10, (Height - 2 - Font.Height) / 2 + dx), Px.Cocoa, TextFormatFlags.NoPadding);
        }
    }
}
