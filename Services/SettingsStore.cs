using System.Text.Json;

namespace ExpenseManager.Services;

public class SettingsStore
{
    private class AppSettings
    {
        public decimal MonthlyLimit { get; set; }
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _path;
    private readonly object _gate = new();

    public SettingsStore(IWebHostEnvironment environment)
    {
        var folder = Path.Combine(environment.ContentRootPath, "Data");
        Directory.CreateDirectory(folder);

        _path = Path.Combine(folder, "settings.json");

        if (!File.Exists(_path))
        {
            Save(new AppSettings());
        }
    }

    public decimal GetMonthlyLimit()
    {
        lock (_gate)
        {
            var json = File.ReadAllText(_path);

            if (string.IsNullOrWhiteSpace(json))
            {
                return 0;
            }

            return Math.Max(0, JsonSerializer.Deserialize<AppSettings>(json, Options)?.MonthlyLimit ?? 0);
        }
    }

    public void SetMonthlyLimit(decimal value)
    {
        lock (_gate)
        {
            Save(new AppSettings { MonthlyLimit = value });
        }
    }

    private void Save(AppSettings settings)
    {
        File.WriteAllText(_path, JsonSerializer.Serialize(settings, Options));
    }
}
