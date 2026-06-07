using Microsoft.Data.Sqlite;
using PersonalFinanceApp.Models;

namespace PersonalFinanceApp.Data;

/// <summary>
/// Репозиторій для роботи з SQLite базою даних.
/// </summary>
public class DatabaseRepository : IDatabaseRepository
{
    private readonly string _connectionString;

    private static readonly (string Name, string Type)[] DefaultCategories =
    {
        ("Зарплата", "income"),
        ("Фріланс", "income"),
        ("Інвестиції", "income"),
        ("Інший дохід", "income"),
        ("Продукти", "expense"),
        ("Транспорт", "expense"),
        ("Житло", "expense"),
        ("Розваги", "expense"),
        ("Здоров'я", "expense"),
        ("Освіта", "expense"),
        ("Одяг", "expense"),
        ("Інша витрата", "expense"),
    };

    public DatabaseRepository(string? databasePath = null)
    {
        var path = databasePath ?? AppPaths.DatabaseFile;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ConnectionString;
    }

    public void Initialize()
    {
        using var connection = OpenConnection();
        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS categories (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL UNIQUE,
                type TEXT NOT NULL CHECK(type IN ('income', 'expense')),
                description TEXT
            );

            CREATE TABLE IF NOT EXISTS transactions (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                type TEXT NOT NULL CHECK(type IN ('income', 'expense')),
                amount REAL NOT NULL CHECK(amount > 0),
                category_id INTEGER NOT NULL,
                description TEXT NOT NULL DEFAULT '',
                transaction_date TEXT NOT NULL,
                created_at TEXT NOT NULL DEFAULT (datetime('now')),
                FOREIGN KEY (category_id) REFERENCES categories(id)
            );

            CREATE TABLE IF NOT EXISTS budgets (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                category_id INTEGER NOT NULL UNIQUE,
                limit_amount REAL NOT NULL CHECK(limit_amount > 0),
                period TEXT NOT NULL DEFAULT 'monthly',
                FOREIGN KEY (category_id) REFERENCES categories(id)
            );
            """);

        using var countCmd = connection.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM categories";
        var count = Convert.ToInt64(countCmd.ExecuteScalar());
        if (count == 0)
        {
            foreach (var (name, type) in DefaultCategories)
            {
                using var insert = connection.CreateCommand();
                insert.CommandText = "INSERT INTO categories (name, type) VALUES ($name, $type)";
                insert.Parameters.AddWithValue("$name", name);
                insert.Parameters.AddWithValue("$type", type);
                insert.ExecuteNonQuery();
            }
        }
    }

    public IReadOnlyList<Category> GetCategories(TransactionType? type = null)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, type, description FROM categories";
        if (type.HasValue)
        {
            command.CommandText += " WHERE type = $type";
            command.Parameters.AddWithValue("$type", type.Value.ToDbValue());
        }
        command.CommandText += " ORDER BY name";

        return ReadCategories(command);
    }

    public int AddCategory(string name, TransactionType type, string description = "")
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO categories (name, type, description)
            VALUES ($name, $type, $description);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$type", type.ToDbValue());
        command.Parameters.AddWithValue("$description", string.IsNullOrWhiteSpace(description) ? DBNull.Value : description.Trim());
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public bool DeleteCategory(int categoryId)
    {
        using var connection = OpenConnection();
        using var check = connection.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM transactions WHERE category_id = $id";
        check.Parameters.AddWithValue("$id", categoryId);
        if (Convert.ToInt64(check.ExecuteScalar()) > 0)
            return false;

        using var deleteBudget = connection.CreateCommand();
        deleteBudget.CommandText = "DELETE FROM budgets WHERE category_id = $id";
        deleteBudget.Parameters.AddWithValue("$id", categoryId);
        deleteBudget.ExecuteNonQuery();

        using var deleteCategory = connection.CreateCommand();
        deleteCategory.CommandText = "DELETE FROM categories WHERE id = $id";
        deleteCategory.Parameters.AddWithValue("$id", categoryId);
        deleteCategory.ExecuteNonQuery();
        return true;
    }

    public int AddTransaction(TransactionType type, decimal amount, int categoryId, string description, DateOnly date)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO transactions (type, amount, category_id, description, transaction_date)
            VALUES ($type, $amount, $categoryId, $description, $date);
            SELECT last_insert_rowid();
            """;
        AddTransactionParameters(command, type, amount, categoryId, description, date);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public void UpdateTransaction(int id, decimal amount, int categoryId, string description, DateOnly date)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE transactions
            SET amount = $amount, category_id = $categoryId, description = $description, transaction_date = $date
            WHERE id = $id
            """;
        command.Parameters.AddWithValue("$id", id);
        AddTransactionParameters(command, null, amount, categoryId, description, date, includeType: false);
        command.ExecuteNonQuery();
    }

    public void DeleteTransaction(int id)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM transactions WHERE id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public Transaction? GetTransaction(int id)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT t.id, t.type, t.amount, t.category_id, c.name, t.description, t.transaction_date, t.created_at
            FROM transactions t
            JOIN categories c ON c.id = t.category_id
            WHERE t.id = $id
            """;
        command.Parameters.AddWithValue("$id", id);
        return ReadTransactions(command).FirstOrDefault();
    }

