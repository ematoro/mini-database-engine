namespace MiniDatabaseEngine.Models;

public class TableData
{
    public List<Dictionary<string, object>> Rows { get; set; } = new();
    public int NextRowId { get; set; }
}

public class StorageData
{
    public Dictionary<int, List<Dictionary<string, object>>> Pages { get; set; } = new();
    public int NextPageId { get; set; }
}