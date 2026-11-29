using System.Text.Json;
using ExpenseManager.Models;

namespace ExpenseManager.Services;

public class CategoryStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _path;

    public CategoryStore(IWebHostEnvironment environment)
    {
        var folder = Path.Combine(environment.ContentRootPath, "Data");
        Directory.CreateDirectory(folder);

        _path = Path.Combine(folder, "categories.json");

        if (!File.Exists(_path))
        {
            var defaults = new List<Category>
            {
                new() { Name = "Food", Icon = "🍔", Color = "#ec4899" },
                new() { Name = "Transport", Icon = "🚗", Color = "#f59e0b" },
                new() { Name = "Clothing", Icon = "👕", Color = "#8b5cf6" },
                new() { Name = "Education", Icon = "📚", Color = "#3b82f6" },
                new() { Name = "Health", Icon = "💊", Color = "#14b8a6" },
                new() { Name = "Entertainment", Icon = "🎮", Color = "#f97316" },
                new() { Name = "Other", Icon = "✨", Color = "#94a3b8" }
            };

            File.WriteAllText(_path, JsonSerializer.Serialize(defaults, Options));
        }
    }

    public List<Category> GetAll()
    {
        var json = File.ReadAllText(_path);
        return JsonSerializer.Deserialize<List<Category>>(json, Options) ?? new List<Category>();
    }

    public bool Exists(string name)
    {
        return GetAll().Any(c => c.Name == name);
    }
}
