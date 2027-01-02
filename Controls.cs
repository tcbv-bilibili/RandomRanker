using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RandomRanker;

/// <summary>圆角路径工具。</summary>
internal static class Gfx
{
    public static GraphicsPath Round(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        if (r.Width <= 0 || r.Height <= 0) return path;
        var d = radius * 2;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        if (radius <= 0 || d < 2) { path.AddRectangle(r); return path; }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

/// <summary>可随时换色的扁平圆角按钮。</summary>
public sealed class FlatButton : Button
{
    private bool _hover, _pressed;

    private int _radius = 0;

    public Color BaseColor { get; private set; } = Color.FromArgb(99, 102, 241);
    public Color HoverColor { get; private set; } = Color.FromArgb(124, 127, 245);
    public Color TextColor { get; private set; } = Color.White;
    public Color BorderColor { get; private set; } = Color.Transparent;
    public int Radius
    {
        get => _radius;
        set { _radius = value; ApplyRegion(); }
    }

    public FlatButton(string text)
    {
        Text = text;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); ApplyRegion(); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); ApplyRegion(); }

    /// <summary>圆角按钮用区域裁剪；直角按钮（Radius=0）不裁剪，保持完整矩形。</summary>
    private void ApplyRegion()
    {
        var old = Region;
        if (_radius <= 0 || Width <= 0 || Height <= 0)
        {
            Region = null;
            old?.Dispose();
            return;
        }
        using var path = Gfx.Round(new Rectangle(0, 0, Width, Height), _radius);
        Region = new Region(path);
        old?.Dispose();
    }

