# 随机排名器 RandomRanker

一款离线 Windows 随机排名小工具：把名单随机打乱，生成公平、可复现的排名结果，支持 OCR 图片识别与摄像头拍照识别，一键导出 Word / Markdown / CSV。

A lightweight offline Windows utility that shuffles name lists into a fair, reproducible ranking, with OCR & webcam list recognition and one-click export to Word / Markdown / CSV.

![主界面预览](preview-v121-real.png)

## 功能特性 · Features

- **随机排名 / Random Ranking**：一键将名单随机排序，结果即时生成。
- **分组排名 / Grouping**：可选功能，默认关闭；开启后可设置「每组人数」，自动标记「第 N 组」，调整后即时重新分组；导出文件同样包含组别列，开关与人数自动保存。
- **OCR 识别名单 / OCR List Recognition**：导入截图或照片，使用 Windows 内置离线 OCR 自动提取文字。
- **摄像头拍照识别 / Webcam Capture**：调用电脑摄像头拍摄纸质名单，立即识别并参与排名。
- **多格式导出 / Multi-format Export**：支持导出 Word（.docx）、Markdown、CSV。
- **深色 / 浅色主题 / Dark & Light Theme**：支持跟随系统，Windows 11 风格圆角无边框窗口。
- **93 种语言 / 93 Languages**：默认简体中文，可随时切换界面语言。
- **个性化设置 / Personalization**：自定义窗口标题，快捷访问作者 B 站主页与个人博客。
- **离线激活 / Offline Activation**：2000 个 256 位一机一码激活码 + 个人主激活码（多机通用），全程离线校验。
- **取消激活 / Deactivate**：可在「设置」中取消本机激活，取消后软件自动重启并返回激活界面；一机一码同时解除本机绑定。
- **隐藏彩蛋 / Hidden Easter Eggs**：连续点击左上角 🏆 图标 7 次（或按 `Ctrl+Alt+E`）可依次查看三条彩蛋。

## 激活与购买 · Activation & Purchase

- 一机一码激活码首次激活时绑定当前电脑，同一激活码不能用于其他电脑；同一台电脑只能绑定一个一机一码激活码。
- **测试激活码见 GitHub 相关页面**（本仓库 Releases / 项目说明）。
- **购买激活码请联系：3834078323@qq.com**。
- 如需取消本机激活：打开「设置 → 激活信息 → 取消激活」，确认后软件自动重启并返回激活窗口。

Activation codes bind to the first device they are used on (one code per device); a master code works on multiple devices. Test codes are available on the GitHub project page. To purchase a code, contact **3834078323@qq.com**. To deactivate this device, open **Settings → Activation → Deactivate**; the app restarts automatically and returns to the activation screen.

## 下载 · Download

前往仓库的 **Releases** 页面下载 `RandomRanker-v1.2.3.exe`（单文件绿色版，下载即用，无需安装 .NET 运行时）。

Download `RandomRanker-v1.2.3.exe` from the **Releases** page — a single portable executable, no .NET runtime installation required.

## 运行环境 · Requirements

- Windows 10 / 11（64 位）
- 全程离线可用，无需联网

## 从源码构建 · Build from Source

需要 .NET 10 SDK：

```powershell
dotnet publish RandomRanker.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o dist
```

## 项目结构 · Project Structure

| 文件 / File | 说明 / Description |
| --- | --- |
| `Program.cs` | 程序入口与激活门禁 / Entry point & activation gate |
| `MainForm.cs` | 主界面 / Main window |
| `Controls.cs` | 自绘控件与 Win11 窗口外观 / Custom controls & window chrome |
| `CameraForm.cs` | 摄像头拍照识别窗口 / Webcam capture dialog |
| `SettingsForm.cs` | 设置窗口 / Settings dialog |
| `ActivationForm.cs` | 激活窗口 / Activation dialog |
| `LicenseManager.cs` | 激活码校验 / License validation |
| `OcrService.cs` | 离线 OCR / Offline OCR |
| `Exporter.cs` | 导出 Word / Markdown / CSV |
| `Theme.cs` | 主题与配置 / Theme & config |
| `Localization.cs` | 多语言 / Localization |

## 鸣谢 · Acknowledgements

- **Microsoft** — Windows 平台、.NET 与 WinRT OCR / 摄像头能力
- **GitHub** — 源码托管与版本发布
- **北京春田知韵科技有限公司** — 特别鸣谢
- **sps 静态网页托管**（sps.yy-gp.com）— 静态网页托管服务
- **何桂双** — 个人特别致谢，感谢一路以来的支持与帮助

Thanks to Microsoft (Windows platform, .NET, WinRT OCR & camera), GitHub (source hosting and releases), Beijing Chuntian Zhiyun Technology Co., Ltd., sps static web hosting (sps.yy-gp.com), and He Guishuang for personal support.

## 关于作者 · Author

- B 站 / Bilibili：<https://space.bilibili.com/1266383513>
- 博客 / Blog：<https://sps.yy-gp.com/h3kcp/i.html>

Copyright © 2026 唐县公交vlog-bilibili 保留所有权利 / All rights reserved.
