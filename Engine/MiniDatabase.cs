using MiniDatabaseEngine.Models;
using System.Text.Json;

namespace MiniDatabaseEngine.Engine;

public class MiniDatabase : IDisposable
    {
        private readonly StorageEngine _storage;
        private readonly Dictionary<string, Table> _tables;
        private readonly Dictionary<string, List<Index>> _indexes;
        private readonly string _metadataFile;

        public MiniDatabase(string filename = "database.json")
        {
            _storage = new StorageEngine(filename);
            _tables = new Dictionary<string, Table>();
            _indexes = new Dictionary<string, List<Index>>();
            _metadataFile = "metadata.json";
            LoadMetadata();
        }

        private void LoadMetadata()
        {
            if (!File.Exists(_metadataFile)) return;

            try
            {
                string json = File.ReadAllText(_metadataFile);
                var schemas = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json);
                
                foreach (var schema in schemas)
                {
                    var typedSchema = new Dictionary<string, Type>();
                    foreach (var field in schema.Value)
                    {
                        typedSchema[field.Key] = Type.GetType(field.Value) ?? typeof(string);
                    }
                    CreateTable(schema.Key, typedSchema);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading metadata: {ex.Message}");
            }
        }

        private void SaveMetadata()
        {
            var schemas = new Dictionary<string, Dictionary<string, string>>();
            foreach (var table in _tables)
            {
                var fieldTypes = new Dictionary<string, string>();
                foreach (var field in table.Value.Schema)
                {
                    fieldTypes[field.Key] = field.Value.AssemblyQualifiedName;
                }
                schemas[table.Key] = fieldTypes;
            }
            
            string json = JsonSerializer.Serialize(schemas, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_metadataFile, json);
        }

        public void CreateTable(string name, Dictionary<string, Type> schema, bool loadData = true)
        {
            if (_tables.ContainsKey(name))
                throw new ArgumentException($"Table '{name}' already exists");

            var table = new Table(name, schema);
            _tables[name] = table;

            if (loadData)
            {
                string dataFile = $"{name}.json";
                if (File.Exists(dataFile))
                {
                    string json = File.ReadAllText(dataFile);
                    var data = JsonSerializer.Deserialize<TableData>(json);
                    table.Rows = data?.Rows ?? new List<Dictionary<string, object>>();
                    table.NextRowId = data?.NextRowId ?? 0;
                }
            }
            
            SaveMetadata();
        }

        private void SaveTableData(string tableName)
        {
            var table = _tables[tableName];
            var data = new TableData
            {
                Rows = table.Rows,
                NextRowId = table.NextRowId
            };
            
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText($"{tableName}.json", json);
        }

        public int Insert(string tableName, Dictionary<string, object> record)
        {
            if (!_tables.TryGetValue(tableName, out var table))
                throw new ArgumentException($"Table '{tableName}' does not exist");

            int rowId = table.Insert(record);
            
            // Actualizar índices
            if (_indexes.TryGetValue(tableName, out var indexes))
            {
                foreach (var idx in indexes)
                {
                    idx.Insert(record);
                }
            }
            
            SaveTableData(tableName);
            return rowId;
        }

        public List<Dictionary<string, object>> Select(string tableName, 
            Func<Dictionary<string, object>, bool> condition = null)
        {
            if (!_tables.TryGetValue(tableName, out var table))
                throw new ArgumentException($"Table '{tableName}' does not exist");

            return table.Select(condition);
        }

        public void CreateIndex(string tableName, string field)
        {
            if (!_tables.TryGetValue(tableName, out var table))
                throw new ArgumentException($"Table '{tableName}' does not exist");

            if (!_indexes.ContainsKey(tableName))
                _indexes[tableName] = new List<Index>();

            var index = new Index(table, field);
            _indexes[tableName].Add(index);
        }

        public List<Dictionary<string, object>> FindByIndex(string tableName, string field, object value)
        {
            if (!_indexes.TryGetValue(tableName, out var indexes))
                return null;

            var index = indexes.FirstOrDefault(i => i.Field == field);
            return index?.Find(value);
        }

        public int Delete(string tableName, Func<Dictionary<string, object>, bool> condition)
        {
            if (!_tables.TryGetValue(tableName, out var table))
                throw new ArgumentException($"Table '{tableName}' does not exist");

            // Obtener registros a eliminar para actualizar índices
            var toDelete = table.Rows.Where(condition).ToList();
            
            // Eliminar de índices
            if (_indexes.TryGetValue(tableName, out var indexes))
            {
                foreach (var row in toDelete)
                {
                    foreach (var idx in indexes)
                    {
                        idx.Delete(row);
                    }
                }
            }
            
            int deleted = table.Delete(condition);
            SaveTableData(tableName);
            return deleted;
        }

        public int Update(string tableName, 
            Func<Dictionary<string, object>, bool> condition,
            Dictionary<string, object> updates)
        {
            if (!_tables.TryGetValue(tableName, out var table))
                throw new ArgumentException($"Table '{tableName}' does not exist");

            // Guardar registros originales para actualizar índices
            var toUpdate = table.Rows.Where(condition).ToList();
            
            table.Update(condition, updates);
            
            // Reconstruir índices afectados (simplificado)
            if (_indexes.TryGetValue(tableName, out var indexes))
            {
                foreach (var idx in indexes)
                {
                    idx.Rebuild();
                }
            }
            
            SaveTableData(tableName);
            return toUpdate.Count;
        }

        public void Dispose()
        {
            _storage?.Dispose();
        }
    }

    public class TableData
    {
        public List<Dictionary<string, object>> Rows { get; set; }
        public int NextRowId { get; set; }
    }
