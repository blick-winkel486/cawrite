using CaWrite.Config;
using CaWrite.Core;
using CaWrite.Input;
using CaWrite.Overlay;
using CaWrite.Platform;

namespace CaWrite.App;

/// <summary>
/// 三态状态机：Idle（待机）→ Drawing（绘画）→ PassThrough（穿透）。
/// 所有模式切换只在这里发生。
/// </summary>
public sealed class AppController : IDisposable
{
    private readonly AppConfig _config;
    private readonly DrawingDocument _document = new();
    private readonly PenState _penState;
    private readonly OverlayManager _overlay;
    private readonly HotkeyManager _hotkeys = new();
    private readonly TrayMenu _tray = new();
    private readonly ForegroundWindow _foreground = new();

    private AppMode _mode = AppMode.Idle;

    public AppController()
    {
        _config = AppConfig.Load();

        var palette = _config.GetPaletteArgb();
        var initialIndex = Array.IndexOf(palette, _config.GetPenArgb());
        _penState = new PenState(palette, initialIndex >= 0 ? initialIndex : 0);

        _overlay = new OverlayManager(_document, _config, _penState);
    }

    public void Start()
    {
        _overlay.CreateAll();
        _overlay.EscapePressed += HandleEscape;

        _tray.Initialize(
            OnToggleHotkey,
            AutoStart.IsEnabled,
            enabled =>
            {
                AutoStart.SetEnabled(enabled);
                _config.AutoStart = enabled;
                _config.Save();
            },
            Exit);
        _tray.UpdateMode(_mode);

        if (_config.AutoStart && !AutoStart.IsEnabled())
        {
            AutoStart.SetEnabled(true);
        }

        if (!_hotkeys.Register(_config.ToggleHotkey, OnToggleHotkey))
        {
            _tray.ShowWarning($"热键 {_config.ToggleHotkey} 注册失败：{_hotkeys.Error}。请修改 config.json 后重启。");
        }
    }

    private void OnToggleHotkey()
    {
        switch (_mode)
        {
            case AppMode.Idle:
                _foreground.Capture();
                _overlay.ShowAll();
                _overlay.SetClickThrough(false);
                _mode = AppMode.Drawing;
                _overlay.ActivateAtCursor();
                break;

            case AppMode.Drawing:
                _overlay.SetClickThrough(true);
                _mode = AppMode.PassThrough;
                _foreground.Restore();
                _foreground.Clear();
                _tray.ShowState("已穿透：鼠标可正常操作桌面");
                break;

            case AppMode.PassThrough:
                // 用户在穿透期间可能换过程序，这里重新记录“当前”前台，
                // 避免 ESC 后焦点跳回最早那个窗口。
                _foreground.Capture();
                _overlay.SetClickThrough(false);
                _mode = AppMode.Drawing;
                _overlay.ActivateAtCursor();
                break;
        }

        _tray.UpdateMode(_mode);
    }

    private void HandleEscape()
    {
        if (_mode != AppMode.Drawing)
        {
            return;
        }

        if (_config.ClearOnEscape)
        {
            _document.Clear();
            _overlay.FlushRender();
        }

        _overlay.HideAll();
        _mode = AppMode.Idle;
        _tray.UpdateMode(_mode);
        _foreground.Restore();
        _foreground.Clear();
    }

    private static void Exit()
    {
        System.Windows.Application.Current.Shutdown();
    }

    public void Dispose()
    {
        _hotkeys.Dispose();
        _tray.Dispose();
        _overlay.Dispose();
    }
}