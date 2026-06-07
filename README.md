# PersonalFinanceApp (C#)

Консольний застосунок для моніторингу особистих доходів та витрат.  
Курсова робота: **C# + .NET 8 + SQLite + Spectre.Console**.

## Вимоги

- [.NET 8 SDK](https://dotnet.microsoft.com/download) або Visual Studio 2022
- Windows 10/11

## Запуск у Visual Studio

1. Відкрийте `csharp/PersonalFinanceApp.sln`
2. У Solution Explorer переконайтесь, що стартовий проєкт — **PersonalFinanceApp**
3. Натисніть **F5** (Debug) або **Ctrl+F5** (без відладки)

## Запуск з терміналу

```powershell
cd C:\Users\1dead\personal-finance-app\csharp\PersonalFinanceApp
dotnet run
```

## Структура проєкту (ООП)

```
PersonalFinanceApp/
├── Program.cs                 — точка входу
├── AppPaths.cs                — шляхи до data/
├── Models/                    — класи даних
│   ├── Transaction.cs
│   ├── Category.cs
│   ├── Budget.cs
│   └── TransactionType.cs
├── Data/
│   ├── IDatabaseRepository.cs — інтерфейс (абстракція)
│   └── DatabaseRepository.cs  — SQLite
├── Services/
│   └── ValidationService.cs   — валідація, dashboard
├── Reports/
│   └── ReportService.cs       — звіти в консолі
├── Export/
│   └── CsvExportService.cs    — експорт CSV
└── UI/
    └── ConsoleApplication.cs  — головне меню
```

## База даних

SQLite файл: `data/finance.db` (у корені personal-finance-app, спільний з Python-версією).

## Можливості

- Додавання / редагування / видалення доходів і витрат
- Категорії, фільтри, пошук
- Баланс, помісячні звіти, діаграми
- Місячні бюджети
- Експорт у CSV

## NuGet пакети

- Microsoft.Data.Sqlite
- Spectre.Console
