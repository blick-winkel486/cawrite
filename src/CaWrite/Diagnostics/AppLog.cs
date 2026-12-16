using System.IO;

namespace CaWrite.Diagnostics;

/// <summary>
/// 轻量文件日志。没有日志时，用户看到程序“闪退”就只能猜。
/// 位置：%LOCALAPPDATA%\CaWrite\logs\cawrite-YYYYMMDD.log
/// </summary>
public static class AppLog
{
    private static readonly object Gate = new();

    public static string LogDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CaWrite",
        "logs");

    public static void Info(string message) => Write("INFO", message, null);

    public static void Error(string message, Exception? exception) => Write("ERROR", message, exception);

    private static void Write(string level, string message, Exception? exception)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            var path = Path.Combine(LogDirectory, $"cawrite-{DateTime.Now:yyyyMMdd}.log");
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}";

            if (exception is not null)
            {
                line += Environment.NewLine + exception;
            }

            lock (Gate)
            {
                File.AppendAllText(path, line + Environment.NewLine);
            }
        }
        catch
        {
            // 日志失败不能影响主流程。
        }
    }
}