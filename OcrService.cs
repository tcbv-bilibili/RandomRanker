using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;
using SD = System.Drawing;
using SDD = System.Drawing.Drawing2D;
using SDI = System.Drawing.Imaging;

namespace RandomRanker;

public sealed class OcrOutcome
{
    public bool Ok { get; init; }
    public string Text { get; init; } = string.Empty;
    public int LineCount { get; init; }
    public string Message { get; init; } = string.Empty;
    public string EngineLanguage { get; init; } = string.Empty;
}

/// <summary>基于 Windows 内置 Windows.Media.Ocr 的离线 OCR 服务（无需联网、无需额外安装）。</summary>
public static class OcrService
{
    public static bool IsAvailable(out string description)
    {
        try
        {
            var langs = OcrEngine.AvailableRecognizerLanguages;
            if (langs == null || langs.Count == 0)
            {
                description = "系统未安装 OCR 语言包";
                return false;
            }
            description = "OCR 引擎可用：" + string.Join(" / ", langs.Select(l => l.DisplayName));
            return true;
        }
        catch (Exception ex)
        {
            description = "OCR 引擎不可用：" + ex.Message;
            return false;
        }
    }

    private static OcrEngine? CreateEngine()
    {
        foreach (var tag in new[] { "zh-Hans-CN", "zh-Hans", "zh-CN" })
        {
            try
            {
                var lang = new Language(tag);
                if (OcrEngine.IsLanguageSupported(lang))
                {
                    var eng = OcrEngine.TryCreateFromLanguage(lang);
                    if (eng != null) return eng;
                }
            }
            catch { }
        }
        try { return OcrEngine.TryCreateFromUserProfileLanguages(); }
        catch { return null; }
    }

    public static async Task<OcrOutcome> RecognizeFileAsync(string path, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var engine = CreateEngine();
        if (engine == null)
            return new OcrOutcome { Ok = false, Message = "没有可用的 OCR 引擎（请在系统设置中安装中文或英文语言包）" };

        // 预处理：把截图/照片裁剪到文字内容区域，可明显提升小字、稀疏文字列表的识别率
        var temp = TryPreprocess(path);
        try
        {
            return await RecognizeCoreAsync(engine, temp ?? path, ct);
        }
        finally
        {
            if (temp != null)
            {
                try { File.Delete(temp); } catch { }
            }
        }
    }

    private static async Task<OcrOutcome> RecognizeCoreAsync(OcrEngine engine, string path, CancellationToken ct)
    {
        try
        {
            var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(path));
            using var stream = await file.OpenAsync(FileAccessMode.Read);
            var decoder = await BitmapDecoder.CreateAsync(stream);

            uint w = decoder.PixelWidth, h = decoder.PixelHeight;
            if (w == 0 || h == 0)
                return new OcrOutcome { Ok = false, Message = "图片尺寸无效" };

            uint max = OcrEngine.MaxImageDimension;
            double scale = 1.0;

            // 小图/中等图放大以提升小字识别率；超大图按比例缩到引擎上限
            var maxSide = Math.Max(w, h);
            if (maxSide < 1400) scale = 2.0;
            else if (maxSide < 2000) scale = 1.5;
            if (w * scale > max || h * scale > max)
                scale = Math.Min((double)max / w, (double)max / h);

            OcrResult result;
            if (Math.Abs(scale - 1.0) > 0.01)
            {
                var transform = new BitmapTransform
                {
                    ScaledWidth = (uint)Math.Max(1, Math.Round(w * scale)),
                    ScaledHeight = (uint)Math.Max(1, Math.Round(h * scale)),
                    InterpolationMode = BitmapInterpolationMode.Fant
                };
                using var bmp = await decoder.GetSoftwareBitmapAsync(
                    BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, transform,
                    ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage);
                ct.ThrowIfCancellationRequested();
                result = await engine.RecognizeAsync(bmp);
            }
            else
            {
                using var bmp = await decoder.GetSoftwareBitmapAsync(
                    BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
                ct.ThrowIfCancellationRequested();
                result = await engine.RecognizeAsync(bmp);
            }

            var lines = new List<string>();
            foreach (var line in result.Lines)
            {
                var text = JoinLine(line);
                if (text.Length > 0) lines.Add(text);
            }

            return new OcrOutcome
            {
                Ok = true,
                Text = string.Join("\n", lines),
                LineCount = lines.Count,
                EngineLanguage = engine.RecognizerLanguage.DisplayName,
                Message = lines.Count == 0 ? "未识别到文字" : $"识别 {lines.Count} 行"
            };
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            return new OcrOutcome { Ok = false, Message = ex.Message };
        }
    }

    // ───────────────────────── 图片预处理 ─────────────────────────

