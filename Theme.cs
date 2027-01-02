using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace RandomRanker;

/// <summary>一套完整的界面配色。</summary>
public sealed class Palette
{
    public bool IsDark;
    public Color Bg, Card, CardAlt, Border, Text, Muted;
    public Color Accent, AccentHover, Blue, BlueHover;
    public Color Success, SuccessHover, Danger, GhostHover;
    public Color InputBg, GridLine, SelectBg;
    public Color OnAccent = Color.White;

    private static Color Mix(Color a, Color b, float t) => Color.FromArgb(
        (int)Math.Round(a.R + (b.R - a.R) * t),
        (int)Math.Round(a.G + (b.G - a.G) * t),
        (int)Math.Round(a.B + (b.B - a.B) * t));

    /// <summary>由少量主色派生出一套完整配色，保证各主题对比度与可用性一致。</summary>
    private static Palette Make(bool dark, Color bg, Color card, Color cardAlt, Color border,
        Color text, Color muted, Color accent, Color blue, Color success, Color danger, Color? accentHover = null)
    {
        var mixTarget = dark ? Color.White : Color.Black;
        return new Palette
        {
            IsDark = dark,
            Bg = bg,
            Card = card,
            CardAlt = cardAlt,
            Border = border,
            Text = text,
            Muted = muted,
            Accent = accent,
            AccentHover = accentHover ?? Mix(accent, mixTarget, dark ? 0.16f : 0.12f),
            Blue = blue,
            BlueHover = Mix(blue, mixTarget, dark ? 0.16f : 0.10f),
            Success = success,
            SuccessHover = Mix(success, mixTarget, dark ? 0.14f : 0.08f),
            Danger = danger,
            GhostHover = dark ? Mix(card, Color.White, 0.07f) : Mix(cardAlt, Color.Black, 0.04f),
            InputBg = dark ? bg : card,
            GridLine = border,
            SelectBg = dark ? Mix(card, accent, 0.34f) : Mix(card, accent, 0.20f),
            OnAccent = Color.White
        };
    }

    public static Palette Dark => new()
    {
        IsDark = true,
        Bg = Color.FromArgb(13, 17, 23),
        Card = Color.FromArgb(22, 27, 34),
        CardAlt = Color.FromArgb(28, 33, 40),
        Border = Color.FromArgb(48, 54, 61),
        Text = Color.FromArgb(230, 237, 243),
        Muted = Color.FromArgb(139, 148, 158),
        Accent = Color.FromArgb(99, 102, 241),
        AccentHover = Color.FromArgb(124, 127, 245),
        Blue = Color.FromArgb(56, 139, 253),
        BlueHover = Color.FromArgb(84, 160, 255),
        Success = Color.FromArgb(35, 134, 54),
        SuccessHover = Color.FromArgb(46, 160, 67),
        Danger = Color.FromArgb(248, 81, 73),
        GhostHover = Color.FromArgb(33, 38, 45),
        InputBg = Color.FromArgb(13, 17, 23),
        GridLine = Color.FromArgb(48, 54, 61),
        SelectBg = Color.FromArgb(45, 52, 96),
    };

    public static Palette Light => new()
    {
        IsDark = false,
        Bg = Color.FromArgb(245, 247, 251),
        Card = Color.FromArgb(255, 255, 255),
        CardAlt = Color.FromArgb(238, 241, 246),
        Border = Color.FromArgb(216, 222, 233),
        Text = Color.FromArgb(31, 35, 40),
        Muted = Color.FromArgb(107, 114, 128),
        Accent = Color.FromArgb(79, 70, 229),
        AccentHover = Color.FromArgb(67, 56, 202),
        Blue = Color.FromArgb(9, 105, 218),
        BlueHover = Color.FromArgb(12, 122, 250),
        Success = Color.FromArgb(26, 127, 55),
        SuccessHover = Color.FromArgb(31, 146, 64),
        Danger = Color.FromArgb(207, 34, 46),
        GhostHover = Color.FromArgb(226, 232, 240),
        InputBg = Color.FromArgb(255, 255, 255),
        GridLine = Color.FromArgb(226, 232, 240),
        SelectBg = Color.FromArgb(224, 231, 255),
    };

