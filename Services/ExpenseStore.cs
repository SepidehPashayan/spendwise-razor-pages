using System.Text.Json;
using ExpenseManager.Models;

namespace ExpenseManager.Services;

public class ExpenseStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _path;
    private readonly object _gate = new();

    public ExpenseStore(IWebHostEnvironment environment)
    {
        var folder = Path.Combine(environment.ContentRootPath, "Data");
        Directory.CreateDirectory(folder);

        _path = Path.Combine(folder, "expenses.json");

        if (!File.Exists(_path))
        {
            File.WriteAllText(_path, "[]");
        }
    }

    public List<Expense> GetAll()
    {
        lock (_gate)
        {
            return Read().OrderByDescending(e => e.Date).ToList();
        }
    }

    public Expense? Get(Guid id)
    {
        lock (_gate)
        {
            return Read().FirstOrDefault(e => e.Id == id);
        }
    }

    public void Add(Expense expense)
    {
        lock (_gate)
        {
            var items = Read();
            expense.Id = Guid.NewGuid();
            items.Insert(0, expense);
            Write(items);
        }
    }

    public void AddRange(IEnumerable<Expense> expenses)
    {
        lock (_gate)
        {
            var items = Read();
            var added = expenses.ToList();

            foreach (var expense in added)
            {
                expense.Id = Guid.NewGuid();
            }

            items.InsertRange(0, added);
            Write(items);
        }
    }

    public bool Update(Expense expense)
    {
        lock (_gate)
        {
            var items = Read();
            var index = items.FindIndex(e => e.Id == expense.Id);

            if (index < 0)
            {
                return false;
            }

            items[index] = expense;
            Write(items);
            return true;
        }
    }

    public bool Delete(Guid id)
    {
        lock (_gate)
        {
            var items = Read();
            var removed = items.RemoveAll(e => e.Id == id);

            if (removed == 0)
            {
                return false;
            }

            Write(items);
            return true;
        }
    }

    private List<Expense> Read()
    {
        var json = File.ReadAllText(_path);

        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<Expense>();
        }

        return JsonSerializer.Deserialize<List<Expense>>(json, Options) ?? new List<Expense>();
    }

    private void Write(List<Expense> items)
    {
        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(items, Options));
        File.Move(temp, _path, true);
    }
}
