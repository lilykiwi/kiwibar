using System.Windows;
using System.Windows.Interop;
using KiwiBar.Native;

namespace KiwiBar.Shell;

/// <summary>A real Win32 popup menu (not a WPF lookalike).</summary>
internal sealed class NativeMenu
{
    private readonly List<(string? Text, Action? Action, bool Checked)> _items = [];

    public NativeMenu Add(string text, Action? action, bool isChecked = false)
    {
        _items.Add((text, action, isChecked));
        return this;
    }

    public NativeMenu Separator()
    {
        _items.Add((null, null, false));
        return this;
    }

    /// <summary>Shows the menu at a screen point (pixels) and runs whatever gets picked.</summary>
    public void Show(Window owner, int x, int y, bool opensUpwards = false)
    {
        IntPtr hwnd = new WindowInteropHelper(owner).Handle;
        IntPtr menu = Win32.CreatePopupMenu();
        for (int i = 0; i < _items.Count; i++)
        {
            var (text, action, isChecked) = _items[i];
            uint flags = text is null ? Win32.MF_SEPARATOR : Win32.MF_STRING;
            if (text is not null && action is null) flags |= Win32.MF_GRAYED;
            if (isChecked) flags |= Win32.MF_CHECKED;
            // ids start at 1 because 0 means "nothing picked"
            Win32.AppendMenu(menu, flags, (nuint)(i + 1), text?.Replace("&", "&&"));
        }

        // the menu only closes on an outside click if its owner is in the foreground
        IntPtr previous = Win32.GetForegroundWindow();
        Win32.SetForegroundWindow(hwnd);
        uint options = Win32.TPM_RETURNCMD | Win32.TPM_RIGHTBUTTON | (opensUpwards ? Win32.TPM_BOTTOMALIGN : 0);
        int picked = Win32.TrackPopupMenuEx(menu, options, x, y, hwnd, IntPtr.Zero);
        Win32.DestroyMenu(menu);
        Win32.SetForegroundWindow(previous);

        if (picked > 0) _items[picked - 1].Action?.Invoke();
    }
}
