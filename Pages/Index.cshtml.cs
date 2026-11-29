using System.Text;
using ExpenseManager.Models;
using ExpenseManager.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ExpenseManager.Pages;

public class IndexModel : PageModel
{
    private readonly ExpenseStore _expenses;
    private readonly CategoryStore _categories;
    private readonly SettingsStore _settings;

    public IndexModel(ExpenseStore expenses, CategoryStore categories, SettingsStore settings)
    {
        _expenses = expenses;
        _categories = categories;
        _settings = settings;
    }

    [BindProperty]
    public Expense Expense { get; set; } = new();

    [BindProperty]
    public LimitInput Limit { get; set; } = new();

    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Q { get; set; }

    [BindProperty(SupportsGet = true, Name = "category")]
    public string? FilterCategory { get; set; }

    [BindProperty(SupportsGet = true, Name = "type")]
    public string? FilterType { get; set; }

    [BindProperty(SupportsGet = true, Name = "sort")]
    public string? Sort { get; set; }

    [BindProperty(SupportsGet = true, Name = "from")]
    public DateTime? From { get; set; }

    [BindProperty(SupportsGet = true, Name = "to")]
    public DateTime? To { get; set; }

    [TempData]
    public string? Message { get; set; }

    public List<Expense> Expenses { get; private set; } = new();
    public List<Expense> Visible { get; private set; } = new();
    public List<Category> Categories { get; private set; } = new();

    public decimal Total { get; private set; }
    public decimal MonthTotal { get; private set; }
    public int MonthCount { get; private set; }
    public int EssentialCount { get; private set; }
    public decimal VisibleTotal { get; private set; }

    public decimal MonthlyLimit { get; private set; }
    public bool OverLimit { get; private set; }
    public string LimitPercent { get; private set; } = "0%";
    public string LimitMessage { get; private set; } = "No limit set";
    public string AlertMessage { get; private set; } = "";

    public string DonutSvg { get; private set; } = "";
    public string DonutLegend { get; private set; } = "";
    public string TrendSvg { get; private set; } = "";

    public bool IsEditing => Expense.Id != Guid.Empty;

    public List<SelectListItem> CategoryItems =>
        Categories.Select(c => new SelectListItem(c.Icon + " " + c.Name, c.Name)).ToList();

    public object FilterRoute => new
    {
        q = Q,
        category = FilterCategory,
        type = FilterType,
        sort = Sort,
        from = From?.ToString("yyyy-MM-dd"),
        to = To?.ToString("yyyy-MM-dd")
    };

    public Category CategoryOf(string name)
    {
        return Categories.FirstOrDefault(c => c.Name == name)
            ?? Categories.LastOrDefault()
            ?? new Category { Name = name };
    }

    public void OnGet()
    {
        Expense.Date = DateTime.Today;
        Load();
    }

    public IActionResult OnGetEdit(Guid id)
    {
        var existing = _expenses.Get(id);

        if (existing is null)
        {
            return NotFound();
        }

        Expense = existing;
        Load();
        return Page();
    }

