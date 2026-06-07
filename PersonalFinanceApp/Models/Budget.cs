namespace PersonalFinanceApp.Models;

/// <summary>
/// Місячний бюджет для категорії витрат.
/// </summary>
public class Budget
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal LimitAmount { get; set; }
    public string Period { get; set; } = "monthly";
}
