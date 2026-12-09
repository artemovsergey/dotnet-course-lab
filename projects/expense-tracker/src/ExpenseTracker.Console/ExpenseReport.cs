using ExpenseTracker.Data;

namespace ExpenseTracker.Console;

public static class ExpenseReport
{
    public static string RenderTable(IEnumerable<Expense> expenses)
    {
        var rows = expenses.OrderBy(x => x.SpentAt).ThenBy(x => x.Id).ToList();
        if (rows.Count == 0)
        {
            return "Пока нет ни одной траты. Добавьте: dotnet run -- add \"Кофе\" 320 Еда";
        }

        var lines = new List<string>
        {
            $"{"Дата",-12} {"Категория",-14} {"Название",-28} {"Сумма",10}",
            new string('-', 68)
        };

        foreach (var item in rows)
        {
            lines.Add($"{item.SpentAt:yyyy-MM-dd}   {Cut(item.Category, 14),-14} {Cut(item.Title, 28),-28} {item.Amount,10:0.00}");
        }

        lines.Add(new string('-', 68));
        lines.Add($"{"Итого",-57} {rows.Sum(x => x.Amount),10:0.00} руб.");
        return string.Join(Environment.NewLine, lines);
    }

    public static string RenderSummary(IEnumerable<Expense> expenses)
    {
        var rows = expenses.ToList();
        if (rows.Count == 0)
        {
            return "Сумма по категориям: данных нет.";
        }

        var total = rows.Sum(x => x.Amount);
        var lines = new List<string> { "Сумма по категориям:", "" };

        foreach (var group in rows
                     .GroupBy(x => x.Category)
                     .Select(g => new { Category = g.Key, Amount = g.Sum(x => x.Amount) })
                     .OrderByDescending(x => x.Amount))
        {
            var share = total == 0 ? 0 : group.Amount / total;
            lines.Add($"{group.Category,-16} {group.Amount,10:0.00} руб.  {share,6:P1}");
        }

        lines.Add("");
        lines.Add($"{"Всего", -16} {total,10:0.00} руб.");
        return string.Join(Environment.NewLine, lines);
    }

    private static string Cut(string value, int width) =>
        value.Length <= width ? value : value[..(width - 1)] + "…";
}