    public IActionResult OnGetExport()
    {
        Load();

        if (Visible.Count == 0)
        {
            return RedirectToPage();
        }

        var rows = new List<string[]> { new[] { "Title", "Amount", "Category", "Date", "Type", "Notes" } };

        foreach (var item in Visible)
        {
            rows.Add(new[]
            {
                item.Title,
                (item.Amount ?? 0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                item.Category,
                item.Date?.ToString("yyyy-MM-dd") ?? "",
                item.Type,
                item.Notes ?? ""
            });
        }

        var csv = "\uFEFF" + string.Join("\r\n", rows.Select(row => string.Join(",", row.Select(CsvCell))));

        return File(new UTF8Encoding(false).GetBytes(csv), "text/csv;charset=utf-8", "expenses.csv");
    }

    public IActionResult OnPostSave()
    {
        Expense.Title = (Expense.Title ?? "").Trim();
        Expense.Notes = string.IsNullOrWhiteSpace(Expense.Notes) ? null : Expense.Notes.Trim();

        ValidateExtra();

        if (!ModelState.IsValid)
        {
            Load();
            return Page();
        }

        Expense.Amount = Math.Round(Expense.Amount!.Value, 2);

        if (Expense.Id == Guid.Empty)
        {
            _expenses.Add(Expense);
            Message = "Expense added";
        }
        else
        {
            if (!_expenses.Update(Expense))
            {
                return NotFound();
            }

            Message = "Expense updated";
        }

        return RedirectToPage();
    }

    public IActionResult OnPostDelete(Guid id)
    {
        Message = _expenses.Delete(id) ? "Expense deleted" : "Expense not found";
        return RedirectToPage();
    }

    public IActionResult OnPostLimit()
    {
        if (Limit.Amount is decimal amount && Math.Round(amount, 2) != amount)
        {
            ModelState.AddModelError("Limit.Amount", "Limit can have at most 2 decimal places.");
        }

        if (ModelState.GetFieldValidationState("Limit.Amount") == ModelValidationState.Invalid)
        {
            Load();
            return Page();
        }

        var value = Math.Round(Limit.Amount ?? 0, 2);
        _settings.SetMonthlyLimit(value);
        Message = value > 0 ? "Monthly limit saved" : "Monthly limit removed";

        return RedirectToPage();
    }

    public IActionResult OnPostSample()
    {
        if (_expenses.GetAll().Count == 0)
        {
            var sample = new (string Title, decimal Amount, string Category, string Type)[]
            {
                ("Grocery shopping", 54.2m, "Food", "essential"),
                ("Metro card", 30m, "Transport", "essential"),
                ("Winter jacket", 120m, "Clothing", "non-essential"),
                ("Online course", 89m, "Education", "essential"),
                ("Pharmacy", 22.5m, "Health", "essential"),
                ("Cinema night", 18m, "Entertainment", "non-essential"),
                ("Coffee with friends", 12.75m, "Food", "non-essential"),
                ("Taxi ride", 16.4m, "Transport", "non-essential"),
                ("Concert ticket", 65m, "Entertainment", "non-essential"),
                ("Notebook set", 14m, "Other", "essential"),
                ("Weekly groceries", 71.3m, "Food", "essential"),
                ("Sneakers", 95m, "Clothing", "non-essential")
            };

            var items = sample.Select((item, i) => new Expense
            {
                Title = item.Title,
                Amount = item.Amount,
                Category = item.Category,
                Date = DateTime.Today.AddDays(-i * 8),
                Type = item.Type
            });

            _expenses.AddRange(items);
            Message = "Sample data loaded";
        }

        return RedirectToPage();
    }

    private static string CsvCell(string value)
    {
        var text = value ?? "";

        if (text.Length > 0 && "=+-@".Contains(text[0]))
        {
            text = "'" + text;
        }

        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }

    private void ValidateExtra()
    {
        if (Expense.Title.Length < 2 && ModelState["Expense.Title"]?.Errors.Count is null or 0)
        {
            ModelState.AddModelError("Expense.Title", "Title must be between 2 and 60 characters.");
        }

        if (Expense.Amount is decimal amount && Math.Round(amount, 2) != amount)
        {
            ModelState.AddModelError("Expense.Amount", "Amount can have at most 2 decimal places.");
        }

        if (!string.IsNullOrEmpty(Expense.Category) && !_categories.Exists(Expense.Category))
        {
            ModelState.AddModelError("Expense.Category", "Choose a valid category.");
        }
    }

    private List<Expense> BuildView()
    {
        var query = (Q ?? "").Trim();

        var list = Expenses.Where(e =>
            e.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
            && (FilterCategory == "all" || e.Category == FilterCategory)
            && (FilterType == "all" || e.Type == FilterType)
            && (From is null || (e.Date.HasValue && e.Date.Value.Date >= From.Value.Date))
            && (To is null || (e.Date.HasValue && e.Date.Value.Date <= To.Value.Date)));

        return (Sort switch
        {
            "high" => list.OrderByDescending(e => e.Amount),
            "low" => list.OrderBy(e => e.Amount),
            "old" => list.OrderBy(e => e.Date),
            _ => list.OrderByDescending(e => e.Date)
        }).ToList();
    }

    private void Load()
    {
        Expenses = _expenses.GetAll();
        Categories = _categories.GetAll();

        if (FilterCategory != "all" && !Categories.Any(c => c.Name == FilterCategory))
        {
            FilterCategory = "all";
        }

        if (FilterType != "essential" && FilterType != "non-essential")
        {
            FilterType = "all";
        }

        if (Sort != "old" && Sort != "high" && Sort != "low")
        {
            Sort = "new";
        }

        Visible = BuildView();
        VisibleTotal = Visible.Sum(e => e.Amount ?? 0);

        var today = DateTime.Today;

        Total = Expenses.Sum(e => e.Amount ?? 0);
        EssentialCount = Expenses.Count(e => e.Type == "essential");

        var monthItems = Expenses
            .Where(e => e.Date.HasValue && e.Date.Value.Year == today.Year && e.Date.Value.Month == today.Month)
            .ToList();

        MonthTotal = monthItems.Sum(e => e.Amount ?? 0);
        MonthCount = monthItems.Count;

        MonthlyLimit = _settings.GetMonthlyLimit();
        OverLimit = MonthlyLimit > 0 && MonthTotal > MonthlyLimit;

        var percent = MonthlyLimit > 0 ? Math.Min(100, (double)(MonthTotal / MonthlyLimit * 100)) : 0;
        LimitPercent = percent.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%";

        if (MonthlyLimit <= 0)
        {
            LimitMessage = "No limit set";
        }
        else if (OverLimit)
        {
            LimitMessage = "Over by " + Format.Money(MonthTotal - MonthlyLimit) + " · " + Format.Money(MonthTotal) + " of " + Format.Money(MonthlyLimit);
        }
        else
        {
            LimitMessage = Format.Money(MonthTotal) + " of " + Format.Money(MonthlyLimit);
        }

        AlertMessage = OverLimit
            ? "⚠️ You have exceeded your monthly limit of " + Format.Money(MonthlyLimit) + " by " + Format.Money(MonthTotal - MonthlyLimit) + "."
            : "";

        if (!ModelState.ContainsKey("Limit.Amount"))
        {
            Limit.Amount = MonthlyLimit > 0 ? MonthlyLimit : null;
        }

        DonutSvg = Charts.Donut(Expenses, Categories);
        DonutLegend = Charts.Legend(Expenses, Categories);
        TrendSvg = Charts.Trend(Expenses, today);
    }
}
