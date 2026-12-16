using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using CaWrite.Config;
using CaWrite.Core;
using CaWrite.Platform;
using Forms = System.Windows.Forms;

namespace CaWrite.Overlay;

/// <summary>
/// 窗口宿主：只负责透明置顶、DPI、定位、鼠标捕获与事件转发。
/// 输入语义在 OverlayInput，色点时长在 ColorHintPresenter，笔画绘制在 StrokeRenderer。
/// </summary>
public sealed class OverlayWindow : Window
{
    private readonly OverlayInput _input;
    private readonly ColorHintPresenter _colorHint;
    private readonly OverlayLayer _layer;
    private readonly AppConfig _config;
    private readonly IntPtr _hwnd;
    private double _scale = 1.0;
    private bool _clickThrough;

    public OverlayWindow(
        Forms.Screen screen,
        DrawingDocument document,
        AppConfig config,
        PenState penState)
    {
        Screen = screen;
        _config = config;

        Title = "CaWrite Overlay";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        // AllowsTransparency 窗口是按像素 alpha 做命中测试的：
        // 完全透明（alpha=0）的区域会被系统直接穿透，鼠标事件收不到。
        // 铺一层 alpha=1 的背景，视觉上不可见，但保证整屏可绘制。
        var hitTestBackground = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        hitTestBackground.Freeze();
        Background = hitTestBackground;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        ShowActivated = false;
        Focusable = true;
        Cursor = PenCursorFactory.Cursor;

        _hwnd = new WindowInteropHelper(this).EnsureHandle();
        PositionWindow();

        var bounds = screen.Bounds;
        _layer = new OverlayLayer(document, bounds.X, bounds.Y, 1.0);
        Content = _layer;

        _input = new OverlayInput(document, penState, config);
        _input.EscapeRequested += () => EscapePressed?.Invoke();

        _colorHint = new ColorHintPresenter(_layer, TimeSpan.FromMilliseconds(350));
        _input.ColorSelected += (point, argb) => _colorHint.Show(point, argb, _scale);

        ApplyExStyle();

        Loaded += (_, _) =>
        {
            PositionWindow();
            RefreshScale();
            Focus();
        };
        Activated += (_, _) => Focus();

        MouseLeftButtonDown += OnMouseLeftButtonDown;
        MouseMove += OnMouseMove;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
        MouseRightButtonDown += OnMouseRightButtonDown;
        MouseRightButtonUp += OnMouseRightButtonUp;
        // 右键用于橡皮擦，屏蔽默认上下文菜单。
        ContextMenu = null;
        KeyDown += OnKeyDown;
    }

    public Forms.Screen Screen { get; }

    public event Action? EscapePressed;

    public void SetClickThrough(bool clickThrough)
    {
        _clickThrough = clickThrough;
        // 穿透态一律箭头；绘画态若正在擦除则保留橡皮光标，否则恢复画笔。
        Cursor = clickThrough
            ? Cursors.Arrow
            : _input.IsEraserActive ? EraserCursor() : PenCursorFactory.Cursor;
        ApplyExStyle();
    }

    /// <summary>橡皮光标直径 = EraserWidth(DIP) × 缩放，与擦除半径同源。</summary>
    private Cursor EraserCursor() =>
        PenCursorFactory.GetEraserCursor(_config.GetEraserWidth() * _scale);

    public void ActivateForDrawing()
    {
        Activate();
        NativeMethods.SetForegroundWindow(_hwnd);
        Focus();
    }

    public void InvalidateLayer() => _layer.InvalidateVisual();

    /// <summary>
    /// 隐藏前强制同步渲染一帧。否则 Clear 后的异步重绘还没落到窗口表面，
    /// 下一次 Show 会先显示清空前的旧笔迹（一闪而过）。
    /// </summary>
    public void FlushRender()
    {
        InvalidateLayer();
        UpdateLayout();
        Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
    }

    private void RefreshScale()
    {
        var source = PresentationSource.FromVisual(this);
        var scale = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        if (scale <= 0)
        {
            scale = 1.0;
        }

        if (Math.Abs(scale - _scale) < 0.001)
        {
            return;
        }

        _scale = scale;
        _layer.Scale = scale;
        _layer.InvalidateVisual();
    }

    private void PositionWindow()
    {
        var bounds = Screen.Bounds;
        NativeMethods.SetWindowPos(
            _hwnd,
            NativeMethods.HwndTopmost,
            bounds.X,
            bounds.Y,
            bounds.Width,
            bounds.Height,
            NativeMethods.SwpNoActivate);
    }

    private void ApplyExStyle()
    {
        var style = NativeMethods.GetWindowLong(_hwnd, NativeMethods.GwlExStyle);
        style |= NativeMethods.WsExToolWindow | NativeMethods.WsExLayered;

        if (_clickThrough)
        {
            style |= NativeMethods.WsExTransparent;
        }
        else
        {
            style &= ~NativeMethods.WsExTransparent;
        }

        NativeMethods.SetWindowLong(_hwnd, NativeMethods.GwlExStyle, style);
        NativeMethods.SetWindowPos(
            _hwnd,
            NativeMethods.HwndTopmost,
            0,
            0,
            0,
            0,
            NativeMethods.SwpNoMove | NativeMethods.SwpNoSize | NativeMethods.SwpNoActivate | NativeMethods.SwpFrameChanged);
    }

    private Pt ToDesktop(Point windowPoint)
    {
        var bounds = Screen.Bounds;
        return new Pt(bounds.X + windowPoint.X * _scale, bounds.Y + windowPoint.Y * _scale);
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_clickThrough || !IsVisible || _input.IsEraserActive)
        {
            return;
        }

        CaptureMouse();
        Focus();
        RefreshScale();
        _input.Begin(ToDesktop(e.GetPosition(this)), _scale);
        e.Handled = true;
    }

    private void OnMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_clickThrough || !IsVisible || IsMouseCaptured)
        {
            return;
        }

        CaptureMouse();
        Focus();
        RefreshScale();
        Cursor = EraserCursor();
        _input.BeginErase(ToDesktop(e.GetPosition(this)), _scale);
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_clickThrough || !IsMouseCaptured)
        {
            return;
        }

        var point = ToDesktop(e.GetPosition(this));
        if (_input.IsEraserActive)
        {
            _input.MoveErase(point, _scale);
            return;
        }

        _input.Move(point);
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!IsMouseCaptured || _input.IsEraserActive)
        {
            return;
        }

        _input.End();
        ReleaseMouseCapture();
        e.Handled = true;
    }

    private void OnMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!IsMouseCaptured || !_input.IsEraserActive)
        {
            return;
        }

        _input.EndErase(_scale);
        ReleaseMouseCapture();
        Cursor = PenCursorFactory.Cursor;
        e.Handled = true;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (_clickThrough)
        {
            return;
        }

        if (_input.HandleKey(
                e.Key,
                (Keyboard.Modifiers & ModifierKeys.Control) != 0,
                ToDesktop(Mouse.GetPosition(this))))
        {
            e.Handled = true;
        }
    }
}