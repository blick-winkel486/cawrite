using CaWrite.Rendering;

namespace CaWrite.Core;

/// <summary>
/// 草稿文档：已完成笔画 + 当前正在画的笔画，纯逻辑，不依赖任何 UI 类型。
/// 所有会改变内容的操作（画、擦、清空）都记录一份可撤销快照，Ctrl+Z 统一回滚。
/// 擦除按“手势”合并历史：一次按下右键到松开，无论移动多少次，只记一步撤销。
/// </summary>
public sealed class DrawingDocument
{
    /// <summary>一次撤销单元的快照：已完成笔画的副本 + 当时的当前笔。</summary>
    private sealed record Snapshot(Stroke[] Strokes, bool HadCurrent, Stroke? Current);

    private readonly List<Stroke> _strokes = new();
    private readonly List<Snapshot> _history = new();

    // 擦除手势期间暂存的"手势开始前"快照，手势真正擦到内容时才写入历史。
    private Snapshot? _eraseSnapshot;
    private bool _eraseGestureActive;
    private bool _eraseGestureChanged;

    public IReadOnlyList<Stroke> Strokes => _strokes;

    public Stroke? Current { get; private set; }

    public bool IsEmpty => _strokes.Count == 0 && Current is null;

    /// <summary>可撤销步数，供上层显示或测试。</summary>
    public int UndoDepth => _history.Count;

    public event Action? Changed;

    public void BeginStroke(Pt point, uint argb, double width)
    {
        PushHistory();
        Current = new Stroke { Argb = argb, Width = width };
        Current.Points.Add(point);
        Changed?.Invoke();
    }

    public void AddPoint(Pt point)
    {
        if (Current is null)
        {
            return;
        }

        Current.Points.Add(point);
        Changed?.Invoke();
    }

    public void EndStroke()
    {
        if (Current is null)
        {
            return;
        }

        _strokes.Add(Current);
        Current = null;
        Changed?.Invoke();
    }

    /// <summary>开始一次擦除手势：记下手势开始前的状态，但暂不入历史。</summary>
    public void BeginEraseGesture()
    {
        _eraseSnapshot = CaptureSnapshot();
        _eraseGestureActive = true;
        _eraseGestureChanged = false;
    }

    /// <summary>
    /// 手势中的增量擦除：只改内容，不记历史。是否真正擦到由返回值告知。
    /// </summary>
    public bool EraseIncremental(IReadOnlyList<Pt> erasePoints, double radius)
    {
        if (!_eraseGestureActive)
        {
            // 非手势上下文（如单元测试）退化为一次性擦除。
            return Erase(erasePoints, radius);
        }

        var changed = ApplyErase(erasePoints, radius);
        if (changed)
        {
            _eraseGestureChanged = true;
        }

        return changed;
    }

    /// <summary>
    /// 结束手势：仅当整个手势确实擦到内容时，把手势开始前的快照压入历史一次。
    /// </summary>
    public void EndEraseGesture()
    {
        if (!_eraseGestureActive)
        {
            return;
        }

        if (_eraseGestureChanged && _eraseSnapshot is not null)
        {
            _history.Add(_eraseSnapshot);
        }

        _eraseSnapshot = null;
        _eraseGestureActive = false;
        _eraseGestureChanged = false;
    }

    /// <summary>
    /// 一次性擦除（等价于一次 begin→incremental→end 手势），保留供兼容与测试。
    /// </summary>
    public bool Erase(IReadOnlyList<Pt> erasePoints, double radius)
    {
        BeginEraseGesture();
        var changed = EraseIncremental(erasePoints, radius);
        EndEraseGesture();
        return changed;
    }

    /// <summary>真正的裁剪逻辑：裁剪所有笔画，但不触碰历史。</summary>
    private bool ApplyErase(IReadOnlyList<Pt> erasePoints, double radius)
    {
        if (erasePoints is null || erasePoints.Count == 0 || radius <= 0)
        {
            return false;
        }

        var erase = StrokeClipper.ToSegments(erasePoints);
        var next = new List<Stroke>(_strokes.Count);
        var changed = false;

        foreach (var stroke in _strokes)
        {
            var pieces = StrokeClipper.Clip(stroke, erase, radius);
            if (pieces.Count == 0)
            {
                changed = true;
                continue;
            }

            if (pieces.Count == 1 && SamePoints(pieces[0].Points, stroke.Points))
            {
                next.Add(stroke);
                continue;
            }

            changed = true;
            next.AddRange(pieces);
        }

        if (Current is not null)
        {
            Current = null;
            changed = true;
        }

        if (!changed)
        {
            return false;
        }

        _strokes.Clear();
        _strokes.AddRange(next);
        Changed?.Invoke();
        return true;
    }

    /// <summary>撤销最近一次内容变更（画、擦、清空统一语义）。</summary>
    public bool Undo()
    {
        if (_history.Count == 0)
        {
            return false;
        }

        var snapshot = _history[^1];
        _history.RemoveAt(_history.Count - 1);

        _strokes.Clear();
        _strokes.AddRange(snapshot.Strokes);
        Current = snapshot.HadCurrent ? snapshot.Current : null;

        Changed?.Invoke();
        return true;
    }

    /// <summary>兼容旧调用：撤销保留为 Undo 的别名。</summary>
    public bool UndoLastStroke() => Undo();

    public void Clear()
    {
        if (_strokes.Count == 0 && Current is null)
        {
            return;
        }

        PushHistory();
        _strokes.Clear();
        Current = null;
        Changed?.Invoke();
    }

    private static bool SamePoints(IReadOnlyList<Pt> a, IReadOnlyList<Pt> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var index = 0; index < a.Count; index++)
        {
            if (!a[index].Equals(b[index]))
            {
                return false;
            }
        }

        return true;
    }

    private Snapshot CaptureSnapshot() => new(
        _strokes.Select(stroke => stroke.Clone()).ToArray(),
        Current is not null,
        Current?.Clone());

    private void PushHistory() => _history.Add(CaptureSnapshot());
}
