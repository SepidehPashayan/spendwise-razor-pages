using System.Globalization;

namespace ExpenseManager.Services;

public static class Format
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

    public static string Money(decimal? value)
    {
        return (value ?? 0).ToString("C", Us);
    }

    public static string Day(DateTime? value)
    {
        return value.HasValue ? value.Value.ToString("MMM d, yyyy", Us) : "";
    }
}
