using System.Globalization;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var rows = new[]
{
    ("2026-12-01", "Еда", "Кофе", 320.00m),
    ("2026-12-02", "Транспорт", "Метро", 65.00m),
    ("2026-12-03", "Учёба", "Книга по C#", 1200.00m),
    ("2026-12-04", "Сервисы", "Подписка на музыку", 299.00m),
    ("2026-12-05", "Еда", "Обед", 540.00m),
    ("2026-12-06", "Транспорт", "Такси", 780.00m),
};
Console.WriteLine("Дата         Категория      Название                          Сумма");
Console.WriteLine(new string('-', 68));
foreach (var row in rows)
{
    Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
        "{0,-12} {1,-14} {2,-32} {3,7:0.00}", row.Item1, row.Item2, row.Item3, row.Item4));
}
Console.WriteLine(new string('-', 68));
Console.WriteLine($"Итого                                                         {rows.Sum(x => x.Item4),7:0.00} руб.");
