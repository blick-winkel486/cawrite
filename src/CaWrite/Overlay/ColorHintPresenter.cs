using System.Windows.Threading;
using CaWrite.Core;

namespace CaWrite.Overlay;

/// <summary>色点提示的显示时长管理，窗口不再自己持有定时器。</summary>
public sealed class ColorHintPresenter
{
    private readonly OverlayLayer _layer;
    private readonly DispatcherTimer _timer;

    public ColorHintPresenter(OverlayLayer layer, TimeSpan duration)
    {
        _layer = layer;
        _timer = new DispatcherTimer { Interval = duration };
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            _layer.HideColorHint();
        };
    }

    public void Show(Pt point, uint argb, double scale)
    {
        _layer.ShowColorHint(point, argb, scale);
        _timer.Stop();
        _timer.Start();
    }
}