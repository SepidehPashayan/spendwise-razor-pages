using System.ComponentModel.DataAnnotations;

namespace ExpenseManager.Models;

public class Expense
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Title must be between 2 and 60 characters.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Enter an amount.")]
    [Range(0.01, 1000000000, ErrorMessage = "Amount must be between 0.01 and 1,000,000,000.")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "Choose a category.")]
    public string Category { get; set; } = "";

    [Required(ErrorMessage = "Pick a date.")]
    [DataType(DataType.Date)]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Choose a type.")]
    [RegularExpression("^(essential|non-essential)$", ErrorMessage = "Type must be essential or non-essential.")]
    public string Type { get; set; } = "essential";

    [StringLength(200, ErrorMessage = "Notes can be at most 200 characters.")]
    public string? Notes { get; set; }
}
