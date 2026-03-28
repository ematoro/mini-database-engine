namespace MiniDatabaseEngine.Engine;

public class Table
{
    public string Name { get; }
    public Dictionary<string, Type> Schema { get; }
    public List<Dictionary<string, object>> Rows { get; set; }
    public int NextRowId { get; set; }

    public Table(string name, Dictionary<string, Type> schema)
    {
        Name = name;
        Schema = schema;
        Rows = new List<Dictionary<string, object>>();
        NextRowId = 0;
    }

    public int Insert(Dictionary<string, object> record)
    {
        // Validar campos requeridos
        foreach (var field in Schema)
        {
            if (!record.ContainsKey(field.Key))
                throw new ArgumentException($"Campo '{field.Key}' es requerido");
            
            if (record[field.Key]?.GetType() != field.Value)
                throw new ArgumentException($"Campo '{field.Key}' debe ser de tipo {field.Value.Name}");
        }

        record["_id"] = NextRowId;
        NextRowId++;
        Rows.Add(new Dictionary<string, object>(record));
        return (int)record["_id"];
    }

    public List<Dictionary<string, object>> Select(Func<Dictionary<string, object>, bool> condition = null)
    {
        if (condition == null)
            return Rows.Select(r => new Dictionary<string, object>(r)).ToList();

        return Rows.Where(condition).Select(r => new Dictionary<string, object>(r)).ToList();
    }

    public int Delete(Func<Dictionary<string, object>, bool> condition)
    {
        var toDelete = Rows.Where(condition).ToList();
        int deletedCount = toDelete.Count;
        
        Rows = Rows.Where(r => !condition(r)).ToList();
        return deletedCount;
    }

    public void Update(Func<Dictionary<string, object>, bool> condition, 
                        Dictionary<string, object> updates)
    {
        foreach (var row in Rows.Where(condition))
        {
            foreach (var update in updates)
            {
                if (Schema.ContainsKey(update.Key))
                {
                    // Validar tipo
                    if (update.Value?.GetType() != Schema[update.Key])
                        throw new ArgumentException($"Campo '{update.Key}' debe ser de tipo {Schema[update.Key].Name}");
                    
                    row[update.Key] = update.Value;
                }
            }
        }
    }
}