using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RandomRanker;

public sealed class MainForm : Form
{
    private static readonly string[] ImageExts = { ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".gif" };

    private ThemeManager.Config _config;
    private Palette _p = Palette.Dark;

    private readonly List<RankItem> _ranked = new();
    private int _resultCount;
    private string _resultTime = string.Empty;

    private Label _lblBadge = null!, _lblTitle = null!, _lblSubtitle = null!;
    private Label _lblInputTitle = null!, _lblCount = null!, _lblResultTitle = null!, _lblResultHint = null!, _lblStatus = null!;
    private Label _lblGroupSize = null!;
    private NumericUpDown _numGroupSize = null!;
    private FlatButton _btnGroupToggle = null!;
    private Panel _groupBar = null!;
    private CardPanel _cardInput = null!, _cardResult = null!;
    private InputBox _input = null!;
    private DataGridView _grid = null!;
    private Panel _header = null!, _bottom = null!, _inputHeader = null!, _inputFooter = null!, _resultHeader = null!;
    private FlatButton _btnRank = null!, _btnOcr = null!, _btnCamera = null!, _btnClear = null!;
    private FlatButton _btnDocx = null!, _btnMd = null!, _btnCsv = null!, _btnSettings = null!;
    private TableLayoutPanel _main = null!;
    private ThemeArtPanel _themeArt = null!;
    private CaptionButton _capMin = null!, _capMax = null!, _capClose = null!;
    private Rectangle _normalBounds = Rectangle.Empty;
    private FormWindowState _lastWindowState = FormWindowState.Normal;
    private bool _restoringNormal;
    private int _badgeClickCount;
    private int _eggIndex;
    private System.Windows.Forms.Timer? _restoreFixTimer;
    private bool _resizing;
    private int _resizeHit;
    private Point _resizeStartCursor;
    private Rectangle _resizeStartBounds;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out System.Drawing.Point pt);

    private void BeginManualResize(int hitTest)
    {
        _resizeHit = hitTest;
        _resizing = true;
        _resizeStartBounds = Bounds;
        GetCursorPos(out _resizeStartCursor);
        Capture = true;
    }

    private void ApplyManualResize(Point cursor)
    {
        if (!_resizing) return;
        var dx = cursor.X - _resizeStartCursor.X;
        var dy = cursor.Y - _resizeStartCursor.Y;
        var sb = _resizeStartBounds;
        int l = sb.Left, t = sb.Top, r = sb.Right, b = sb.Bottom;

        switch (_resizeHit)
        {
            case 10: l += dx; break;                    // HTLEFT
            case 11: r += dx; break;                    // HTRIGHT
            case 12: t += dy; break;                    // HTTOP
            case 13: l += dx; t += dy; break;           // HTTOPLEFT
            case 14: r += dx; t += dy; break;           // HTTOPRIGHT
            case 15: b += dy; break;                    // HTBOTTOM
            case 16: l += dx; b += dy; break;           // HTBOTTOMLEFT
            case 17: r += dx; b += dy; break;           // HTBOTTOMRIGHT
        }

        var minW = Math.Max(200, MinimumSize.Width);
        var minH = Math.Max(160, MinimumSize.Height);
        if (r - l < minW)
        {
            if (_resizeHit == 10 || _resizeHit == 13 || _resizeHit == 16) l = r - minW;
            else r = l + minW;
        }
        if (b - t < minH)
        {
            if (_resizeHit == 12 || _resizeHit == 13 || _resizeHit == 14) t = b - minH;
            else b = t + minH;
        }

        var nb = new Rectangle(l, t, r - l, b - t);
        if (nb != Bounds) Bounds = nb;
    }

    private void EndManualResize()
    {
        _resizing = false;
        Capture = false;
        _normalBounds = Bounds;
    }

    private Font _cellFont = null!, _rankFont = null!, _rankHeaderFont = null!;
    private bool _ocrBusy;
    private bool _ocrAvailable;
    private string _ocrDesc = string.Empty;
    private int _bottomButtonsRight;

    public MainForm()
    {
        _config = ThemeManager.LoadConfig();
        L.SetLanguage(_config.Language);

        BuildUi();
        _numGroupSize.Value = Math.Clamp(_config.GroupSize, 2, 9999);

        var ok = OcrService.IsAvailable(out var desc);
        _ocrAvailable = ok;
        _ocrDesc = desc;
        _btnOcr.Enabled = ok;
        _btnCamera.Enabled = ok;

        ApplyLanguage();
        ApplyTheme();
        RefreshCount();

        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    // ───────────────────────── 界面构建 ─────────────────────────

    private void BuildUi()
    {
        SuspendLayout();

        Font = new Font("Microsoft YaHei UI", 9.5f);
        StartPosition = FormStartPosition.CenterScreen;
        // Windows 11 风格：无原生标题栏 + 自绘圆角窗口 + 自绘标题栏按钮
        FormBorderStyle = FormBorderStyle.None;
        Padding = new Padding(1);
        ClientSize = new Size(1200, 800);
        MinimumSize = new Size(1060, 700);
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        AllowDrop = true;

        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch { }

        _cellFont = new Font("Microsoft YaHei UI", 9.5f);
        _rankFont = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
        _rankHeaderFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);

        // ── 顶部标题栏（同时承担 Win11 风格窗口标题栏） ──
        _header = new Panel { Dock = DockStyle.Top, Height = 96 };
        _lblBadge = new Label
        {
            Text = "🏆",
            Font = new Font("Segoe UI Emoji", 21f),
            AutoSize = true,
            Location = new Point(22, 20),
            BackColor = Color.Transparent
        };
        _lblTitle = new Label
        {
            Text = "随机排名器",
            Font = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(66, 14),
            BackColor = Color.Transparent
        };
        _lblSubtitle = new Label
        {
            Font = new Font("Microsoft YaHei UI", 9f),
            AutoSize = true,
            Location = new Point(68, 52),
            BackColor = Color.Transparent
        };

        _btnSettings = MakeSmallButton(84);
        _btnSettings.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
        _btnSettings.Click += (_, _) => OpenSettings();

        _capMin = new CaptionButton(CaptionButton.Glyph.Minimize);
        _capMax = new CaptionButton(CaptionButton.Glyph.Maximize);
        _capClose = new CaptionButton(CaptionButton.Glyph.Close);
        _capMin.Click += (_, _) => { WindowState = FormWindowState.Minimized; };
        _capMax.Click += (_, _) => WindowFx.ToggleMaximize(this);
        _capClose.Click += (_, _) => Close();

        _header.Controls.AddRange(new Control[]
        {
            _lblBadge, _lblTitle, _lblSubtitle, _btnSettings,
            _capMin, _capMax, _capClose
        });
        _capMin.BringToFront();
        _capMax.BringToFront();
        _capClose.BringToFront();

        foreach (var dragArea in new Control[] { _header, _lblTitle, _lblSubtitle })
        {
            dragArea.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                if (e.Clicks == 2) WindowFx.ToggleMaximize(this);
                else WindowFx.BeginDrag(this);
            };
        }

        // 隐藏彩蛋：连续点击左上角 🏆 图标 7 次（或 Ctrl+Alt+E）依次展示普通彩蛋（1/3 ~ 3/3）
        // 专属彩蛋：右键点击 🏆 图标（或 Ctrl+Alt+H）
        _lblBadge.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                _badgeClickCount = 0;
                BeginInvoke(new Action(ShowSpecialEgg));
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            _badgeClickCount++;
            if (_badgeClickCount >= 7)
            {
                _badgeClickCount = 0;
                BeginInvoke(new Action(ShowNextEasterEgg));
                return;
            }
            WindowFx.BeginDrag(this);
        };

        _header.Resize += (_, _) => LayoutHeaderButtons();

        // ── 主体：左输入 / 右结果 ──
        _main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 2, 24, 2),
            ColumnCount = 2,
            RowCount = 1
        };
        _main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
        _main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));

        // 左卡片
        _cardInput = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 10, 4), Padding = new Padding(16) };

        _input = new InputBox { Dock = DockStyle.Fill };
        _input.Box.TextChanged += (_, _) => RefreshCount();

        _inputHeader = new Panel { Dock = DockStyle.Top, Height = 38 };
        _lblInputTitle = new Label
        {
            Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(0, 4),
            BackColor = Color.Transparent
        };
        _lblCount = new Label
        {
            Font = new Font("Microsoft YaHei UI", 9f),
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 8, 0, 0),
            BackColor = Color.Transparent
        };
        _inputHeader.Controls.Add(_lblInputTitle);
        _inputHeader.Controls.Add(_lblCount);

        _inputFooter = new Panel { Dock = DockStyle.Bottom, Height = 50 };
        _btnOcr = new FlatButton("OCR") { Location = new Point(0, 6), Size = new Size(168, 40) };
        _btnCamera = new FlatButton("Camera") { Location = new Point(180, 6), Size = new Size(120, 40) };
        _btnClear = new FlatButton("Clear") { Location = new Point(312, 6), Size = new Size(84, 40) };
        _btnOcr.Click += async (_, _) => await PickAndRunOcrAsync();
        _btnCamera.Click += async (_, _) => await CaptureFromCameraAsync();
        _btnClear.Click += (_, _) => ClearAll();
        _inputFooter.Controls.AddRange(new Control[] { _btnOcr, _btnCamera, _btnClear });
        _inputFooter.Resize += (_, _) => LayoutInputFooter();

        _cardInput.Controls.Add(_input);
        _cardInput.Controls.Add(_inputFooter);
        _cardInput.Controls.Add(_inputHeader);

        // 右卡片
        _cardResult = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(10, 4, 0, 4), Padding = new Padding(16) };

        _resultHeader = new Panel { Dock = DockStyle.Top, Height = 38 };
        _lblResultTitle = new Label
        {
            Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(0, 4),
            BackColor = Color.Transparent
        };
        _lblResultHint = new Label
        {
            Font = new Font("Microsoft YaHei UI", 9f),
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 8, 0, 0),
            BackColor = Color.Transparent
        };
        _resultHeader.Controls.Add(_lblResultTitle);
        _resultHeader.Controls.Add(_lblResultHint);

        // 分组设置栏：可选功能，默认关闭
        _groupBar = new Panel { Dock = DockStyle.Top, Height = 34 };
        _btnGroupToggle = new FlatButton("Grouping: Off")
        {
            Location = new Point(0, 1),
            Size = new Size(122, 30),
            Font = new Font("Microsoft YaHei UI", 9f)
        };
        _btnGroupToggle.Click += (_, _) => ToggleGrouping();
        _lblGroupSize = new Label
        {
            Font = new Font("Microsoft YaHei UI", 9f),
            AutoSize = true,
            Location = new Point(132, 7),
            BackColor = Color.Transparent
        };
        _numGroupSize = new NumericUpDown
        {
            Minimum = 2,
            Maximum = 9999,
            Value = 2,
            Location = new Point(220, 1),
            Size = new Size(78, 30),
            Font = new Font("Microsoft YaHei UI", 10f),
            TextAlign = HorizontalAlignment.Center
        };
        _numGroupSize.ValueChanged += (_, _) => OnGroupSizeChanged();
        _groupBar.Controls.Add(_btnGroupToggle);
        _groupBar.Controls.Add(_lblGroupSize);
        _groupBar.Controls.Add(_numGroupSize);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToResizeColumns = false,
            AllowUserToOrderColumns = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeight = 40,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            AutoGenerateColumns = false
        };
        _grid.RowTemplate.Height = 36;

        _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            Font = _rankHeaderFont,
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        };
        _grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            Font = _cellFont,
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        };

        var colRank = new DataGridViewTextBoxColumn
        {
            Name = "rank",
            HeaderText = "名次",
            FillWeight = 16,            SortMode = DataGridViewColumnSortMode.NotSortable,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Font = _rankFont,
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                Padding = new Padding(0)
            },
            HeaderCell = { Style = { Alignment = DataGridViewContentAlignment.MiddleCenter, Padding = new Padding(0) } }
        };
        var colGroup = new DataGridViewTextBoxColumn
        {
            Name = "group",
            HeaderText = "组别",
            FillWeight = 18,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                Padding = new Padding(0)
            },
            HeaderCell = { Style = { Alignment = DataGridViewContentAlignment.MiddleCenter, Padding = new Padding(0) } }
        };
        var colItem = new DataGridViewTextBoxColumn
        {
            Name = "item",
            HeaderText = "条目",
            FillWeight = 66,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        _grid.Columns.AddRange(colRank, colGroup, colItem);

        _cardResult.Controls.Add(_grid);
        _cardResult.Controls.Add(_groupBar);
        _cardResult.Controls.Add(_resultHeader);

        _main.Controls.Add(_cardInput, 0, 0);
        _main.Controls.Add(_cardResult, 1, 0);

        // ── 底部操作栏 ──
        _bottom = new Panel { Dock = DockStyle.Bottom, Height = 90 };

        _btnRank = new FlatButton("Rank") { Location = new Point(24, 20), Size = new Size(176, 48) };
        _btnRank.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);
        _btnDocx = new FlatButton("Word") { Location = new Point(212, 20), Size = new Size(166, 48) };
        _btnDocx.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
        _btnMd = new FlatButton("Markdown") { Location = new Point(390, 20), Size = new Size(142, 48) };
        _btnCsv = new FlatButton("CSV") { Location = new Point(544, 20), Size = new Size(112, 48) };

        _btnRank.Click += (_, _) => Rank();
        _btnDocx.Click += (_, _) => ExportDocx();
        _btnMd.Click += (_, _) => ExportMarkdown();
        _btnCsv.Click += (_, _) => ExportCsv();

        _lblStatus = new Label
        {
            Font = new Font("Microsoft YaHei UI", 9f),
            AutoSize = false,
            Size = new Size(420, 26),
            TextAlign = ContentAlignment.MiddleRight,
            AutoEllipsis = true,
            Text = ""
        };

        _bottom.Controls.AddRange(new Control[] { _btnRank, _btnDocx, _btnMd, _btnCsv, _lblStatus });
        _bottom.Resize += (_, _) => LayoutStatus();

        _themeArt = new ThemeArtPanel { Visible = false };
        Controls.Add(_main);
        Controls.Add(_bottom);
        Controls.Add(_header);
        Controls.Add(_themeArt);
        _themeArt.BringToFront();

        Resize += (_, _) => { LayoutHeaderButtons(); LayoutStatus(); LayoutThemeArt(); };
        DragEnter += OnDragEnterFiles;
        DragDrop += OnDragDropFiles;

        ResumeLayout(true);
    }

    private FlatButton MakeSmallButton(int width)
    {
        return new FlatButton("") { Size = new Size(width, 30), Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular) };
    }

    private static int MeasureText(string text, Font font) => TextRenderer.MeasureText(text, font).Width;

    private void LayoutThemeArt()
    {
        if (_themeArt == null || _main == null) return;
        var show = _themeArt.Art != null;
        if (show)
        {
            const int artW = 236;
            var x = Math.Max(24, ClientSize.Width - 24 - artW);
            var y = _header.Bottom + 6;
            var h = Math.Max(140, _bottom.Top - y - 6);
            _themeArt.SetBounds(x, y, artW, h);
            _themeArt.Visible = true;
            _themeArt.BringToFront();
            var padding = new Padding(24, 2, 24 + artW + 18, 2);
            if (_main.Padding != padding) _main.Padding = padding;
        }
        else
        {
            _themeArt.Visible = false;
            var padding = new Padding(24, 2, 24, 2);
            if (_main.Padding != padding) _main.Padding = padding;
        }
    }

    private void LayoutHeaderButtons()
    {
        // 右上角：Win11 风格的最小化 / 最大化 / 关闭按钮（46×32）
        const int capW = 46, capH = 32;
        _capClose.SetBounds(_header.Width - capW, 0, capW, capH);
        _capMax.SetBounds(_header.Width - capW * 2, 0, capW, capH);
        _capMin.SetBounds(_header.Width - capW * 3, 0, capW, capH);

        const int y = 46, h = 30;
        var wSet = Math.Max(74, MeasureText(_btnSettings.Text, _btnSettings.Font) + 26);
        var x = Math.Max(68, _header.Width - 24 - wSet);
        _btnSettings.SetBounds(x, y, wSet, h);
    }

    private void LayoutInputFooter()
    {
        const int gap = 10, y = 6, h = 40;
        var wOcr = Math.Max(140, MeasureText(_btnOcr.Text, _btnOcr.Font) + 34);
        var wCam = Math.Max(104, MeasureText(_btnCamera.Text, _btnCamera.Font) + 30);
        var wClear = Math.Max(76, MeasureText(_btnClear.Text, _btnClear.Font) + 30);

        // 空间不足时压缩摄像头按钮文字宽度，避免溢出卡片
        var maxTotal = Math.Max(240, _inputFooter.Width);
        while (wOcr + wCam + wClear + gap * 2 > maxTotal && wCam > 84) wCam -= 4;

        _btnOcr.SetBounds(0, y, wOcr, h);
        _btnCamera.SetBounds(wOcr + gap, y, wCam, h);
        _btnClear.SetBounds(wOcr + gap + wCam + gap, y, wClear, h);
    }

    private void LayoutBottom()
    {
        const int x0 = 24, y = 20, h = 48, gap = 12;
        var x = x0;
        void Place(FlatButton b, int extra, int min)
        {
            var w = Math.Max(min, MeasureText(b.Text, b.Font) + extra);
            b.SetBounds(x, y, w, h);
            x += w + gap;
        }
        Place(_btnRank, 56, 150);
        Place(_btnDocx, 44, 112);
        Place(_btnMd, 40, 112);
        Place(_btnCsv, 36, 96);
        _bottomButtonsRight = x - gap;
        LayoutStatus();
    }

    private void LayoutStatus()
    {
        var w = Math.Max(120, _bottom.Width - 24 - (_bottomButtonsRight + 16));
        _lblStatus.SetBounds(_bottomButtonsRight + 16, 31, w, 26);
    }

    // ───────────────────────── 语言 ─────────────────────────

    private string BuildWindowTitle()
    {
        var custom = (_config.WindowTitle ?? string.Empty).Trim();
        if (custom.Length > 0) return custom;
        var v = typeof(MainForm).Assembly.GetName().Version;
        var ver = v == null ? string.Empty : $" v{v.Major}.{v.Minor}.{Math.Max(v.Build, 0)}";
        return L.T("AppName") + ver;
    }

    private void ApplyLanguage()
    {
        SuspendLayout();

        Text = BuildWindowTitle();
        _lblTitle.Text = L.T("AppName");
        _lblSubtitle.Text = L.T("Subtitle");
        _lblInputTitle.Text = L.T("InputTitle");
        _lblResultTitle.Text = L.T("ResultTitle");
        _input.Box.PlaceholderText = L.T("Placeholder");
        _btnRank.Text = L.T("BtnRank");
        _btnOcr.Text = L.T("BtnOcr");
        _btnCamera.Text = L.T("BtnCamera");
        _btnClear.Text = L.T("BtnClear");
        _btnDocx.Text = L.T("BtnDocx");
        _btnMd.Text = L.T("BtnMd");
        _btnCsv.Text = L.T("BtnCsv");
        _btnSettings.Text = "⚙ " + L.T("BtnSettings");
        _grid.Columns["rank"].HeaderText = L.T("ColRank");
        _grid.Columns["group"].HeaderText = L.T("ColGroup");
        _grid.Columns["item"].HeaderText = L.T("ColItem");
        _lblGroupSize.Text = L.T("LblGroupSize");
        UpdateGroupControls();

        if (_ranked.Count > 0) RenderGrid();
        UpdateResultHint();

        RefreshCount();

        if (!_ocrBusy)
            _lblStatus.Text = _ocrAvailable
                ? L.T("StatusReady") + " · " + _ocrDesc
                : L.T("StatusNoOcr") + " · " + _ocrDesc;

        ResumeLayout(true);
        LayoutHeaderButtons();
        LayoutInputFooter();
        LayoutGroupBar();
        LayoutBottom();
    }

    // ───────────────────────── 主题 ─────────────────────────

    private void OpenSettings()
    {
        using var dlg = new SettingsForm(_config);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        _config = dlg.Result;
        ThemeManager.SaveConfig(_config);
        L.SetLanguage(_config.Language);
        ApplyLanguage();
        ApplyTheme();
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (_config.ThemeMode != ThemeManager.ModeAuto) return;
        if (IsDisposed) return;
        try
        {
            BeginInvoke(new Action(() => { if (!IsDisposed) ApplyTheme(); }));
        }
        catch { }
    }

    private void ApplyTheme()
    {
        _p = ThemeManager.Resolve(_config.ThemeMode);
        var p = _p;

        SuspendLayout();
        BackColor = p.Bg;
        ForeColor = p.Text;
        _header.BackColor = p.Bg;
        _bottom.BackColor = p.Bg;

        var capHover = p.IsDark ? Color.FromArgb(42, 49, 59) : Color.FromArgb(230, 233, 238);
        var capPressed = p.IsDark ? Color.FromArgb(56, 63, 74) : Color.FromArgb(214, 219, 226);
        _capMin.SetTheme(p.Text, capHover, capPressed);
        _capMax.SetTheme(p.Text, capHover, capPressed);
        _capClose.SetTheme(p.Text, capHover, capPressed);

        _lblBadge.ForeColor = p.Accent;
        _lblTitle.ForeColor = p.Text;
        _lblSubtitle.ForeColor = p.Muted;

        _cardInput.SetColors(p.Card, p.Border);
        _cardResult.SetColors(p.Card, p.Border);
        _inputHeader.BackColor = p.Card;
        _inputFooter.BackColor = p.Card;
        _resultHeader.BackColor = p.Card;
        _groupBar.BackColor = p.Card;
        _lblGroupSize.ForeColor = p.Muted;
        _numGroupSize.BackColor = p.InputBg;
        _numGroupSize.ForeColor = p.Text;
        _lblInputTitle.ForeColor = p.Text;
        _lblCount.ForeColor = p.Muted;
        _lblResultTitle.ForeColor = p.Text;
        _lblResultHint.ForeColor = p.Muted;
        _input.SetColors(p.InputBg, p.Border, p.Accent, p.Text);

        ThemeGrid();

        _btnRank.SetColors(p.Accent, Color.White, p.AccentHover);
        _btnOcr.SetColors(p.Blue, Color.White, p.BlueHover);
        _btnCamera.SetColors(p.Card, p.Text, p.GhostHover, p.Border);
        _btnClear.SetColors(p.Card, p.Muted, p.GhostHover, p.Border);
        _btnDocx.SetColors(p.Success, Color.White, p.SuccessHover);
        _btnMd.SetColors(p.Card, p.Text, p.GhostHover, p.Border);
        _btnCsv.SetColors(p.Card, p.Text, p.GhostHover, p.Border);

        _btnSettings.SetColors(p.CardAlt, p.Text, p.GhostHover, p.Border);
        _themeArt.Art = ThemeArt.Get(_config.ThemeMode);
        _themeArt.BorderColor = p.Accent;
        _themeArt.AccentColor = p.Accent;
        _themeArt.CardColor = p.Card;
        _themeArt.IsDark = p.IsDark;
        _themeArt.Caption = _themeArt.Art != null ? ThemeManager.DisplayName(_config.ThemeMode) : string.Empty;

        ThemeGroupButton();

        _lblStatus.ForeColor = p.Muted;

        ResumeLayout(true);
        LayoutThemeArt();
        ApplyWindowChrome();
        Invalidate(true);
    }

    private void ApplyWindowChrome()
    {
        WindowFx.Apply(this, _p.IsDark, 10);
        if (_input.Box.IsHandleCreated) WindowFx.SetControlTheme(_input.Box.Handle, _p.IsDark);
        if (_numGroupSize.IsHandleCreated) WindowFx.SetControlTheme(_numGroupSize.Handle, _p.IsDark);
        Invalidate();
    }

    private void ThemeGrid()
    {
        var p = _p;
        _grid.BackgroundColor = p.Card;
        _grid.GridColor = p.GridLine;

        _grid.ColumnHeadersDefaultCellStyle.BackColor = p.CardAlt;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = p.Muted;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = p.CardAlt;
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = p.Muted;

        _grid.DefaultCellStyle.BackColor = p.Card;
        _grid.DefaultCellStyle.ForeColor = p.Text;
        _grid.DefaultCellStyle.SelectionBackColor = p.SelectBg;
        _grid.DefaultCellStyle.SelectionForeColor = p.Text;

        // RowsDefaultCellStyle 默认自带白底，会覆盖 DataGridView 级默认色，必须单独设置
        var rs = _grid.RowsDefaultCellStyle;
        rs.BackColor = p.Card;
        rs.ForeColor = p.Text;
        rs.SelectionBackColor = p.SelectBg;
        rs.SelectionForeColor = p.Text;

        _grid.Columns[0].DefaultCellStyle.ForeColor = p.Accent;
        _grid.Columns[0].DefaultCellStyle.SelectionForeColor = p.Accent;
        _grid.Columns[0].HeaderCell.Style.ForeColor = p.Muted;
        _grid.Columns["group"].DefaultCellStyle.ForeColor = p.Muted;
        _grid.Columns["group"].DefaultCellStyle.SelectionForeColor = p.Muted;
        _grid.Columns["group"].HeaderCell.Style.ForeColor = p.Muted;
        _grid.Invalidate();
    }

    // ───────────────────────── 输入与排名 ─────────────────────────

    private List<string> ParseItems()
    {
        return _input.Box.Text
            .Replace("\r\n", "\n").Replace('\r', '\n')
            .Split('\n')
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .ToList();
    }

    private void RefreshCount()
    {
        var n = ParseItems().Count;
        _lblCount.Text = L.F("CountFmt", n);
    }

    private void Rank()
    {
        RefreshCount();
        var items = ParseItems();
        if (items.Count == 0)
        {
            MessageBox.Show(this, L.T("MsgNoList"), L.T("AppName"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Fisher–Yates 洗牌，随机源使用密码学安全 RNG
        var arr = items.ToArray();
        for (var i = arr.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }

        _ranked.Clear();
        for (var i = 0; i < arr.Length; i++)
            _ranked.Add(new RankItem { Rank = i + 1, Text = arr[i] });

        RenderGrid();

        _resultCount = arr.Length;
        _resultTime = DateTime.Now.ToString("HH:mm:ss");
        UpdateResultHint();
        _lblStatus.Text = BuildRankDoneStatus(arr.Length);
    }

    // ───────────────────────── 分组 ─────────────────────────

    private bool GroupingEnabled => _config.GroupEnabled;

    private int GroupSize => GroupingEnabled ? Math.Max(2, (int)_numGroupSize.Value) : 1;

    private void ToggleGrouping()
    {
        _config.GroupEnabled = !_config.GroupEnabled;
        if (_config.GroupEnabled && _numGroupSize.Value < 2) _numGroupSize.Value = 2;
        _config.GroupSize = Math.Max(2, (int)_numGroupSize.Value);
        ThemeManager.SaveConfig(_config);

        UpdateGroupControls();
        ThemeGroupButton();
        if (_ranked.Count == 0) return;
        RenderGrid();
        UpdateResultHint();
        _lblStatus.Text = BuildRankDoneStatus(_ranked.Count);
    }

    private void UpdateGroupControls()
    {
        _btnGroupToggle.Text = L.T(GroupingEnabled ? "GroupToggleOn" : "GroupToggleOff");
        _lblGroupSize.Enabled = GroupingEnabled;
        _numGroupSize.Enabled = GroupingEnabled;
        LayoutGroupBar();
    }

    private void ThemeGroupButton()
    {
        var p = _p;
        if (GroupingEnabled)
            _btnGroupToggle.SetColors(p.CardAlt, p.Text, p.GhostHover, p.Accent);
        else
            _btnGroupToggle.SetColors(p.Card, p.Muted, p.GhostHover, p.Border);
    }

    private void OnGroupSizeChanged()
    {
        var gs = Math.Max(2, (int)_numGroupSize.Value);
        _config.GroupSize = gs;
        if (!GroupingEnabled) return;
        ThemeManager.SaveConfig(_config);

        if (_ranked.Count == 0) return;
        RenderGrid();
        UpdateResultHint();
        _lblStatus.Text = BuildRankDoneStatus(_ranked.Count);
    }

    private string BuildRankDoneStatus(int count)
    {
        var gs = GroupSize;
        return gs > 1
            ? L.F("StatusRankGroupDoneFmt", count, (count + gs - 1) / gs)
            : L.F("StatusRankDoneFmt", count);
    }

    private void RenderGrid()
    {
        var gs = GroupSize;
        var grouped = gs > 1;
        _grid.Columns["group"].Visible = grouped;
        _grid.Rows.Clear();
        for (var i = 0; i < _ranked.Count; i++)
        {
            var groupText = grouped ? L.F("GroupFmt", i / gs + 1) : string.Empty;
            _grid.Rows.Add(i + 1, groupText, _ranked[i].Text);
        }
        _grid.ClearSelection();
    }

    private void UpdateResultHint()
    {
        if (_ranked.Count == 0)
        {
            _lblResultHint.Text = L.T("NotGenerated");
            return;
        }
        var gs = GroupSize;
        _lblResultHint.Text = gs > 1
            ? L.F("ResultHintGroupFmt", _ranked.Count, gs, (_ranked.Count + gs - 1) / gs, _resultTime)
            : L.F("ResultHintFmt", _resultCount, _resultTime);
    }

    private void LayoutGroupBar()
    {
        _btnGroupToggle.SetBounds(0, 1, 148, 30);
        var w = TextRenderer.MeasureText(_lblGroupSize.Text, _lblGroupSize.Font).Width;
        _lblGroupSize.Location = new Point(160, 7);
        _numGroupSize.SetBounds(160 + w + 8, 1, 78, 30);
    }

    private void ClearAll()
    {
        _input.Box.Text = string.Empty;
        _grid.Rows.Clear();
        _ranked.Clear();
        _resultCount = 0;
        _resultTime = string.Empty;
        _lblResultHint.Text = L.T("NotGenerated");
        _lblStatus.Text = L.T("StatusCleared");
        RefreshCount();
    }

    // ───────────────────────── OCR ─────────────────────────

    private async Task PickAndRunOcrAsync()
    {
        using var dlg = new OpenFileDialog
        {
            Title = L.T("BtnOcr"),
            Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff;*.gif|All files (*.*)|*.*",
            Multiselect = true
        };

        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        await RunOcrAsync(dlg.FileNames);
    }

    private async Task CaptureFromCameraAsync()
    {
        if (_ocrBusy) return;
        if (!_ocrAvailable)
        {
            MessageBox.Show(this, L.F("MsgOcrNoEngine", _ocrDesc), L.T("BtnOcr"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var dlg = new CameraForm(_p);
        if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(dlg.CapturedPath)) return;

        var path = dlg.CapturedPath!;
        try
        {
            await RunOcrAsync(new[] { path }, L.T("CamPhotoName"));
        }
        finally
        {
            try { File.Delete(path); } catch { }
        }
    }

    private async Task RunOcrAsync(IReadOnlyList<string> files, string? displayName = null)
    {
        if (_ocrBusy || files.Count == 0) return;

        if (!_ocrAvailable)
        {
            MessageBox.Show(this, L.F("MsgOcrNoEngine", _ocrDesc), L.T("BtnOcr"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _ocrBusy = true;
        _btnOcr.Enabled = false;
        _btnCamera.Enabled = false;
        _btnRank.Enabled = false;
        var sw = Stopwatch.StartNew();
        var allLines = new List<string>();
        var errors = new List<string>();

        try
        {
            for (var i = 0; i < files.Count; i++)
            {
                var itemName = displayName ?? Path.GetFileName(files[i]);
                _lblStatus.Text = L.F("StatusOcrBusyFmt", i + 1, files.Count, itemName);
                var outcome = await OcrService.RecognizeFileAsync(files[i]);
                if (outcome.Ok)
                {
                    if (outcome.LineCount > 0)
                    {
                        allLines.AddRange(outcome.Text
                            .Split('\n')
                            .Select(s => s.Trim())
                            .Where(s => s.Length > 0));
                    }
                }
                else
                {
                    errors.Add($"{itemName}: {outcome.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
        }
        finally
        {
            sw.Stop();
        }

        if (allLines.Count > 0)
        {
            var append = string.Join(Environment.NewLine, allLines);
            var existing = _input.Box.Text;
            _input.Box.Text = string.IsNullOrWhiteSpace(existing)
                ? append
                : existing.TrimEnd('\r', '\n') + Environment.NewLine + append;
            RefreshCount();
            _lblStatus.Text = L.F("StatusOcrDoneFmt", allLines.Count, sw.Elapsed.TotalSeconds);
        }
        else
        {
            _lblStatus.Text = errors.Count > 0 ? L.T("StatusOcrFail") : L.T("StatusOcrEmpty");
        }

        _ocrBusy = false;
        _btnOcr.Enabled = true;
        _btnCamera.Enabled = true;
        _btnRank.Enabled = true;

        if (errors.Count > 0)
        {
            var detail = string.Join("\n", errors.Take(8)) +
                         (errors.Count > 8 ? $"\n… (+{errors.Count - 8})" : string.Empty);
            MessageBox.Show(this, L.F("MsgOcrPartialFmt", detail), "OCR",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static bool IsImageFile(string path)
    {
        try { return ImageExts.Contains(Path.GetExtension(path).ToLowerInvariant()); }
        catch { return false; }
    }

    private void OnDragEnterFiles(object? sender, DragEventArgs e)
    {
        if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            e.Effect = files != null && files.Any(IsImageFile) ? DragDropEffects.Copy : DragDropEffects.None;
        }
    }

    private async void OnDragDropFiles(object? sender, DragEventArgs e)
    {
        if (e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        var files = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (files == null) return;
        var images = files.Where(IsImageFile).ToList();
        if (images.Count > 0) await RunOcrAsync(images);
    }

    // ───────────────────────── 导出 ─────────────────────────

    private bool EnsureRanked()
    {
        if (_ranked.Count > 0) return true;
        MessageBox.Show(this, L.T("MsgNoResult"), L.T("AppName"),
            MessageBoxButtons.OK, MessageBoxIcon.Information);
        return false;
    }

    private static string DesktopDir => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    private static string SafeFileBase()
    {
        var name = L.T("AppName");
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return $"{name}-{DateTime.Now:yyyyMMdd-HHmmss}";
    }

    private void ExportDocx()
    {
        if (!EnsureRanked()) return;
        using var dlg = new SaveFileDialog
        {
            Title = L.T("BtnDocx"),
            Filter = "Word (*.docx)|*.docx",
            FileName = SafeFileBase() + ".docx",
            InitialDirectory = DesktopDir,
            OverwritePrompt = true,
            AddExtension = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            Exporter.ExportDocx(_ranked, dlg.FileName, "随机排名结果", GroupSize);
            _lblStatus.Text = "✓ " + Path.GetFileName(dlg.FileName);
            AskOpen(dlg.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, L.F("MsgExportFailFmt", ex.Message), L.T("AppName"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportMarkdown()
    {
        if (!EnsureRanked()) return;
        using var dlg = new SaveFileDialog
        {
            Title = L.T("BtnMd"),
            Filter = "Markdown (*.md)|*.md",
            FileName = SafeFileBase() + ".md",
            InitialDirectory = DesktopDir,
            OverwritePrompt = true,
            AddExtension = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            Exporter.ExportMarkdown(_ranked, dlg.FileName, groupSize: GroupSize);
            _lblStatus.Text = "✓ " + Path.GetFileName(dlg.FileName);
            AskOpen(dlg.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, L.F("MsgExportFailFmt", ex.Message), L.T("AppName"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportCsv()
    {
        if (!EnsureRanked()) return;
        using var dlg = new SaveFileDialog
        {
            Title = L.T("BtnCsv"),
            Filter = "CSV (*.csv)|*.csv",
            FileName = SafeFileBase() + ".csv",
            InitialDirectory = DesktopDir,
            OverwritePrompt = true,
            AddExtension = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            Exporter.ExportCsv(_ranked, dlg.FileName, GroupSize);
            _lblStatus.Text = "✓ " + Path.GetFileName(dlg.FileName);
            AskOpen(dlg.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, L.F("MsgExportFailFmt", ex.Message), L.T("AppName"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AskOpen(string path)
    {
        var r = MessageBox.Show(this, L.F("MsgExportOkFmt", path), L.T("AppName"),
            MessageBoxButtons.YesNo, MessageBoxIcon.Information);
        if (r != DialogResult.Yes) return;
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch { }
    }

    // ───────────────────────── 其它事件 ─────────────────────────

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowFx.EnableBorderless(this, true);
        ApplyWindowChrome();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        MaximizedBounds = Screen.FromControl(this).WorkingArea;
        _normalBounds = Bounds;
        _lastWindowState = WindowState;
        UpdateCaptionState();
    }

    protected override void OnMove(EventArgs e)
    {
        base.OnMove(e);
        if (WindowState == FormWindowState.Normal && _lastWindowState == FormWindowState.Normal && !_restoringNormal && _normalBounds.Width > 0)
            _normalBounds = Bounds;
    }

    private void UpdateCaptionState()
    {
        if (_capMax == null) return;
        var glyph = WindowState == FormWindowState.Maximized
            ? CaptionButton.Glyph.Restore
            : CaptionButton.Glyph.Maximize;
        if (_capMax.ButtonGlyph != glyph) _capMax.ButtonGlyph = glyph;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        var state = WindowState;
        if (state == FormWindowState.Normal)
        {
            if (_lastWindowState == FormWindowState.Maximized && _normalBounds.Width > 0)
            {
                // 还原时系统会按隐藏的边框把窗口放大一圈，这里纠正回最大化前的尺寸
                var target = _normalBounds;
                _restoringNormal = true;
                BeginInvoke(new Action(() =>
                {
                    if (!IsDisposed && WindowState == FormWindowState.Normal && Bounds.Size != target.Size)
                        Bounds = target;
                }));
                if (_restoreFixTimer == null)
                {
                    _restoreFixTimer = new System.Windows.Forms.Timer { Interval = 70 };
                    _restoreFixTimer.Tick += (_, _) =>
                    {
                        _restoreFixTimer!.Stop();
                        try
                        {
                            if (!IsDisposed && WindowState == FormWindowState.Normal)
                            {
                                if (_normalBounds.Width > 0 && Bounds.Size != _normalBounds.Size)
                                    Bounds = _normalBounds;
                                _normalBounds = Bounds;
                            }
                        }
                        finally { _restoringNormal = false; }
                    };
                }
                _restoreFixTimer.Stop();
                _restoreFixTimer.Start();
            }
            else if (_lastWindowState == FormWindowState.Normal && !_restoringNormal)
            {
                _normalBounds = Bounds;
            }
        }
        else if (_lastWindowState == FormWindowState.Normal && state == FormWindowState.Maximized)
        {
            // 保留最大化前的正常尺寸，供还原使用
        }
        _lastWindowState = state;

        WindowFx.Clip(this, 10);
        UpdateCaptionState();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (WindowState != FormWindowState.Maximized)
            WindowFx.PaintRoundedBorder(e.Graphics, ClientSize, _p.Border, 10);
    }

    protected override void WndProc(ref Message m)
    {
        // 手动边缘缩放：不使用 WS_THICKFRAME（Win10 会给带该样式的窗口重画原生标题栏）
        if (_resizing)
        {
            if (m.Msg == 0x0200) // WM_MOUSEMOVE
            {
                var lp = unchecked((int)(long)m.LParam);
                var client = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
                ApplyManualResize(PointToScreen(client));
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == 0x0202 || m.Msg == 0x0203 || m.Msg == 0x001F) // LBUTTONUP / LBUTTONDBLCLK / CANCELMODE
            {
                EndManualResize();
                m.Result = IntPtr.Zero;
                return;
            }
        }
        if (m.Msg == 0x00A1 && WindowState != FormWindowState.Maximized) // WM_NCLBUTTONDOWN
        {
            var ht = unchecked((int)(long)m.WParam);
            if (ht >= 10 && ht <= 17)
            {
                BeginManualResize(ht);
                return;
            }
        }

        // 边缘缩放命中测试（左/右/上/下/四角）
        if (m.Msg == 0x0084 && WindowState != FormWindowState.Maximized)
        {
            var lp = unchecked((int)(long)m.LParam);
            var screenPt = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
            var ht = WindowFx.HitTest(this, PointToClient(screenPt));
            if (ht != 0) { m.Result = (IntPtr)ht; return; }
        }
        base.WndProc(ref m);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Control && e.Alt && e.KeyCode == Keys.E)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            ShowNextEasterEgg();
            base.OnKeyDown(e);
            return;
        }
        if (e.Control && e.Alt && e.KeyCode == Keys.H)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            ShowSpecialEgg();
            base.OnKeyDown(e);
            return;
        }
        if (e.Control && e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            Rank();
        }
        base.OnKeyDown(e);
    }

    private void ShowNextEasterEgg()
    {
        _eggIndex = _eggIndex % 3 + 1;
        var title = L.T("Egg" + _eggIndex + "Title");
        var body = L.T("Egg" + _eggIndex + "Body");
        MessageBox.Show(this, body, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowSpecialEgg()
    {
        MessageBox.Show(this, L.T("Egg4Body"), L.T("Egg4Title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        base.OnFormClosed(e);
    }
}