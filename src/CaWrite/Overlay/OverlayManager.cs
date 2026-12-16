using CaWrite.Config;
using CaWrite.Core;
using Forms = System.Windows.Forms;

namespace CaWrite.Overlay;

/// <summary>管理每块屏幕的覆盖窗口，统一显示、隐藏、穿透与重绘。</summary>
public sealed class OverlayManager : IDisposable
{
    private readonly DrawingDocument _document;
    private readonly AppConfig _config;
    private readonly PenState _penState;
    private readonly List<OverlayWindow> _windows = new();
    private bool _disposed;

    public OverlayManager(DrawingDocument document, AppConfig config, PenState penState)
    {
        _document = document;
        _config = config;
        _penState = penState;
    }

    public event Action? EscapePressed;

    public void CreateAll()
    {
        foreach (var screen in Forms.Screen.AllScreens)
        {
            var window = new OverlayWindow(screen, _document, _config, _penState);
            window.EscapePressed += () => EscapePressed?.Invoke();
            _windows.Add(window);
        }

        _document.Changed += InvalidateAll;
    }

    public void ShowAll()
    {
        foreach (var window in _windows)
        {
            window.Show();
        }
    }

    public void HideAll()
    {
        foreach (var window in _windows)
        {
            window.Hide();
        }
    }

    public void SetClickThrough(bool clickThrough)
    {
        foreach (var window in _windows)
        {
            window.SetClickThrough(clickThrough);
        }
    }

    public void ActivateAtCursor()
    {
        var screen = Forms.Screen.FromPoint(Forms.Cursor.Position);
        var target = _windows.FirstOrDefault(window => window.Screen.DeviceName == screen.DeviceName)
                     ?? _windows.FirstOrDefault();
        target?.ActivateForDrawing();
    }

    public void InvalidateAll()
    {
        foreach (var window in _windows)
        {
            window.InvalidateLayer();
        }
    }

    /// <summary>清空后、隐藏前，把所有窗口的渲染同步落到表面。</summary>
    public void FlushRender()
    {
        foreach (var window in _windows)
        {
            window.FlushRender();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _document.Changed -= InvalidateAll;

        foreach (var window in _windows)
        {
            window.Close();
        }

        _windows.Clear();
    }
}