using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using KiwiBar.Native;
using KiwiBar.Shell;

namespace KiwiBar;

/// <summary>
/// The strip along the top. Windows offers no way to borrow another app's File/Edit menus,
/// so the app name gets window actions instead.
/// </summary>
public partial class MenuBarWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private AppWindow? _active;

    internal MenuBarWindow(Display display)
    {
        InitializeComponent();
        AppName.Text = "Desktop";
        _ = new AppBar(this, display, Edge.Top, Height, (hwnd, strip, _) =>
            Win32.MoveWindow(hwnd, strip.Left, strip.Top, strip.Right - strip.Left, strip.Bottom - strip.Top, true));

        HotCorners.Watch(this, display);
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
        Closed += (_, _) => _timer.Stop();
        Refresh();
    }

    private void Refresh()
    {
        Clock.Text = DateTime.Now.ToString("ddd d MMM  ") + DateTime.Now.ToShortTimeString();

        // our own windows never count, so opening a menu doesn't change the app name
        IntPtr foreground = Win32.GetForegroundWindow();
        Win32.GetWindowThreadProcessId(foreground, out uint processId);
        if (processId == Environment.ProcessId) return;

        var window = WindowList.Describe(foreground);
        if (window?.Handle != _active?.Handle || window?.Title != _active?.Title)
        {
            _active = window;
            AppName.Text = window?.AppName ?? "Desktop";
        }
    }

    private void OnKiwiClick(object sender, MouseButtonEventArgs e) => ShowUnder(KiwiItem, new NativeMenu()
        .Add("KiwiBar settings…", SettingsWindow.Open)
        .Add("Windows settings", () => Open("ms-settings:"))
        .Add("Task Manager", () => Open("taskmgr.exe"))
        .Separator()
        .Add("Lock", () => Win32.LockWorkStation())
        .Add("Sleep", () => Win32.SetSuspendState(false, false, false))
        .Add("Restart…", () => Confirm("Restart this PC?", "/r"))
        .Add("Shut down…", () => Confirm("Shut down this PC?", "/s"))
        .Separator()
        .Add("Quit KiwiBar\tCtrl+Alt+Shift+K", () => ((App)Application.Current).Quit()));

    private void OnAppClick(object sender, MouseButtonEventArgs e)
    {
        var active = _active;
        ShowUnder(AppItem, new NativeMenu()
            .Add("Minimize", active is null ? null : active.Minimize)
            .Add("Maximize", active is null ? null : active.Maximize)
            .Separator()
            .Add("Close window", active is null ? null : active.Close));
    }

    private void OnWindowClick(object sender, MouseButtonEventArgs e)
    {
        var menu = new NativeMenu();
        var windows = WindowList.Get();
        if (windows.Count == 0) menu.Add("No open windows", null);
        foreach (var window in windows)
        {
            string title = window.Title.Length > 60 ? window.Title[..59] + "…" : window.Title;
            menu.Add(title, window.BringToFront, window.Handle == _active?.Handle);
        }
        ShowUnder(WindowItem, menu);
    }

    private void ShowUnder(FrameworkElement element, NativeMenu menu)
    {
        Point point = element.PointToScreen(new Point(0, element.ActualHeight));
        menu.Show(this, (int)point.X, (int)point.Y);
    }

    private static void Open(string target) => Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });

    private static void Confirm(string question, string shutdownFlag)
    {
        if (MessageBox.Show(question, "KiwiBar", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK)
            Process.Start("shutdown.exe", $"{shutdownFlag} /t 0");
    }
}
