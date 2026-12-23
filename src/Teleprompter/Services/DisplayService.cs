using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using Teleprompter.Models;

namespace Teleprompter.Services;

/// <summary>
/// 显示器检测 + 跨 DPI 全屏定位服务。
/// 复杂度来源：WPF 坐标是 DIP(1/96 英寸)，而 Screen.Bounds 是物理像素；
/// 当各显示器缩放不同，必须按目标显示器的 DPI 缩放比做换算，否则会「只占屏幕一角」。
/// </summary>
public sealed class DisplayService
{
    /// <summary>枚举当前已连接的所有显示器（程序启动时调用一次）。</summary>
    public List<DisplayInfo> GetAll()
    {
        var result = new List<DisplayInfo>();
        Screen[] screens;
        try { screens = Screen.AllScreens; }
        catch { screens = Array.Empty<Screen>(); }

        int index = 1;
        foreach (Screen screen in screens)
        {
            var b = screen.Bounds;
            (double sx, double sy) = GetScaleForMonitor(b);
            string tag = screen.Primary ? "（主显示器）" : "";
            result.Add(new DisplayInfo
            {
                DeviceName = screen.DeviceName,
                Name = $"显示器 {index}  {b.Width} × {b.Height}  {tag}",
                IsPrimary = screen.Primary,
                Left = b.Left,
                Top = b.Top,
                Width = b.Width,
                Height = b.Height,
                ScaleX = sx,
                ScaleY = sy
            });
            index++;
        }

        // 兜底：只有一台显示器时简化为「本机显示器」；一台都没检测到（如远程桌面）
        // 时用虚拟屏幕构造一个可选项，保证下拉菜单永远有显示器可挑。
        if (result.Count == 1)
        {
            var only = result[0];
            result[0] = new DisplayInfo
            {
                DeviceName = only.DeviceName, Name = "本机显示器", IsPrimary = true,
                Left = only.Left, Top = only.Top, Width = only.Width, Height = only.Height,
                ScaleX = only.ScaleX, ScaleY = only.ScaleY
            };
        }
        else if (result.Count == 0)
        {
            var vs = SystemInformation.VirtualScreen;
            (double sx, double sy) = GetScaleForMonitor(vs);
            result.Add(new DisplayInfo
            {
                DeviceName = "DISPLAY1", Name = "本机显示器", IsPrimary = true,
                Left = vs.Left, Top = vs.Top, Width = vs.Width, Height = vs.Height,
                ScaleX = sx, ScaleY = sy
            });
        }
        return result;
    }

    /// <summary>把 WPF 窗口精确全屏贴合到指定显示器（DPI 感知，支持负坐标/副屏在左）。</summary>
    public void FitWindowToScreen(Window window, DisplayInfo display)
    {
        if (display == null) return;

        // 用物理像素设置窗口位置/尺寸，绕开 WPF 的 DIP 换算，多屏混合缩放也精准。
        var hwnd = new WindowInteropHelper(window).EnsureHandle();
        SetWindowPos(
            hwnd,
            new IntPtr(-1), // HWND_TOPMOST：提词窗口永远浮在最前
            display.Left,
            display.Top,
            display.Width,
            display.Height,
            SWP_SHOWWINDOW);
    }

    private static (double sx, double sy) GetScaleForMonitor(System.Drawing.Rectangle bounds)
    {
        try
        {
            var point = new POINT { X = bounds.Left + bounds.Width / 2, Y = bounds.Top + bounds.Height / 2 };
            IntPtr hMonitor = MonitorFromPoint(point, MONITOR_DEFAULTTONEAREST);
            if (hMonitor != IntPtr.Zero &&
                GetDpiForMonitor(hMonitor, MDT_EFFECTIVE_DPI, out uint dpiX, out uint dpiY) == 0)
            {
                return (dpiX / 96.0, dpiY / 96.0);
            }
        }
        catch
        {
            // shcore.dll 在极老系统不存在时回退 1.0，Win10/11 不会走到这里
        }
        return (1.0, 1.0);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    private const int MONITOR_DEFAULTTONEAREST = 0x00000002;
    private const int MDT_EFFECTIVE_DPI = 0;
    private const uint SWP_SHOWWINDOW = 0x0040;

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hMonitor, int dpiType, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
}
