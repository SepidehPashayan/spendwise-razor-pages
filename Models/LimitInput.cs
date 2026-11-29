using System.ComponentModel.DataAnnotations;

namespace ExpenseManager.Models;

public class LimitInput
{
    [Range(0, 1000000000, ErrorMessage = "Enter a limit between 0 and 1,000,000,000.")]
    public decimal? Amount { get; set; }
}