    public IReadOnlyList<Transaction> ListTransactions(
        TransactionType? type = null,
        int? categoryId = null,
        DateOnly? dateFrom = null,
        DateOnly? dateTo = null,
        string? search = null)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        var sql = """
            SELECT t.id, t.type, t.amount, t.category_id, c.name, t.description, t.transaction_date, t.created_at
            FROM transactions t
            JOIN categories c ON c.id = t.category_id
            WHERE 1=1
            """;

        if (type.HasValue)
        {
            sql += " AND t.type = $type";
            command.Parameters.AddWithValue("$type", type.Value.ToDbValue());
        }
        if (categoryId.HasValue)
        {
            sql += " AND t.category_id = $categoryId";
            command.Parameters.AddWithValue("$categoryId", categoryId.Value);
        }
        if (dateFrom.HasValue)
        {
            sql += " AND t.transaction_date >= $dateFrom";
            command.Parameters.AddWithValue("$dateFrom", dateFrom.Value.ToString("yyyy-MM-dd"));
        }
        if (dateTo.HasValue)
        {
            sql += " AND t.transaction_date <= $dateTo";
            command.Parameters.AddWithValue("$dateTo", dateTo.Value.ToString("yyyy-MM-dd"));
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            sql += " AND (t.description LIKE $search OR c.name LIKE $search)";
            command.Parameters.AddWithValue("$search", $"%{search.Trim()}%");
        }

