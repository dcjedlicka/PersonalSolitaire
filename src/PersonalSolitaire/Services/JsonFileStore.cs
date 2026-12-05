using System.IO;
using System.Text.Json;

namespace PersonalSolitaire.Services;

/// <summary>
/// Loads and saves one object as a JSON file. A missing or unreadable file gives a fresh default
/// object, so a corrupt file never stops the app from starting.
/// </summary>
public sealed class JsonFileStore<T>(string path) where T : new()
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public string Path { get; } = path;

    public T Load()
    {
        try
        {
            if (File.Exists(Path))
            {
                return JsonSerializer.Deserialize<T>(File.ReadAllText(Path), Options) ?? new T();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Fall through to defaults.
        }

        return new T();
    }

    /// <summary>Writes to a temporary file first, then swaps it in, so a crash mid-write cannot leave half a file.</summary>
    public void Save(T value)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            string temp = Path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(value, Options));
            File.Move(temp, Path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Saving settings or statistics is best effort; never crash the game over it.
        }
    }
}

/// <summary>Where the app keeps its files: %AppData%\PersonalSolitaire.</summary>
public static class AppPaths
{
    public static string DataFolder { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PersonalSolitaire");

    public static string File(string name) => System.IO.Path.Combine(DataFolder, name);
}
