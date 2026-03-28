using MiniDatabaseEngine.Engine;

namespace MiniDatabaseEngine;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("🚀 Mini Database Engine - Iniciando...\n");
        
        using (var db = new MiniDatabase("mi_bd.json"))
        {
            try
            {
                // Crear tabla
                /*
                var schema = new Dictionary<string, Type>
                {
                    ["id"] = typeof(int),
                    ["nombre"] = typeof(string),
                    ["email"] = typeof(string),
                    ["edad"] = typeof(int)
                };
                
                db.CreateTable("usuarios", schema);
                Console.WriteLine("✅ Tabla 'usuarios' creada");

                // Insertar datos
                var usuario1 = new Dictionary<string, object>
                {
                    ["id"] = 1,
                    ["nombre"] = "Ana",
                    ["email"] = "ana@mail.com",
                    ["edad"] = 25
                };
                
                db.Insert("usuarios", usuario1);
                Console.WriteLine("✅ Registro insertado: Ana");
                */
                
                // Consultar
                var resultados = db.Select("usuarios");
                Console.WriteLine("\n📋 Datos en la tabla:");
                foreach (var row in resultados)
                {
                    Console.WriteLine($"  {row["nombre"]} - {row["email"]} - {row["edad"]} años");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error: {ex.Message}");
            }
        }
        
        Console.WriteLine("\n✨ Base de datos cerrada");
    }
}