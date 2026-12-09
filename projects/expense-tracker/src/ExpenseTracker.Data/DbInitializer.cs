namespace ExpenseTracker.Data;

public static class DbInitializer
{
    /// <summary>Демонстрационные данные. Даты фиксированы, чтобы скриншоты и тесты были воспроизводимы.</summary>
    public static IReadOnlyList<Expense> SeedExpenses() =>
    [
        new() { Id = 1, Title = "Кофе", Amount = 320m, Category = "Еда", SpentAt = new(2026, 12, 1) },
        new() { Id = 2, Title = "Метро", Amount = 65m, Category = "Транспорт", SpentAt = new(2026, 12, 2) },
        new() { Id = 3, Title = "Книга по C#", Amount = 1200m, Category = "Учёба", SpentAt = new(2026, 12, 3) },
        new() { Id = 4, Title = "Подписка на музыку", Amount = 299m, Category = "Сервисы", SpentAt = new(2026, 12, 4) },
        new() { Id = 5, Title = "Обед", Amount = 540m, Category = "Еда", SpentAt = new(2026, 12, 5) },
        new() { Id = 6, Title = "Такси", Amount = 780m, Category = "Транспорт", SpentAt = new(2026, 12, 6) }
    ];
}
