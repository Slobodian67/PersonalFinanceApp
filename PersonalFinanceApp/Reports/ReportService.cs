using PersonalFinanceApp.Data;
using PersonalFinanceApp.Models;
using Spectre.Console;

namespace PersonalFinanceApp.Reports;

/// <summary>
/// Формування звітів і таблиць у консолі.
/// </summary>
public class ReportService
{
    private readonly IDatabaseRepository _repository;

    private static readonly string[] MonthNames =
    [
        "", "Січень", "Лютий", "Березень", "Квітень", "Травень", "Червень",
        "Липень", "Серпень", "Вересень", "Жовтень", "Листопад", "Грудень"
    ];

    public ReportService(IDatabaseRepository repository)
    {
        _repository = repository;
    }

    public static string FormatMoney(decimal amount) =>
        $"{amount:N2} грн".Replace(",", " ").Replace(".", ",");

    public void ShowBalancePanel(DateOnly? dateFrom = null, DateOnly? dateTo = null)
    {
        var data = _repository.GetBalance(dateFrom, dateTo);
        var balanceStyle = data.Balance >= 0 ? "green" : "red";

        var panel = new Panel(new Rows(
            new Markup($"Дохід: [green]{FormatMoney(data.Income)}[/]"),
            new Markup($"Витрати: [red]{FormatMoney(data.Expense)}[/]"),
            new Markup($"Баланс: [{balanceStyle}]{FormatMoney(data.Balance)}[/]")
        ))
        {
            Header = new PanelHeader("Фінансовий підсумок"),
            Border = BoxBorder.Rounded
        };
        AnsiConsole.Write(panel);
    }

    public void ShowTransactionsTable(IReadOnlyList<Transaction> transactions)
    {
        if (transactions.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]![/] Записів не знайдено.");
            return;
        }

        var table = new Table().Title("Операції").Border(TableBorder.Rounded);
        table.AddColumn("ID");
        table.AddColumn("Тип");
        table.AddColumn(new TableColumn("Сума").RightAligned());
        table.AddColumn("Категорія");
        table.AddColumn("Опис");
        table.AddColumn("Дата");

        foreach (var tx in transactions)
        {
            var color = tx.Type == TransactionType.Income ? "green" : "red";
            table.AddRow(
                tx.Id.ToString(),
                $"[{color}]{tx.Type.ToDisplayName()}[/]",
                $"[{color}]{FormatMoney(tx.Amount)}[/]",
                tx.CategoryName,
                string.IsNullOrWhiteSpace(tx.Description) ? "—" : tx.Description,
                tx.TransactionDate.ToString("dd.MM.yyyy"));
        }

