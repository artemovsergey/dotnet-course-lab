using System.Globalization;
using ExpenseTracker.Console;
using ExpenseTracker.Data;

var store = new ExpenseStore(Path.Combine(Environment.CurrentDirectory, "expenses.json"));

if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
{
    PrintHelp();
    return 0;
}

try
{
    switch (args[0])
    {
        case "seed":
            store.ReplaceAll(DbInitializer.SeedExpenses().Select(x => new Expense
            {
                Id = x.Id,
                Title = x.Title,
                Amount = x.Amount,
                Category = x.Category,
                SpentAt = x.SpentAt,
                CreatedAt = x.CreatedAt
            }));
            Console.WriteLine($"Демо-данные записаны в {store.Path}");
            return 0;

        case "add":
            if (args.Length < 4)
            {
                Console.Error.WriteLine("Нужно: add \"Название\" Сумма Категория [yyyy-MM-dd]");
                return 2;
            }

            var amount = ParseMoney(args[2]);
            var date = args.Length >= 5
                ? DateOnly.ParseExact(args[4], "yyyy-MM-dd", CultureInfo.InvariantCulture)
                : DateOnly.FromDateTime(DateTime.Today);
            var added = store.Add(args[1], amount, args[3], date);
            Console.WriteLine($"Добавлено: #{added.Id} {added.Title} — {added.Amount:0.00} руб., {added.Category}, {added.SpentAt:yyyy-MM-dd}");
            return 0;

        case "list":
            Console.WriteLine(ExpenseReport.RenderTable(store.Load()));
            return 0;

        case "report":
            Console.WriteLine(ExpenseReport.RenderSummary(store.Load()));
            return 0;

        default:
            Console.Error.WriteLine($"Неизвестная команда: {args[0]}");
            PrintHelp();
            return 2;
    }
}
catch (Exception ex) when (ex is ArgumentException or FormatException)
{
    Console.Error.WriteLine($"Ошибка: {ex.Message}");
    return 2;
}

static decimal ParseMoney(string value)
{
    if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var invariant))
    {
        return invariant;
    }

    if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.GetCultureInfo("ru-RU"), out var russian))
    {
        return russian;
    }

    throw new FormatException($"Не удалось разобрать сумму «{value}». Пример: 320 или 320,50");
}

static void PrintHelp()
{
    Console.WriteLine("""
        Учёт расходов — консольное приложение.

        Команды:
          dotnet run -- seed                         заполнить демо-данными
          dotnet run -- add "Кофе" 320 Еда           добавить трату
          dotnet run -- add "Книга" 1200 Учёба 2026-12-03
          dotnet run -- list                         показать таблицу
          dotnet run -- report                       итоги по категориям

        Файл данных: expenses.json в текущем каталоге.
        """);
}
