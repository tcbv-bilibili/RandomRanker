using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RandomRanker;

/// <summary>「关于本软件」与「关于我们」信息窗口。</summary>
public sealed class AboutForm : Form
{
    private readonly Palette _p;
    private readonly string _headingText;
    private readonly string _subtitleText;
    private readonly string _bodyText;

    private Panel _content = null!, _titleBar = null!, _bodyPanel = null!;
    private Label _tbIcon = null!, _tbTitle = null!, _lblHeading = null!, _lblSub = null!;
    private CaptionButton _btnClose = null!;
    private TextBox _txtBody = null!;
    private FlatButton _btnOk = null!;

    private AboutForm(Palette p, string heading, string subtitle, string body)
    {
        _p = p;
        _headingText = heading;
        _subtitleText = subtitle;
        _bodyText = body;

        BuildUi();
        ApplyTheme();
    }

    public static void ShowApp(IWin32Window owner, Palette palette) =>
        new AboutForm(palette, "关于本软件", "版本信息、系统架构与硬件环境", BuildAppInfo()).ShowDialog(owner);

    public static void ShowTeam(IWin32Window owner, Palette palette) =>
        new AboutForm(palette, "关于我们", "版权信息、开发者与联系方式", BuildTeamInfo()).ShowDialog(owner);

