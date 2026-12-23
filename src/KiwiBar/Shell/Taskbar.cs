using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using KiwiBar.Native;

namespace KiwiBar.Shell;

/// <summary>
/// Hides and restores the Windows taskbar, without injecting anything into explorer.
/// Two steps: auto-hide makes Windows give the space back, then we hide the windows so
/// the taskbar can't slide up under the mouse.
/// </summary>
internal static class Taskbar
{
    // exists only while the taskbar is changed. it holds the user's original ABM state.
    private static readonly string SaveFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KiwiBar", "taskbar-state.txt");

    /// <summary>Write down how the taskbar is now. Call before <see cref="Hide"/>.</summary>
    public static void Save()
    {
        // a leftover save is the real original: never overwrite it with our own changes
        if (File.Exists(SaveFile)) return;

        var data = NewData(IntPtr.Zero);
        Directory.CreateDirectory(Path.GetDirectoryName(SaveFile)!);
        File.WriteAllText(SaveFile, ((int)Win32.SHAppBarMessage(Win32.ABM_GETSTATE, ref data)).ToString());
    }

    /// <summary>Safe to repeat: explorer likes to bring the taskbar back (Start menu, restarts).</summary>
    public static void Hide()
    {
        var data = NewData(IntPtr.Zero);
        int state = (int)Win32.SHAppBarMessage(Win32.ABM_GETSTATE, ref data);
        if ((state & Win32.ABS_AUTOHIDE) == 0) SetState(state | Win32.ABS_AUTOHIDE);

        foreach (var window in Windows())
            if (Win32.IsWindowVisible(window)) Win32.ShowWindow(window, Win32.SW_HIDE);
    }

    /// <summary>Put it back how it was. Does nothing if we never changed it.</summary>
    public static void Restore()
    {
        if (!File.Exists(SaveFile)) return;

        foreach (var window in Windows()) Win32.ShowWindow(window, Win32.SW_SHOWNOACTIVATE);
        // if the file is damaged, 0 = always visible, the safe choice
        SetState(int.TryParse(File.ReadAllText(SaveFile), out int state) ? state : 0);

        // explorer not running? keep the save so the next start can try again
        if (Windows().Count > 0) File.Delete(SaveFile);
    }

    private static void SetState(int state)
    {
        var data = NewData(Windows().FirstOrDefault());
        data.lParam = state;
        Win32.SHAppBarMessage(Win32.ABM_SETSTATE, ref data);
    }

    /// <summary>The main taskbar, then the ones on other displays.</summary>
    private static List<IntPtr> Windows()
    {
        var windows = new List<IntPtr>();
        Win32.EnumWindows((hwnd, _) =>
        {
            var name = new StringBuilder(64);
            Win32.GetClassName(hwnd, name, name.Capacity);
            if (name.ToString() == "Shell_TrayWnd") windows.Insert(0, hwnd);
            else if (name.ToString() == "Shell_SecondaryTrayWnd") windows.Add(hwnd);
            return true;
        }, IntPtr.Zero);
        return windows;
    }

    private static Win32.APPBARDATA NewData(IntPtr hwnd) => new()
    {
        cbSize = Marshal.SizeOf<Win32.APPBARDATA>(),
        hWnd = hwnd,
    };
}
