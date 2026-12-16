using System.Windows;
using System.Windows.Media;
using CaWrite.Core;

namespace CaWrite.Rendering;

/// <summary>只负责“一笔怎么画”和“色点怎么画”，不关心窗口、DPI 与输入。</summary>
public static class StrokeRenderer
{
    public static void Draw(DrawingContext drawingContext, Stroke stroke)
    {
        if (stroke.Points.Count == 0)
        {
            return;
        }

        var brush = new SolidColorBrush(ToColor(stroke.Argb));
        brush.Freeze();

        if (stroke.Points.Count == 1)
        {
            var point = stroke.Points[0];
            drawingContext.DrawEllipse(
                brush,
                null,
                new Point(point.X, point.Y),
                stroke.Width / 2,
                stroke.Width / 2);
            return;
        }

        var pen = new Pen(brush, stroke.Width)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            var first = stroke.Points[0];
            context.BeginFigure(new Point(first.X, first.Y), isFilled: false, isClosed: false);

            var rest = new List<Point>(stroke.Points.Count - 1);
            for (var index = 1; index < stroke.Points.Count; index++)
            {
                var point = stroke.Points[index];
                rest.Add(new Point(point.X, point.Y));
            }

            context.PolyLineTo(rest, isStroked: true, isSmoothJoin: true);
        }

        geometry.Freeze();
        drawingContext.DrawGeometry(null, pen, geometry);
    }

    public static void DrawColorHint(DrawingContext drawingContext, Pt point, uint argb, double scale)
    {
        var fill = new SolidColorBrush(ToColor(argb));
        fill.Freeze();

        var outline = new Pen(new SolidColorBrush(Colors.White), Math.Max(1.0, 1.5 * scale));
        outline.Freeze();

        var radius = 9 * scale;
        drawingContext.DrawEllipse(fill, outline, new Point(point.X, point.Y), radius, radius);
    }

    private static Color ToColor(uint argb)
    {
        return Color.FromArgb(
            (byte)(argb >> 24),
            (byte)(argb >> 16),
            (byte)(argb >> 8),
            (byte)argb);
    }
}