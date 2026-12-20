using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Sidg.Breeze.Wpf.Interop;

/// <summary>
/// Clean Win32 / DWM interop layer:
/// - Exact WM_GETMINMAXINFO work-area bounds (multi-monitor + auto-hide taskbar safe).
/// - Windows 11 rounded corners (sharp while maximized) and subtle frame border color.
/// - Windows 10/11 immersive dark mode attribute.
/// </summary>
public static class NativeWindowHelper
{
    private const int WmGetMinMaxInfo = 0x0024;
    private const uint MonitorDefaultToNearest = 0x00000002;
    private const uint AbmGetState = 0x00000004;
    private const int AbsAutohide = 0x0000001;

    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;

    private const int DwmwcpDoNotRound = 1;
    private const int DwmwcpRound = 2;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr handle, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    [DllImport("shell32.dll")]
    private static extern uint SHAppBarMessage(uint dwMessage, ref AppBarData pData);

    [StructLayout(LayoutKind.Sequential)]
    private struct PointNative { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct RectNative { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int CbSize;
        public RectNative RcMonitor;
        public RectNative RcWork;
        public uint DwFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public PointNative PtReserved;
        public PointNative PtMaxSize;
        public PointNative PtMaxPosition;
        public PointNative PtMinTrackSize;
        public PointNative PtMaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public int CbSize;
        public IntPtr Hwnd;
        public uint UCallbackMessage;
        public uint UEdge;
        public RectNative Rc;
        public IntPtr LParam;
    }

    public static bool IsWindows11OrGreater => Environment.OSVersion.Version.Build >= 22000;
    public static int WindowsBuild => Environment.OSVersion.Version.Build;

    public static void AttachMaximizeFix(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        var source = HwndSource.FromHwnd(hwnd);
        source?.AddHook((IntPtr h, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
        {
            if (msg == WmGetMinMaxInfo)
            {
                AdjustMaximizedBounds(h, lParam);
                handled = true;
            }
            return IntPtr.Zero;
        });
    }

    public static void ApplyDwmAttributes(
        Window window,
        bool isDark,
        bool roundedCorners,
        Color? borderColor = null)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        try
        {
            int dark = isDark ? 1 : 0;
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));

            if (IsWindows11OrGreater)
            {
                int corner = roundedCorners ? DwmwcpRound : DwmwcpDoNotRound;
                _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref corner, sizeof(int));

                int colorRef = borderColor.HasValue
                    ? (borderColor.Value.B << 16) | (borderColor.Value.G << 8) | borderColor.Value.R
                    : unchecked((int)0xFFFFFFFE);
                _ = DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref colorRef, sizeof(int));
            }
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    public static Rect GetWorkAreaForWindow(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return SystemParameters.WorkArea;

        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        if (monitor == IntPtr.Zero) return SystemParameters.WorkArea;

        var info = new MonitorInfo { CbSize = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(monitor, ref info)) return SystemParameters.WorkArea;

        return new Rect(
            info.RcWork.Left,
            info.RcWork.Top,
            info.RcWork.Right - info.RcWork.Left,
            info.RcWork.Bottom - info.RcWork.Top);
    }

    private static void AdjustMaximizedBounds(IntPtr hwnd, IntPtr lParam)
    {
        var mmi = Marshal.PtrToStructure<MinMaxInfo>(lParam);
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);

        if (monitor != IntPtr.Zero)
        {
            var info = new MonitorInfo { CbSize = Marshal.SizeOf<MonitorInfo>() };
            if (GetMonitorInfo(monitor, ref info))
            {
                var work = info.RcWork;
                var full = info.RcMonitor;

                mmi.PtMaxPosition.X = Math.Abs(work.Left - full.Left);
                mmi.PtMaxPosition.Y = Math.Abs(work.Top - full.Top);
                mmi.PtMaxSize.X = Math.Abs(work.Right - work.Left);
                mmi.PtMaxSize.Y = Math.Abs(work.Bottom - work.Top);

                if (IsTaskbarAutoHideEnabled() && mmi.PtMaxSize.Y == Math.Abs(full.Bottom - full.Top))
                    mmi.PtMaxSize.Y -= 1;

                mmi.PtMaxTrackSize.X = mmi.PtMaxSize.X;
                mmi.PtMaxTrackSize.Y = mmi.PtMaxSize.Y;
            }
        }

        Marshal.StructureToPtr(mmi, lParam, true);
    }

    private static bool IsTaskbarAutoHideEnabled()
    {
        var data = new AppBarData { CbSize = Marshal.SizeOf<AppBarData>() };
        return (SHAppBarMessage(AbmGetState, ref data) & AbsAutohide) != 0;
    }
}
