using System.Text.Json;
using System.Text.Json.Serialization;

namespace UrsDBEngine.Storage;

public sealed class JsonDatabaseStore(string directory)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public string DirectoryPath { get; } = Path.GetFullPath(directory);

    public void CreateDatabase(string name)
    {
        Directory.CreateDirectory(DirectoryPath);
        var path = GetPath(name);
        if (File.Exists(path))
        {
            throw new InvalidOperationException($"Database '{name}' already exists.");
        }

        Save(new DatabaseState { Name = name });
    }

    public DatabaseState LoadDatabase(string name)
    {
        var path = GetPath(name);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"Database '{name}' does not exist. Create it first.");
        }

        var json = File.ReadAllText(path);
        var database = JsonSerializer.Deserialize<DatabaseState>(json, Options)
            ?? throw new InvalidOperationException($"Database file for '{name}' is empty or invalid.");
        database.Tables = new Dictionary<string, TableState>(database.Tables, StringComparer.OrdinalIgnoreCase);
        foreach (var table in database.Tables.Values)
        {
            table.Rows = table.Rows
                .Select(row => new Dictionary<string, string?>(row, StringComparer.OrdinalIgnoreCase))
                .ToList();
            DatabaseIndexes.Rebuild(table);
        }

        return database;
    }

    public void Save(DatabaseState database)
    {
        Directory.CreateDirectory(DirectoryPath);
        var path = GetPath(database.Name);
        var temporaryPath = path + ".tmp";
        using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, database, Options);
            stream.Flush(flushToDisk: true);
        }

        File.Move(temporaryPath, path, overwrite: true);
    }

    public bool DeleteDatabase(string name)
    {
        var path = GetPath(name);
        if (!File.Exists(path))
        {
            return false;
        }

        File.Delete(path);
        return true;
    }

    private string GetPath(string name)
    {
        if (!IsValidIdentifier(name))
        {
            throw new InvalidOperationException($"Invalid database name '{name}'. Use letters, digits, or underscores.");
        }

        return Path.Combine(DirectoryPath, name + ".json");
    }

    public static bool IsValidIdentifier(string name) =>
        name.Length > 0 && (char.IsLetter(name[0]) || name[0] == '_') &&
        name.All(character => char.IsLetterOrDigit(character) || character == '_');
}
