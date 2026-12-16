namespace CaWrite.Platform;

/// <summary>
/// 记录并恢复“唤起绘画前用户正在使用的窗口”。
/// 只在窗口仍然存在时恢复，避免恢复到已关闭的程序。
/// </summary>
public sealed class ForegroundWindow
{
    private IntPtr _handle;

    public void Capture() => _handle = NativeMethods.GetForegroundWindow();

    public void Clear() => _handle = IntPtr.Zero;

    public void Restore()
    {
        if (_handle == IntPtr.Zero || !NativeMethods.IsWindow(_handle))
        {
            return;
        }

        NativeMethods.SetForegroundWindow(_handle);
    }
}