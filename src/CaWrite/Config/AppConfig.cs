using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CaWrite.Config;

/// <summary>
/// 全部可调项的唯一入口。修改默认值只改这个文件；
/// 运行期覆盖值写在 exe 同目录的 config.json，不需要重新编译。
/// </summary>
public sealed class AppConfig
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        // 否则 "Ctrl+Alt+Q" 会被写成 "Ctrl\u002BAlt\u002BQ"，不利于手改。
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>唤起 / 穿透共用的全局热键。</summary>
    public string ToggleHotkey { get; set; } = "Ctrl+Alt+Q";

    /// <summary>按 ESC 时是否清空草稿（仅绘画态生效）。</summary>
    public bool ClearOnEscape { get; set; } = true;

    /// <summary>是否写入 HKCU 开机自启。</summary>
    public bool AutoStart { get; set; } = true;

    /// <summary>起始笔色，需在 PenPalette 中；用于决定程序启动时选中哪一格。</summary>
    public string PenColor { get; set; } = "#FF3B30";

    /// <summary>数字键 1~7 对应的色板，顺序即键位顺序。</summary>
    public string[] PenPalette { get; set; } =
    {
        "#FF3B30",
        "#FF9500",
        "#FFD60A",
        "#34C759",
        "#0A84FF",
        "#BF5AF2",
        "#1C1C1E"
    };

    /// <summary>笔宽，单位 DIP（96 DPI 下的像素）。</summary>
    public double PenWidth { get; set; } = 3.0;

    /// <summary>橡皮擦半径，单位 DIP。按住右键临时擦除时生效。</summary>
    public double EraserWidth { get; set; } = 12.0;

    [JsonIgnore]
    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "config.json");

    public static AppConfig Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                var created = new AppConfig();
                created.Save();
                return created;
            }

            var json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? new AppConfig();
        }
        catch
        {
            // 配置损坏时退回默认值，保证程序能起来。
            return new AppConfig();
        }
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch
        {
            // 只读目录下不阻断启动。
        }
    }

    public uint GetPenArgb() => ParseArgb(PenColor, 0xFFFF3B30);

    public uint[] GetPaletteArgb()
    {
        var source = PenPalette is { Length: > 0 } ? PenPalette : new[] { PenColor };
        var palette = new uint[source.Length];
        for (var index = 0; index < source.Length; index++)
        {
            palette[index] = ParseArgb(source[index], 0xFFFF3B30);
        }

        return palette;
    }

    public double GetPenWidth() => PenWidth <= 0 ? 3.0 : PenWidth;

    public double GetEraserWidth() => EraserWidth <= 0 ? 12.0 : EraserWidth;

    private static uint ParseArgb(string? text, uint fallback)
    {
        var normalized = (text ?? string.Empty).Trim().TrimStart('#');
        if (normalized.Length == 6)
        {
            normalized = "FF" + normalized;
        }

        return uint.TryParse(normalized, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;
    }
}