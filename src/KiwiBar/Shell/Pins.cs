using System.IO;

namespace KiwiBar.Shell;

internal sealed record Pin(string Name, string ShortcutPath, string? TargetPath);

/// <summary>
/// Taskbar pins, read from the shortcut folder. This is the fallback in docs/design.md;
/// the registry read (which also knows the order and store apps) is still to do.
/// </summary>
internal static class Pins
{
    public static List<Pin> Read()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
        if (!Directory.Exists(folder)) return [];

        // Windows' own scripting object is the shortest way to ask a .lnk where it points
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        var pins = new List<Pin>();
        foreach (string file in Directory.EnumerateFiles(folder, "*.lnk"))
        {
            string target = shell.CreateShortcut(file).TargetPath;
            pins.Add(new Pin(Path.GetFileNameWithoutExtension(file), file,
                string.IsNullOrEmpty(target) ? null : target));
        }
        return pins;
    }
}
