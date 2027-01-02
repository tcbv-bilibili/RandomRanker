using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace RandomRanker;

/// <summary>设置界面：主题、界面语言、窗口标题、激活状态、B 站主页与个人博客超链接。</summary>
public sealed class SettingsForm : Form
{
    public const string BilibiliUrl = "https://space.bilibili.com/1266383513";
    public const string BlogUrl = "https://sps.yy-gp.com/h3kcp/i.html";

    private static readonly string[] ThemeModes = ThemeManager.Options.Select(o => o.Mode).ToArray();

    private ThemeManager.Config _result;
    public ThemeManager.Config Result => _result;

    private Palette _p;
    private readonly LicenseState _lic;

    private Label _lblTitle = null!, _lblSub = null!, _lblSecApp = null!, _lblTheme = null!, _lblLang = null!;
    private Label _lblSecWin = null!, _lblWinTitle = null!, _lblHint = null!, _lblSecAct = null!, _lblActState = null!;
    private Label _lblMachine = null!, _lblSecAbout = null!, _lblDescLinks = null!;
    private Label _lblSecThanks = null!, _lblThanks = null!;
    private ThemedComboBox _cmbTheme = null!, _cmbLang = null!;
    private TextBox _txtTitle = null!, _txtMachine = null!;
    private FlatButton _btnCopy = null!, _btnSave = null!, _btnCancel = null!, _btnDeactivate = null!;
    private FlatButton _btnAboutApp = null!, _btnAboutUs = null!;
    private Panel _content = null!, _titleBar = null!;
    private Label _tbIcon = null!, _tbTitle = null!;
    private CaptionButton _btnClose = null!;
    private LinkLabel _linkBili = null!, _linkBlog = null!;
    private System.Windows.Forms.Timer _copyTimer = null!;
    private readonly IReadOnlyList<LangInfo> _langs = L.Languages;
    private bool _loading = true;
    private readonly int _groupSize;
    private readonly bool _groupEnabled;

    public SettingsForm(ThemeManager.Config current)
    {
        _groupSize = current.GroupSize;
        _groupEnabled = current.GroupEnabled;
        _result = new ThemeManager.Config
        {
            ThemeMode = current.ThemeMode,
            Language = current.Language,
            WindowTitle = current.WindowTitle,
            GroupEnabled = current.GroupEnabled,
            GroupSize = current.GroupSize
        };
        _p = ThemeManager.Resolve(current.ThemeMode);
        _lic = LicenseManager.GetState();

        BuildUi();
        LoadValues();
        _loading = false;
        ApplyTheme();

        _cmbTheme.SelectedIndexChanged += (_, _) =>
        {
            if (_loading) return;
            _p = ThemeManager.Resolve(ThemeModes[Math.Max(0, _cmbTheme.SelectedIndex)]);
            ApplyTheme();
        };
    }

    private void BuildUi()
    {
        SuspendLayout();

        Text = L.T("SettingsTitle");
        Font = new Font("Microsoft YaHei UI", 9.5f);
        FormBorderStyle = FormBorderStyle.None;
        Padding = new Padding(1);
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 756);
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.Dpi;

        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch { }

