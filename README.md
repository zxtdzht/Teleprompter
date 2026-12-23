# 提词器 Teleprompter

![.NET 9](https://img.shields.io/badge/.NET-9.0--windows-512BD4?logo=dotnet)
![Windows 10/11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078D6?logo=windows)
![Version](https://img.shields.io/badge/version-v1.0.0-blue)
![License](https://img.shields.io/badge/license-All%20Rights%20Reserved-lightgrey)

一款绿色免安装的 Windows 提词器，兼容 **Windows 10 / Windows 11**。基于 WPF（.NET 9）开发，可选定任意已连接显示器全屏置顶输出提词画面，适合直播口播、视频录制、演讲等场景。

Copyright © 2026 YZCC.NET

## 功能特性

- **提词内容录入**：多行文本框，支持粘贴长稿，实时同步到预览与提词窗口
- **样式自定义**：系统字体（中文系统显示「微软雅黑/黑体」等本地化名）、字号 20–300（默认 100）、文字颜色、背景颜色
- **多显示器检测**：启动时自动枚举已连接显示器，单显示器显示「本机显示器」，无显示器时自动兜底
- **自动全屏匹配**：选择显示器后，提词窗口按物理像素 + Per-Monitor V2 DPI 感知铺满该显示器并置顶
- **实时预览**：预览区按目标显示器 DIP 逻辑尺寸等比缩放，样式与全屏效果完全一致；右侧带可拖动滚动条
- **滚动控制**：↑/↓ 键滚动（按住连续滚动）、PageUp/PageDown 翻页、主控窗口上滚/下滚按钮；提词窗口开启时 ↑/↓ 全局锁定为滚动，不会误改主控控件
- **绿色运行**：自包含单文件 exe，无需安装 .NET 运行时，不写注册表，关闭无残留

## 快速开始

### 方式一：下载绿色版（推荐）

从 [Releases](../../releases) 下载 `Teleprompter.exe`，双击即可运行。

### 方式二：从源码构建

环境要求：[.NET 9 SDK](https://dotnet.microsoft.com/download)（含 Windows Desktop 工作负载）、Windows 10/11。

```bat
cd src/Teleprompter
dotnet build -c Release
```

程序图标由 `tools/make_icon.py` 生成（仅依赖 Python 标准库，无第三方包）；构建时若 `Resources\app.ico` 不存在会自动执行该脚本，也可手动生成：

```bat
python tools\make_icon.py
```

### 打包绿色单文件版

```bat
cd src/Teleprompter
dotnet publish -c Release -r win-x64 -o ..\..\publish\win-x64
```

产物：`publish/win-x64/Teleprompter.exe`（自包含单文件，约 66MB，无需安装 .NET）。
如需 x86 版本，将 `-r win-x64` 改为 `-r win-x86`。

### 制作标准安装包

1. 安装 [Inno Setup 6](https://jrsoftware.org/isinfo.php)
2. 先执行上面的 `dotnet publish` 生成绿色版 exe
3. 用 Inno Setup 打开 `installer/setup.iss`，菜单 **Build → Compile**
4. 输出 `installer/Output/提词器安装包.exe`，包含安装向导、开始菜单项、桌面快捷方式（可选）、卸载入口

## 目录结构

```
.
├── .gitignore                    # 忽略 bin/obj/publish 等构建产物
├── LICENSE                       # 版权声明
├── README.md                     # 本文件
├── src/
│   └── Teleprompter/
│       ├── Teleprompter.csproj   # 项目配置（含单文件发布参数与图标生成目标）
│       ├── app.manifest          # Per-Monitor V2 DPI 感知声明
│       ├── App.xaml(.cs)         # 应用入口、显示器与字体检测、全局共享状态
│       ├── MainWindow.xaml(.cs)  # 主控窗口（录入/样式/预览/显示器/滚动）
│       ├── PrompterWindow.xaml(.cs) # 提词窗口（全屏置顶/键盘滚动）
│       ├── Models/               # DisplayInfo / FontItem / PromptSettings
│       ├── Services/             # DisplayService（显示器枚举 + DPI 全屏定位）
│       ├── Resources/            # app.ico 由 tools/make_icon.py 生成（不入仓）
│       └── tools/make_icon.py    # 图标生成脚本
└── installer/setup.iss           # Inno Setup 6 安装包脚本
```

## 技术实现要点

- **多屏混合 DPI**：`app.manifest` 声明 `PerMonitorV2`，通过 `Screen.AllScreens` + `GetDpiForMonitor` 获取各显示器物理边界与缩放比，用 `SetWindowPos` 以**物理像素**直接定位，避免 WPF DIP 换算误差与副屏负坐标问题。
- **共享状态**：`PromptSettings` 实现 `INotifyPropertyChanged`，主控与提词窗口共用同一实例，文字、样式、滚动偏移一处修改处处同步。
- **深色主题控件模板**：ComboBox / ComboBoxItem / Button / ScrollBar 均使用自定义 ControlTemplate 写死各状态配色，避免系统主题覆盖导致文字看不清。
- **键盘焦点锁定**：主控窗口级 `PreviewKeyDown` 隧道事件在提词窗口开启时统一拦截 ↑/↓/PageUp/PageDown 并转发为滚动。

## 常见问题与排错

| 现象 | 处理 |
|---|---|
| Windows Defender / 杀软报毒 | 单文件打包程序可能被误报，属通用现象。建议购买代码签名证书签名；临时可在「Windows 安全中心 → 病毒和威胁防护 → 排除项」添加白名单 |
| 按上下键没有滚动 | 先点击一下提词窗口使其获得焦点；提词窗口开启时主控窗口内上下键也已锁定为滚动 |
| 提词窗口没有铺满副屏 | 确认显示器缩放为系统推荐值；本程序已做 Per-Monitor V2 DPI 感知，需在你的目标系统实测 |
| 字体列表看不到中文字体 | 中文系统下字体以本地化名显示（微软雅黑、黑体等），且中文字体排在列表最前 |
| 提词窗口不见了 | 它可能全屏显示在另一台显示器上；切换「输出显示器」为当前屏幕，或按 ESC 关闭后重开 |

## 许可

Copyright © 2026 YZCC.NET. All rights reserved. 详见 [LICENSE](LICENSE)。
