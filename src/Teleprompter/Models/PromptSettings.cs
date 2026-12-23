using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using Brush = System.Windows.Media.Brush;
using Colors = System.Windows.Media.Colors;

namespace Teleprompter.Models;

/// <summary>
/// 主控窗口与提词窗口共享的设置/状态对象。所有 UI 通过数据绑定读写它，
/// 因此 modifiers 一处修改即可实时同步到预览区与提词窗口。
/// </summary>
public sealed class PromptSettings : INotifyPropertyChanged
{
    private string _text =
        "欢迎使用提词器\n\n" +
        "• 在左侧「提词内容」区域输入或粘贴需要提示的文字，右侧预览会实时更新。\n" +
        "• 选择字体、字号、文字颜色与背景色，打造适合你的提词画面。\n" +
        "• 选择一台显示器后点击「开启提词窗口」，提词画面将在该显示器自动全屏。\n" +
        "• 在提词窗口中按 ↑ / ↓ 键滚动文字；按住可连续滚动。\n" +
        "• 按 ESC 关闭提词窗口。\n\n" +
        "祝你录制顺利！";

    private string _fontFamily = "Microsoft YaHei";
    private double _fontSize = 100;
    private Color _textColor = Colors.White;
    private Color _backgroundColor = Color.FromRgb(0, 0, 0);
    private DisplayInfo _selectedDisplay;
    private double _scrollOffset;
    private List<FontItem> _fontFamilies = new();
    private List<DisplayInfo> _displays = new();

    public string Text
    {
        get => _text;
        set => Set(ref _text, value ?? "");
    }

    public string FontFamily
    {
        get => _fontFamily;
        set => Set(ref _fontFamily, value);
    }

    public double FontSize
    {
        get => _fontSize;
        set => Set(ref _fontSize, value);
    }

    public Color TextColor
    {
        get => _textColor;
        set { if (Set(ref _textColor, value)) OnPropertyChanged(nameof(TextBrush)); }
    }

    public Color BackgroundColor
    {
        get => _backgroundColor;
        set { if (Set(ref _backgroundColor, value)) OnPropertyChanged(nameof(BackgroundBrush)); }
    }

    public DisplayInfo SelectedDisplay
    {
        get => _selectedDisplay;
        set => Set(ref _selectedDisplay, value);
    }

    /// <summary>提词窗口滚动偏移量（DIP）。主控与提词窗口共享，实现预览同步。</summary>
    public double ScrollOffset
    {
        get => _scrollOffset;
        set => Set(ref _scrollOffset, Math.Max(0, value));
    }

    /// <summary>系统已安装字体列表（启动时填充）。</summary>
    public List<FontItem> FontFamilies
    {
        get => _fontFamilies;
        set => Set(ref _fontFamilies, value);
    }

    /// <summary>已连接显示器列表（启动时检测填充）。</summary>
    public List<DisplayInfo> Displays
    {
        get => _displays;
        set => Set(ref _displays, value);
    }

    // 供 XAML 直接绑定的 Brush 形式
    public Brush TextBrush => new SolidColorBrush(_textColor);
    public Brush BackgroundBrush => new SolidColorBrush(_backgroundColor);

    public event PropertyChangedEventHandler PropertyChanged;

    private bool Set<T>(ref T field, T value, [CallerMemberName] string name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
