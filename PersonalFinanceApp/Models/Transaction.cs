namespace PersonalFinanceApp.Models;

/// <summary>
/// Фінансова операція (дохід або витрата).
/// </summary>
public class Transaction
{
    public int Id { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly TransactionDate { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}
