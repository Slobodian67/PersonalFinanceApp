/*
 * Курсова робота: Розробка консольного застосунку для моніторингу особистих доходів та витрат
 * Мова: C#
 * Автор: [ПІБ]
 * Дата: 2026
 */

using PersonalFinanceApp.Data;
using PersonalFinanceApp.Export;
using PersonalFinanceApp.Reports;
using PersonalFinanceApp.Services;
using PersonalFinanceApp.UI;

try
{
    IDatabaseRepository repository = new DatabaseRepository();
    var validation = new ValidationService(repository);
    var dashboard = new DashboardService(repository);
    var reports = new ReportService(repository);
    var export = new CsvExportService(repository);

    var app = new ConsoleApplication(repository, validation, dashboard, reports, export);
    app.Run();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Критична помилка: {ex.Message}");
    Console.ResetColor();
}
