using System.Globalization;
using PersonalFinanceApp.Data;
using PersonalFinanceApp.Models;

namespace PersonalFinanceApp.Services;

/// <summary>
/// Сервіс валідації та допоміжної бізнес-логіки.
/// </summary>
public class ValidationService
{
    private readonly IDatabaseRepository _repository;

    public ValidationService(IDatabaseRepository repository)
    {
        _repository = repository;
    }

    public decimal ParseAmount(string input)
    {
        var cleaned = input.Trim().Replace(',', '.');
        if (!decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
            throw new FormatException("Невірний формат суми.");

        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Сума має бути більше нуля.");

        return Math.Round(amount, 2);
    }

    public DateOnly ParseDate(string input, DateOnly? defaultValue = null)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            if (defaultValue.HasValue)
                return defaultValue.Value;
            throw new FormatException("Дату не вказано.");
        }

        string[] formats = ["dd.MM.yyyy", "yyyy-MM-dd", "dd/MM/yyyy"];
        if (DateOnly.TryParseExact(input.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date;

        throw new FormatException("Невірний формат дати. Використовуйте ДД.ММ.РРРР.");
    }

    public DateOnly? ParseOptionalDate(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;
        return ParseDate(input);
    }

    public void ValidateCategoryForType(int categoryId, TransactionType type)
    {
        var exists = _repository.GetCategories(type).Any(c => c.Id == categoryId);
        if (!exists)
            throw new InvalidOperationException("Обрана категорія не відповідає типу операції.");
    }
}

public class DashboardService
{
    private readonly IDatabaseRepository _repository;

    public DashboardService(IDatabaseRepository repository)
    {
        _repository = repository;
    }

    public DashboardStats GetStats()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var monthStats = _repository.GetBalance(monthStart, today);
        var allTime = _repository.GetBalance();

        return new DashboardStats
        {
            MonthIncome = monthStats.Income,
            MonthExpense = monthStats.Expense,
            TotalBalance = allTime.Balance,
            TransactionCount = _repository.ListTransactions().Count
        };
    }
}
