using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Teleprompter.Models;
using WinForms = System.Windows.Forms;
using Color = System.Windows.Media.Color;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace Teleprompter;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = App.Settings;

        // 预览比例跟随所选显示器（宽高比一致，直观体现"全屏匹配"）
        UpdatePreviewAspect();
        App.Settings.PropertyChanged += (s, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(App.Settings.SelectedDisplay):
                    UpdatePreviewAspect();
                    UpdateScrollBarRange();
                    break;
                case nameof(App.Settings.ScrollOffset):
                    PreviewScroller.ScrollToVerticalOffset(App.Settings.ScrollOffset);
                    SyncScrollBarValue();
                    break;
                case nameof(App.Settings.Text):
                case nameof(App.Settings.FontSize):
                case nameof(App.Settings.FontFamily):
                    UpdateScrollBarRange();
                    break;
            }
        };

        // 首帧布局完成后刷新滚动条范围
        Loaded += (_, _) => Dispatcher.BeginInvoke(new Action(UpdateScrollBarRange));
    }

    private bool _syncingScrollBar;

    /// <summary>按预览可滚动内容高度刷新滚动条范围（预览与提词窗口共用同一 ScrollOffset 坐标系）。</summary>
    private void UpdateScrollBarRange()
    {
        _syncingScrollBar = true;
        try
        {
            double max = Math.Max(0, PreviewScroller.ScrollableHeight);
            PreviewScrollBar.Maximum = max < 1 ? 1 : max;
            PreviewScrollBar.IsEnabled = max > 0.5;
            double v = Math.Clamp(App.Settings.ScrollOffset, 0, PreviewScrollBar.Maximum);
            if (Math.Abs(PreviewScrollBar.Value - v) > 0.5)
                PreviewScrollBar.Value = v;
        }
        finally { _syncingScrollBar = false; }
    }

    /// <summary>外部滚动（键盘/提词窗口）时，同步滚动条位置，避免递归。</summary>
    private void SyncScrollBarValue()
    {
        if (_syncingScrollBar) return;
        _syncingScrollBar = true;
        try
        {
            double v = Math.Clamp(App.Settings.ScrollOffset, PreviewScrollBar.Minimum, PreviewScrollBar.Maximum);
            if (Math.Abs(PreviewScrollBar.Value - v) > 0.5)
                PreviewScrollBar.Value = v;
        }
        finally { _syncingScrollBar = false; }
    }

    private void PreviewScrollBar_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncingScrollBar) return;
        _syncingScrollBar = true;
        try
        {
            App.Settings.ScrollOffset = PreviewScrollBar.Value;
        }
        finally { _syncingScrollBar = false; }
    }

    private void UpdatePreviewAspect()
    {
        var d = App.Settings.SelectedDisplay;
        if (d == null || d.Width <= 0 || d.Height <= 0)
        {
            PreviewScreen.Width = 1280;
            PreviewScreen.Height = 720;
            PreviewInfoText.Text = "未检测到显示器";
            return;
        }

        // 提词窗口内部是 DIP 坐标系，其逻辑尺寸 = 物理分辨率 ÷ DPI 缩放。
        // 预览画布用同样的 DIP 逻辑尺寸，Viewbox 等比缩放后即与全屏效果完全一致。
        double logicalW = Math.Max(1, d.Width / Math.Max(0.01, d.ScaleX));
        double logicalH = Math.Max(1, d.Height / Math.Max(0.01, d.ScaleY));
        PreviewScreen.Width = logicalW;
        PreviewScreen.Height = logicalH;
        PreviewInfoText.Text = $"目标：{d.Width}×{d.Height} · 缩放 {d.ScaleX:0%}";
    }

    private void TextColorButton_Click(object sender, RoutedEventArgs e)
    {
        var color = PickColor(ToDrawing(App.Settings.TextColor), "选择文字颜色");
        if (color.HasValue) App.Settings.TextColor = ToMedia(color.Value);
    }

    private void BgColorButton_Click(object sender, RoutedEventArgs e)
    {
        var color = PickColor(ToDrawing(App.Settings.BackgroundColor), "选择背景颜色");
        if (color.HasValue) App.Settings.BackgroundColor = ToMedia(color.Value);
    }

    private static System.Drawing.Color? PickColor(System.Drawing.Color initial, string title)
    {
        using var dialog = new WinForms.ColorDialog
        {
            Color = initial,
            FullOpen = true
        };
        return dialog.ShowDialog() == WinForms.DialogResult.OK ? dialog.Color : null;
    }

    private static System.Drawing.Color ToDrawing(Color c) =>
        System.Drawing.Color.FromArgb(c.A, c.R, c.G, c.B);

    private static Color ToMedia(System.Drawing.Color c) =>
        Color.FromArgb(c.A, c.R, c.G, c.B);

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // 窗口级隧道事件：先于任何子控件（文字框/字号滑块/显示器下拉框）触发。
        // 提词窗口开启时，把上下键统一锁定为"滚动提词"，不再改动任何主控控件。
        if (e.Key is Key.Up or Key.Down or Key.PageUp or Key.PageDown)
        {
            var window = Application.Current.Windows.OfType<PrompterWindow>().FirstOrDefault();
            if (window != null)
            {
                window.ScrollByKey(e.Key);
                e.Handled = true;
            }
        }
    }

    private void DisplayCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // 若提词窗口已开启，切换显示器时同步重新定位为全屏
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is DisplayInfo d)
        {
            var window = Application.Current.Windows.OfType<PrompterWindow>().FirstOrDefault();
            window?.MoveToDisplay(d);
        }
    }

    private void OpenPrompter_Click(object sender, RoutedEventArgs e)
    {
        OpenPrompter(App.Settings.SelectedDisplay);
    }

    private void ClosePrompter_Click(object sender, RoutedEventArgs e)
    {
        foreach (var w in Application.Current.Windows.OfType<PrompterWindow>().ToList())
            w.Close();
    }

    private void OpenPrompter(DisplayInfo display)
    {
        if (display == null)
        {
            MessageBox.Show("未检测到可用显示器，无法开启提词窗口。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var existing = Application.Current.Windows.OfType<PrompterWindow>().FirstOrDefault();
        if (existing != null)
        {
            existing.MoveToDisplay(display);
            existing.Activate();
            return;
        }
        var window = new PrompterWindow();
        window.Show();
        window.MoveToDisplay(display);
    }

    private void ScrollUp_Click(object sender, RoutedEventArgs e) => App.Settings.ScrollOffset = Math.Max(0, App.Settings.ScrollOffset - 80);
    private void ScrollDown_Click(object sender, RoutedEventArgs e) => App.Settings.ScrollOffset += 80;

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        foreach (var w in Application.Current.Windows.OfType<PrompterWindow>().ToList())
            w.Close();
        base.OnClosing(e);
    }
}