    // ── 二次元人物主题（8 个） ──
    /// <summary>初音未来：葱绿薄荷 × 深夜青蓝</summary>
    public static Palette AnimeMiku => Make(true,
        Color.FromArgb(8, 22, 26), Color.FromArgb(14, 34, 39), Color.FromArgb(18, 44, 50), Color.FromArgb(36, 72, 78),
        Color.FromArgb(226, 248, 246), Color.FromArgb(124, 166, 166), Color.FromArgb(14, 148, 140), Color.FromArgb(31, 111, 192),
        Color.FromArgb(42, 156, 118), Color.FromArgb(255, 99, 112), Color.FromArgb(22, 176, 166));

    /// <summary>蕾姆：冰蓝女仆 × 靛黑夜色</summary>
    public static Palette AnimeRem => Make(true,
        Color.FromArgb(11, 17, 30), Color.FromArgb(19, 27, 45), Color.FromArgb(24, 34, 56), Color.FromArgb(44, 62, 92),
        Color.FromArgb(232, 240, 255), Color.FromArgb(132, 150, 180), Color.FromArgb(45, 112, 200), Color.FromArgb(28, 150, 200),
        Color.FromArgb(46, 160, 130), Color.FromArgb(240, 90, 110), Color.FromArgb(70, 140, 228));

    /// <summary>芙莉莲：翡翠森林 × 深墨绿</summary>
    public static Palette AnimeFrieren => Make(true,
        Color.FromArgb(9, 23, 21), Color.FromArgb(15, 35, 31), Color.FromArgb(20, 44, 39), Color.FromArgb(38, 72, 64),
        Color.FromArgb(231, 245, 238), Color.FromArgb(130, 160, 149), Color.FromArgb(24, 140, 106), Color.FromArgb(40, 132, 170),
        Color.FromArgb(58, 160, 96), Color.FromArgb(230, 96, 96), Color.FromArgb(40, 164, 126));

    /// <summary>薇尔莉特：金箔信笺 × 夜海军蓝</summary>
    public static Palette AnimeViolet => Make(true,
        Color.FromArgb(18, 16, 31), Color.FromArgb(28, 25, 47), Color.FromArgb(35, 31, 58), Color.FromArgb(62, 55, 92),
        Color.FromArgb(242, 236, 224), Color.FromArgb(162, 152, 138), Color.FromArgb(156, 107, 30), Color.FromArgb(72, 98, 208),
        Color.FromArgb(60, 150, 110), Color.FromArgb(224, 86, 90), Color.FromArgb(196, 142, 48));

    /// <summary>远坂凛：宝石绯红 × 暗夜酒红</summary>
    public static Palette AnimeRin => Make(true,
        Color.FromArgb(22, 10, 10), Color.FromArgb(35, 15, 17), Color.FromArgb(46, 19, 22), Color.FromArgb(82, 40, 44),
        Color.FromArgb(250, 236, 235), Color.FromArgb(176, 139, 141), Color.FromArgb(166, 36, 54), Color.FromArgb(94, 76, 200),
        Color.FromArgb(50, 150, 110), Color.FromArgb(248, 81, 73), Color.FromArgb(198, 52, 72));

    /// <summary>绫波丽：苍白冰蓝 × 雾白浅色</summary>
    public static Palette AnimeRei => Make(false,
        Color.FromArgb(238, 245, 250), Color.FromArgb(255, 255, 255), Color.FromArgb(226, 237, 246), Color.FromArgb(196, 214, 230),
        Color.FromArgb(34, 46, 60), Color.FromArgb(104, 124, 144), Color.FromArgb(76, 127, 184), Color.FromArgb(33, 111, 190),
        Color.FromArgb(26, 127, 100), Color.FromArgb(200, 60, 72));

