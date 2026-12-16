using System.Windows;
using CaWrite.App;
using CaWrite.Diagnostics;
using CaWrite.Platform;

namespace CaWrite;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            AppLog.Error("非 UI 线程未处理异常", args.ExceptionObject as Exception);

        using var singleInstance = SingleInstance.Acquire("CaWrite.SingleInstance");
        if (!singleInstance.IsFirstInstance)
        {
            return;
        }

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (_, args) =>
        {
            AppLog.Error("UI 线程未处理异常", args.Exception);
            args.Handled = true;
        };

        AppController? controller = null;

        try
        {
            controller = new AppController();
            controller.Start();
            AppLog.Info("CaWrite 启动");
            app.Run();
        }
        catch (Exception exception)
        {
            AppLog.Error("CaWrite 启动失败", exception);
            MessageBox.Show(
                exception.ToString(),
                "CaWrite 启动失败",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            controller?.Dispose();
            AppLog.Info("CaWrite 退出");
        }
    }
}