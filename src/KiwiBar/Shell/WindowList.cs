using System.Diagnostics;
using System.IO;
using System.Text;
using KiwiBar.Native;

namespace KiwiBar.Shell;

internal sealed record AppWindow(IntPtr Handle, string Title, string ExePath)
{
    public string AppName
    {
        get
        {
            // store apps all live in one host process, so their title is the better name
            if (ExePath.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) return Title;
            try
            {
                string? description = FileVersionInfo.GetVersionInfo(ExePath).FileDescription;
                if (!string.IsNullOrWhiteSpace(description)) return description;
            }
            catch (FileNotFoundException) { }
            return Path.GetFileNameWithoutExtension(ExePath);
        }
    }

    public void BringToFront()
    {
        if (Win32.IsIconic(Handle)) Win32.ShowWindowAsync(Handle, Win32.SW_RESTORE);
        Win32.SetForegroundWindow(Handle);
    }

    public void Minimize() => Win32.ShowWindowAsync(Handle, Win32.SW_MINIMIZE);
    public void Maximize() => Win32.ShowWindowAsync(Handle, Win32.SW_MAXIMIZE);

    /// <summary>Same as pressing the X: the app can still ask to save.</summary>
    public void Close() => Win32.PostMessage(Handle, Win32.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
}

internal static class WindowList
{
    /// <summary>The windows a taskbar would show.</summary>
    public static List<AppWindow> Get()
    {
        var windows = new List<AppWindow>();
        Win32.EnumWindows((hwnd, _) =>
        {
            if (Describe(hwnd) is { } window) windows.Add(window);
            return true;
        }, IntPtr.Zero);
        return windows;
    }

    /// <summary>Null if the window doesn't belong on a taskbar.</summary>
    public static AppWindow? Describe(IntPtr hwnd)
    {
        if (!Win32.IsWindowVisible(hwnd)) return null;

        long style = Win32.GetWindowLongPtr(hwnd, Win32.GWL_EXSTYLE);
        bool forced = (style & Win32.WS_EX_APPWINDOW) != 0;
        if (!forced && (style & (Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE)) != 0) return null;
        if (!forced && Win32.GetWindow(hwnd, Win32.GW_OWNER) != IntPtr.Zero) return null;

        // "cloaked" = invisible despite saying visible (other virtual desktop, suspended store app)
        if (Win32.DwmGetWindowAttribute(hwnd, Win32.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
            return null;

        var title = new StringBuilder(256);
        Win32.GetWindowText(hwnd, title, title.Capacity);
        if (title.Length == 0) return null;

        var className = new StringBuilder(64);
        Win32.GetClassName(hwnd, className, className.Capacity);
        if (className.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd") return null;

        Win32.GetWindowThreadProcessId(hwnd, out uint processId);
        string? path = ExePathOf((int)processId);
        return path is null ? null : new AppWindow(hwnd, title.ToString(), path);
    }

    private static string? ExePathOf(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.MainModule?.FileName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null; // already exited, or runs as admin and won't tell us
        }
    }
}