    /// <summary>亚丝娜：栗色暖阳 × 奶油浅色</summary>
    public static Palette AnimeAsuna => Make(false,
        Color.FromArgb(252, 245, 240), Color.FromArgb(255, 255, 255), Color.FromArgb(249, 232, 222), Color.FromArgb(235, 204, 188),
        Color.FromArgb(56, 42, 36), Color.FromArgb(140, 110, 98), Color.FromArgb(190, 82, 64), Color.FromArgb(52, 120, 200),
        Color.FromArgb(35, 140, 80), Color.FromArgb(210, 55, 55));

    /// <summary>樱岛麻衣：夜色紫罗兰 × 月白星光</summary>
    public static Palette AnimeMai => Make(true,
        Color.FromArgb(17, 12, 26), Color.FromArgb(28, 20, 42), Color.FromArgb(35, 25, 53), Color.FromArgb(70, 52, 98),
        Color.FromArgb(240, 234, 250), Color.FromArgb(158, 144, 180), Color.FromArgb(139, 92, 214), Color.FromArgb(160, 96, 210),
        Color.FromArgb(53, 160, 125), Color.FromArgb(246, 90, 120), Color.FromArgb(162, 116, 238));

    // ── 硬件品牌主题（4 个） ──
    /// <summary>英伟达 · GeForce：NVIDIA 绿 × 碳黑</summary>
    public static Palette NvidiaGeForce => Make(true,
        Color.FromArgb(6, 10, 8), Color.FromArgb(13, 20, 16), Color.FromArgb(18, 27, 21), Color.FromArgb(40, 58, 44),
        Color.FromArgb(235, 244, 236), Color.FromArgb(142, 158, 146), Color.FromArgb(63, 143, 0), Color.FromArgb(0, 145, 120),
        Color.FromArgb(76, 185, 0), Color.FromArgb(230, 80, 70), Color.FromArgb(76, 185, 0));

    /// <summary>英伟达 · Studio：极光青白 × 苔原浅绿</summary>
    public static Palette NvidiaStudio => Make(false,
        Color.FromArgb(243, 248, 241), Color.FromArgb(255, 255, 255), Color.FromArgb(229, 240, 226), Color.FromArgb(202, 217, 198),
        Color.FromArgb(30, 40, 32), Color.FromArgb(107, 124, 110), Color.FromArgb(63, 126, 0), Color.FromArgb(0, 126, 140),
        Color.FromArgb(76, 160, 40), Color.FromArgb(200, 60, 60));

    /// <summary>Intel：酷睿冰蓝 × 雪白</summary>
    public static Palette Intel => Make(false,
        Color.FromArgb(238, 246, 252), Color.FromArgb(255, 255, 255), Color.FromArgb(222, 237, 249), Color.FromArgb(190, 216, 236),
        Color.FromArgb(24, 42, 62), Color.FromArgb(94, 118, 140), Color.FromArgb(0, 104, 181), Color.FromArgb(0, 140, 200),
        Color.FromArgb(24, 130, 95), Color.FromArgb(201, 42, 42));

    /// <summary>AMD：锐龙暗红 × 曜石黑</summary>
    public static Palette Amd => Make(true,
        Color.FromArgb(16, 9, 9), Color.FromArgb(26, 15, 15), Color.FromArgb(34, 20, 20), Color.FromArgb(68, 42, 42),
        Color.FromArgb(248, 238, 238), Color.FromArgb(166, 140, 140), Color.FromArgb(190, 28, 30), Color.FromArgb(200, 80, 50),
        Color.FromArgb(46, 155, 110), Color.FromArgb(255, 90, 70), Color.FromArgb(226, 44, 46));
}

/// <summary>主题检测与主题偏好持久化。</summary>
public static class ThemeManager
{
    public const string ModeAuto = "auto";
    public const string ModeLight = "light";
    public const string ModeDark = "dark";
    public const string ModeMiku = "anime_miku";
    public const string ModeRem = "anime_rem";
    public const string ModeFrieren = "anime_frieren";
    public const string ModeViolet = "anime_violet";
    public const string ModeRin = "anime_rin";
    public const string ModeRei = "anime_rei";
    public const string ModeAsuna = "anime_asuna";
    public const string ModeMai = "anime_mai";
    public const string ModeNvidiaGeforce = "nvidia_geforce";
    public const string ModeNvidiaStudio = "nvidia_studio";
    public const string ModeIntel = "intel";
    public const string ModeAmd = "amd";

