using System.Text.Json;

namespace TimeSafe.Core;

/// <summary>Stockage JSON atomique. Un fichier illisible est copié en .corrompu, jamais supprimé.</summary>
public sealed class JsonStore<T> where T : new()
{
    private static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };
    private readonly string _path;
    public JsonStore(string path) => _path = path;

    public T Load()
    {
        if (!File.Exists(_path)) return new T();
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(_path), Opt) ?? new T(); }
        catch (JsonException)
        {
            File.Copy(_path, _path + ".corrompu", overwrite: true);
            return new T();
        }
    }

    public void Save(T value)
    {
        var dir = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Opt));
        File.Move(tmp, _path, overwrite: true);
    }
}

public sealed class HistoryFile { public List<BackupRecord> Records { get; set; } = new(); }

public sealed class HistoryStore
{
    private readonly JsonStore<HistoryFile> _store;
    private readonly object _lock = new();
    public HistoryStore(string path) => _store = new(path);

    public IReadOnlyList<BackupRecord> All() { lock (_lock) return _store.Load().Records.ToList(); }

    public void Add(BackupRecord r)
    {
        lock (_lock) { var f = _store.Load(); f.Records.Add(r); _store.Save(f); }
    }
}
