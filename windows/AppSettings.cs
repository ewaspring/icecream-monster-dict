
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

// 设置：保存在程序旁边的 settings.json
internal sealed class AppSettings
{
    public string theme = "sakura";
    public string hotkey = "Ctrl+Alt+Q";
    public bool autostart = false;
    public string accent = "uk";          // uk | us
    public bool autoSpeak = false;
    public string source = "youdao";      // youdao | system
    public int volume = 80;               // 0..100
    public bool autoPopup = false;        // 划词自动弹出
    public bool topMost = true;
    public string fontSize = "medium";    // small | medium | large

    public static string Path_()
    {
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
    }

    public static AppSettings Load()
    {
        var s = new AppSettings();
        try
        {
            if (File.Exists(Path_()))
            {
                var js = new JavaScriptSerializer();
                var d = js.DeserializeObject(File.ReadAllText(Path_(), Encoding.UTF8)) as Dictionary<string, object>;
                if (d != null)
                {
                    s.theme = Str(d, "theme", s.theme);
                    s.hotkey = Str(d, "hotkey", s.hotkey);
                    s.autostart = Bool(d, "autostart", s.autostart);
                    s.accent = Str(d, "accent", s.accent);
                    s.autoSpeak = Bool(d, "autoSpeak", s.autoSpeak);
                    s.source = Str(d, "source", s.source);
                    s.volume = Int(d, "volume", s.volume);
                    s.autoPopup = Bool(d, "autoPopup", s.autoPopup);
                    s.topMost = Bool(d, "topMost", s.topMost);
                    s.fontSize = Str(d, "fontSize", s.fontSize);
                }
            }
        }
        catch { }
        return s;
    }

    static string Str(Dictionary<string, object> d, string k, string def) { object v; return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v) : def; }
    static bool Bool(Dictionary<string, object> d, string k, bool def) { object v; try { return d.TryGetValue(k, out v) && v != null ? Convert.ToBoolean(v) : def; } catch { return def; } }
    static int Int(Dictionary<string, object> d, string k, int def) { object v; try { return d.TryGetValue(k, out v) && v != null ? Convert.ToInt32(v) : def; } catch { return def; } }

    public AppSettings Clone() { return (AppSettings)MemberwiseClone(); }

    public void Save()
    {
        var sb = new StringBuilder();
        sb.Append("{\n");
        sb.Append("  \"theme\": \"" + theme + "\",\n");
        sb.Append("  \"hotkey\": \"" + hotkey + "\",\n");
        sb.Append("  \"autostart\": " + (autostart ? "true" : "false") + ",\n");
        sb.Append("  \"accent\": \"" + accent + "\",\n");
        sb.Append("  \"autoSpeak\": " + (autoSpeak ? "true" : "false") + ",\n");
        sb.Append("  \"source\": \"" + source + "\",\n");
        sb.Append("  \"volume\": " + volume + ",\n");
        sb.Append("  \"autoPopup\": " + (autoPopup ? "true" : "false") + ",\n");
        sb.Append("  \"topMost\": " + (topMost ? "true" : "false") + ",\n");
        sb.Append("  \"fontSize\": \"" + fontSize + "\"\n");
        sb.Append("}\n");
        File.WriteAllText(Path_(), sb.ToString(), new UTF8Encoding(false));
    }

    public float WordPt { get { return fontSize == "small" ? 13f : fontSize == "large" ? 17f : 15f; } }
    public float BodyPt { get { return fontSize == "small" ? 9.5f : fontSize == "large" ? 12.5f : 11f; } }

    public static void ApplyAutostart(bool on)
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
            {
                if (k == null) return;
                if (on) k.SetValue("IcecreamMonsterDict", "\"" + System.Windows.Forms.Application.ExecutablePath + "\"");
                else if (k.GetValue("IcecreamMonsterDict") != null) k.DeleteValue("IcecreamMonsterDict");
            }
        }
        catch { }
    }
}

internal static class Theme
{
    public static readonly string[] Keys = { "sakura", "mint", "butter", "sky", "taro" };
    public static readonly string[] Names = { "樱花粉", "薄荷绿", "奶油黄", "晴空蓝", "香芋紫" };
    public static readonly Color[] Header = {
        Color.FromArgb(0xFF, 0xE8, 0xF0),
        Color.FromArgb(0xE4, 0xF7, 0xEE),
        Color.FromArgb(0xFF, 0xF6, 0xD8),
        Color.FromArgb(0xE5, 0xF3, 0xFF),
        Color.FromArgb(0xF1, 0xE8, 0xFF),
    };
    public static readonly Color[] Accent = {
        Color.FromArgb(0xFF, 0xC1, 0xD6),
        Color.FromArgb(0xA9, 0xE6, 0xCC),
        Color.FromArgb(0xFF, 0xE2, 0x8A),
        Color.FromArgb(0xAE, 0xD8, 0xFA),
        Color.FromArgb(0xD3, 0xBE, 0xF7),
    };
    public static readonly Color[] Soft = {
        Color.FromArgb(0xFF, 0xF0, 0xF6),
        Color.FromArgb(0xEC, 0xFB, 0xF4),
        Color.FromArgb(0xFF, 0xF9, 0xE6),
        Color.FromArgb(0xEE, 0xF7, 0xFF),
        Color.FromArgb(0xF6, 0xF0, 0xFF),
    };
    // 每套主题自己的柔和同色系像素边框 / 投影
    public static readonly Color[] Border = {
        Color.FromArgb(0xC9, 0x7A, 0x95),
        Color.FromArgb(0x5E, 0x94, 0x7A),
        Color.FromArgb(0xC4, 0x93, 0x45),
        Color.FromArgb(0x5F, 0x8E, 0xC2),
        Color.FromArgb(0x8E, 0x70, 0xB8),
    };
    public static readonly Color[] ShadowTint = {
        Color.FromArgb(0xF3, 0xC9, 0xD8),
        Color.FromArgb(0xC4, 0xE6, 0xD5),
        Color.FromArgb(0xF1, 0xDF, 0xA8),
        Color.FromArgb(0xC6, 0xDF, 0xF5),
        Color.FromArgb(0xDC, 0xCC, 0xF3),
    };
    public static readonly Color[] Ink = {
        Color.FromArgb(0x8E, 0x4A, 0x62),
        Color.FromArgb(0x3F, 0x6E, 0x59),
        Color.FromArgb(0x8A, 0x64, 0x28),
        Color.FromArgb(0x3F, 0x66, 0x94),
        Color.FromArgb(0x64, 0x4C, 0x8C),
    };

    public static int Index(string key)
    {
        for (int i = 0; i < Keys.Length; i++) if (Keys[i] == key) return i;
        return 0;
    }
}