    public void SetColors(Color baseColor, Color textColor, Color? hover = null, Color? border = null)
    {
        BaseColor = baseColor;
        TextColor = textColor;
        HoverColor = hover ?? ControlPaint.Light(baseColor, 0.22f);
        BorderColor = border ?? Color.Transparent;
        ForeColor = textColor;
        BackColor = baseColor;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (Width < 2 || Height < 2) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Gfx.Round(rect, Radius);

        Color fill;
        if (!Enabled) fill = Color.FromArgb(110, 118, 129);
        else if (_pressed) fill = ControlPaint.Dark(BaseColor, 0.08f);
        else if (_hover) fill = HoverColor;
        else fill = BaseColor;

        using (var b = new SolidBrush(fill)) g.FillPath(b, path);

        if (BorderColor.A > 0)
        {
            using var p = new Pen(BorderColor, 1f);
            g.DrawPath(p, path);
        }

        TextRenderer.DrawText(g, Text, Font, rect,
            Enabled ? TextColor : Color.FromArgb(230, 237, 243),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>圆角卡片面板。</summary>
public sealed class CardPanel : Panel
{
    public Color FillColor { get; private set; } = Color.FromArgb(22, 27, 34);
    public Color BorderColor { get; private set; } = Color.FromArgb(48, 54, 61);
    public int Radius { get; set; } = 12;

    public CardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    public void SetColors(Color fill, Color border)
    {
        FillColor = fill;
        BorderColor = border;
        BackColor = fill;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 2 || Height < 2) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Gfx.Round(rect, Radius);
        using var fill = new SolidBrush(FillColor);
        using var pen = new Pen(BorderColor);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(pen, path);
    }
}

/// <summary>主题背景插画面板：圆角裁切、等比铺满，底部渐变与主题名角标。</summary>
public sealed class ThemeArtPanel : Control
{
    private Image? _art;
    public Image? Art
    {
        get => _art;
        set { _art = value; Visible = value != null; Invalidate(); }
    }
    public Color BorderColor { get; set; } = Color.FromArgb(48, 54, 61);
    public Color AccentColor { get; set; } = Color.FromArgb(99, 102, 241);
    public Color CardColor { get; set; } = Color.FromArgb(22, 27, 34);
    public bool IsDark { get; set; } = true;
    public string Caption { get; set; } = string.Empty;
    public int Radius { get; set; } = 16;

    public ThemeArtPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    private static Color Mix(Color a, Color b, float t) => Color.FromArgb(
        (int)Math.Round(a.R + (b.R - a.R) * t),
        (int)Math.Round(a.G + (b.G - a.G) * t),
        (int)Math.Round(a.B + (b.B - a.B) * t));

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 4 || Height < 4) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Gfx.Round(rect, Radius);

        // 底色：主色与卡片色的竖向渐变，图片取不到时也有完整观感
        var top = Mix(CardColor, AccentColor, IsDark ? 0.32f : 0.18f);
        using (var bg = new LinearGradientBrush(new Rectangle(0, 0, Width, Height + 1), top, CardColor, 90f))
            g.FillPath(bg, path);

        if (_art != null)
        {
            g.SetClip(path);
            var ia = _art.Width / (float)_art.Height;
            var pa = Width / (float)Height;
            RectangleF src;
            if (ia > pa)
            {
                // 图片比面板更宽：裁两侧，人物/主体居中
                var sw = _art.Height * pa;
                src = new RectangleF((_art.Width - sw) / 2f, 0, sw, _art.Height);
            }
            else
            {
                // 图片比面板更窄：裁上下，保留偏上位置以突出人物面部
                var sh = _art.Width / pa;
                src = new RectangleF(0, (_art.Height - sh) * 0.16f, _art.Width, sh);
            }
            g.DrawImage(_art, new RectangleF(0, 0, Width, Height), src, GraphicsUnit.Pixel);

            // 底部暗角，确保标题文字清晰
            var shadeH = Math.Min(110, Math.Max(64, Height / 5));
            var shadeRect = new Rectangle(0, Height - shadeH, Width, shadeH);
            using (var shade = new LinearGradientBrush(shadeRect,
                       Color.FromArgb(0, 0, 0, 0), Color.FromArgb(190, 0, 0, 0), 90f))
                g.FillRectangle(shade, shadeRect);
            g.ResetClip();
        }

        using (var pen = new Pen(BorderColor, 1.2f))
            g.DrawPath(pen, path);

        if (!string.IsNullOrWhiteSpace(Caption))
        {
            using var font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            var tr = new Rectangle(14, Height - 40, Width - 28, 26);
            TextRenderer.DrawText(g, Caption, font, tr, Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}

/// <summary>带圆角描边的多行输入框容器（TextBox 本体无边框）。</summary>
public sealed class InputBox : Panel
{
    public TextBox Box { get; }

    private Color _fill = Color.FromArgb(13, 17, 23);
    private Color _border = Color.FromArgb(48, 54, 61);
    private Color _focus = Color.FromArgb(99, 102, 241);
    private bool _focused;

    public InputBox()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Padding = new Padding(12, 10, 8, 10);

        Box = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            BorderStyle = BorderStyle.None,
            ScrollBars = ScrollBars.Vertical,
            AcceptsReturn = true,
            AcceptsTab = false,
            WordWrap = true,
            Font = new Font("Microsoft YaHei UI", 10.5f)
        };
        Box.GotFocus += (_, _) => { _focused = true; Invalidate(); };
        Box.LostFocus += (_, _) => { _focused = false; Invalidate(); };

        Controls.Add(Box);
    }

    public void SetColors(Color fill, Color border, Color focus, Color text)
    {
        _fill = fill;
        _border = border;
        _focus = focus;
        Box.BackColor = fill;
        Box.ForeColor = text;
        Invalidate();
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        if (Width <= 0 || Height <= 0) { Region = null; return; }
        // 圆角裁剪区域，避免直角覆盖圆角
        using var path = Gfx.Round(new Rectangle(0, 0, Width, Height), 9);
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Gfx.Round(rect, 9);
        using var fill = new SolidBrush(_fill);
        e.Graphics.FillPath(fill, path);
        using var pen = new Pen(_focused ? _focus : _border, _focused ? 1.6f : 1f);
        e.Graphics.DrawPath(pen, path);
    }
}

/// <summary>可随主题着色的下拉框（系统默认下拉框在深色模式下仍为白底）。</summary>
public sealed class ThemedComboBox : ComboBox
{
    private Color _fill = Color.White, _text = Color.Black;
    private Color _hi = Color.FromArgb(224, 231, 255), _hiText = Color.Black;

    public ThemedComboBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        DropDownStyle = ComboBoxStyle.DropDownList;
        FlatStyle = FlatStyle.Flat;
        IntegralHeight = false;
        ItemHeight = 26;
    }

