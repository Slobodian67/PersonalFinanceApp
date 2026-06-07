using PersonalFinanceApp.Data;
using PersonalFinanceApp.Export;
using PersonalFinanceApp.Models;
using PersonalFinanceApp.Reports;
using PersonalFinanceApp.Services;
using Spectre.Console;

namespace PersonalFinanceApp.UI;

/// <summary>
/// Консольний інтерфейс застосунку моніторингу фінансів.
/// </summary>
public class ConsoleApplication
{
    private readonly IDatabaseRepository _repository;
    private readonly ValidationService _validation;
    private readonly DashboardService _dashboard;
    private readonly ReportService _reports;
    private readonly CsvExportService _export;

    public ConsoleApplication(
        IDatabaseRepository repository,
        ValidationService validation,
        DashboardService dashboard,
        ReportService reports,
        CsvExportService export)
    {
        _repository = repository;
        _validation = validation;
        _dashboard = dashboard;
        _reports = reports;
        _export = export;
    }

    public void Run()
    {
        _repository.Initialize();

        AnsiConsole.Write(new Panel(
            "[bold]Моніторинг особистих доходів та витрат[/]\n" +
            "Консольний застосунок для курсової роботи (C#)")
        {
            Border = BoxBorder.Rounded
        });

        while (true)
        {
            AnsiConsole.WriteLine();
            _reports.ShowDashboard(_dashboard.GetStats());
            ShowMainMenu();

            var choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
                .Title("[green]Оберіть пункт меню[/]")
                .AddChoices("1", "2", "3", "4", "5", "6", "7", "8", "9", "0"));

            if (choice == "0")
            {
                if (AnsiConsole.Confirm("Завершити роботу?", true))
                {
                    AnsiConsole.MarkupLine("[cyan]До побачення![/]");
                    break;
                }
                continue;
            }

            try
            {
                ExecuteChoice(choice);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException)
            {
                AnsiConsole.MarkupLine($"[red]✗[/] {ex.Message}");
            }
            catch (Microsoft.Data.Sqlite.SqliteException)
            {
                AnsiConsole.MarkupLine("[red]✗[/] Помилка бази даних. Перевірте коректність даних.");
            }

            Pause();
        }
    }

    private static void ShowMainMenu()
    {
        var table = new Table().Border(TableBorder.Rounded).Title("Головне меню");
        table.AddColumn("№");
        table.AddColumn("Дія");
        table.AddRow("1", "Додати дохід");
        table.AddRow("2", "Додати витрату");
        table.AddRow("3", "Переглянути операції");
        table.AddRow("4", "Редагувати операцію");
        table.AddRow("5", "Видалити операцію");
        table.AddRow("6", "Категорії");
        table.AddRow("7", "Бюджети");
        table.AddRow("8", "Звіти та діаграми");
        table.AddRow("9", "Експорт у CSV");
        table.AddRow("0", "Вихід");
        AnsiConsole.Write(table);
    }

    private void ExecuteChoice(string choice)
    {
        switch (choice)
        {
            case "1": AddTransactionFlow(TransactionType.Income); break;
            case "2": AddTransactionFlow(TransactionType.Expense); break;
            case "3": ListTransactionsFlow(); break;
            case "4": EditTransactionFlow(); break;
            case "5": DeleteTransactionFlow(); break;
            case "6": ManageCategoriesFlow(); break;
            case "7": ManageBudgetsFlow(); break;
            case "8": ReportsFlow(); break;
            case "9": ExportFlow(); break;
        }
    }

    private void AddTransactionFlow(TransactionType type)
    {
        var label = type == TransactionType.Income ? "дохід" : "витрату";
        AnsiConsole.Write(new Panel($"Додавання {label}").RoundedBorder());

        var amount = _validation.ParseAmount(AnsiConsole.Ask<string>("Сума (грн):"));
        var categoryId = ChooseCategory(type);
        var description = AnsiConsole.Ask("Опис:", string.Empty);
        var defaultDate = DateOnly.FromDateTime(DateTime.Today).ToString("dd.MM.yyyy");
        var date = _validation.ParseDate(AnsiConsole.Ask("Дата (ДД.ММ.РРРР):", defaultDate));
        _validation.ValidateCategoryForType(categoryId, type);

        var id = _repository.AddTransaction(type, amount, categoryId, description, date);
        AnsiConsole.MarkupLine($"[green]✓[/] Операцію #{id} додано.");
    }

    private void EditTransactionFlow()
    {
        AnsiConsole.Write(new Panel("Редагування операції").RoundedBorder());
        var txId = AnsiConsole.Ask<int>("ID операції:");
        var transaction = _repository.GetTransaction(txId);
        if (transaction is null)
        {
            AnsiConsole.MarkupLine("[red]✗[/] Операцію не знайдено.");
            return;
        }

        AnsiConsole.MarkupLine(
            $"[dim]Поточна: {transaction.Type.ToDisplayName()}, {ReportService.FormatMoney(transaction.Amount)}, " +
            $"{transaction.CategoryName}, {transaction.TransactionDate:dd.MM.yyyy}[/]");

        var amount = _validation.ParseAmount(
            AnsiConsole.Ask("Нова сума (грн):", transaction.Amount.ToString("F2")));
        var categoryId = ChooseCategory(transaction.Type);
        var description = AnsiConsole.Ask("Новий опис:", transaction.Description);
        var date = _validation.ParseDate(
            AnsiConsole.Ask("Нова дата (ДД.ММ.РРРР):", transaction.TransactionDate.ToString("dd.MM.yyyy")));

        _validation.ValidateCategoryForType(categoryId, transaction.Type);
        _repository.UpdateTransaction(txId, amount, categoryId, description, date);
        AnsiConsole.MarkupLine("[green]✓[/] Операцію оновлено.");
    }

    private void DeleteTransactionFlow()
    {
        AnsiConsole.Write(new Panel("Видалення операції").RoundedBorder());
        var txId = AnsiConsole.Ask<int>("ID операції:");
        var transaction = _repository.GetTransaction(txId);
        if (transaction is null)
        {
            AnsiConsole.MarkupLine("[red]✗[/] Операцію не знайдено.");
            return;
        }

        AnsiConsole.WriteLine(
            $"{transaction.Type.ToDisplayName()} | {ReportService.FormatMoney(transaction.Amount)} | " +
            $"{transaction.CategoryName} | {transaction.Description}");

        if (AnsiConsole.Confirm("Підтвердити видалення?", false))
        {
            _repository.DeleteTransaction(txId);
            AnsiConsole.MarkupLine("[green]✓[/] Операцію видалено.");
        }
        else
        {
            AnsiConsole.MarkupLine("[yellow]![/] Скасовано.");
        }
    }

    private void ListTransactionsFlow()
    {
        AnsiConsole.Write(new Panel("Перегляд операцій").RoundedBorder());

        var typeChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Тип")
            .AddChoices("all", "income", "expense"));

        var search = AnsiConsole.Ask("Пошук (Enter — пропустити):", string.Empty);
        var dateFrom = _validation.ParseOptionalDate(AnsiConsole.Ask("Дата від (ДД.ММ.РРРР):", string.Empty));
        var dateTo = _validation.ParseOptionalDate(AnsiConsole.Ask("Дата до (ДД.ММ.РРРР):", string.Empty));

        TransactionType? type = typeChoice switch
        {
            "income" => TransactionType.Income,
            "expense" => TransactionType.Expense,
            _ => null
        };

        var transactions = _repository.ListTransactions(
            type, null, dateFrom, dateTo, string.IsNullOrWhiteSpace(search) ? null : search);

        _reports.ShowTransactionsTable(transactions);
        _reports.ShowBalancePanel(dateFrom, dateTo);
    }

    private void ManageCategoriesFlow()
    {
        AnsiConsole.Write(new Panel("Управління категоріями").RoundedBorder());
        var action = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Дія")
            .AddChoices("list", "add", "delete"));

        if (action == "list")
        {
            ShowCategoryListInternal(TransactionType.Income, "Дохід");
            ShowCategoryListInternal(TransactionType.Expense, "Витрата");
            return;
        }

        if (action == "add")
        {
            var type = AnsiConsole.Prompt(new SelectionPrompt<TransactionType>()
                .Title("Тип")
                .AddChoices(TransactionType.Income, TransactionType.Expense));
            var name = AnsiConsole.Ask<string>("Назва категорії:");
            if (string.IsNullOrWhiteSpace(name))
            {
                AnsiConsole.MarkupLine("[red]✗[/] Назва не може бути порожньою.");
                return;
            }

            try
            {
                var id = _repository.AddCategory(name, type);
                AnsiConsole.MarkupLine($"[green]✓[/] Категорію #{id} створено.");
            }
            catch (Microsoft.Data.Sqlite.SqliteException)
            {
                AnsiConsole.MarkupLine("[red]✗[/] Категорія з такою назвою вже існує.");
            }
            return;
        }

        var catId = AnsiConsole.Ask<int>("ID категорії для видалення:");
        if (_repository.DeleteCategory(catId))
            AnsiConsole.MarkupLine("[green]✓[/] Категорію видалено.");
        else
            AnsiConsole.MarkupLine("[red]✗[/] Неможливо видалити: категорія використовується.");
    }

    private void ManageBudgetsFlow()
    {
        AnsiConsole.Write(new Panel("Управління бюджетами").RoundedBorder());
        var action = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Дія")
            .AddChoices("list", "set", "delete"));

        if (action == "list")
        {
            _reports.ShowBudgetStatus();
            return;
        }

        if (action == "set")
        {
            var categoryId = ChooseCategory(TransactionType.Expense);
            var limit = _validation.ParseAmount(AnsiConsole.Ask<string>("Місячний ліміт (грн):"));
            _repository.SetBudget(categoryId, limit);
            AnsiConsole.MarkupLine("[green]✓[/] Бюджет збережено.");
            return;
        }

        var budgets = _repository.GetBudgets();
        if (budgets.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]![/] Бюджетів немає.");
            return;
        }

        var table = new Table().Title("Бюджети").Border(TableBorder.Rounded);
        table.AddColumn("№");
        table.AddColumn("ID");
        table.AddColumn("Категорія");
        for (var i = 0; i < budgets.Count; i++)
            table.AddRow((i + 1).ToString(), budgets[i].Id.ToString(), budgets[i].CategoryName);
        AnsiConsole.Write(table);

        var choice = AnsiConsole.Ask<int>("Оберіть номер для видалення:");
        if (choice >= 1 && choice <= budgets.Count)
        {
            _repository.DeleteBudget(budgets[choice - 1].Id);
            AnsiConsole.MarkupLine("[green]✓[/] Бюджет видалено.");
        }
        else
        {
            AnsiConsole.MarkupLine("[red]✗[/] Невірний номер.");
        }
    }

    private void ReportsFlow()
    {
        AnsiConsole.Write(new Panel("Звіти та аналітика").RoundedBorder());
        var report = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Звіт")
            .AddChoices("balance", "expense-chart", "income-chart", "monthly", "budgets"));

        switch (report)
        {
            case "balance":
                var dateFrom = _validation.ParseOptionalDate(AnsiConsole.Ask("Дата від:", string.Empty));
                var dateTo = _validation.ParseOptionalDate(AnsiConsole.Ask("Дата до:", string.Empty));
                _reports.ShowBalancePanel(dateFrom, dateTo);
                break;
            case "expense-chart":
                _reports.ShowCategoryChart(
                    TransactionType.Expense,
                    _validation.ParseOptionalDate(AnsiConsole.Ask("Дата від:", string.Empty)),
                    _validation.ParseOptionalDate(AnsiConsole.Ask("Дата до:", string.Empty)));
                break;
            case "income-chart":
                _reports.ShowCategoryChart(
                    TransactionType.Income,
                    _validation.ParseOptionalDate(AnsiConsole.Ask("Дата від:", string.Empty)),
                    _validation.ParseOptionalDate(AnsiConsole.Ask("Дата до:", string.Empty)));
                break;
            case "monthly":
                _reports.ShowMonthlyReport(AnsiConsole.Ask("Рік:", DateTime.Today.Year));
                break;
            case "budgets":
                _reports.ShowBudgetStatus();
                break;
        }
    }

    private void ExportFlow()
    {
        AnsiConsole.Write(new Panel("Експорт у CSV").RoundedBorder());
        var dateFrom = _validation.ParseOptionalDate(AnsiConsole.Ask("Дата від:", string.Empty));
        var dateTo = _validation.ParseOptionalDate(AnsiConsole.Ask("Дата до:", string.Empty));
        var defaultPath = Path.Combine(AppPaths.DataDirectory, $"export_{DateOnly.FromDateTime(DateTime.Today):yyyy-MM-dd}.csv");
        var path = AnsiConsole.Ask("Шлях до файлу:", defaultPath);

        try
        {
            var count = _export.ExportToCsv(path, dateFrom, dateTo);
            AnsiConsole.MarkupLine($"[green]✓[/] Експортовано {count} записів у {Path.GetFullPath(path)}");
        }
        catch (IOException ex)
        {
            AnsiConsole.MarkupLine($"[red]✗[/] Помилка запису файлу: {ex.Message}");
        }
    }

    private int ChooseCategory(TransactionType type)
    {
        var categories = _repository.GetCategories(type);
        if (categories.Count == 0)
            throw new InvalidOperationException("Категорії відсутні.");

        var table = new Table().Title("Категорії").Border(TableBorder.Rounded);
        table.AddColumn("№");
        table.AddColumn("Назва");
        for (var i = 0; i < categories.Count; i++)
            table.AddRow((i + 1).ToString(), categories[i].Name);
        AnsiConsole.Write(table);

        while (true)
        {
            var choice = AnsiConsole.Ask<int>("Оберіть номер категорії:", 1);
            if (choice >= 1 && choice <= categories.Count)
                return categories[choice - 1].Id;
            AnsiConsole.MarkupLine("[red]✗[/] Невірний номер категорії.");
        }
    }

    private void ShowCategoryListInternal(TransactionType type, string label)
    {
        var categories = _repository.GetCategories(type);
        var table = new Table().Title($"Категорії: {label}").Border(TableBorder.Rounded);
        table.AddColumn("ID");
        table.AddColumn("Назва");
        foreach (var category in categories)
            table.AddRow(category.Id.ToString(), category.Name);
        AnsiConsole.Write(table);
    }

    private static void Pause() =>
        AnsiConsole.Ask<string>("\n[dim]Натисніть Enter для продовження[/]", string.Empty);
}
