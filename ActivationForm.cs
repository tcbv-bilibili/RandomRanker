using System;
using System.Drawing;
using System.Windows.Forms;

namespace RandomRanker;

/// <summary>启动时的激活窗口：未激活时必须输入有效激活码才能进入主界面。</summary>
public sealed class ActivationForm : Form
{
    private readonly Palette _p;

    private Label _lblTitle = null!, _lblSub = null!, _lblDesc = null!, _lblMachine = null!, _lblCode = null!, _lblStatus = null!, _lblFoot = null!;
    private TextBox _txtMachine = null!, _txtCode = null!;
    private FlatButton _btnCopy = null!, _btnActivate = null!, _btnExit = null!;
    private Panel _content = null!, _titleBar = null!;
    private Label _tbIcon = null!, _tbTitle = null!;
    private CaptionButton _btnClose = null!;

    public ActivationForm()
    {
        var cfg = ThemeManager.LoadConfig();
        _p = ThemeManager.Resolve(cfg.ThemeMode);

        BuildUi();
        ApplyTheme();

        Shown += (_, _) => _txtCode.Focus();
    }

    private void BuildUi()
    {
        SuspendLayout();
        Text = "随机排名器 · 激活 / Activation";
        Font = new Font("Microsoft YaHei UI", 9.5f);
        FormBorderStyle = FormBorderStyle.None;
        Padding = new Padding(1);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(660, 530);
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;

        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch { }

        // Win11 风格自绘标题栏
        _titleBar = new Panel { Location = new Point(1, 1), Size = new Size(660 - 1 - 46, 36) };
        _tbIcon = new Label
        {
            Text = "🏆",
            Font = new Font("Segoe UI Emoji", 10.5f),
            AutoSize = true,
            Location = new Point(12, 7),
            BackColor = Color.Transparent
        };
        _tbTitle = new Label
        {
            Text = "随机排名器 · 激活 / Activation",
            Font = new Font("Microsoft YaHei UI", 10f),
            AutoSize = true,
            Location = new Point(40, 8),
            BackColor = Color.Transparent
        };
        _titleBar.Controls.Add(_tbIcon);
        _titleBar.Controls.Add(_tbTitle);
        _btnClose = new CaptionButton(CaptionButton.Glyph.Close) { Location = new Point(660 - 1 - 46, 1), Size = new Size(46, 32) };
        _btnClose.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        foreach (var dragArea in new Control[] { _titleBar, _tbIcon, _tbTitle })
        {
            dragArea.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Left) WindowFx.BeginDrag(this);
            };
        }

        _lblTitle = new Label
        {
            Text = "🔐 激活随机排名器",
            Font = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(36, 24),
            BackColor = Color.Transparent
        };
        _lblSub = new Label
        {
            Text = "Activation required · 请输入激活码后继续使用",
            Font = new Font("Microsoft YaHei UI", 9.5f),
            AutoSize = true,
            Location = new Point(39, 66),
            BackColor = Color.Transparent
        };
        _lblDesc = new Label
        {
            Text = "• 一机一码：2000 个独立 256 位激活码，每个激活码只能绑定一台设备\n• 个人主激活码：由作者设置，可在多台设备上使用\n• 激活完全离线完成，授权信息仅保存在本机",
            Font = new Font("Microsoft YaHei UI", 9.2f),
            AutoSize = false,
            Size = new Size(588, 68),
            Location = new Point(39, 98),
            BackColor = Color.Transparent
        };

        _lblMachine = new Label
        {
            Text = "机器识别码 / Machine ID",
            Font = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(36, 180),
            BackColor = Color.Transparent
        };
        _txtMachine = new TextBox
        {
            ReadOnly = true,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 11f),
            Location = new Point(36, 206),
            Size = new Size(486, 32),
            TabStop = false
        };
        _btnCopy = new FlatButton("复制") { Location = new Point(532, 203), Size = new Size(92, 36) };
        _btnCopy.Click += (_, _) =>
        {
            try { Clipboard.SetText(_txtMachine.Text); _btnCopy.Text = "已复制"; } catch { }
        };

        _lblCode = new Label
        {
            Text = "激活码 / Activation code",
            Font = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(36, 262),
            BackColor = Color.Transparent
        };
        _txtCode = new TextBox
        {
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 12f),
            Location = new Point(36, 288),
            Size = new Size(588, 36),
            PlaceholderText = "XXXX-XXXX-XXXX-… 或输入主激活码",
            MaxLength = 128
        };

        _lblStatus = new Label
        {
            Text = "",
            Font = new Font("Microsoft YaHei UI", 9.2f),
            AutoSize = false,
            Size = new Size(588, 44),
            Location = new Point(36, 334),
            BackColor = Color.Transparent
        };

        _btnExit = new FlatButton("退出 / Exit") { Location = new Point(320, 392), Size = new Size(112, 44) };
        _btnActivate = new FlatButton("激活 / Activate") { Location = new Point(444, 392), Size = new Size(180, 44) };
        _btnActivate.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
        _btnExit.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        _btnActivate.Click += (_, _) => DoActivate();

        _lblFoot = new Label
        {
            Text = "激活码不区分连字符与空格 · 一机一码激活码仅可绑定一台电脑，测试激活码可见Github相关页面，购买可联系3834078323@qq.com",
            Font = new Font("Microsoft YaHei UI", 8.5f),
            AutoSize = false,
            Size = new Size(588, 38),
            Location = new Point(36, 448),
            BackColor = Color.Transparent
        };

        _content = new Panel { Location = new Point(1, 37), Size = new Size(658, 492) };
        _content.Controls.AddRange(new Control[]
        {
            _lblTitle, _lblSub, _lblDesc, _lblMachine, _txtMachine, _btnCopy,
            _lblCode, _txtCode, _lblStatus, _btnExit, _btnActivate, _lblFoot
        });
        Controls.AddRange(new Control[] { _content, _titleBar, _btnClose });
        _btnClose.BringToFront();

        AcceptButton = _btnActivate;
    }

    private void DoActivate()
    {
        if (LicenseManager.TryActivate(_txtCode.Text, out var msg))
        {
            MessageBox.Show(this, msg, "激活成功 / Activated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        else
        {
            _lblStatus.Text = msg;
            _lblStatus.ForeColor = _p.Danger;
            _txtCode.Focus();
            _txtCode.SelectAll();
        }
    }

    private void ApplyTheme()
    {
        var p = _p;
        BackColor = p.Bg;
        ForeColor = p.Text;
        _content.BackColor = p.Bg;
        _titleBar.BackColor = p.Bg;
        _tbIcon.ForeColor = p.Accent;
        _tbTitle.ForeColor = p.Text;
        var capHover = p.IsDark ? Color.FromArgb(42, 49, 59) : Color.FromArgb(230, 233, 238);
        var capPressed = p.IsDark ? Color.FromArgb(56, 63, 74) : Color.FromArgb(214, 219, 226);
        _btnClose.SetTheme(p.Text, capHover, capPressed);
        _lblTitle.ForeColor = p.Text;
        _lblSub.ForeColor = p.Muted;
        _lblDesc.ForeColor = p.Muted;
        _lblMachine.ForeColor = p.Text;
        _lblCode.ForeColor = p.Text;
        _lblStatus.ForeColor = p.Danger;
        _lblFoot.ForeColor = p.Muted;

        _txtMachine.BackColor = p.CardAlt;
        _txtMachine.ForeColor = p.Text;
        _txtCode.BackColor = p.InputBg;
        _txtCode.ForeColor = p.Text;

        _btnCopy.SetColors(p.Card, p.Text, p.GhostHover, p.Border);
        _btnExit.SetColors(p.Card, p.Text, p.GhostHover, p.Border);
        _btnActivate.SetColors(p.Accent, Color.White, p.AccentHover);

        _txtMachine.Text = LicenseManager.GetMachineIdShort();

        WindowFx.Apply(this, p.IsDark, 10);
        WindowFx.SetControlTheme(_txtCode.Handle, p.IsDark);
        Invalidate(true);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowFx.EnableBorderless(this, false);
        WindowFx.Apply(this, _p.IsDark, 10);
        WindowFx.SetControlTheme(_txtCode.Handle, _p.IsDark);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        WindowFx.Clip(this, 10);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        WindowFx.PaintRoundedBorder(e.Graphics, ClientSize, _p.Border, 10);
    }
}