# 截图暂存盒

连续截图后，还能找回刚才那张图。Windows 10/11 托盘小工具，自动收集剪贴板里的图片，最多保留最近 20 张。

[下载 Windows 版](https://github.com/CQB-STAR/screenshot-tray/releases/latest)

## 功能

- 单击蓝色悬浮按钮打开暂存盒，拖动它可调整位置。右键菜单和托盘菜单都能切换显示。
- 点击缩略图下方的「贴图」打开独立窗口。拖标题栏移动，拖边框缩放，每张贴图都能单独切换「置顶」。
- 开启「画笔」用红笔批注，按 Ctrl+Z 撤销。按 Ctrl+C 或点击「复制贴图」复制带批注的图片。批注仅在当前窗口保留，关闭前请复制需要的内容。
- 一秒内连续收到相同 PNG 时仅收录一次，历史列表也会合并显示这类重复项。

- 点击托盘图标浏览近期图片，再点缩略图即可复制并粘贴。
- 支持 Windows 截图快捷键 `Win + Shift + S`，也可从窗口直接启动截图。
- 历史保留在本机，应用重启后仍可使用。
- 托盘菜单可暂停收图、清空历史或退出。
- 不收集文本和资源管理器复制的文件，不上传图片。

Windows 托盘小工具，保留最近 20 张复制到剪贴板的图片。截图后点托盘图标，点击缩略图即可把旧图复制回来，再按 Ctrl+V 粘贴。

## 使用

1. 从 [Releases](https://github.com/CQB-STAR/screenshot-tray/releases/latest) 下载 ZIP 并解压，双击 `ScreenshotTray.exe`。程序运行在通知区域，可通过右键菜单暂停收图、清空历史或退出。
2. 按 `Win + Shift + S` 截图。系统截图工具将截图复制到剪贴板时，本工具自动保存图片。
3. 点击通知区域的图标打开暂存盒，点击缩略图复制图片。

工具运行时会收录其他应用复制到剪贴板的图片内容，因此请使用暂停菜单阻止不希望保存的图片进入历史。文本和资源管理器里复制的文件会跳过。图片只保存在本机的 `%LOCALAPPDATA%\ScreenshotTray\History`，退出重启仍然保留。

## 从源码构建

需要 Windows 及 .NET 8 SDK。在项目目录运行以下命令，生成 Windows x64 独立运行版：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## 反馈

欢迎通过 [Issues](https://github.com/CQB-STAR/screenshot-tray/issues) 报告问题或提出改进建议。

本项目使用 [MIT License](LICENSE)。