        AnsiConsole.Write(table);
    }

    public void ShowCategoryChart(TransactionType type, DateOnly? dateFrom = null, DateOnly? dateTo = null)
    {
        var totals = _repository.GetCategoryTotals(type, dateFrom, dateTo);
        if (totals.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]![/] Немає даних для побудови діаграми.");
            return;
        }

        var title = type == TransactionType.Income ? "Структура доходів" : "Структура витрат";
        var grandTotal = totals.Sum(t => t.Total);
        var maxTotal = totals.Max(t => t.Total);

        var table = new Table().Title(title).Border(TableBorder.Rounded);
        table.AddColumn("Категорія");
        table.AddColumn(new TableColumn("Сума").RightAligned());
        table.AddColumn(new TableColumn("Частка").RightAligned());
        table.AddColumn("Діаграма");

        foreach (var item in totals)
        {
            var share = grandTotal > 0 ? item.Total / grandTotal * 100 : 0;
            var width = maxTotal > 0 ? (int)(item.Total / maxTotal * 30) : 0;
            var bar = new string('█', width);
            var barColorName = type == TransactionType.Income ? "green" : "red";
            table.AddRow(item.Name, FormatMoney(item.Total), $"{share:F1}%", $"[{barColorName}]{bar}[/]");
        }

        AnsiConsole.Write(table);
    }

    public void ShowMonthlyReport(int year)
    {
        var summary = _repository.GetMonthlySummary(year);
        var table = new Table().Title($"Помісячний звіт за {year} рік").Border(TableBorder.Rounded);
        table.AddColumn("Місяць");
        table.AddColumn(new TableColumn("Дохід").RightAligned());
        table.AddColumn(new TableColumn("Витрати").RightAligned());
        table.AddColumn(new TableColumn("Баланс").RightAligned());

        decimal totalIncome = 0, totalExpense = 0;
        var hasData = false;

        foreach (var row in summary)
        {
            if (row.Income == 0 && row.Expense == 0)
                continue;

            hasData = true;
            var balanceStyle = row.Balance >= 0 ? "green" : "red";
            table.AddRow(
                MonthNames[row.Month],
                $"[green]{FormatMoney(row.Income)}[/]",
                $"[red]{FormatMoney(row.Expense)}[/]",
                $"[{balanceStyle}]{FormatMoney(row.Balance)}[/]");
            totalIncome += row.Income;
            totalExpense += row.Expense;
        }

        if (!hasData)
        {
            AnsiConsole.MarkupLine($"[yellow]![/] За {year} рік операцій немає.");
            return;
        }

        var totalBalance = totalIncome - totalExpense;
        var totalStyle = totalBalance >= 0 ? "green" : "red";
        table.AddEmptyRow();
        table.AddRow(
            "РАЗОМ",
            FormatMoney(totalIncome),
            FormatMoney(totalExpense),
            $"[{totalStyle}]{FormatMoney(totalBalance)}[/]");

        AnsiConsole.Write(table);
    }

    public void ShowBudgetStatus(DateOnly? reference = null)
    {
        var today = reference ?? DateOnly.FromDateTime(DateTime.Today);
        var budgets = _repository.GetBudgets();
        if (budgets.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]![/] Бюджети не налаштовані.");
            return;
        }

        var table = new Table()
            .Title($"Бюджети ({MonthNames[today.Month]} {today.Year})")
            .Border(TableBorder.Rounded);
        table.AddColumn("Категорія");
        table.AddColumn(new TableColumn("Ліміт").RightAligned());
        table.AddColumn(new TableColumn("Витрачено").RightAligned());
        table.AddColumn(new TableColumn("Залишок").RightAligned());
        table.AddColumn("Статус");

        foreach (var budget in budgets)
        {
            var spent = _repository.GetBudgetUsage(budget.CategoryId, today.Year, today.Month);
            var remaining = budget.LimitAmount - spent;
            string status;
            string remainingStyle;

            if (spent > budget.LimitAmount)
            {
                status = "[bold red]Перевищено![/]";
                remainingStyle = "red";
            }
            else if (spent >= budget.LimitAmount * 0.8m)
            {
                status = "[yellow]Майже вичерпано[/]";
                remainingStyle = "yellow";
            }
            else
            {
                status = "[green]OK[/]";
                remainingStyle = "green";
            }

            table.AddRow(
                budget.CategoryName,
                FormatMoney(budget.LimitAmount),
                FormatMoney(spent),
                $"[{remainingStyle}]{FormatMoney(remaining)}[/]",
                status);
        }

        AnsiConsole.Write(table);
    }

    public void ShowDashboard(DashboardStats stats)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var panel = new Panel(new Rows(
            new Markup($"Сьогодні: {today:dd.MM.yyyy}"),
            new Markup($"Місяць: {MonthNames[today.Month]}"),
            new Markup($"Дохід (місяць): [green]{FormatMoney(stats.MonthIncome)}[/]"),
            new Markup($"Витрати (місяць): [red]{FormatMoney(stats.MonthExpense)}[/]"),
            new Markup($"Баланс (місяць): {(stats.MonthBalance >= 0 ? "[green]" : "[red]")}{FormatMoney(stats.MonthBalance)}[/]"),
            new Markup($"Загальний баланс: {(stats.TotalBalance >= 0 ? "[green]" : "[red]")}{FormatMoney(stats.TotalBalance)}[/]"),
            new Markup($"Операцій у базі: {stats.TransactionCount}")
        ))
        {
            Header = new PanelHeader("Панель моніторингу"),
            Border = BoxBorder.Rounded
        };
        AnsiConsole.Write(panel);
    }
}
