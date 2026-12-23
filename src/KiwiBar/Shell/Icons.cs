using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using KiwiBar.Native;

namespace KiwiBar.Shell;

internal static class Icons
{
    private const int IconOnly = 0x4;
    private static readonly Dictionary<string, ImageSource?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static ImageSource? For(string path)
    {
        if (Cache.TryGetValue(path, out var cached)) return cached;
        return Cache[path] = Load(path);
    }

    private static ImageSource? Load(string path)
    {
        try
        {
            Guid iid = typeof(IShellItemImageFactory).GUID;
            Win32.SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out var item);
            if (item.GetImage(new Win32.SIZE { Width = 128, Height = 128 }, IconOnly, out IntPtr bitmap) != 0)
                return null;
            try
            {
                var source = Imaging.CreateBitmapSourceFromHBitmap(
                    bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return source;
            }
            finally
            {
                Win32.DeleteObject(bitmap);
            }
        }
        catch (Exception ex) when (ex is COMException or System.IO.IOException or ArgumentException)
        {
            return null; // the dock shows a letter instead
        }
    }
}
