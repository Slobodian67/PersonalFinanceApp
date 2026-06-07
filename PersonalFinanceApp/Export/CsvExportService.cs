using System.Globalization;
using System.Text;
using PersonalFinanceApp.Data;
using PersonalFinanceApp.Models;

namespace PersonalFinanceApp.Export;

/// <summary>
/// Експорт фінансових операцій у CSV.
/// </summary>
public class CsvExportService
{
    private readonly IDatabaseRepository _repository;

    public CsvExportService(IDatabaseRepository repository)
    {
        _repository = repository;
    }

    public int ExportToCsv(string outputPath, DateOnly? dateFrom = null, DateOnly? dateTo = null)
    {
        var transactions = _repository.ListTransactions(dateFrom: dateFrom, dateTo: dateTo);
        var directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var builder = new StringBuilder();
        builder.AppendLine("ID;Тип;Сума;Категорія;Опис;Дата");
        foreach (var tx in transactions)
        {
            builder.Append(tx.Id).Append(';')
                .Append(tx.Type.ToDisplayName()).Append(';')
                .Append(tx.Amount.ToString("F2", CultureInfo.InvariantCulture)).Append(';')
                .Append(EscapeCsv(tx.CategoryName)).Append(';')
                .Append(EscapeCsv(tx.Description)).Append(';')
                .Append(tx.TransactionDate.ToString("yyyy-MM-dd"))
                .AppendLine();
        }

        File.WriteAllText(outputPath, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        return transactions.Count;
    }

    private static string EscapeCsv(string value) =>
        value.Contains(';') ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
}