        sql += " ORDER BY t.transaction_date DESC, t.id DESC";
        command.CommandText = sql;
        return ReadTransactions(command);
    }

    public BalanceSummary GetBalance(DateOnly? dateFrom = null, DateOnly? dateTo = null)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        var sql = """
            SELECT type, COALESCE(SUM(amount), 0)
            FROM transactions
            WHERE 1=1
            """;
        if (dateFrom.HasValue)
        {
            sql += " AND transaction_date >= $dateFrom";
            command.Parameters.AddWithValue("$dateFrom", dateFrom.Value.ToString("yyyy-MM-dd"));
        }
        if (dateTo.HasValue)
        {
            sql += " AND transaction_date <= $dateTo";
            command.Parameters.AddWithValue("$dateTo", dateTo.Value.ToString("yyyy-MM-dd"));
        }
        sql += " GROUP BY type";
        command.CommandText = sql;

        var summary = new BalanceSummary();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var type = reader.GetString(0);
            var total = reader.GetDecimal(1);
            if (type == "income") summary.Income = total;
            else summary.Expense = total;
        }
        return summary;
    }

    public IReadOnlyList<CategoryTotal> GetCategoryTotals(
        TransactionType type,
        DateOnly? dateFrom = null,
        DateOnly? dateTo = null)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        var sql = """
            SELECT c.name, COALESCE(SUM(t.amount), 0)
            FROM categories c
            LEFT JOIN transactions t ON t.category_id = c.id AND t.type = $txType
            """;
        command.Parameters.AddWithValue("$txType", type.ToDbValue());

        if (dateFrom.HasValue)
        {
            sql += " AND t.transaction_date >= $dateFrom";
            command.Parameters.AddWithValue("$dateFrom", dateFrom.Value.ToString("yyyy-MM-dd"));
        }
        if (dateTo.HasValue)
        {
            sql += " AND t.transaction_date <= $dateTo";
            command.Parameters.AddWithValue("$dateTo", dateTo.Value.ToString("yyyy-MM-dd"));
        }

        sql += """
             WHERE c.type = $catType
             GROUP BY c.id, c.name
             HAVING COALESCE(SUM(t.amount), 0) > 0
             ORDER BY 2 DESC
            """;
        command.Parameters.AddWithValue("$catType", type.ToDbValue());
        command.CommandText = sql;

        var result = new List<CategoryTotal>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new CategoryTotal
            {
                Name = reader.GetString(0),
                Total = reader.GetDecimal(1)
            });
        }
        return result;
    }

    public IReadOnlyList<MonthlySummary> GetMonthlySummary(int year)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT strftime('%m', transaction_date), type, COALESCE(SUM(amount), 0)
            FROM transactions
            WHERE strftime('%Y', transaction_date) = $year
            GROUP BY 1, 2
            ORDER BY 1
            """;
        command.Parameters.AddWithValue("$year", year.ToString());

        var months = Enumerable.Range(1, 12).ToDictionary(
            m => m,
            m => new MonthlySummary { Month = m });
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var month = int.Parse(reader.GetString(0));
            var type = reader.GetString(1);
            var total = reader.GetDecimal(2);
            if (type == "income") months[month].Income = total;
            else months[month].Expense = total;
        }
        return months.Values.ToList();
    }

    public void SetBudget(int categoryId, decimal limitAmount)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO budgets (category_id, limit_amount)
            VALUES ($categoryId, $limit)
            ON CONFLICT(category_id) DO UPDATE SET limit_amount = excluded.limit_amount
            """;
        command.Parameters.AddWithValue("$categoryId", categoryId);
        command.Parameters.AddWithValue("$limit", limitAmount);
        command.ExecuteNonQuery();
    }

    public void DeleteBudget(int budgetId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM budgets WHERE id = $id";
        command.Parameters.AddWithValue("$id", budgetId);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<Budget> GetBudgets()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT b.id, b.category_id, c.name, b.limit_amount, b.period
            FROM budgets b
            JOIN categories c ON c.id = b.category_id
            ORDER BY c.name
            """;

        var result = new List<Budget>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Budget
            {
                Id = reader.GetInt32(0),
                CategoryId = reader.GetInt32(1),
                CategoryName = reader.GetString(2),
                LimitAmount = reader.GetDecimal(3),
                Period = reader.GetString(4)
            });
        }
        return result;
    }

    public decimal GetBudgetUsage(int categoryId, int year, int month)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COALESCE(SUM(amount), 0)
            FROM transactions
            WHERE category_id = $categoryId
              AND type = 'expense'
              AND strftime('%Y-%m', transaction_date) = $monthKey
            """;
        command.Parameters.AddWithValue("$categoryId", categoryId);
        command.Parameters.AddWithValue("$monthKey", $"{year:0000}-{month:00}");
        return Convert.ToDecimal(command.ExecuteScalar());
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static void ExecuteNonQuery(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static List<Category> ReadCategories(SqliteCommand command)
    {
        var result = new List<Category>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Category
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Type = TransactionTypeExtensions.FromDbValue(reader.GetString(2)),
                Description = reader.IsDBNull(3) ? null : reader.GetString(3)
            });
        }
        return result;
    }

    private static List<Transaction> ReadTransactions(SqliteCommand command)
    {
        var result = new List<Transaction>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Transaction
            {
                Id = reader.GetInt32(0),
                Type = TransactionTypeExtensions.FromDbValue(reader.GetString(1)),
                Amount = reader.GetDecimal(2),
                CategoryId = reader.GetInt32(3),
                CategoryName = reader.GetString(4),
                Description = reader.GetString(5),
                TransactionDate = DateOnly.Parse(reader.GetString(6)),
                CreatedAt = reader.GetString(7)
            });
        }
        return result;
    }

    private static void AddTransactionParameters(
        SqliteCommand command,
        TransactionType? type,
        decimal amount,
        int categoryId,
        string description,
        DateOnly date,
        bool includeType = true)
    {
        if (includeType && type.HasValue)
            command.Parameters.AddWithValue("$type", type.Value.ToDbValue());
        command.Parameters.AddWithValue("$amount", amount);
        command.Parameters.AddWithValue("$categoryId", categoryId);
        command.Parameters.AddWithValue("$description", description.Trim());
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
    }
}
