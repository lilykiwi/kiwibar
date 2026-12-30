using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using KiwiBar.Native;
using KiwiBar.Shell;

namespace KiwiBar;

/// <summary>
/// Pinned apps first, then whatever else is running. Icons swell under the mouse.
/// Either always visible, or hidden until the mouse touches the bottom edge of its display.
/// </summary>
public partial class DockWindow : Window
{
    private const double MaxZoom = 1.6;
    private const double ZoomReach = 110; // how far from the mouse an icon still reacts
    private const double KeepOpenHeight = 96; // leaving this much above the edge hides the dock
    private const double DotWidth = 4;

    private sealed record DockApp(string Key, string Name, string IconPath, string LaunchPath, List<AppWindow> Windows);

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    // a hidden window gets no mouse events, so watch the cursor ourselves
    private readonly DispatcherTimer _mouseWatch = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private DateTime _lastInside;
    private bool _revealed, _menuOpen;
    private List<Pin> _pins = Pins.Read();
    private string _shown = "";
    private Win32.RECT _strip;
    private IntPtr _hwnd;
    private readonly AppBar _appBar;
    private IntPtr _lastForeground;
    private int _ticks;

    internal DockWindow(Display display)
    {
        InitializeComponent();

        // a hiding dock reserves nothing. a visible one reserves the plate and the gap under it.
        bool hides = Settings.Current.HideDock;
        double reserve = hides ? 0 : (double)FindResource("PlateHeight") + ((Thickness)FindResource("PlateMargin")).Bottom;
        _appBar = new AppBar(this, display, Edge.Bottom, reserve, (hwnd, strip, _) =>
        {
            (_hwnd, _strip) = (hwnd, strip);
            Centre();
        });
        SizeChanged += (_, _) => Centre();
        MouseMove += (_, e) => Magnify(e.GetPosition(Items).X);
        MouseLeave += (_, _) => Magnify(null);

        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
        _mouseWatch.Tick += (_, _) => WatchMouse();
        if (hides) _mouseWatch.Start();
        else Slide.Y = 0;
        Closed += (_, _) => { _timer.Stop(); _mouseWatch.Stop(); };
        Refresh();
    }

    /// <summary>Bottom-centre of our reserved strip.</summary>
    private void Centre()
    {
        if (_hwnd == IntPtr.Zero) return;
        double scale = Win32.GetDpiForWindow(_hwnd) / 96.0;
        int width = (int)Math.Ceiling(ActualWidth * scale);
        int height = (int)Math.Ceiling(ActualHeight * scale);
        int x = _strip.Left + (_strip.Right - _strip.Left - width) / 2;
        Win32.SetWindowPos(_hwnd, IntPtr.Zero, x, _strip.Bottom - height, 0, 0,
            Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE | 0x4 /* keep z-order */);
    }

    /// <summary>Show on touching the edge or opening the launcher, hide a moment after.</summary>
    private void WatchMouse()
    {
        if (_hwnd == IntPtr.Zero) return;
        Win32.GetCursorPos(out var mouse);
        double scale = Win32.GetDpiForWindow(_hwnd) / 96.0;
        int above = _strip.Bottom - mouse.Y; // pixels above the edge; negative = on a screen below

        bool below = mouse.X >= _strip.Left && mouse.X < _strip.Right && above >= 0; // anywhere along the edge
        bool inside = below && above <= (_revealed ? KeepOpenHeight * scale : 2);

        bool summoned = _appBar.Summoned;
        if (inside || summoned || _menuOpen) _lastInside = DateTime.UtcNow;
        if ((inside || summoned) && !_revealed) SlideTo(true);
        else if (_revealed && DateTime.UtcNow - _lastInside > TimeSpan.FromMilliseconds(400)) SlideTo(false);
    }

