# CaWrite

[中文](README.md) | English

CaWrite is a Windows desktop annotation tool. A hotkey brings up a transparent canvas you can draw on; another hotkey switches to pass-through mode, where the ink stays on screen but the mouse works on the apps underneath. Good for circling a point, showing a colleague where to look, or marking something during a demo. Esc puts the canvas away. Ink lives only in memory and is gone when you quit, so there are no files or save prompts.

Windows 10/11, multi-monitor supported. Built with .NET 8 and WPF; the Release is a single-file exe with no runtime to install.

## Quick start

Grab `CaWrite.exe` from [Releases](../../releases) and double-click it. It is self-contained, so you do not need .NET installed. On first launch it creates a `config.json` next to the exe.

To build from source you need the .NET 8 SDK:

```powershell
git clone https://github.com/blick-winkel486/cawrite.git
cd cawrite
.\publish.ps1
```

The result is `publish/CaWrite.exe`.

## Usage

| Action | Effect |
| --- | --- |
| `Ctrl+Alt+Q` | Cycle standby → drawing → pass-through → drawing |
| Hold left mouse button and drag | Draw a stroke |
| Hold right mouse button and drag | Eraser, removes the ink it passes over |
| Number keys `1` to `7` | Switch color; a dot flashes at the cursor |
| `Ctrl+Z` | Undo the last step; one right-button drag counts as one step |
| `Esc` | Only works in drawing mode: clears the ink and hides the canvas |

`Ctrl+Alt+Q` is the one to remember. Bring up the canvas, draw a few strokes, then press it again for pass-through: the ink stays put while the mouse clicks through to open a file or flip a slide. Press it once more to keep annotating, then Esc to put everything away.

Right-click the tray icon for a menu: start / pause drawing, run at startup, exit. Double-clicking the icon is the same as the hotkey.

## Configuration

Edit `config.json` next to `CaWrite.exe`, then restart the app.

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

A hotkey is modifiers plus a key. Modifiers are `Ctrl`, `Alt`, `Shift`, `Win`. The key can be a letter, a digit, `F1` through `F24`, or a name like `esc`, `space`, `tab`. If registration fails the tray shows a balloon tip; edit the config and restart.

`PenWidth` and `EraserWidth` are in DIPs, which equal pixels at 96 DPI. `EraserWidth` is the diameter of the eraser circle; the cursor is drawn at exactly that size, so what you see is what you erase. Ink lives only in memory and is gone when you quit.

## Building from source

The project is a .NET 8 WPF app that also uses WinForms for the tray icon and screen enumeration. Open `CaWrite.sln` in Visual Studio to debug, or use the command line:

```powershell
dotnet build CaWrite.sln -c Debug
```

For a single-file publish, run `publish.ps1`. It does the same as:

```powershell
dotnet publish src/CaWrite/CaWrite.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=true -o publish
```

Trimming is off because WPF and WinForms rely on reflection. Single-file compression is off too; it saves space but slows startup, which is a bad trade for a tool you open and close casually.

## How the code is laid out

`Core` holds pure data: strokes, the document, pen color state. It references no UI types. `Rendering` draws strokes; `StrokeClipper` is plain geometry that splits a stroke when you erase part of it. `Overlay` manages the transparent topmost window, input semantics, and the color dot. `Input` is global hotkeys and the tray; `Platform` collects the Win32 calls; `App` is the three-state state machine.

Undo is a snapshot history stack. Drawing a stroke, erasing, and clearing each record one step; erasing is grouped per gesture, so however far you drag with the right button held, a single Ctrl+Z puts it all back.

Logs go to `%LOCALAPPDATA%\CaWrite\logs`. Look there if the app ever crashes.

## Support

If CaWrite is useful to you, a star on the repo is the easiest way to show it. Issues are welcome too, whether it is a bug you hit or a feature you want.

## License

MIT. See [LICENSE](LICENSE).
