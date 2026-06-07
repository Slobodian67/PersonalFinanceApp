using PersonalFinanceApp.Models;

namespace PersonalFinanceApp.Data;

/// <summary>
/// Інтерфейс доступу до даних фінансового застосунку.
/// </summary>
public interface IDatabaseRepository
{
    void Initialize();
    IReadOnlyList<Category> GetCategories(TransactionType? type = null);
    int AddCategory(string name, TransactionType type, string description = "");
    bool DeleteCategory(int categoryId);
    int AddTransaction(TransactionType type, decimal amount, int categoryId, string description, DateOnly date);
    void UpdateTransaction(int id, decimal amount, int categoryId, string description, DateOnly date);
    void DeleteTransaction(int id);
    Transaction? GetTransaction(int id);
    IReadOnlyList<Transaction> ListTransactions(
        TransactionType? type = null,
        int? categoryId = null,
        DateOnly? dateFrom = null,
        DateOnly? dateTo = null,
        string? search = null);
    BalanceSummary GetBalance(DateOnly? dateFrom = null, DateOnly? dateTo = null);
    IReadOnlyList<CategoryTotal> GetCategoryTotals(TransactionType type, DateOnly? dateFrom = null, DateOnly? dateTo = null);
    IReadOnlyList<MonthlySummary> GetMonthlySummary(int year);
    void SetBudget(int categoryId, decimal limitAmount);
    void DeleteBudget(int budgetId);
    IReadOnlyList<Budget> GetBudgets();
    decimal GetBudgetUsage(int categoryId, int year, int month);
}
