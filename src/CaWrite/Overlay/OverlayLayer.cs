using System.Windows;
using System.Windows.Media;
using CaWrite.Core;
using CaWrite.Rendering;

namespace CaWrite.Overlay;

/// <summary>
/// 绘制层：文档坐标是桌面物理像素，渲染时换算成窗口所在屏幕的 DIP。
/// </summary>
public sealed class OverlayLayer : FrameworkElement
{
    private readonly DrawingDocument _document;
    private readonly double _viewportX;
    private readonly double _viewportY;

    private bool _hintVisible;
    private Pt _hintPoint;
    private uint _hintArgb;
    private double _hintScale = 1.0;

    public OverlayLayer(DrawingDocument document, double viewportX, double viewportY, double scale)
    {
        _document = document;
        _viewportX = viewportX;
        _viewportY = viewportY;
        Scale = scale <= 0 ? 1.0 : scale;
        IsHitTestVisible = false;
    }

    /// <summary>WPF 视角下的 DIP → 物理像素比例，必须与输入侧用同一个来源。</summary>
    public double Scale { get; set; }

    /// <summary>短暂显示当前笔色的圆点，位置为桌面物理坐标。</summary>
    public void ShowColorHint(Pt point, uint argb, double scale)
    {
        _hintVisible = true;
        _hintPoint = point;
        _hintArgb = argb;
        _hintScale = scale <= 0 ? 1.0 : scale;
        InvalidateVisual();
    }

    public void HideColorHint()
    {
        _hintVisible = false;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (_document.Strokes.Count == 0 && _document.Current is null && !_hintVisible)
        {
            return;
        }

        var transform = new MatrixTransform(
            1 / Scale,
            0,
            0,
            1 / Scale,
            -_viewportX / Scale,
            -_viewportY / Scale);
        drawingContext.PushTransform(transform);

        foreach (var stroke in _document.Strokes)
        {
            StrokeRenderer.Draw(drawingContext, stroke);
        }

        if (_document.Current is not null)
        {
            StrokeRenderer.Draw(drawingContext, _document.Current);
        }

        if (_hintVisible)
        {
            StrokeRenderer.DrawColorHint(drawingContext, _hintPoint, _hintArgb, _hintScale);
        }

        drawingContext.Pop();
    }
}