namespace PersonalFinanceApp.Models;

/// <summary>
/// Тип фінансової операції.
/// </summary>
public enum TransactionType
{
    Income,
    Expense
}

public static class TransactionTypeExtensions
{
    public static string ToDbValue(this TransactionType type) =>
        type == TransactionType.Income ? "income" : "expense";

    public static TransactionType FromDbValue(string value) =>
        value == "income" ? TransactionType.Income : TransactionType.Expense;

    public static string ToDisplayName(this TransactionType type) =>
        type == TransactionType.Income ? "Дохід" : "Витрата";
}