        // Win11 风格自绘标题栏
        _titleBar = new Panel { Location = new Point(1, 1), Size = new Size(718 - 46, 36) };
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
            Text = L.T("SettingsTitle"),
            Font = new Font("Microsoft YaHei UI", 10f),
            AutoSize = true,
            Location = new Point(40, 8),
            BackColor = Color.Transparent
        };
        _titleBar.Controls.Add(_tbIcon);
        _titleBar.Controls.Add(_tbTitle);
        _btnClose = new CaptionButton(CaptionButton.Glyph.Close) { Location = new Point(720 - 1 - 46, 1), Size = new Size(46, 32) };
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
            Text = L.T("SettingsTitle"),
            Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 18),
            BackColor = Color.Transparent
        };
        _lblSub = new Label
        {
            Text = L.T("SettingsSubtitle"),
            Font = new Font("Microsoft YaHei UI", 9f),
            AutoSize = true,
            Location = new Point(27, 58),
            BackColor = Color.Transparent
        };

        // 外观
        _lblSecApp = SectionLabel("SecAppearance", 24, 96);
        _lblTheme = new Label { Text = L.T("LblTheme"), AutoSize = true, Location = new Point(28, 133), BackColor = Color.Transparent };
        _cmbTheme = MakeCombo(196, 126, 300);
        _cmbTheme.MaxDropDownItems = 16;
        _cmbTheme.IntegralHeight = false;
        _cmbTheme.DropDownHeight = 430;
        _cmbTheme.Items.AddRange(ThemeManager.Options.Select(o => (object)L.T(o.NameKey)).ToArray());
        _lblLang = new Label { Text = L.T("LblLanguage"), AutoSize = true, Location = new Point(28, 175), BackColor = Color.Transparent };
        _cmbLang = MakeCombo(196, 168, 380);
        _cmbLang.MaxDropDownItems = 16;
        _cmbLang.IntegralHeight = false;
        _cmbLang.DropDownHeight = 380;

        // 窗口
        _lblSecWin = SectionLabel("SecWindow", 24, 214);
        _lblWinTitle = new Label { Text = L.T("LblWindowTitle"), AutoSize = true, Location = new Point(28, 251), BackColor = Color.Transparent };
        _txtTitle = new TextBox
        {
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Microsoft YaHei UI", 10f),
            Location = new Point(196, 244),
            Size = new Size(484, 32),
            MaxLength = 80
        };
        _lblHint = new Label
        {
            Text = L.T("HintWindowTitle"),
            Font = new Font("Microsoft YaHei UI", 8.5f),
            AutoSize = true,
            Location = new Point(197, 280),
            BackColor = Color.Transparent
        };

        // 激活信息
        _lblSecAct = SectionLabel("SecActivation", 24, 314);
        _lblActState = new Label
        {
            Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(28, 347),
            BackColor = Color.Transparent
        };
        _lblMachine = new Label { Text = L.T("LblMachineId"), AutoSize = true, Location = new Point(28, 381), BackColor = Color.Transparent };
        _txtMachine = new TextBox
        {
            ReadOnly = true,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 10.5f),
            Location = new Point(196, 374),
            Size = new Size(238, 30),
            TabStop = false
        };
        _btnCopy = new FlatButton(L.T("BtnCopy")) { Location = new Point(446, 371), Size = new Size(96, 34) };
        _btnCopy.Font = new Font("Microsoft YaHei UI", 9f);
        _btnCopy.Click += (_, _) =>
        {
            try { Clipboard.SetText(_txtMachine.Text); } catch { }
            _btnCopy.Text = L.T("Copied");
            _copyTimer.Stop();
            _copyTimer.Start();
        };
        _copyTimer = new System.Windows.Forms.Timer { Interval = 1600 };
        _copyTimer.Tick += (_, _) => { _copyTimer.Stop(); _btnCopy.Text = L.T("BtnCopy"); };
        _btnDeactivate = new FlatButton(L.T("BtnDeactivate")) { Location = new Point(554, 371), Size = new Size(126, 34) };
        _btnDeactivate.Font = new Font("Microsoft YaHei UI", 9f);
        _btnDeactivate.Click += (_, _) => OnDeactivate();

        // 关于与链接
        _lblSecAbout = SectionLabel("SecAbout", 24, 420);
        _lblDescLinks = new Label
        {
            Text = L.T("DescLinks"),
            Font = new Font("Microsoft YaHei UI", 9f),
            AutoSize = true,
            Location = new Point(28, 451),
            BackColor = Color.Transparent
        };
        _linkBili = MakeLink(L.T("BilibiliLink"), 28, 478, BilibiliUrl);
        _linkBlog = MakeLink(L.T("BlogLink"), 28, 504, BlogUrl);

        _btnAboutApp = new FlatButton(L.T("BtnAboutApp")) { Location = new Point(404, 472), Size = new Size(148, 38) };
        _btnAboutApp.Font = new Font("Microsoft YaHei UI", 9.5f);
        _btnAboutApp.Click += (_, _) => AboutForm.ShowApp(this, _p);
        _btnAboutUs = new FlatButton(L.T("BtnAboutUs")) { Location = new Point(560, 472), Size = new Size(128, 38) };
        _btnAboutUs.Font = new Font("Microsoft YaHei UI", 9.5f);
        _btnAboutUs.Click += (_, _) => AboutForm.ShowTeam(this, _p);

        // 鸣谢
        _lblSecThanks = SectionLabel("SecThanks", 24, 540);
        _lblThanks = new Label
        {
            Text = L.T("ThanksBody"),
            Font = new Font("Microsoft YaHei UI", 9f),
            AutoSize = false,
            Size = new Size(660, 114),
            Location = new Point(28, 568),
            BackColor = Color.Transparent
        };

        // 底部按钮
        _btnSave = new FlatButton(L.T("BtnSave")) { Location = new Point(416, 690), Size = new Size(140, 44) };
        _btnSave.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
        _btnCancel = new FlatButton(L.T("BtnCancel")) { Location = new Point(568, 690), Size = new Size(128, 44) };
        _btnSave.Click += (_, _) => OnSave();
        _btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        _content = new Panel { Location = new Point(1, 37), Size = new Size(718, 718) };
        _content.Controls.AddRange(new Control[]
        {
            _lblTitle, _lblSub,
            _lblSecApp, _lblTheme, _cmbTheme, _lblLang, _cmbLang,
            _lblSecWin, _lblWinTitle, _txtTitle, _lblHint,
            _lblSecAct, _lblActState, _lblMachine, _txtMachine, _btnCopy, _btnDeactivate,
            _lblSecAbout, _lblDescLinks, _linkBili, _linkBlog, _btnAboutApp, _btnAboutUs,
            _lblSecThanks, _lblThanks,
            _btnSave, _btnCancel
        });
        Controls.AddRange(new Control[] { _content, _titleBar, _btnClose });
        _btnClose.BringToFront();

        AcceptButton = _btnSave;
        CancelButton = _btnCancel;
        ResumeLayout(true);
    }

    private Label SectionLabel(string key, int x, int y) => new()
    {
        Text = "● " + L.T(key),
        Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold),
        AutoSize = true,
        Location = new Point(x, y),
        BackColor = Color.Transparent
    };

    private ThemedComboBox MakeCombo(int x, int y, int w) => new()
    {
        Font = new Font("Microsoft YaHei UI", 10f),
        Location = new Point(x, y),
        Size = new Size(w, 34)
    };

    private LinkLabel MakeLink(string text, int x, int y, string url)
    {
        var l = new LinkLabel
        {
            Text = text,
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 10f),
            Location = new Point(x, y),
            LinkBehavior = LinkBehavior.HoverUnderline,
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };
        l.LinkClicked += (_, _) => OpenUrl(url);
        return l;
    }

    private void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Link", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadValues()
    {
        var ti = Array.IndexOf(ThemeModes, _result.ThemeMode);
        _cmbTheme.SelectedIndex = ti >= 0 ? ti : 0;

        for (var i = 0; i < _langs.Count; i++)
            _cmbLang.Items.Add(_langs[i]);
        var li = -1;
        for (var i = 0; i < _langs.Count; i++)
            if (_langs[i].Code == _result.Language) { li = i; break; }
        _cmbLang.SelectedIndex = li >= 0 ? li : 0;

        _txtTitle.Text = _result.WindowTitle;

        _lblActState.Text = _lic.IsMaster
            ? L.T("ActivatedMaster")
            : L.F("ActivatedCodeFmt", _lic.CodeIndex.ToString("D2"));
        _txtMachine.Text = _lic.MachineIdShort;
        _btnDeactivate.Visible = _lic.Activated;
    }

    private void OnDeactivate()
    {
        if (MessageBox.Show(this, L.T("DeactivateConfirm"), L.T("DeactivateTitle"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        if (!LicenseManager.Deactivate(out var err))
        {
            MessageBox.Show(this, L.F("DeactivateFailedFmt", err), L.T("DeactivateTitle"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        MessageBox.Show(this, L.T("DeactivateDone"), L.T("DeactivateTitle"),
            MessageBoxButtons.OK, MessageBoxIcon.Information);
        RestartApp();
    }

    private void RestartApp()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
            {
                Process.Start(new ProcessStartInfo(exe)
                {
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(exe) ?? string.Empty
                });
            }
        }
        catch { }
        Application.Exit();
    }

    private void OnSave()
    {
        var lang = _cmbLang.SelectedItem as LangInfo ?? _langs[0];
        var title = (_txtTitle.Text ?? string.Empty).Trim();
        if (title.Length > 80) title = title[..80];

        _result = new ThemeManager.Config
        {
            ThemeMode = ThemeModes[Math.Max(0, _cmbTheme.SelectedIndex)],
            Language = lang.Code,
            WindowTitle = title,
            GroupEnabled = _groupEnabled,
            GroupSize = _groupSize
        };
        DialogResult = DialogResult.OK;
        Close();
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
        _tbTitle.Text = L.T("SettingsTitle");
        var capHover = p.IsDark ? Color.FromArgb(42, 49, 59) : Color.FromArgb(230, 233, 238);
        var capPressed = p.IsDark ? Color.FromArgb(56, 63, 74) : Color.FromArgb(214, 219, 226);
        _btnClose.SetTheme(p.Text, capHover, capPressed);

        foreach (var lbl in new[] { _lblTitle, _lblTheme, _lblLang, _lblWinTitle, _lblMachine })
            lbl.ForeColor = p.Text;
        _lblSub.ForeColor = p.Muted;
        _lblHint.ForeColor = p.Muted;
        _lblDescLinks.ForeColor = p.Muted;
        _lblThanks.ForeColor = p.Muted;

        foreach (var sec in new[] { _lblSecApp, _lblSecWin, _lblSecAct, _lblSecAbout, _lblSecThanks })
            sec.ForeColor = p.Accent;

        _lblActState.ForeColor = _lic.IsMaster ? p.Accent : p.Success;

        foreach (var cb in new[] { _cmbTheme, _cmbLang })
        {
            cb.SetColors(p.InputBg, p.Text, p.SelectBg, p.Text);
            WindowFx.SetControlTheme(cb.Handle, p.IsDark);
        }

        foreach (var tb in new[] { _txtTitle, _txtMachine })
        {
            tb.BackColor = p.InputBg;
            tb.ForeColor = p.Text;
            WindowFx.SetControlTheme(tb.Handle, p.IsDark);
        }
        _txtMachine.BackColor = p.CardAlt;

        _btnCopy.SetColors(p.Card, p.Text, p.GhostHover, p.Border);
        _btnDeactivate.SetColors(p.Card, p.Danger, p.GhostHover, p.Border);
        _btnCancel.SetColors(p.Card, p.Text, p.GhostHover, p.Border);
        _btnSave.SetColors(p.Accent, Color.White, p.AccentHover);
        _btnAboutApp.SetColors(p.Card, p.Text, p.GhostHover, p.Border);
        _btnAboutUs.SetColors(p.Card, p.Text, p.GhostHover, p.Border);

        foreach (var link in new[] { _linkBili, _linkBlog })
        {
            link.LinkColor = p.Accent;
            link.ActiveLinkColor = p.AccentHover;
            link.VisitedLinkColor = p.Accent;
            link.ForeColor = p.Accent;
        }

        WindowFx.Apply(this, p.IsDark, 10);
        Invalidate(true);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowFx.EnableBorderless(this, false);
        WindowFx.Apply(this, _p.IsDark, 10);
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

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _copyTimer?.Stop();
        _copyTimer?.Dispose();
        base.OnFormClosed(e);
    }
}