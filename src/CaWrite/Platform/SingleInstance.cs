using System.IO;
using System.Threading;

namespace CaWrite.Platform;

/// <summary>
/// 单实例互斥量。优先使用全局命名空间；
/// 受限账户创建 Global 对象失败时退回当前会话的 Local，保证程序仍能启动。
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private Mutex? _mutex;
    private bool _owned;

    public bool IsFirstInstance { get; private set; }

    public static SingleInstance Acquire(string name)
    {
        var instance = new SingleInstance();

        if (TryCreate(instance, @"Global\" + name) || TryCreate(instance, @"Local\" + name))
        {
            return instance;
        }

        // 连互斥量都创建不了时，宁可允许运行，也不要让程序起不来。
        instance.IsFirstInstance = true;
        return instance;
    }

    private static bool TryCreate(SingleInstance instance, string name)
    {
        try
        {
            instance._mutex = new Mutex(initiallyOwned: true, name: name, createdNew: out var createdNew);
            instance._owned = createdNew;
            instance.IsFirstInstance = createdNew;
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (_owned)
        {
            _mutex?.ReleaseMutex();
            _owned = false;
        }

        _mutex?.Dispose();
        _mutex = null;
    }
}