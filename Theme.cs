using System;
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
}

/// <summary>主题检测与主题偏好持久化。</summary>
public static class ThemeManager
{
    public const string ModeAuto = "auto";
    public const string ModeLight = "light";
    public const string ModeDark = "dark";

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
            if (cfg.ThemeMode != ModeAuto && cfg.ThemeMode != ModeLight && cfg.ThemeMode != ModeDark)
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