using System.Windows.Interop;
using CaWrite.Core;
using CaWrite.Platform;

namespace CaWrite.Input;

/// <summary>全局热键：用一个隐藏的 HwndSource 接收 WM_HOTKEY。</summary>
public sealed class HotkeyManager : IDisposable
{
    private const int HotkeyId = 0x7A11;

    private HwndSource? _source;
    private Action? _callback;

    public string Error { get; private set; } = string.Empty;

    public bool Register(string spec, Action callback)
    {
        Unregister();

        if (!HotkeySpec.TryParse(spec, out var parsed, out var error))
        {
            Error = error;
            return false;
        }

        var parameters = new HwndSourceParameters("CaWrite.HotkeySink")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            WindowStyle = 0,
            ExtendedWindowStyle = 0
        };

        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);

        if (!NativeMethods.RegisterHotKey(
                _source.Handle,
                HotkeyId,
                parsed.Modifiers | NativeMethods.ModNoRepeat,
                parsed.VirtualKey))
        {
            Error = "热键注册失败，可能已被其他程序占用";
            _source.RemoveHook(WndProc);
            _source.Dispose();
            _source = null;
            return false;
        }

        _callback = callback;
        Error = string.Empty;
        return true;
    }

    public void Unregister()
    {
        if (_source is null)
        {
            return;
        }

        NativeMethods.UnregisterHotKey(_source.Handle, HotkeyId);
        _source.RemoveHook(WndProc);
        _source.Dispose();
        _source = null;
        _callback = null;
    }

    public void Dispose() => Unregister();

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            _callback?.Invoke();
        }

        return IntPtr.Zero;
    }
}