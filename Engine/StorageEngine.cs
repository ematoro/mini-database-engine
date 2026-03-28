using System.Text.Json;

namespace MiniDatabaseEngine.Engine;

public class StorageEngine : IDisposable
{
    private readonly string _filename;
    private Dictionary<int, List<Dictionary<string, object>>> _pages;
    private int _nextPageId;
    private readonly object _lock = new object();

    public StorageEngine(string filename)
    {
        _filename = filename;
        _pages = new Dictionary<int, List<Dictionary<string, object>>>();
        Load();
    }

    private void Load()
    {
        if (!File.Exists(_filename)) return;

        try
        {
            string json = File.ReadAllText(_filename);
            var data = JsonSerializer.Deserialize<StorageData>(json);
            _pages = data?.Pages ?? new Dictionary<int, List<Dictionary<string, object>>>();
            _nextPageId = data?.NextPageId ?? 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading storage: {ex.Message}");
            _pages = new Dictionary<int, List<Dictionary<string, object>>>();
            _nextPageId = 0;
        }
    }

    public void Save()
    {
        lock (_lock)
        {
            var data = new StorageData
            {
                Pages = _pages,
                NextPageId = _nextPageId
            };
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_filename, json);
        }
    }

    public void WritePage(int pageId, List<Dictionary<string, object>> records)
    {
        lock (_lock)
        {
            _pages[pageId] = records;
            Save();
        }
    }

    public List<Dictionary<string, object>> ReadPage(int pageId)
    {
        lock (_lock)
        {
            return _pages.TryGetValue(pageId, out var page) 
                ? new List<Dictionary<string, object>>(page) 
                : new List<Dictionary<string, object>>();
        }
    }

    public int AllocatePage()
    {
        lock (_lock)
        {
            int pageId = _nextPageId++;
            _pages[pageId] = new List<Dictionary<string, object>>();
            return pageId;
        }
    }

    public void Dispose()
    {
        Save();
    }    
}

public class StorageData
{
    public Dictionary<int, List<Dictionary<string, object>>> Pages { get; set; }
    public int NextPageId { get; set; }
}