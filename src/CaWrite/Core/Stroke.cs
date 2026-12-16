namespace CaWrite.Core;

/// <summary>一笔草稿：点序列 + 颜色 + 宽度，全部为桌面物理像素。</summary>
public sealed class Stroke
{
    public List<Pt> Points { get; } = new();

    public uint Argb { get; init; }

    public double Width { get; init; }

    /// <summary>深拷贝，供历史快照与裁剪分段使用；Pt 为不可变值类型只需复制列表。</summary>
    public Stroke Clone()
    {
        var copy = new Stroke { Argb = Argb, Width = Width };
        copy.Points.AddRange(Points);
        return copy;
    }
}