    private void BuildUi()
    {
        SuspendLayout();

        Text = _headingText;
        Font = new Font("Microsoft YaHei UI", 9.5f);
        FormBorderStyle = FormBorderStyle.None;
        Padding = new Padding(1);
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 648);
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.Dpi;

        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch { }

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
            Text = _headingText,
            Font = new Font("Microsoft YaHei UI", 10f),
            AutoSize = true,
            Location = new Point(40, 8),
            BackColor = Color.Transparent
        };
        _titleBar.Controls.Add(_tbIcon);
        _titleBar.Controls.Add(_tbTitle);
        _btnClose = new CaptionButton(CaptionButton.Glyph.Close) { Location = new Point(720 - 1 - 46, 1), Size = new Size(46, 32) };
        _btnClose.Click += (_, _) => Close();
        foreach (var dragArea in new Control[] { _titleBar, _tbIcon, _tbTitle })
        {
            dragArea.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Left) WindowFx.BeginDrag(this);
            };
        }

        _lblHeading = new Label
        {
            Text = _headingText,
            Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 18),
            BackColor = Color.Transparent
        };
        _lblSub = new Label
        {
            Text = _subtitleText,
            Font = new Font("Microsoft YaHei UI", 9f),
            AutoSize = true,
            Location = new Point(27, 58),
            BackColor = Color.Transparent
        };

        _bodyPanel = new Panel
        {
            Location = new Point(26, 92),
            Size = new Size(666, 444),
            Padding = new Padding(14, 12, 10, 12)
        };
        _txtBody = new TextBox
        {
            Text = _bodyText,
            Multiline = true,
            ReadOnly = true,
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            Font = new Font("Microsoft YaHei UI", 10f),
            Dock = DockStyle.Fill,
            TabStop = false,
            ShortcutsEnabled = true
        };
        _txtBody.Select(0, 0);
        _bodyPanel.Controls.Add(_txtBody);

        _btnOk = new FlatButton(L.T("BtnDlgClose")) { Location = new Point(552, 566), Size = new Size(140, 42) };
        _btnOk.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
        _btnOk.Click += (_, _) => Close();

        _content = new Panel { Location = new Point(1, 37), Size = new Size(718, 610) };
        _content.Controls.AddRange(new Control[]
        {
            _lblHeading, _lblSub, _bodyPanel, _btnOk
        });
        Controls.AddRange(new Control[] { _content, _titleBar, _btnClose });
        _btnClose.BringToFront();

        AcceptButton = _btnOk;
        CancelButton = _btnOk;
        ResumeLayout(true);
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
        _lblHeading.ForeColor = p.Text;
        _lblSub.ForeColor = p.Muted;
        _bodyPanel.BackColor = p.Card;
        _bodyPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(p.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, _bodyPanel.Width - 1, _bodyPanel.Height - 1);
        };
        _txtBody.BackColor = p.Card;
        _txtBody.ForeColor = p.Text;

        var capHover = p.IsDark ? Color.FromArgb(42, 49, 59) : Color.FromArgb(230, 233, 238);
        var capPressed = p.IsDark ? Color.FromArgb(56, 63, 74) : Color.FromArgb(214, 219, 226);
        _btnClose.SetTheme(p.Text, capHover, capPressed);
        _btnOk.SetColors(p.Accent, Color.White, p.AccentHover);

        WindowFx.Apply(this, p.IsDark, 10);
        Invalidate(true);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowFx.EnableBorderless(this, false);
        WindowFx.Apply(this, _p.IsDark, 10);
        try { WindowFx.SetControlTheme(_txtBody.Handle, _p.IsDark); } catch { }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try { WindowFx.SetControlTheme(_txtBody.Handle, _p.IsDark); } catch { }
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

    // ───────────────────────── 文案与系统信息 ─────────────────────────

    private static string BuildTeamInfo()
    {
        var sb = new StringBuilder();
        sb.AppendLine("【版权信息】");
        sb.AppendLine("Copyright © 2026 唐县公交vlog-bilibili 保留所有权利 / All rights reserved.");
        sb.AppendLine();
        sb.AppendLine("【开发者信息】");
        sb.AppendLine("开发者：唐县公交vlog-bilibili");
        sb.AppendLine("简介：独立开发者 / 《随机排名器 RandomRanker》作者");
        sb.AppendLine("Bilibili：https://space.bilibili.com/1266383513");
        sb.AppendLine("个人博客：https://sps.yy-gp.com/h3kcp/i.html");
        sb.AppendLine();
        sb.AppendLine("【开发者联系方式】");
        sb.AppendLine("邮箱：3834078323@qq.com");
        sb.AppendLine("　　　a15998981643@outlook.com");
        return sb.ToString().TrimEnd();
    }

    private static string BuildAppInfo()
    {
        var sb = new StringBuilder();

        sb.AppendLine("【软件信息】");
        sb.AppendLine("软件名称：随机排名器 RandomRanker");
        sb.AppendLine("版本号：" + GetVersion());

        sb.AppendLine();
        sb.AppendLine("【架构信息】");
        sb.AppendLine("系统架构：" + ArchName(RuntimeInformation.OSArchitecture));
        sb.AppendLine("运行架构：" + ArchName(RuntimeInformation.ProcessArchitecture));

        sb.AppendLine();
        sb.AppendLine("【系统信息】");
        sb.AppendLine("操作系统：" + GetOsName());
        sb.AppendLine("计算机名：" + SafeGet(() => Environment.MachineName, "未知"));
        sb.AppendLine("系统目录：" + SafeGet(() => Environment.SystemDirectory, "未知"));

        sb.AppendLine();
        sb.AppendLine("【硬件信息】");
        sb.AppendLine("CPU：" + GetCpuInfo());
        sb.AppendLine("显卡：" + GetGpuInfo());
        sb.AppendLine("内存：" + GetMemoryInfo());
        sb.AppendLine("硬盘：");
        foreach (var line in GetDiskInfo())
            sb.AppendLine(line);
        return sb.ToString().TrimEnd();
    }

    private static string GetVersion()
    {
        var asm = typeof(AboutForm).Assembly;
        var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
            return "v" + info.Split('+')[0].Trim();
        return "v" + (Application.ProductVersion ?? asm.GetName().Version?.ToString() ?? "未知");
    }

    private static string ArchName(Architecture a) => a switch
    {
        Architecture.X64 => "x64（64 位）",
        Architecture.X86 => "x86（32 位）",
        Architecture.Arm64 => "ARM64（64 位）",
        Architecture.Arm => "ARM（32 位）",
        Architecture.Wasm => "WebAssembly",
        _ => a.ToString()
    };

    private static string SafeGet(Func<string> getter, string fallback)
    {
        try
        {
            var v = getter();
            return string.IsNullOrWhiteSpace(v) ? fallback : v;
        }
        catch { return fallback; }
    }

    private static string GetOsName()
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            var name = k?.GetValue("ProductName") as string;
            var disp = (k?.GetValue("DisplayVersion") as string) ?? (k?.GetValue("ReleaseId") as string);
            var build = k?.GetValue("CurrentBuildNumber") as string;
            var ubr = k?.GetValue("UBR")?.ToString();
            if (!string.IsNullOrWhiteSpace(name))
            {
                var sb = new StringBuilder(name.Trim());
                if (!string.IsNullOrWhiteSpace(disp)) sb.Append(' ').Append(disp.Trim());
                if (!string.IsNullOrWhiteSpace(build))
                {
                    sb.Append("（Build ").Append(build.Trim());
                    if (!string.IsNullOrWhiteSpace(ubr)) sb.Append('.').Append(ubr.Trim());
                    sb.Append('）');
                }
                return sb.ToString();
            }
        }
        catch { }
        return SafeGet(() => RuntimeInformation.OSDescription, Environment.OSVersion.VersionString);
    }

    private static string GetCpuInfo()
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            var name = (k?.GetValue("ProcessorNameString") as string)?.Trim();
            if (!string.IsNullOrWhiteSpace(name))
            {
                var cores = Environment.ProcessorCount;
                var ghz = "";
                try
                {
                    var mhz = k?.GetValue("~MHz");
                    if (mhz != null) ghz = $" · {Convert.ToDouble(mhz) / 1000.0:0.00} GHz";
                }
                catch { }
                return $"{name}（{cores} 逻辑处理器{ghz}）";
            }
        }
        catch { }
        return $"未知（{Environment.ProcessorCount} 逻辑处理器）";
    }

    private static string GetGpuInfo()
    {
        var list = new List<string>();
        try
        {
            using var cls = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
            if (cls != null)
            {
                foreach (var sub in cls.GetSubKeyNames().OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
                {
                    if (sub.Length != 4 || !sub.All(char.IsDigit)) continue;
                    try
                    {
                        using var k = cls.OpenSubKey(sub);
                        var desc = (k?.GetValue("DriverDesc") as string)?.Trim();
                        if (!string.IsNullOrWhiteSpace(desc) && !list.Contains(desc, StringComparer.OrdinalIgnoreCase))
                            list.Add(desc);
                    }
                    catch { }
                }
            }
        }
        catch { }
        if (list.Count == 0) return "未检测到显卡信息";
        return string.Join(" / ", list);
    }

    private static string GetMemoryInfo()
    {
        try
        {
            var st = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            if (GlobalMemoryStatusEx(ref st))
            {
                var total = FormatBytes(st.ullTotalPhys);
                var avail = FormatBytes(st.ullAvailPhys);
                return $"共 {total} · 可用 {avail} · 已用 {st.dwMemoryLoad}%";
            }
        }
        catch { }
        try
        {
            var total = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
            if (total > 0) return $"共 {FormatBytes((ulong)total)}";
        }
        catch { }
        return "获取失败";
    }

    private static IEnumerable<string> GetDiskInfo()
    {
        var lines = new List<string>();
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                    var name = d.Name.TrimEnd('\\');
                    var fs = string.IsNullOrWhiteSpace(d.DriveFormat) ? "" : d.DriveFormat + " ";
                    lines.Add($"  {name}  {fs}共 {FormatBytes((ulong)d.TotalSize)} · 可用 {FormatBytes((ulong)d.AvailableFreeSpace)}");
                }
                catch { }
            }
        }
        catch { }
        if (lines.Count == 0) lines.Add("  未检测到固定磁盘");
        return lines;
    }

    private static string FormatBytes(ulong bytes)
    {
        const double gb = 1024.0 * 1024.0 * 1024.0;
        var v = bytes / gb;
        if (v >= 1024.0) return $"{v / 1024.0:0.00} TB";
        return $"{v:0.0} GB";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
}
