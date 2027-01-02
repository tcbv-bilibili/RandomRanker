using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace RandomRanker;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // x86（32 位）版本仅允许在 32 位 Windows 上运行，禁止在 64 位 Windows 上使用
        if (RuntimeInformation.ProcessArchitecture == Architecture.X86 && Environment.Is64BitOperatingSystem)
        {
            ShowNativeIncompatibleDialog();
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

        // 激活校验：未激活时先弹出激活窗口，激活成功才进入主界面
        if (!LicenseManager.IsActivated(out _))
        {
            using var activation = new ActivationForm();
            if (activation.ShowDialog() != DialogResult.OK) return;
        }

        Application.Run(new MainForm());
    }

    /// <summary>
    /// 生成一个 PE 架构与当前 64 位系统不兼容的临时副本，并交给 Windows Shell 启动，
    /// 从而触发系统原生的「此应用无法在你的电脑上运行」提示。
    /// </summary>
    private static void ShowNativeIncompatibleDialog()
    {
        string? tmp = null;
        try
        {
            var self = Environment.ProcessPath;
            if (string.IsNullOrEmpty(self) || !File.Exists(self)) return;

            tmp = Path.Combine(Path.GetTempPath(), $"RandomRanker_{Guid.NewGuid():N}.exe");
            File.Copy(self, tmp, true);

            // 修改 PE 头中的 Machine 字段：x64 系统改成 ARM64，ARM64 系统改成 ARM32
            using (var fs = new FileStream(tmp, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            using (var br = new BinaryReader(fs))
            using (var bw = new BinaryWriter(fs))
            {
                fs.Position = 0x3C;
                var peOffset = br.ReadInt32();
                if (peOffset <= 0 || peOffset > fs.Length - 6) return;
                fs.Position = peOffset;
                if (br.ReadUInt32() != 0x00004550) return; // "PE\0\0"
                var incompatible = RuntimeInformation.OSArchitecture == Architecture.Arm64
                    ? (ushort)0x01C4 // ARM32
                    : (ushort)0xAA64; // ARM64
                fs.Position = peOffset + 4;
                bw.Write(incompatible);
                bw.Flush();
            }

            // 交给资源管理器按“双击”方式打开，Windows 会弹出原生的「此应用无法在你的电脑上运行」提示
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{tmp}\"") { UseShellExecute = true });
            Thread.Sleep(1200);
        }
        catch
        {
            // Shell 无法启动时保持静默退出，不弹自定义样式提示
        }
        finally
        {
            if (tmp != null)
            {
                for (var i = 0; i < 20; i++)
                {
                    try
                    {
                        if (!File.Exists(tmp)) break;
                        File.Delete(tmp);
                        break;
                    }
                    catch
                    {
                        Thread.Sleep(100);
                    }
                }
            }
        }
    }
}