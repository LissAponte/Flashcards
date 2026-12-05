using System.Text.Json;

namespace Flashcards.Web.Data;

/// <summary>
/// Saves and loads app data as JSON files in one folder.
/// Kept separate from FlashcardService so storage can be swapped later
/// (for example, for a database) without touching business logic.
/// </summary>
public class JsonDataStore
{
    private readonly string _directory;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        // Skip calculated, get-only values like AccuracyRate and TypeLabel.
        IgnoreReadOnlyProperties = true
    };

    public JsonDataStore(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    public bool Exists(string fileName) => File.Exists(PathFor(fileName));

    public List<T> LoadList<T>(string fileName)
    {
        var path = PathFor(fileName);
        if (!File.Exists(path)) return new List<T>();

        try
        {
            return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path), Options) ?? new List<T>();
        }
        catch (JsonException ex)
        {
            // Keep the broken file so data isn't silently lost, then start fresh.
            File.Copy(path, path + ".corrupt", overwrite: true);
            Console.Error.WriteLine($"[JsonDataStore] Could not read {fileName}: {ex.Message}");
            return new List<T>();
        }
    }

    public void SaveList<T>(string fileName, List<T> items)
    {
        // Write to a temp file first, then swap it in, so a crash mid-save can't corrupt the data.
        var path = PathFor(fileName);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(items, Options));
        File.Move(temp, path, overwrite: true);
    }

    private string PathFor(string fileName) => Path.Combine(_directory, fileName);
}
