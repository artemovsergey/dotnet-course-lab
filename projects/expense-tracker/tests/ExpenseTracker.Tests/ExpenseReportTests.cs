using ExpenseTracker.Console;
using ExpenseTracker.Data;

namespace ExpenseTracker.Tests;

public sealed class ExpenseReportTests
{
    private static readonly List<Expense> Sample =
    [
        new() { Id = 1, Title = "Кофе", Amount = 320m, Category = "Еда", SpentAt = new(2026, 12, 1) },
        new() { Id = 2, Title = "Метро", Amount = 65m, Category = "Транспорт", SpentAt = new(2026, 12, 2) },
        new() { Id = 3, Title = "Обед", Amount = 540m, Category = "Еда", SpentAt = new(2026, 12, 5) }
    ];

    [Fact]
    public void Table_ContainsRowsAndTotal()
    {
        var text = ExpenseReport.RenderTable(Sample);

        Assert.Contains("Кофе", text);
        Assert.Contains("Метро", text);
        Assert.Contains("925.00", text);
        Assert.Contains("Итого", text);
    }

    [Fact]
    public void Summary_GroupsByCategory_AndShowsShare()
    {
        var text = ExpenseReport.RenderSummary(Sample);

        Assert.Contains("Еда", text);
        Assert.Contains("860.00", text);
        Assert.Contains("Транспорт", text);
        Assert.Contains("Всего", text);
    }

    [Fact]
    public void EmptyTable_ExplainsHowToAddFirstExpense()
    {
        var text = ExpenseReport.RenderTable([]);

        Assert.Contains("Пока нет ни одной траты", text);
        Assert.Contains("dotnet run -- add", text);
    }
}
