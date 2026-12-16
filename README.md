# CaWrite

[English](README.en.md) | 中文

CaWrite 是一个 Windows 桌面批注工具。按热键唤起一层透明画布，可以直接在屏幕上写字画线；再按一次切到穿透模式，笔迹留在原地，鼠标照常操作下面的程序。适合临时圈重点、给同事指位置、演示时做标记。按 Esc 收起画布，笔迹只存在内存里，退出即丢，没有文件和保存流程。

Windows 10/11，支持多显示器。用 .NET 8 和 WPF 写成，Release 提供单文件 exe，不需要装运行时。

CaWrite is a lightweight Windows desktop annotation tool. A hotkey turns your whole screen into a transparent drawing canvas; another hotkey makes the overlay click-through, so the mouse works on the apps underneath while your ink stays visible. Built for quick, throwaway annotation. No files, no saving.

## 快速开始

从 [Releases](../../releases) 下载 `CaWrite.exe`，双击运行就行。它是自包含单文件，不需要装 .NET。第一次启动会在 exe 旁边生成 `config.json`。

想自己编译，需要 .NET 8 SDK：

```powershell
git clone https://github.com/blick-winkel486/cawrite.git
cd cawrite
.\publish.ps1
```

产物在 `publish/CaWrite.exe`。

## 怎么用

| 操作 | 效果 |
| --- | --- |
| `Ctrl+Alt+Q` | 待机 → 绘画 → 穿透 → 绘画，循环切换 |
| 按住鼠标左键拖动 | 画线 |
| 按住鼠标右键拖动 | 橡皮擦，擦掉笔迹经过的部分 |
| 数字键 `1` 到 `7` | 换颜色，光标处闪一个当前色的圆点 |
| `Ctrl+Z` | 撤销上一步，一次右键拖动算一步 |
| `Esc` | 只在绘画态生效：清空笔迹并收起画布 |

`Ctrl+Alt+Q` 是核心。召唤出画布后画几笔，再按一次进入穿透：笔迹还在屏幕上，鼠标却能照常点下面的程序，比如打开一个文件、翻一页 PPT。再按一次回到绘画继续标注，画完按 `Esc` 收起。

托盘图标右键有菜单：开始 / 暂停绘画、开机自启、退出。双击图标等同于按热键。

## 配置

改 `CaWrite.exe` 同目录的 `config.json`，保存后重启程序生效。

```json
{
  "ToggleHotkey": "Ctrl+Alt+Q",
  "ClearOnEscape": true,
  "AutoStart": true,
  "PenColor": "#FF3B30",
  "PenPalette": ["#FF3B30", "#FF9500", "#FFD60A", "#34C759", "#0A84FF", "#BF5AF2", "#1C1C1E"],
  "PenWidth": 3,
  "EraserWidth": 18
}
```

热键写法是修饰键加按键，修饰键认 `Ctrl` / `Alt` / `Shift` / `Win`。按键可以是单个字母、数字、`F1` 到 `F24`，或者 `esc`、`space`、`tab` 这些名字。注册失败时托盘会弹提示，改完配置重启就行。

`PenWidth` 和 `EraserWidth` 的单位都是 DIP，96 DPI 下就是像素。`EraserWidth` 是橡皮圆圈的直径；光标画多大，就擦多大，两者用的是同一个数。笔迹只存在内存里，退出即丢。

## 从源码构建

项目是 .NET 8 的 WPF 程序，同时用了 WinForms 做托盘和屏幕枚举。用 Visual Studio 打开 `CaWrite.sln` 就能调试，或者命令行：

```powershell
dotnet build CaWrite.sln -c Debug
```

单文件发布用 `publish.ps1`，它等价于：

```powershell
dotnet publish src/CaWrite/CaWrite.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=true -o publish
```

没有开裁剪，因为 WPF 和 WinForms 依赖反射，裁掉会出问题。也没有开单文件压缩，那个选项省体积但拖慢启动，对一个随手打开的工具不划算。

## 代码怎么分的

`Core` 里是纯数据：笔画、文档、笔色状态，不引用任何 UI 类型。`Rendering` 只管把笔画画出来，其中 `StrokeClipper` 是一段纯几何代码，负责擦除时把一笔切成几段。`Overlay` 管那层透明置顶窗口、输入语义和色点提示。`Input` 是全局热键和托盘，`Platform` 收着所有 Win32 调用，`App` 是三态状态机。

撤销用的是快照式历史栈。画一笔、擦一次、清空各记一步；擦除按手势合并，按住右键拖多远都只算一步，一次 `Ctrl+Z` 全部还原。

日志写在 `%LOCALAPPDATA%\CaWrite\logs`，程序闪退时先看这里。

## 支持

如果 CaWrite 对你有用，去仓库页面点个 star 就是最好的支持。也欢迎提 issue 说你遇到的问题，或者你想要的功能。

## 许可

见 [LICENSE](LICENSE)。