    private void SlideTo(bool revealed)
    {
        _revealed = revealed;
        if (!revealed) Magnify(null);
        Slide.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(revealed ? 0 : ActualHeight, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            });
    }

    private void Refresh()
    {
        // remember who had focus before a click on us, for click-to-minimize
        IntPtr foreground = Win32.GetForegroundWindow();
        Win32.GetWindowThreadProcessId(foreground, out uint processId);
        if (processId != Environment.ProcessId) _lastForeground = foreground;

        if (++_ticks % 40 == 0) _pins = Pins.Read(); // every 10s is plenty

        var apps = BuildApps();

        // only rebuild the buttons when something visible changed, or hovering would flicker
        string signature = string.Join("|", apps.Select(a => $"{a.Key}:{a.Windows.Count}"));
        if (signature != _shown)
        {
            _shown = signature;
            Items.Children.Clear();
            foreach (var app in apps) Items.Children.Add(MakeButton(app));
        }

        // focus changes don't rebuild anything, they only restyle the indicator.
        // only the dock on the focused window's display gets the pill, so there's just one.
        bool here = Win32.MonitorFromWindow(_lastForeground, 2) == Win32.MonitorFromWindow(_hwnd, 2);
        for (int i = 0; i < apps.Count; i++)
        {
            var panel = (StackPanel)Items.Children[i];
            bool focused = here && apps[i].Windows.Any(w => w.Handle == _lastForeground);
            var indicator = (Border)panel.Children[1];
            indicator.Width = focused ? (double)FindResource("PillWidth") : DotWidth;
            indicator.SetResourceReference(Border.BackgroundProperty, focused ? "Pill" : "Dot");
            var tile = (Border)panel.Children[0];
            if (focused) tile.SetResourceReference(Border.BackgroundProperty, "FocusTile");
            else tile.Background = Brushes.Transparent;
        }
    }

    private List<DockApp> BuildApps()
    {
        var running = WindowList.Get()
            .GroupBy(w => w.ExePath, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var apps = new List<DockApp>();
        foreach (var pin in _pins)
        {
            List<AppWindow> windows = [];
            if (pin.TargetPath is not null && running.Remove(pin.TargetPath, out var found)) windows = found;
            string icon = File.Exists(pin.TargetPath) ? pin.TargetPath! : pin.ShortcutPath;
            apps.Add(new DockApp(pin.ShortcutPath, pin.Name, icon, pin.ShortcutPath, windows));
        }

        foreach (var (path, windows) in running.OrderBy(r => r.Value[0].AppName))
            apps.Add(new DockApp(path, windows[0].AppName, path, path, windows));

        return apps;
    }

    private FrameworkElement MakeButton(DockApp app)
    {
        string key = app.Key;

        ImageSource? source = Icons.For(app.IconPath);
        FrameworkElement icon = source is null
            ? new TextBlock { Text = app.Name[..1], FontSize = 28, Foreground = Brushes.White, TextAlignment = TextAlignment.Center }
            : new Image { Source = source };
        icon.Width = icon.Height = (double)FindResource("IconSize");
        icon.RenderTransformOrigin = new Point(0.5, 1); // grow upwards, like the mac
        icon.RenderTransform = new ScaleTransform(1, 1);

        var indicator = new Border
        {
            Style = (Style)FindResource("DockIndicator"),
            Visibility = app.Windows.Count > 0 ? Visibility.Visible : Visibility.Hidden,
        };

        var panel = new StackPanel { Background = Brushes.Transparent, ToolTip = app.Name, Tag = key };
        panel.Children.Add(new Border { Child = icon, Padding = new Thickness(4, 0, 4, 0), CornerRadius = new CornerRadius(10) });
        panel.Children.Add(indicator);
        panel.MouseLeftButtonUp += (_, _) => OnClick(key);
        panel.MouseRightButtonUp += (_, _) => OnRightClick(key);
        return panel;
    }

    /// <summary>Look the app up fresh at click time: its windows may have changed.</summary>
    private DockApp? Find(string key) => BuildApps().FirstOrDefault(a => a.Key == key);

    private void OnClick(string key)
    {
        if (Find(key) is not { } app) return;

        if (app.Windows.Count == 0) Launch(app.LaunchPath);
        else if (app.Windows.FirstOrDefault(w => w.Handle == _lastForeground) is { } focused && !Win32.IsIconic(focused.Handle))
            focused.Minimize();
        else app.Windows[0].BringToFront(); // EnumWindows order is top-most first
    }

    private void OnRightClick(string key)
    {
        if (Find(key) is not { } app) return;

        var menu = new NativeMenu();
        foreach (var window in app.Windows)
            menu.Add(window.Title.Length > 60 ? window.Title[..59] + "…" : window.Title, window.BringToFront);
        if (app.Windows.Count > 0) menu.Separator();
        menu.Add(app.Windows.Count > 0 ? "Open new window" : "Open", () => Launch(app.LaunchPath));
        if (app.Windows.Count > 0)
            menu.Add(app.Windows.Count > 1 ? "Close all windows" : "Close window", () => app.Windows.ForEach(w => w.Close()));

        Win32.GetCursorPos(out var cursor);
        _menuOpen = true; // keep the dock up while its menu is
        menu.Show(this, cursor.X, cursor.Y, opensUpwards: true);
        _menuOpen = false;
    }

    private static void Launch(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            MessageBox.Show($"Couldn't open {path}\n\n{ex.Message}", "KiwiBar");
        }
    }

    private void Magnify(double? mouseX)
    {
        foreach (StackPanel panel in Items.Children)
        {
            var icon = (FrameworkElement)((Border)panel.Children[0]).Child;
            var scale = (ScaleTransform)icon.RenderTransform;
            double zoom = 1;
            if (mouseX is double x)
            {
                double centre = panel.TranslatePoint(new Point(panel.ActualWidth / 2, 0), Items).X;
                double closeness = Math.Max(0, 1 - Math.Abs(x - centre) / ZoomReach);
                zoom = 1 + (MaxZoom - 1) * closeness * closeness;
            }
            scale.ScaleX = scale.ScaleY = zoom;
        }
    }
}
