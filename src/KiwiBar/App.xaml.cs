using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using KiwiBar.Native;
using KiwiBar.Shell;

namespace KiwiBar;

public partial class App : Application
{
    private const int PanicHotkeyId = 1;
    private Mutex? _singleInstance;
    private HwndSource? _hotkeyWindow;
    private bool _ownsTaskbar; // true only in the one instance that hid it
    private Process? _watchdog;
    private EventWaitHandle? _heartbeat;
    // on the UI thread on purpose: if the UI hangs, the beats stop
    private readonly DispatcherTimer _beat = new() { Interval = TimeSpan.FromMilliseconds(500) };
    // plugging in a screen fires several messages in a row, so wait for them to settle
    private readonly DispatcherTimer _displaysChanged = new() { Interval = TimeSpan.FromSeconds(1) };

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args is [Watchdog.Argument, var barId])
        {
            Watchdog.Run(int.Parse(barId));
            Shutdown();
            return;
        }

        _singleInstance = new Mutex(true, "KiwiBar.SingleInstance", out bool first);
        if (!first)
        {
            Shutdown();
            return;
        }

        // any crash still has to give the screen space and the taskbar back
        DispatcherUnhandledException += (_, _) => CleanUp();
        SessionEnding += (_, _) => CleanUp();

        // panic hotkey: Ctrl+Alt+Shift+K quits, whatever the bars are doing
        _hotkeyWindow = new HwndSource(new HwndSourceParameters("KiwiBarHotkey") { Width = 0, Height = 0, WindowStyle = 0 });
        _hotkeyWindow.AddHook(HotkeyHook);
        Win32.RegisterHotKey(_hotkeyWindow.Handle, PanicHotkeyId,
            Win32.MOD_CONTROL | Win32.MOD_ALT | Win32.MOD_SHIFT | Win32.MOD_NOREPEAT, 'K');

        _displaysChanged.Tick += (_, _) =>
        {
            _displaysChanged.Stop();
            CloseBars();
            OpenBars();
        };
        ApplyLook();
        HideTaskbar(); // before the bars, so they get the screen edges
        OpenBars();
    }

    /// <summary>Only with a watchdog running and the old state saved. Otherwise leave it be.</summary>
    private void HideTaskbar()
    {
        Taskbar.Restore(); // leftover from a run that never got to clean up
        if (Watchdog.Start() is not { } watchdog) return;
        (_watchdog, _heartbeat) = watchdog;

        _ownsTaskbar = true;
        Taskbar.Save();
        Taskbar.Hide();

        _beat.Tick += (_, _) =>
        {
            if (_watchdog.HasExited) { Quit(); return; } // no safety net, so give the taskbar back
            _heartbeat.Set();
            Taskbar.Hide();
        };
        _beat.Start();
    }

    private void CleanUp()
    {
        _beat.Stop();
        CloseBars();
        if (_ownsTaskbar) Taskbar.Restore();
    }

    /// <summary>A menu bar and a dock on every display.</summary>
    private static void OpenBars()
    {
        foreach (var display in Display.All())
        {
            new MenuBarWindow(display).Show();
            new DockWindow(display).Show();
        }
    }

    /// <summary>Remake the bars after a setting changed, so sizes and colours all follow.</summary>
    public void ReloadBars()
    {
        ApplyLook();
        foreach (var bar in Windows.Cast<Window>().Where(w => w is MenuBarWindow or DockWindow).ToList())
            bar.Close();
        OpenBars();
    }

    private void ApplyLook() => Resources.MergedDictionaries[0] =
        new ResourceDictionary { Source = new Uri($"Themes/{Settings.Current.Look}.xaml", UriKind.Relative) };

    public void Quit()
    {
        _displaysChanged.Stop();
        CleanUp();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        CleanUp();
        _hotkeyWindow?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    private void CloseBars()
    {
        foreach (Window window in Windows.Cast<Window>().ToList())
            window.Close();
    }

    private IntPtr HotkeyHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32.WM_HOTKEY && wParam == PanicHotkeyId)
        {
            handled = true;
            Quit();
        }
        if (msg == Win32.WM_DISPLAYCHANGE)
        {
            _displaysChanged.Stop();
            _displaysChanged.Start();
        }
        return IntPtr.Zero;
    }
}
