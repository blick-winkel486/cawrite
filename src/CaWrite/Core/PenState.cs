namespace CaWrite.Core;

/// <summary>
/// 当前笔色状态。色板与索引都在这里，窗口和文档只读取 CurrentArgb。
/// </summary>
public sealed class PenState
{
    private readonly uint[] _palette;
    private int _index;

    public PenState(IReadOnlyList<uint>? palette, int initialIndex = 0)
    {
        _palette = palette is { Count: > 0 }
            ? palette.ToArray()
            : new[] { 0xFFFF3B30u };

        _index = initialIndex >= 0 && initialIndex < _palette.Length ? initialIndex : 0;
    }

    public int Count => _palette.Length;

    public int Index => _index;

    public uint CurrentArgb => _palette[_index];

    public uint GetAt(int index) => _palette[Normalize(index)];

    public bool Select(int index)
    {
        var normalized = Normalize(index);
        if (normalized == _index)
        {
            return false;
        }

        _index = normalized;
        return true;
    }

    private int Normalize(int index) => ((index % Count) + Count) % Count;
}