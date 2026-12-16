using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Input;
using CaWrite.Diagnostics;

namespace CaWrite.Platform;

/// <summary>
/// 运行时生成笔形光标，避免依赖二进制资源。
/// 生成失败时回退到系统箭头，不影响程序启动。
/// </summary>
public static class PenCursorFactory
{
    public static Cursor Cursor { get; } = Create();

    private static readonly Dictionary<int, Cursor> EraserCursors = new();

    /// <summary>
    /// 按屏幕像素直径生成橡皮光标，使光标大小与擦除半径一致（所见即所擦）。
    /// Windows 光标上限 32×32，直径被夹在 8~32；相同直径会缓存复用。
    /// </summary>
    public static Cursor GetEraserCursor(double diameterPixels)
    {
        var diameter = (int)Math.Round(Math.Clamp(diameterPixels, 8, 32));
        lock (EraserCursors)
        {
            if (EraserCursors.TryGetValue(diameter, out var cached))
            {
                return cached;
            }

            var cursor = CreateEraser(diameter);
            EraserCursors[diameter] = cursor;
            return cursor;
        }
    }

    private static Cursor Create()
    {
        try
        {
            using var bitmap = new Bitmap(32, 32);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.Clear(Color.Transparent);

                using var body = new SolidBrush(Color.FromArgb(250, 250, 250));
                using var edge = new Pen(Color.FromArgb(50, 50, 50), 1.6f);
                using var tip = new SolidBrush(Color.FromArgb(255, 59, 48));

                var bodyPoints = new[]
                {
                    new PointF(13, 26),
                    new PointF(24, 5),
                    new PointF(28, 8),
                    new PointF(17, 29)
                };
                graphics.FillPolygon(body, bodyPoints);
                graphics.DrawPolygon(edge, bodyPoints);

                var tipPoints = new[]
                {
                    new PointF(13, 26),
                    new PointF(17, 29),
                    new PointF(9, 31)
                };
                graphics.FillPolygon(tip, tipPoints);
            }

            return FromBitmap(bitmap, hotX: 13, hotY: 26);
        }
        catch (Exception exception)
        {
            AppLog.Error("笔形光标生成失败，回退系统箭头", exception);
            return Cursors.Arrow;
        }
    }

    private static Cursor CreateEraser(int diameter)
    {
        try
        {
            const int canvas = 32;
            using var bitmap = new Bitmap(canvas, canvas);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.Clear(Color.Transparent);

                var center = canvas / 2.0;
                var radius = diameter / 2.0;
                var left = (float)(center - radius);
                var top = (float)(center - radius);

                // 空心圆精确对应擦除半径：光标边缘即擦除边界。
                using var outline = new Pen(Color.FromArgb(150, 40, 40, 40), 1.2f);
                graphics.DrawEllipse(outline, left, top, diameter, diameter);

                using var fill = new SolidBrush(Color.FromArgb(35, 255, 255, 255));
                graphics.FillEllipse(fill, left, top, diameter, diameter);

                // 中心十字，标出热点。
                using var cross = new Pen(Color.FromArgb(120, 40, 40, 40), 1f);
                var c = (float)center;
                graphics.DrawLine(cross, c - 2, c, c + 2, c);
                graphics.DrawLine(cross, c, c - 2, c, c + 2);
            }

            return FromBitmap(bitmap, hotX: canvas / 2, hotY: canvas / 2);
        }
        catch (Exception exception)
        {
            AppLog.Error("橡皮光标生成失败，回退系统箭头", exception);
            return Cursors.Arrow;
        }
    }

    private static Cursor FromBitmap(Bitmap bitmap, int hotX, int hotY)
    {
        var width = bitmap.Width;
        var height = bitmap.Height;
        var stride = width * 4;
        var pixels = new byte[stride * height];

        var data = bitmap.LockBits(
            new Rectangle(0, 0, width, height),
            ImageLockMode.ReadOnly,
            PixelFormat.Format32bppArgb);

        try
        {
            for (var row = 0; row < height; row++)
            {
                var source = IntPtr.Add(data.Scan0, (height - 1 - row) * data.Stride);
                Marshal.Copy(source, pixels, row * stride, stride);
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        var maskStride = ((width + 31) / 32) * 4;
        var mask = new byte[maskStride * height];
        var imageSize = 40 + pixels.Length + mask.Length;

        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write((short)0);
            writer.Write((short)2);
            writer.Write((short)1);

            writer.Write((byte)width);
            writer.Write((byte)height);
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((short)hotX);
            writer.Write((short)hotY);
            writer.Write(imageSize);
            writer.Write(22);

            writer.Write(40);
            writer.Write(width);
            writer.Write(height * 2);
            writer.Write((short)1);
            writer.Write((short)32);
            writer.Write(0);
            writer.Write(pixels.Length + mask.Length);
            writer.Write(0);
            writer.Write(0);
            writer.Write(0);
            writer.Write(0);

            writer.Write(pixels);
            writer.Write(mask);
            writer.Flush();
        }

        stream.Position = 0;
        return new Cursor(stream);
    }
}