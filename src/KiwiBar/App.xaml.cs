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
    // plugging in a screen fires several messages in a row, so wait for them to settle
    private readonly DispatcherTimer _displaysChanged = new() { Interval = TimeSpan.FromSeconds(1) };

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new Mutex(true, "KiwiBar.SingleInstance", out bool first);
        if (!first)
        {
            Shutdown();
            return;
        }

        // any crash still has to give the screen space back
        DispatcherUnhandledException += (_, _) => CloseBars();
        SessionEnding += (_, _) => CloseBars();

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
        OpenBars();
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

    public void Quit()
    {
        _displaysChanged.Stop();
        CloseBars();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        CloseBars();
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