    public void SetColors(Color fill, Color text, Color highlight, Color highlightText)
    {
        _fill = fill;
        _text = text;
        _hi = highlight;
        _hiText = highlightText;
        BackColor = fill;
        ForeColor = text;
        Invalidate();
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        var g = e.Graphics;
        if (e.Index < 0 || e.Index >= Items.Count)
        {
            using var b0 = new SolidBrush(_fill);
            g.FillRectangle(b0, e.Bounds);
            return;
        }

        var selected = (e.State & DrawItemState.Selected) != 0;
        var isEdit = (e.State & DrawItemState.ComboBoxEdit) != 0;
        var highlight = selected && !isEdit;

        using (var b = new SolidBrush(highlight ? _hi : _fill)) g.FillRectangle(b, e.Bounds);
        var text = GetItemText(Items[e.Index]);
        var r = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height);
        TextRenderer.DrawText(g, text, Font, r, highlight ? _hiText : _text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Windows 11 风格的自绘标题栏按钮（最小化 / 最大化 / 还原 / 关闭）。</summary>
public sealed class CaptionButton : Control
{
    public enum Glyph { Minimize, Maximize, Restore, Close }

    private static readonly Color CloseHover = Color.FromArgb(196, 43, 28);
    private static readonly Color ClosePressed = Color.FromArgb(160, 30, 20);

    private Glyph _glyph;
    private Color _glyphColor = Color.Black;
    private Color _hoverBg = Color.FromArgb(230, 230, 230);
    private Color _pressedBg = Color.FromArgb(210, 210, 210);
    private bool _hover, _down;

    public Glyph ButtonGlyph { get => _glyph; set { _glyph = value; Invalidate(); } }

    public CaptionButton(Glyph glyph)
    {
        _glyph = glyph;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        TabStop = false;
        Cursor = Cursors.Default;
    }

    public void SetTheme(Color glyphColor, Color hoverBg, Color pressedBg)
    {
        _glyphColor = glyphColor;
        _hoverBg = hoverBg;
        _pressedBg = pressedBg;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnMouseCaptureChanged(EventArgs e) { if (!Capture) { _down = false; Invalidate(); } base.OnMouseCaptureChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var isClose = _glyph == Glyph.Close;

        var bg = Parent?.BackColor ?? BackColor;
        if (_down) bg = isClose ? ClosePressed : _pressedBg;
        else if (_hover) bg = isClose ? CloseHover : _hoverBg;
        using (var b = new SolidBrush(bg)) g.FillRectangle(b, ClientRectangle);

        var fg = isClose && (_hover || _down) ? Color.White : _glyphColor;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(fg, 1.15f);
        float cx = Width / 2f, cy = Height / 2f;

        switch (_glyph)
        {
            case Glyph.Minimize:
                g.DrawLine(pen, cx - 5f, cy + 0.5f, cx + 5f, cy + 0.5f);
                break;
            case Glyph.Maximize:
                g.DrawRectangle(pen, cx - 4.5f, cy - 4.5f, 9f, 9f);
                break;
            case Glyph.Restore:
                g.DrawRectangle(pen, cx - 3.5f, cy - 4.5f, 8f, 8f);
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - 4.5f, cy + 1.5f),
                    new PointF(cx - 5.5f, cy + 1.5f),
                    new PointF(cx - 5.5f, cy - 3.5f),
                    new PointF(cx - 1.5f, cy - 3.5f),
                    new PointF(cx - 1.5f, cy - 2.5f)
                });
                break;
            case Glyph.Close:
                g.DrawLine(pen, cx - 4.5f, cy - 4.5f, cx + 4.5f, cy + 4.5f);
                g.DrawLine(pen, cx + 4.5f, cy - 4.5f, cx - 4.5f, cy + 4.5f);
                break;
        }
    }
}

/// <summary>窗口外观辅助：圆角窗口（Win11 原生，旧系统用圆角区域回退）、无边框 Win11 风格窗口辅助。</summary>
internal static class WindowFx
{
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct MARGINS { public int Left, Right, Top, Bottom; }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    /// <summary>无边框窗口：仅请求 DWM 阴影边距，绝不添加 WS_THICKFRAME 等样式（Win10 会给这类窗口重画原生标题栏）。</summary>
    public static void EnableBorderless(Form form, bool resizable)
    {
        if (!form.IsHandleCreated) return;
        try
        {
            var margins = new MARGINS { Left = 0, Right = 0, Top = 0, Bottom = 1 };
            DwmExtendFrameIntoClientArea(form.Handle, ref margins);
        }
        catch { }
    }

