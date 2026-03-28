namespace MiniDatabaseEngine.Engine;

public class Index
{
    public string Field { get; }
    private readonly Table _table;
    private Dictionary<object, List<int>> _index;

    public Index(Table table, string field)
    {
        _table = table;
        Field = field;
        _index = new Dictionary<object, List<int>>();
        Rebuild();
    }

    public void Rebuild()
    {
        _index.Clear();
        foreach (var row in _table.Rows)
        {
            var key = row[Field];
            if (!_index.ContainsKey(key))
                _index[key] = new List<int>();
            
            _index[key].Add((int)row["_id"]);
        }
    }

    public List<Dictionary<string, object>> Find(object value)
    {
        if (!_index.TryGetValue(value, out var rowIds))
            return new List<Dictionary<string, object>>();

        return _table.Rows
            .Where(r => rowIds.Contains((int)r["_id"]))
            .Select(r => new Dictionary<string, object>(r))
            .ToList();
    }

    public void Insert(Dictionary<string, object> row)
    {
        var key = row[Field];
        if (!_index.ContainsKey(key))
            _index[key] = new List<int>();
        
        _index[key].Add((int)row["_id"]);
    }

    public void Delete(Dictionary<string, object> row)
    {
        var key = row[Field];
        if (_index.ContainsKey(key))
        {
            _index[key].Remove((int)row["_id"]);
            if (_index[key].Count == 0)
                _index.Remove(key);
        }
    }
}