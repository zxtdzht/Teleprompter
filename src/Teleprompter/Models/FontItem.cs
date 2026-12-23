namespace Teleprompter.Models;

/// <summary>
/// 字体下拉项：Name 为本地化显示名（中文系统显示"微软雅黑"），
/// Source 为字体家族源名（Microsoft YaHei），用于实际渲染与绑定。
/// </summary>
public sealed class FontItem
{
    public string Name { get; init; } = "";
    public string Source { get; init; } = "";

    public override string ToString() => Name;
}
