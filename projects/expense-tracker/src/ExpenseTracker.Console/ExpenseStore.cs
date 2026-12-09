using System.Text.Json;
using ExpenseTracker.Data;

namespace ExpenseTracker.Console;

public sealed class ExpenseStore(string path)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public string Path { get; } = path;

    public List<Expense> Load()
    {
        if (!File.Exists(Path))
        {
            return [];
        }

        var json = File.ReadAllText(Path);
        return JsonSerializer.Deserialize<List<Expense>>(json, JsonOptions) ?? [];
    }

    public void Save(IEnumerable<Expense> expenses)
    {
        var json = JsonSerializer.Serialize(expenses.ToList(), JsonOptions);
        File.WriteAllText(Path, json);
    }

    public Expense Add(string title, decimal amount, string category, DateOnly spentAt)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Название не может быть пустым.", nameof(title));
        }

        if (amount <= 0)
        {
            throw new ArgumentException("Сумма должна быть больше нуля.", nameof(amount));
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new ArgumentException("Категория не может быть пустой.", nameof(category));
        }

        var expenses = Load();
        var nextId = expenses.Count == 0 ? 1 : expenses.Max(x => x.Id) + 1;
        var expense = new Expense
        {
            Id = nextId,
            Title = title.Trim(),
            Amount = amount,
            Category = category.Trim(),
            SpentAt = spentAt,
            CreatedAt = DateTime.UtcNow
        };
        expenses.Add(expense);
        Save(expenses);
        return expense;
    }

    public void ReplaceAll(IEnumerable<Expense> expenses) => Save(expenses);
}
