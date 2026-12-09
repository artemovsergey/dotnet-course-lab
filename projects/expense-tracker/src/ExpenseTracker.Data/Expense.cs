namespace ExpenseTracker.Data;

/// <summary>Одна трата: что купили, сколько, на что и когда.</summary>
public sealed class Expense
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public decimal Amount { get; set; }
    public string Category { get; set; } = "";
    public DateOnly SpentAt { get; set; } = new(2026, 12, 1);
    public DateTime CreatedAt { get; set; } = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
}
