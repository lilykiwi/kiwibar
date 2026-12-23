using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using KiwiBar.Native;

namespace KiwiBar.Shell;

internal enum Edge { Top, Bottom }

/// <summary>
/// Makes a window an "app bar": Windows reserves a strip on a screen edge for it, so
/// maximised windows stop there. Primary monitor only for now.
/// Also stops the window from ever stealing focus.
/// </summary>
internal sealed class AppBar
{
    private readonly Window _window;
    private readonly Edge _edge;
    private readonly double _reservedDips;
    private readonly Action<IntPtr, Win32.RECT, double> _place;
    private IntPtr _hwnd;
    private uint _callbackMessage;
    private bool _registered;

    /// <param name="reservedDips">height of the strip, in WPF units</param>
    /// <param name="place">moves the window: (handle, reserved strip in pixels, dpi scale)</param>
    public AppBar(Window window, Edge edge, double reservedDips, Action<IntPtr, Win32.RECT, double> place)
    {
        _window = window;
        _edge = edge;
        _reservedDips = reservedDips;
        _place = place;
        window.SourceInitialized += (_, _) => Register();
        window.Closed += (_, _) => Remove();
    }

    private double Scale => Win32.GetDpiForWindow(_hwnd) / 96.0;

    private void Register()
    {
        _hwnd = new WindowInteropHelper(_window).Handle;

        // tool window: not in Alt+Tab. no-activate: clicking us leaves the focused app focused.
        long style = Win32.GetWindowLongPtr(_hwnd, Win32.GWL_EXSTYLE);
        Win32.SetWindowLongPtr(_hwnd, Win32.GWL_EXSTYLE,
            (IntPtr)(style | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE));
        HwndSource.FromHwnd(_hwnd)!.AddHook(Hook);

        _callbackMessage = Win32.RegisterWindowMessage("KiwiBar.AppBar");
        var data = NewData();
        data.uCallbackMessage = _callbackMessage;
        _registered = Win32.SHAppBarMessage(Win32.ABM_NEW, ref data) != IntPtr.Zero;
        Reposition();
    }

    /// <summary>Ask Windows for our strip again and move the window into it.</summary>
    public void Reposition()
    {
        if (_hwnd == IntPtr.Zero) return;

        int height = (int)Math.Round(_reservedDips * Scale);
        var data = NewData();
        data.uEdge = _edge == Edge.Top ? Win32.ABE_TOP : Win32.ABE_BOTTOM;
        data.rc = new Win32.RECT
        {
            Left = 0,
            Top = 0,
            Right = Win32.GetSystemMetrics(Win32.SM_CXSCREEN),
            Bottom = Win32.GetSystemMetrics(Win32.SM_CYSCREEN),
        };

        if (_registered)
        {
            // QUERYPOS shrinks the rect around other bars (e.g. the normal taskbar)
            Win32.SHAppBarMessage(Win32.ABM_QUERYPOS, ref data);
        }

        if (_edge == Edge.Top) data.rc.Bottom = data.rc.Top + height;
        else data.rc.Top = data.rc.Bottom - height;

        if (_registered) Win32.SHAppBarMessage(Win32.ABM_SETPOS, ref data);
        _place(_hwnd, data.rc, Scale);
    }

    private void Remove()
    {
        if (!_registered) return;
        var data = NewData();
        Win32.SHAppBarMessage(Win32.ABM_REMOVE, ref data);
        _registered = false;
    }

    private Win32.APPBARDATA NewData() => new()
    {
        cbSize = Marshal.SizeOf<Win32.APPBARDATA>(),
        hWnd = _hwnd,
    };

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32.WM_MOUSEACTIVATE)
        {
            handled = true;
            return Win32.MA_NOACTIVATE;
        }

        if (msg == _callbackMessage && wParam == Win32.ABN_POSCHANGED)
            _window.Dispatcher.BeginInvoke(Reposition);
        else if (msg == _callbackMessage && wParam == Win32.ABN_FULLSCREENAPP)
            _window.Topmost = lParam == IntPtr.Zero; // get out of the way of games and video

        return IntPtr.Zero;
    }
}
