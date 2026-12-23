using KiwiBar.Native;

namespace KiwiBar.Shell;

/// <summary>One screen: where it sits on the desktop (in real pixels) and its scaling.</summary>
internal sealed record Display(Win32.RECT Bounds, double Scale)
{
    public static List<Display> All()
    {
        var displays = new List<Display>();
        Win32.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero,
            (IntPtr monitor, IntPtr _, ref Win32.RECT bounds, IntPtr _) =>
            {
                // 0 = "effective" DPI, the one that follows the scaling setting
                double scale = Win32.GetDpiForMonitor(monitor, 0, out uint dpi, out _) == 0 ? dpi / 96.0 : 1;
                displays.Add(new Display(bounds, scale));
                return true;
            }, IntPtr.Zero);
        return displays;
    }
}
