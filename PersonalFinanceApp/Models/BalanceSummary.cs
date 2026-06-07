namespace PersonalFinanceApp.Models;

public class BalanceSummary
{
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
    public decimal Balance => Income - Expense;
}

public class MonthlySummary
{
    public int Month { get; set; }
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
    public decimal Balance => Income - Expense;
}

public class DashboardStats
{
    public decimal MonthIncome { get; set; }
    public decimal MonthExpense { get; set; }
    public decimal MonthBalance => MonthIncome - MonthExpense;
    public decimal TotalBalance { get; set; }
    public int TransactionCount { get; set; }
}

public class CategoryTotal
{
    public string Name { get; set; } = string.Empty;
    public decimal Total { get; set; }
}
