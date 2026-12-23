using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Teleprompter.Models;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace Teleprompter;

public partial class PrompterWindow : Window
{
    private readonly DispatcherTimer _scrollTimer;
    private Key? _heldKey;
    private bool _hintShown;

    public PrompterWindow()
    {
        InitializeComponent();
        DataContext = App.Settings;

        // 持续滚动定时器：按住 ↑/↓ 时平滑连续滚动
        _scrollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        _scrollTimer.Tick += (_, _) => ApplyScrollStep();

        App.Settings.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(App.Settings.ScrollOffset))
                PrompterScroller.ScrollToVerticalOffset(App.Settings.ScrollOffset);
        };
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _ = Dispatcher.BeginInvoke(new Action(() =>
        {
            GrabFocus();
            ShowHintTemporarily();
        }));
    }

    /// <summary>抢占键盘焦点：激活窗口并把焦点放到滚动区，确保上下键作用于提词而非主控窗口。</summary>
    private void GrabFocus()
    {
        Activate();
        Focus();
        PrompterScroller.Focus();
        Keyboard.Focus(PrompterScroller);
    }

    /// <summary>把本窗口精确全屏贴合到指定显示器（物理像素 + DPI 感知）。</summary>
    public void MoveToDisplay(DisplayInfo display)
    {
        if (display == null) return;
        App.DisplayService.FitWindowToScreen(this, display);
        _ = Dispatcher.BeginInvoke(new Action(GrabFocus));
    }

    /// <summary>供主控窗口转发方向键：滚动一次，不启动连续定时器（按键来自主控窗口）。</summary>
    public void ScrollByKey(Key key)
    {
        double step = StepFor(key);
        if (step == 0) return;
        PrompterScroller.ScrollToVerticalOffset(PrompterScroller.VerticalOffset + step);
        App.Settings.ScrollOffset = PrompterScroller.VerticalOffset;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
            return;
        }

        if (e.Key is Key.Up or Key.Down or Key.PageUp or Key.PageDown)
        {
            _heldKey = e.Key;
            ApplyScrollStep();                 // 立即滚动一步，响应更灵敏
            if (!_scrollTimer.IsEnabled) _scrollTimer.Start();
            e.Handled = true;
        }
    }

    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        if (_heldKey.HasValue && e.Key == _heldKey.Value)
        {
            _heldKey = null;
            _scrollTimer.Stop();
        }
        base.OnPreviewKeyUp(e);
    }

    private void ApplyScrollStep()
    {
        if (!_heldKey.HasValue) return;
        double step = StepFor(_heldKey.Value);
        PrompterScroller.ScrollToVerticalOffset(PrompterScroller.VerticalOffset + step);
        App.Settings.ScrollOffset = PrompterScroller.VerticalOffset;
    }

    private static double StepFor(Key key) => key switch
    {
        Key.PageUp => -360,
        Key.PageDown => 360,
        Key.Up => -48,
        Key.Down => 48,
        _ => 0
    };

    private void ShowHintTemporarily()
    {
        if (_hintShown) return;
        _hintShown = true;
        HintText.Opacity = 0.85;
        var anim = new DoubleAnimation(0.85, 0, TimeSpan.FromMilliseconds(600))
        {
            BeginTime = TimeSpan.FromSeconds(3)
        };
        anim.Completed += (_, _) => HintText.Visibility = Visibility.Collapsed;
        HintText.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    protected override void OnClosed(EventArgs e)
    {
        _scrollTimer.Stop();
        _heldKey = null;
        base.OnClosed(e);
    }
}
