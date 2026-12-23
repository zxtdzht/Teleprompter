namespace Teleprompter.Models;

/// <summary>
/// 一台已连接显示器的信息。Bounds 为物理像素，Scale 为该显示器的 DPI 缩放倍数。
/// </summary>
public sealed class DisplayInfo
{
    public string DeviceName { get; init; } = "";
    public string Name { get; init; } = "";
    public bool IsPrimary { get; init; }
    public int Left { get; init; }
    public int Top { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public double ScaleX { get; init; } = 1.0;
    public double ScaleY { get; init; } = 1.0;

    public override string ToString() => Name;
}
