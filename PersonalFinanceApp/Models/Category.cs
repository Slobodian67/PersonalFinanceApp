namespace PersonalFinanceApp.Models;

/// <summary>
/// Категорія доходів або витрат.
/// </summary>
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public string? Description { get; set; }
}
