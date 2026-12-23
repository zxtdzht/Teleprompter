using System.Windows;
using System.Windows.Media;
using Application = System.Windows.Application;
using FontFamily = System.Windows.Media.FontFamily;
using Teleprompter.Models;
using Teleprompter.Services;

namespace Teleprompter;

public partial class App : Application
{
    /// <summary>全局共享：设置 + 显示器服务。主窗口与提词窗口共用同一实例。</summary>
    public static PromptSettings Settings { get; } = new();
    public static DisplayService DisplayService { get; } = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        // 启动时自动检测已连接显示器
        var displays = DisplayService.GetAll();
        Settings.Displays = displays;
        if (displays.Count > 0)
            Settings.SelectedDisplay = displays.FirstOrDefault(d => d.IsPrimary) ?? displays[0];

        // 系统字体列表：显示本地化名称（中文系统显示"微软雅黑/黑体"），
        // Source 保留英文家族名用于实际渲染。中文字体排在最前，方便查找。
        var fontItems = new List<FontItem>();
        foreach (var f in Fonts.SystemFontFamilies)
        {
            if (string.IsNullOrWhiteSpace(f.Source)) continue;
            string display = GetLocalizedName(f);
            fontItems.Add(new FontItem { Name = display, Source = f.Source });
        }
        Settings.FontFamilies = fontItems
            .OrderByDescending(f => IsChineseFont(f.Name))
            .ThenBy(f => f.Name, StringComparer.CurrentCulture)
            .ToList();

        base.OnStartup(e);
    }

    /// <summary>取字体的中文本地化名：优先 zh-Hans/zh-CN/zh-HK/zh-TW，找不到则回退英文 Source。</summary>
    private static string GetLocalizedName(FontFamily family)
    {
        if (family.FamilyNames != null)
        {
            // 先按中文语言标签精确查找
            foreach (var tag in new[] { "zh-hans", "zh-cn", "zh-hk", "zh-tw", "zh" })
            {
                var lang = System.Windows.Markup.XmlLanguage.GetLanguage(tag);
                if (family.FamilyNames.TryGetValue(lang, out string name) && !string.IsNullOrWhiteSpace(name))
                    return name;
            }
            // 再宽松匹配任何以 zh 开头的标签
            foreach (var kv in family.FamilyNames)
            {
                if (kv.Key.IetfLanguageTag.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(kv.Value))
                    return kv.Value;
            }
        }
        return family.Source;
    }

    /// <summary>名称是否含中文字符，用于把中文字体排到列表前面。</summary>
    private static bool IsChineseFont(string name)
    {
        foreach (char c in name)
            if (c >= 0x4E00 && c <= 0x9FFF) return true;
        return false;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // 关闭主控窗口时，确保提词窗口也一并关闭
        foreach (Window w in Windows.OfType<PrompterWindow>().ToList())
            w.Close();
        base.OnExit(e);
    }
}
