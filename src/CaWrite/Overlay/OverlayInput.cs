using System.Windows.Input;
using CaWrite.Config;
using CaWrite.Core;

namespace CaWrite.Overlay;

/// <summary>
/// 输入语义层：把"鼠标/键盘动作"翻译成"文档操作与笔色切换"。
/// 左键落笔、按住右键临时擦除；窗口只负责捕获鼠标和坐标换算。
/// </summary>
public sealed class OverlayInput
{
    private readonly DrawingDocument _document;
    private readonly PenState _penState;
    private readonly AppConfig _config;
    private readonly List<Pt> _erasePoints = new();

    private bool _erasing;

    public OverlayInput(DrawingDocument document, PenState penState, AppConfig config)
    {
        _document = document;
        _penState = penState;
        _config = config;
    }

    public event Action? EscapeRequested;

    public event Action<Pt, uint>? ColorSelected;

    public bool IsEraserActive => _erasing;

    public void Begin(Pt point, double scale)
    {
        if (_erasing)
        {
            return;
        }

        _document.BeginStroke(
            point,
            _penState.CurrentArgb,
            _config.GetPenWidth() * scale);
    }

    public void Move(Pt point)
    {
        if (_erasing)
        {
            _erasePoints.Add(point);
            return;
        }

        _document.AddPoint(point);
    }

    public void End()
    {
        if (_erasing)
        {
            return;
        }

        _document.EndStroke();
    }

    public void BeginErase(Pt point, double scale)
    {
        _erasing = true;
        _erasePoints.Clear();
        _erasePoints.Add(point);
        _document.BeginEraseGesture();
        // 落点本身也要擦（用户可能只是点一下），但这一次手势仍只记一步历史。
        ApplyErase(scale);
    }

    public void MoveErase(Pt point, double scale)
    {
        if (!_erasing)
        {
            return;
        }

        AppendInterpolated(point);
        ApplyErase(scale);
    }

    public void EndErase(double scale)
    {
        if (!_erasing)
        {
            return;
        }

        ApplyErase(scale);
        _document.EndEraseGesture();
        _erasePoints.Clear();
        _erasing = false;
    }

    /// <summary>
    /// 处理按键。controlPressed 由窗口层根据 Keyboard.Modifiers 传入，
    /// 输入语义层不直接依赖 WPF 的全局键盘状态，便于测试与复用。
    /// </summary>
    public bool HandleKey(Key key, bool controlPressed, Pt hintPoint)
    {
        // Ctrl+Z：撤销上一步绘画，优先于数字键换色等普通语义。
        if (controlPressed && key == Key.Z)
        {
            _document.Undo();
            return true;
        }

        // 按住 Ctrl 时不响应单键换色，避免 Ctrl+数字 被误判为换色。
        if (controlPressed)
        {
            return false;
        }

        var colorIndex = DigitIndex(key);
        if (colorIndex is not null && colorIndex.Value < _penState.Count)
        {
            _penState.Select(colorIndex.Value);
            ColorSelected?.Invoke(hintPoint, _penState.CurrentArgb);
            return true;
        }

        if (key != Key.Escape)
        {
            return false;
        }

        // 擦除中途按 ESC：先正常收尾手势（保证历史一致），再交由上层退出绘画态。
        if (_erasing)
        {
            _document.EndEraseGesture();
            _erasePoints.Clear();
            _erasing = false;
        }

        EscapeRequested?.Invoke();
        return true;
    }

    /// <summary>
    /// 把新采样点加入擦除轨迹，并在与上一点之间按固定步长插值，
    /// 避免鼠标移动快时擦除轨迹断裂、擦不干净。
    /// </summary>
    private void AppendInterpolated(Pt point)
    {
        if (_erasePoints.Count == 0)
        {
            _erasePoints.Add(point);
            return;
        }

        var last = _erasePoints[^1];
        var dx = point.X - last.X;
        var dy = point.Y - last.Y;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        // 每 ~6 物理像素补一个点，保证擦除带连续。
        var steps = Math.Max(1, (int)Math.Ceiling(distance / 6.0));

        for (var index = 1; index <= steps; index++)
        {
            var t = index / (double)steps;
            _erasePoints.Add(new Pt(last.X + dx * t, last.Y + dy * t));
        }
    }

    /// <summary>
    /// 将当前轨迹增量喂给文档。EraserWidth 是直径(DIP)，半径按同一比例换算，
    /// 与橡皮光标的直径保持一致，做到"所见即所擦"。
    /// </summary>
    private void ApplyErase(double scale)
    {
        if (_erasePoints.Count == 0)
        {
            return;
        }

        var radius = _config.GetEraserWidth() * scale / 2.0;
        _document.EraseIncremental(_erasePoints, radius);

        // 只保留最后一个点作为下一次的起点，控制每次裁剪的计算量。
        var last = _erasePoints[^1];
        _erasePoints.Clear();
        _erasePoints.Add(last);
    }

    private static int? DigitIndex(Key key) => key switch
    {
        Key.D1 or Key.NumPad1 => 0,
        Key.D2 or Key.NumPad2 => 1,
        Key.D3 or Key.NumPad3 => 2,
        Key.D4 or Key.NumPad4 => 3,
        Key.D5 or Key.NumPad5 => 4,
        Key.D6 or Key.NumPad6 => 5,
        Key.D7 or Key.NumPad7 => 6,
        _ => null
    };
}
