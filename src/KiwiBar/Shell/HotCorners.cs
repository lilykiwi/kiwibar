using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using KiwiBar.Native;

namespace KiwiBar.Shell;

/// <summary>
/// Click a corner of a display to do something. Each corner with an action gets its own tiny
/// see-through window, so the click doesn't also land on whatever is underneath.
/// </summary>
internal static class HotCorners
{
    private const int Size = 6; // pixels

    /// <summary>One set per display, living as long as its menu bar.</summary>
    public static void Watch(Window menuBar, Display display)
    {
        var screen = display.Bounds;
        var settings = Settings.Current;
        (Window Button, Func<CornerAction> Action)[] corners =
        [
            (MakeButton(screen.Left, screen.Top, () => settings.TopLeft), () => settings.TopLeft),
            (MakeButton(screen.Right - Size, screen.Top, () => settings.TopRight), () => settings.TopRight),
            (MakeButton(screen.Left, screen.Bottom - Size, () => settings.BottomLeft), () => settings.BottomLeft),
            (MakeButton(screen.Right - Size, screen.Bottom - Size, () => settings.BottomRight), () => settings.BottomRight),
        ];

        // picks up settings changes, and gets out of the way of fullscreen games and video
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        timer.Tick += (_, _) =>
        {
            foreach (var (button, action) in corners)
            {
                bool wanted = action() != CornerAction.None && menuBar.Topmost;
                if (wanted && !button.IsVisible) button.Show();
                else if (!wanted && button.IsVisible) button.Hide();
            }
        };
        timer.Start();

        menuBar.Closed += (_, _) =>
        {
            timer.Stop();
            foreach (var (button, _) in corners) button.Close();
        };
    }

    private static Window MakeButton(int x, int y, Func<CornerAction> action)
    {
        // alpha 1 looks invisible but still receives clicks (alpha 0 would not)
        var face = new Border { Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };
        var window = new Window
        {
            Title = "KiwiBar corner", Content = face, Width = 1, Height = 1,
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = true,
            Background = Brushes.Transparent, ShowInTaskbar = false, ShowActivated = false, Topmost = true,
        };
        window.SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            long style = Win32.GetWindowLongPtr(hwnd, Win32.GWL_EXSTYLE);
            Win32.SetWindowLongPtr(hwnd, Win32.GWL_EXSTYLE,
                (IntPtr)(style | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE));
        };
        // placed in real pixels, after WPF has done its own sizing
        window.IsVisibleChanged += (_, _) => window.Dispatcher.BeginInvoke(() =>
            Win32.SetWindowPos(new WindowInteropHelper(window).Handle, -1 /* topmost */, x, y, Size, Size, Win32.SWP_NOACTIVATE));
        face.MouseEnter += (_, _) => face.SetResourceReference(Border.BackgroundProperty, "Pill"); // "you can click here"
        face.MouseLeave += (_, _) => face.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        face.MouseLeftButtonUp += (_, _) => Run(action());
        return window;
    }

    private static void Run(CornerAction action)
    {
        const byte Win = 0x5B, Tab = 0x09;
        switch (action)
        {
            case CornerAction.TaskView: Press(Win, Tab); break;
            case CornerAction.ShowDesktop: Press(Win, (byte)'D'); break;
            case CornerAction.StartMenu: Press(Win); break;
            case CornerAction.Notifications: Press(Win, (byte)'N'); break;
            case CornerAction.QuickSettings: Press(Win, (byte)'A'); break;
            case CornerAction.Lock: Win32.LockWorkStation(); break;
        }
    }

    /// <summary>Press a shortcut as if typed: keys down in order, up in reverse.</summary>
    private static void Press(params byte[] keys)
    {
        foreach (var key in keys) Win32.keybd_event(key, 0, 0, IntPtr.Zero);
        foreach (var key in keys.Reverse()) Win32.keybd_event(key, 0, 2 /* key up */, IntPtr.Zero);
    }
}