    /// <summary>按住标题栏拖动窗口（交给系统处理移动与贴靠）。</summary>
    public static void BeginDrag(Form form)
    {
        if (!form.IsHandleCreated) return;
        if (form.WindowState == FormWindowState.Maximized) return;
        ReleaseCapture();
        SendMessage(form.Handle, 0x00A1, (IntPtr)2, IntPtr.Zero); // WM_NCLBUTTONDOWN / HTCAPTION
    }

    public static void ToggleMaximize(Form form)
    {
        form.WindowState = form.WindowState == FormWindowState.Maximized
            ? FormWindowState.Normal
            : FormWindowState.Maximized;
    }

    /// <summary>无边框窗口的边缘命中测试：返回 HTLEFT 等值，0 表示不是边缘。</summary>
    public static int HitTest(Form form, Point clientPoint)
    {
        if (form.WindowState == FormWindowState.Maximized) return 0;
        const int b = 6;
        int w = form.ClientSize.Width, h = form.ClientSize.Height;
        bool left = clientPoint.X < b, right = clientPoint.X >= w - b;
        bool top = clientPoint.Y < b, bottom = clientPoint.Y >= h - b;

        if (left && top) return 13;      // HTTOPLEFT
        if (right && top) return 14;     // HTTOPRIGHT
        if (left && bottom) return 16;   // HTBOTTOMLEFT
        if (right && bottom) return 17;  // HTBOTTOMRIGHT
        if (left) return 10;             // HTLEFT
        if (right) return 11;            // HTRIGHT
        if (top) return 12;              // HTTOP
        if (bottom) return 15;           // HTBOTTOM
        return 0;
    }

    /// <summary>绘制 1px 圆角窗口描边。</summary>
    public static void PaintRoundedBorder(Graphics g, Size size, Color color, int radius = 10)
    {
        if (size.Width < 4 || size.Height < 4) return;
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, size.Width - 1, size.Height - 1);
        using var path = Gfx.Round(rect, radius);
        using var pen = new Pen(color, 1f);
        g.DrawPath(pen, path);
        g.SmoothingMode = old;
    }
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int w, int h);

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);

    /// <summary>应用深色标题栏与圆角窗口；返回是否由 DWM 原生圆角接管。</summary>
    public static bool Apply(Form form, bool dark, int fallbackRadius = 12)
    {
        if (!form.IsHandleCreated) return false;

        try
        {
            var d = dark ? 1 : 0;
            DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref d, sizeof(int));
            DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref d, sizeof(int));
        }
        catch { }

        return Clip(form, fallbackRadius);
    }

    /// <summary>优先 DWM 原生圆角；不可用时用设置窗口区域的方式做圆角回退。</summary>
    public static bool Clip(Form form, int fallbackRadius = 12)
    {
        if (!form.IsHandleCreated) return false;

        var pref = DWMWCP_ROUND;
        try
        {
            if (DwmSetWindowAttribute(form.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int)) == 0)
            {
                // DWM 已接管圆角，清除旧的回退区域（避免最大化时被裁切）
                SetWindowRgn(form.Handle, IntPtr.Zero, true);
                return true;
            }
        }
        catch { }

        if (form.WindowState == FormWindowState.Maximized)
        {
            SetWindowRgn(form.Handle, IntPtr.Zero, true);
            return false;
        }

        var r = form.Bounds;
        var rgn = CreateRoundRectRgn(0, 0, r.Width + 1, r.Height + 1, fallbackRadius * 2, fallbackRadius * 2);
        if (rgn == IntPtr.Zero) return false;
        if (SetWindowRgn(form.Handle, rgn, true) == 0) { DeleteObject(rgn); return false; }
        return false;
    }

    public static void SetControlTheme(IntPtr handle, bool dark)
    {
        if (handle == IntPtr.Zero) return;
        try { SetWindowTheme(handle, dark ? "DarkMode_Explorer" : null, null); }
        catch { }
    }
}