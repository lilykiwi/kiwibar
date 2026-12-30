using System.Diagnostics;
using KiwiBar.Native;

namespace KiwiBar.Shell;

/// <summary>
/// Notices when Flow Launcher takes the focus. Windows brings the taskbar over a fullscreen app
/// for its own Start menu only, so for other launchers we have to do it ourselves.
/// </summary>
internal static class Launcher
{
    private const string ProcessName = "Flow.Launcher";

    // kept in a field: Windows holds on to it, so the garbage collector mustn't take it
    private static readonly Win32.WinEventProc Callback = (_, _, hwnd, _, _, _, _) => Update(hwnd);
    private static bool _hooked;

    /// <summary>The display the launcher is on while it has the focus, otherwise zero.</summary>
    public static IntPtr Monitor { get; private set; }

    public static event Action? Changed;

    /// <summary>Call from the UI thread: the events arrive on the thread that asked.</summary>
    public static void Watch()
    {
        if (_hooked) return;
        _hooked = Win32.SetWinEventHook(Win32.EVENT_SYSTEM_FOREGROUND, Win32.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero, Callback, 0, 0, 0 /* out of context */) != IntPtr.Zero;
    }

    private static void Update(IntPtr foreground)
    {
        var monitor = IsLauncher(foreground) ? Win32.MonitorFromWindow(foreground, 2 /* nearest */) : IntPtr.Zero;
        if (monitor == Monitor) return;
        Monitor = monitor;
        Changed?.Invoke();
    }

    private static bool IsLauncher(IntPtr hwnd)
    {
        Win32.GetWindowThreadProcessId(hwnd, out uint processId);
        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName.Equals(ProcessName, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return false; // already gone
        }
    }
}
