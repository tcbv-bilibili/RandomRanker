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
- **多主题 / Themes**：跟随系统、浅色、深色，另有 12 套专属主题——二次元人物 8 套（初音未来、蕾姆、芙莉莲、薇尔莉特、远坂凛、绫波丽、亚丝娜、樱岛麻衣）、英伟达 2 套（GeForce 黑绿、Studio 极光）、Intel 冰蓝、AMD 暗红；每套专属主题均内嵌对应的背景插画（二次元人物与硬件品牌图，来源互联网，仅作界面装饰，版权归原作者/品牌所有），主界面右侧显示主题海报，主题统一在「设置 → 外观」中切换，Windows 11 风格圆角无边框窗口。
- **93 种语言 / 93 Languages**：默认简体中文，可随时切换界面语言。
- **个性化设置 / Personalization**：自定义窗口标题，内置「关于本软件」（版本号、系统架构、运行架构、操作系统、CPU、显卡、内存、硬盘）与「关于我们」（版权、开发者信息、联系方式），快捷访问作者 B 站主页与个人博客。
- **离线激活 / Offline Activation**：2000 个 256 位一机一码激活码 + 个人主激活码（多机通用），全程离线校验。
- **取消激活 / Deactivate**：可在「设置」中取消本机激活，取消后软件自动重启并返回激活界面；一机一码同时解除本机绑定。
- **隐藏彩蛋 / Hidden Easter Eggs**：连续点击左上角 🏆 图标 7 次（或按 `Ctrl+Alt+E`）可依次查看 3 条彩蛋（1/3 ~ 3/3）；另有 1 条专属彩蛋，右键点击 🏆 图标（或按 `Ctrl+Alt+H`）触发。

## 激活与购买 · Activation & Purchase

- 一机一码激活码首次激活时绑定当前电脑，同一激活码不能用于其他电脑；同一台电脑只能绑定一个一机一码激活码。
- **测试激活码见 GitHub 相关页面**（本仓库 Releases / 项目说明）。
- **购买激活码请联系：3834078323@qq.com**。
- 如需取消本机激活：打开「设置 → 激活信息 → 取消激活」，确认后软件自动重启并返回激活窗口。

Activation codes bind to the first device they are used on (one code per device); a master code works on multiple devices. Test codes are available on the GitHub project page. To purchase a code, contact **3834078323@qq.com**. To deactivate this device, open **Settings → Activation → Deactivate**; the app restarts automatically and returns to the activation screen.

## 下载 · Download

前往仓库的 **Releases** 页面下载 `RandomRanker-v1.2.12.exe`（单文件绿色版，下载即用，无需安装 .NET 运行时）。

Download `RandomRanker-v1.2.12.exe` from the **Releases** page — a single portable executable, no .NET runtime installation required.

## 运行环境 · Requirements

- Windows 10 / 11（64 位） Windows 10（32位） Windows 10 S/Windows 11 ARM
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

Thanks to Microsoft (Windows platform, .NET, WinRT OCR & camera), GitHub (source hosting and releases), Beijing Chuntian Zhiyun Technology Co., Ltd., and sps static web hosting (sps.yy-gp.com).

## 关于作者 · Author

- B 站 / Bilibili：<https://space.bilibili.com/1266383513>
- 博客 / Blog：<https://sps.yy-gp.com/h3kcp/i.html>

Copyright © 2026 唐县公交vlog-bilibili 保留所有权利 / All rights reserved.
