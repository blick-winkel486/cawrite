using System.Drawing;
using System.Drawing.Drawing2D;
using CaWrite.Core;
using CaWrite.Platform;
using Forms = System.Windows.Forms;

namespace CaWrite.Input;

/// <summary>托盘图标与右键菜单：进入/暂停绘画、开机自启、退出。</summary>
public sealed class TrayMenu : IDisposable
{
    private Forms.NotifyIcon? _notifyIcon;
    private Forms.ToolStripMenuItem? _toggleItem;
    private Icon? _trayIcon;
    private IntPtr _iconHandle;

    public void Initialize(
        Action onToggle,
        Func<bool> isAutoStart,
        Action<bool> setAutoStart,
        Action onExit)
    {
        _toggleItem = new Forms.ToolStripMenuItem("开始绘画");
        _toggleItem.Click += (_, _) => onToggle();

        var autoStartItem = new Forms.ToolStripMenuItem("开机自启")
        {
            CheckOnClick = true,
            Checked = isAutoStart()
        };
        autoStartItem.CheckedChanged += (_, _) => setAutoStart(autoStartItem.Checked);

        var exitItem = new Forms.ToolStripMenuItem("退出");
        exitItem.Click += (_, _) => onExit();

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(_toggleItem);
        menu.Items.Add(autoStartItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        _trayIcon = CreatePenIcon(out _iconHandle);
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _trayIcon,
            Text = "CaWrite（待机）",
            Visible = true,
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += (_, _) => onToggle();
    }

    public void UpdateMode(AppMode mode)
    {
        if (_toggleItem is null)
        {
            return;
        }

        _toggleItem.Text = mode switch
        {
            AppMode.Idle => "开始绘画",
            AppMode.Drawing => "暂停绘画（可操作桌面）",
            AppMode.PassThrough => "继续绘画",
            _ => "开始绘画"
        };

        if (_notifyIcon is not null)
        {
            _notifyIcon.Text = mode switch
            {
                AppMode.Idle => "CaWrite（待机）",
                AppMode.Drawing => "CaWrite（绘画中）",
                AppMode.PassThrough => "CaWrite（穿透：可操作桌面）",
                _ => "CaWrite"
            };
        }
    }

    public void ShowState(string text)
    {
        _notifyIcon?.ShowBalloonTip(1200, "CaWrite", text, Forms.ToolTipIcon.Info);
    }

    public void ShowWarning(string text)
    {
        _notifyIcon?.ShowBalloonTip(5000, "CaWrite", text, Forms.ToolTipIcon.Warning);
    }

    public void Dispose()
    {
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        _trayIcon?.Dispose();
        _trayIcon = null;

        if (_iconHandle != IntPtr.Zero)
        {
            NativeMethods.DestroyIcon(_iconHandle);
            _iconHandle = IntPtr.Zero;
        }
    }

    private static Icon CreatePenIcon(out IntPtr handle)
    {
        using var bitmap = new Bitmap(32, 32);

        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            using var bodyBrush = new SolidBrush(Color.FromArgb(240, 240, 240));
            using var edgePen = new Pen(Color.FromArgb(45, 45, 45), 2f);
            using var tipBrush = new SolidBrush(Color.FromArgb(255, 59, 48));

            var body = new[]
            {
                new PointF(11, 24),
                new PointF(22, 6),
                new PointF(27, 9),
                new PointF(16, 27)
            };
            graphics.FillPolygon(bodyBrush, body);
            graphics.DrawPolygon(edgePen, body);

            var tip = new[]
            {
                new PointF(11, 24),
                new PointF(16, 27),
                new PointF(7, 30)
            };
            graphics.FillPolygon(tipBrush, tip);
        }

        handle = bitmap.GetHicon();
        return Icon.FromHandle(handle);
    }
}