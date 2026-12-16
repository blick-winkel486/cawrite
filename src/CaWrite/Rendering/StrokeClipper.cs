using CaWrite.Core;

namespace CaWrite.Rendering;

/// <summary>
/// 笔画局部裁剪：用擦除轨迹（若干线段 + 半径）把一笔切成若干保留段。
/// 纯几何运算，不依赖任何 UI 类型，便于单独测试。
/// </summary>
public static class StrokeClipper
{
    /// <summary>把点序列转成线段（开始/结束点用 P3 = P2 退化处理为单次落笔）。</summary>
    public static (Pt A, Pt B)[] ToSegments(IReadOnlyList<Pt> points)
    {
        var segments = new List<(Pt, Pt)>(Math.Max(0, points.Count - 1));
        for (var index = 1; index < points.Count; index++)
        {
            segments.Add((points[index - 1], points[index]));
        }

        return segments.ToArray();
    }

    /// <summary>
    /// 裁剪一条笔画，返回保留下来的若干段（每段点数 >= 2 或 1 个孤立点）。
    /// 没有任何裁切时返回原笔画的一份克隆，调用方据此判断是否真的发生变化。
    /// </summary>
    public static List<Stroke> Clip(
        Stroke stroke,
        (Pt A, Pt B)[] eraseSegments,
        double radius)
    {
        if (stroke.Points.Count == 0)
        {
            return new List<Stroke>();
        }

        if (eraseSegments.Length == 0)
        {
            return new List<Stroke> { stroke.Clone() };
        }

        var points = stroke.Points;
        var pieces = new List<Stroke>();
        var kept = new List<Pt>();
        var changed = false;
        var radiusSq = radius * radius;

        for (var index = 0; index < points.Count; index++)
        {
            var current = points[index];
            var erased = IsErased(current, eraseSegments, radiusSq);

            if (erased)
            {
                changed = true;
                FlushKept(kept, pieces, stroke);
                continue;
            }

            // 从上一个保留点到当前点跨过了擦除区：
            // 沿线段二分找到擦除边界，把边界点补进保留段，切口更贴合擦除轨迹。
            if (index > 0 && IsErased(points[index - 1], eraseSegments, radiusSq))
            {
                var boundary = FindBoundary(points[index - 1], current, eraseSegments, radiusSq);
                if (boundary.HasValue)
                {
                    kept.Add(boundary.Value);
                }
            }

            kept.Add(current);
        }

        FlushKept(kept, pieces, stroke);

        // 完全没有裁切，交回克隆让上层使用引用比较即可判断无变化。
        if (!changed)
        {
            return new List<Stroke> { stroke.Clone() };
        }

        return pieces;
    }

    private static void FlushKept(List<Pt> kept, List<Stroke> pieces, Stroke source)
    {
        if (kept.Count == 0)
        {
            return;
        }

        // 单点段也有意义（用户快速点了一下），保留为圆点。
        var piece = new Stroke { Argb = source.Argb, Width = source.Width };
        piece.Points.AddRange(kept);
        pieces.Add(piece);
        kept.Clear();
    }

    /// <summary>点是否落在任一擦除线段的半径内（点到线段最短距离平方 <= r²）。</summary>
    private static bool IsErased(Pt point, (Pt A, Pt B)[] segments, double radiusSq)
    {
        foreach (var (a, b) in segments)
        {
            if (DistanceToSegmentSq(point, a, b) <= radiusSq)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 在线段 from→to 上二分找到"不在擦除区"的最近点，作为保留段的边界。
    /// from 被擦除、to 未被擦除时调用。
    /// </summary>
    private static Pt? FindBoundary(Pt from, Pt to, (Pt A, Pt B)[] segments, double radiusSq)
    {
        var low = 0.0;
        var high = 1.0;

        for (var iteration = 0; iteration < 12; iteration++)
        {
            var mid = (low + high) / 2;
            var probe = new Pt(from.X + (to.X - from.X) * mid, from.Y + (to.Y - from.Y) * mid);
            if (IsErased(probe, segments, radiusSq))
            {
                low = mid;
            }
            else
            {
                high = mid;
            }
        }

        // 取刚好脱离擦除区的一侧，避免边界点仍在被擦除范围内。
        return new Pt(from.X + (to.X - from.X) * high, from.Y + (to.Y - from.Y) * high);
    }

    private static double DistanceToSegmentSq(Pt p, Pt a, Pt b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var lengthSq = dx * dx + dy * dy;

        if (lengthSq < 1e-9)
        {
            var ex = p.X - a.X;
            var ey = p.Y - a.Y;
            return ex * ex + ey * ey;
        }

        var t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lengthSq;
        t = t < 0 ? 0 : t > 1 ? 1 : t;

        var closestX = a.X + t * dx;
        var closestY = a.Y + t * dy;
        var ex2 = p.X - closestX;
        var ey2 = p.Y - closestY;
        return ex2 * ex2 + ey2 * ey2;
    }
}