    /// <summary>按 EXIF 方向摆正并裁剪到文字外接框（留边距），返回临时 PNG 路径；无收益或失败返回 null。</summary>
    private static string? TryPreprocess(string path)
    {
        try
        {
            using var src = SD.Image.FromFile(path);
            using var oriented = ApplyExifOrientation(src);
            int W = oriented.Width, H = oriented.Height;
            if (W < 24 || H < 24) return null;

            // 用缩略图扫描内容区域，避免逐像素扫描大图
            int tw = Math.Min(480, W);
            int th = Math.Max(1, (int)Math.Round(H * (double)tw / W));
            using var small = new SD.Bitmap(oriented, new SD.Size(tw, th));

            // 以四角中出现最多的颜色作为背景色（兼容白底、黑底截图）
            var corners = new[]
            {
                small.GetPixel(0, 0), small.GetPixel(tw - 1, 0),
                small.GetPixel(0, th - 1), small.GetPixel(tw - 1, th - 1)
            };
            SD.Color bg = corners[0];
            int bestCount = 0;
            foreach (var c in corners)
            {
                int cnt = 0;
                foreach (var d in corners)
                    if (Math.Abs(d.R - c.R) + Math.Abs(d.G - c.G) + Math.Abs(d.B - c.B) < 36) cnt++;
                if (cnt > bestCount) { bestCount = cnt; bg = c; }
            }

            int minX = tw, minY = th, maxX = -1, maxY = -1;
            for (int y = 0; y < th; y++)
            {
                for (int x = 0; x < tw; x++)
                {
                    var c = small.GetPixel(x, y);
                    int dist = Math.Abs(c.R - bg.R) + Math.Abs(c.G - bg.G) + Math.Abs(c.B - bg.B);
                    if (dist > 72)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }
            if (maxX < minX || maxY < minY) return null; // 纯色图

            double sx = (double)W / tw, sy = (double)H / th;
            const int pad = 28;
            int left = Math.Max(0, (int)Math.Floor(minX * sx) - pad);
            int top = Math.Max(0, (int)Math.Floor(minY * sy) - pad);
            int right = Math.Min(W, (int)Math.Ceiling((maxX + 1) * sx) + pad);
            int bottom = Math.Min(H, (int)Math.Ceiling((maxY + 1) * sy) + pad);
            int cw = right - left, ch = bottom - top;
            if (cw < 24 || ch < 24) return null;

            // 裁剪收益不足（面积仍超过原图 90%）则不裁剪
            if ((long)cw * ch > (long)W * H * 0.9) return null;

            var tmp = Path.Combine(Path.GetTempPath(), "rr_ocr_" + Guid.NewGuid().ToString("N") + ".png");
            using (var outBmp = new SD.Bitmap(cw, ch, SDI.PixelFormat.Format24bppRgb))
            {
                using (var g = SD.Graphics.FromImage(outBmp))
                {
                    g.InterpolationMode = SDD.InterpolationMode.HighQualityBicubic;
                    g.DrawImage(oriented, new SD.Rectangle(0, 0, cw, ch), new SD.Rectangle(left, top, cw, ch), SD.GraphicsUnit.Pixel);
                }
                outBmp.Save(tmp, SDI.ImageFormat.Png);
            }
            return tmp;
        }
        catch { return null; }
    }

    private static SD.Bitmap ApplyExifOrientation(SD.Image src)
    {
        int orientation = 1;
        try
        {
            if (Array.IndexOf(src.PropertyIdList, 0x0112) >= 0)
                orientation = src.GetPropertyItem(0x0112).Value[0];
        }
        catch { }

        var bmp = new SD.Bitmap(src.Width, src.Height, SDI.PixelFormat.Format24bppRgb);
        bmp.SetResolution(96, 96);
        using (var g = SD.Graphics.FromImage(bmp))
        {
            g.InterpolationMode = SDD.InterpolationMode.HighQualityBicubic;
            g.DrawImage(src, 0, 0, src.Width, src.Height);
        }

        switch (orientation)
        {
            case 2: bmp.RotateFlip(SD.RotateFlipType.RotateNoneFlipX); break;
            case 3: bmp.RotateFlip(SD.RotateFlipType.Rotate180FlipNone); break;
            case 4: bmp.RotateFlip(SD.RotateFlipType.Rotate180FlipX); break;
            case 5: bmp.RotateFlip(SD.RotateFlipType.Rotate90FlipX); break;
            case 6: bmp.RotateFlip(SD.RotateFlipType.Rotate90FlipNone); break;
            case 7: bmp.RotateFlip(SD.RotateFlipType.Rotate270FlipX); break;
            case 8: bmp.RotateFlip(SD.RotateFlipType.Rotate270FlipNone); break;
        }
        return bmp;
    }

    /// <summary>把一行里的单词拼起来：中文之间不加空格，西文之间补空格。</summary>
    private static string JoinLine(OcrLine line)
    {
        var sb = new StringBuilder();
        foreach (var word in line.Words)
        {
            var t = word.Text;
            if (string.IsNullOrEmpty(t)) continue;
            if (sb.Length > 0)
            {
                var last = sb[^1];
                var first = t[0];
                if (!IsCjk(last) && !IsCjk(first) && last != ' ' && first != ' ')
                    sb.Append(' ');
            }
            sb.Append(t);
        }
        return sb.ToString().Trim();
    }

    private static bool IsCjk(char c)
        => (c >= 0x4E00 && c <= 0x9FFF) || (c >= 0x3400 && c <= 0x4DBF) ||
           (c >= 0x3000 && c <= 0x303F) || (c >= 0xFF00 && c <= 0xFFEF);
}