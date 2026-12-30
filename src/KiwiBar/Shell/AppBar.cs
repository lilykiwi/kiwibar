using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using KiwiBar.Native;

namespace KiwiBar.Shell;

internal enum Edge { Top, Bottom }

/// <summary>
/// Makes a window an "app bar": Windows reserves a strip on a screen edge for it, so
/// maximised windows stop there. One per window, on the display it's given.
/// Also stops the window from ever stealing focus.
/// </summary>
internal sealed class AppBar
{
    private readonly Window _window;
    private readonly Display _display;
    private readonly Edge _edge;
    private readonly double _reservedDips;
    private readonly Action<IntPtr, Win32.RECT, double> _place;
    private IntPtr _hwnd;
    private uint _callbackMessage;
    private bool _registered;
    private bool _fullscreen;

    /// <summary>The launcher is open on our display, so show up even over a fullscreen app.</summary>
    public bool Summoned => _hwnd != IntPtr.Zero && Launcher.Monitor == Win32.MonitorFromWindow(_hwnd, 2);

    /// <param name="reservedDips">height of the strip, in WPF units</param>
    /// <param name="place">moves the window: (handle, reserved strip in pixels, dpi scale)</param>
    public AppBar(Window window, Display display, Edge edge, double reservedDips, Action<IntPtr, Win32.RECT, double> place)
    {
        _window = window;
        _display = display;
        _edge = edge;
        _reservedDips = reservedDips;
        _place = place;
        window.SourceInitialized += (_, _) => Register();
        window.Closed += (_, _) => Remove();
        // moving to a display with other scaling makes WPF resize itself, so place it again after
        window.DpiChanged += (_, _) => window.Dispatcher.BeginInvoke(Reposition);
    }

    private void Register()
    {
        _hwnd = new WindowInteropHelper(_window).Handle;

        // tool window: not in Alt+Tab. no-activate: clicking us leaves the focused app focused.
        long style = Win32.GetWindowLongPtr(_hwnd, Win32.GWL_EXSTYLE);
        Win32.SetWindowLongPtr(_hwnd, Win32.GWL_EXSTYLE,
            (IntPtr)(style | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE));
        HwndSource.FromHwnd(_hwnd)!.AddHook(Hook);
        Launcher.Watch();
        Launcher.Changed += UpdateTopmost;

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

        int height = (int)Math.Round(_reservedDips * _display.Scale);
        var data = NewData();
        data.uEdge = _edge == Edge.Top ? Win32.ABE_TOP : Win32.ABE_BOTTOM;
        data.rc = _display.Bounds;

        if (_registered)
        {
            // QUERYPOS shrinks the rect around other bars (e.g. the normal taskbar)
            Win32.SHAppBarMessage(Win32.ABM_QUERYPOS, ref data);
        }

        if (_edge == Edge.Top) data.rc.Bottom = data.rc.Top + height;
        else data.rc.Top = data.rc.Bottom - height;

        if (_registered) Win32.SHAppBarMessage(Win32.ABM_SETPOS, ref data);
        _place(_hwnd, data.rc, _display.Scale);
    }

    // get out of the way of games and video, unless the launcher is asking for us
    private void UpdateTopmost()
    {
        bool topmost = !_fullscreen || Summoned;
        _window.Topmost = topmost;
        // losing topmost still leaves us above ordinary windows, the fullscreen one included
        if (!topmost)
            Win32.SetWindowPos(_hwnd, 1 /* bottom */, 0, 0, 0, 0,
                Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE);
    }

    private void Remove()
    {
        Launcher.Changed -= UpdateTopmost;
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
        {
            _fullscreen = lParam != IntPtr.Zero;
            UpdateTopmost();
        }

        return IntPtr.Zero;
    }
}
