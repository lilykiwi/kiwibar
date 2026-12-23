using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KiwiBar.Shell;

internal enum Look { Glass, Graphite, Frost }

internal enum CornerAction { None, TaskView, ShowDesktop, StartMenu, Notifications, QuickSettings, Lock }

/// <summary>What you picked in the settings window, kept in %APPDATA%\KiwiBar\settings.json.</summary>
internal sealed class Settings
{
    public Look Look { get; set; } = Look.Graphite;
    public bool HideDock { get; set; } = true;
    public CornerAction TopLeft { get; set; }
    public CornerAction TopRight { get; set; }
    public CornerAction BottomLeft { get; set; }
    public CornerAction BottomRight { get; set; }

    private static readonly string Path = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KiwiBar", "settings.json");

    // names instead of numbers, so the file is readable and survives reordering the list
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public static Settings Current { get; } = Load();

    private static Settings Load()
    {
        try
        {
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(Path), Json) ?? new();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new(); // no file yet, or a damaged one: all corners off
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            File.WriteAllText(Path, JsonSerializer.Serialize(this, Json));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // still applies until quit
    }
}
