using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace RandomRanker;

/// <summary>主题背景插画：以内嵌资源随单文件 exe 分发，离线可用。</summary>
public static class ThemeArt
{
    private static readonly Dictionary<string, Image?> Cache = new();
    private static readonly object Gate = new();

    public static Image? Get(string mode)
    {
        if (string.IsNullOrWhiteSpace(mode) || mode == ThemeManager.ModeAuto ||
            mode == ThemeManager.ModeLight || mode == ThemeManager.ModeDark)
            return null;

        lock (Gate)
        {
            if (Cache.TryGetValue(mode, out var cached)) return cached;

            Image? img = null;
            try
            {
                using var s = Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream("theme_" + mode + ".jpg");
                if (s != null)
                {
                    using var ms = new MemoryStream();
                    s.CopyTo(ms);
                    ms.Position = 0;
                    using var tmp = Image.FromStream(ms);
                    img = new Bitmap(tmp); // 脱离流独立持有，避免释放流后图片失效
                }
            }
            catch { img = null; }

            Cache[mode] = img;
            return img;
        }
    }
}
