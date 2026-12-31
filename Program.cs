using System;
using System.Windows.Forms;

namespace RandomRanker;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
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
}