    /// <summary>所有可选主题（设置页下拉框按此顺序展示）。</summary>
    public static readonly IReadOnlyList<(string Mode, string NameKey)> Options = new[]
    {
        (ModeAuto, "ThemeAuto"),
        (ModeLight, "ThemeLight"),
        (ModeDark, "ThemeDark"),
        (ModeMiku, "ThemeMiku"),
        (ModeRem, "ThemeRem"),
        (ModeFrieren, "ThemeFrieren"),
        (ModeViolet, "ThemeViolet"),
        (ModeRin, "ThemeRin"),
        (ModeRei, "ThemeRei"),
        (ModeAsuna, "ThemeAsuna"),
        (ModeMai, "ThemeMai"),
        (ModeNvidiaGeforce, "ThemeNvidiaGeforce"),
        (ModeNvidiaStudio, "ThemeNvidiaStudio"),
        (ModeIntel, "ThemeIntel"),
        (ModeAmd, "ThemeAmd"),
    };

    public static bool IsValidMode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode)) return false;
        foreach (var o in Options)
            if (o.Mode == mode) return true;
        return false;
    }

    public static string DisplayName(string mode)
    {
        foreach (var o in Options)
            if (o.Mode == mode) return L.T(o.NameKey);
        return string.Empty;
    }

    /// <summary>读取系统「应用模式」：true = 浅色，false = 深色。</summary>
    public static bool SystemIsLight()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var v = key?.GetValue("AppsUseLightTheme");
            if (v is int i) return i != 0;
        }
        catch { }
        return false;
    }

    public static Palette Resolve(string mode) => mode switch
    {
        ModeLight => Palette.Light,
        ModeDark => Palette.Dark,
        ModeMiku => Palette.AnimeMiku,
        ModeRem => Palette.AnimeRem,
        ModeFrieren => Palette.AnimeFrieren,
        ModeViolet => Palette.AnimeViolet,
        ModeRin => Palette.AnimeRin,
        ModeRei => Palette.AnimeRei,
        ModeAsuna => Palette.AnimeAsuna,
        ModeMai => Palette.AnimeMai,
        ModeNvidiaGeforce => Palette.NvidiaGeForce,
        ModeNvidiaStudio => Palette.NvidiaStudio,
        ModeIntel => Palette.Intel,
        ModeAmd => Palette.Amd,
        _ => SystemIsLight() ? Palette.Light : Palette.Dark
    };

    private static string ConfigPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RandomRanker", "config.json");

    public sealed class Config
    {
        public string ThemeMode { get; set; } = ModeAuto;
        public string Language { get; set; } = L.DefaultLanguage;
        public string WindowTitle { get; set; } = string.Empty;
        public bool GroupEnabled { get; set; } = false;
        public int GroupSize { get; set; } = 2;
    }

    public static Config LoadConfig()
    {
        try
        {
            if (!File.Exists(ConfigPath)) return new Config();
            var cfg = JsonSerializer.Deserialize<Config>(File.ReadAllText(ConfigPath));
            if (cfg == null) return new Config();
            if (!IsValidMode(cfg.ThemeMode))
                cfg.ThemeMode = ModeAuto;
            if (!L.Exists(cfg.Language)) cfg.Language = L.DefaultLanguage;
            cfg.WindowTitle = (cfg.WindowTitle ?? string.Empty).Trim();
            if (cfg.WindowTitle.Length > 80) cfg.WindowTitle = cfg.WindowTitle[..80];
            if (cfg.GroupSize < 2) cfg.GroupSize = 2;
            if (cfg.GroupSize > 9999) cfg.GroupSize = 9999;
            return cfg;
        }
        catch { return new Config(); }
    }

    public static void SaveConfig(Config cfg)
    {
        try
        {
            var dir = Path.GetDirectoryName(ConfigPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(cfg,
                new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}
