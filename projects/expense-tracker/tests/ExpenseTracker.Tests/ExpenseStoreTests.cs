using ExpenseTracker.Console;

namespace ExpenseTracker.Tests;

public sealed class ExpenseStoreTests
{
    [Fact]
    public void Add_AssignsNextId_AndPersists()
    {
        var path = TempPath();
        try
        {
            var store = new ExpenseStore(path);
            var first = store.Add("Кофе", 320m, "Еда", new DateOnly(2026, 12, 1));
            var second = store.Add("Метро", 65m, "Транспорт", new DateOnly(2026, 12, 2));

            var loaded = store.Load();

            Assert.Equal(1, first.Id);
            Assert.Equal(2, second.Id);
            Assert.Equal(2, loaded.Count);
            Assert.Equal("Кофе", loaded[0].Title);
            Assert.Equal(320m, loaded[0].Amount);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Add_RejectsNonPositiveAmount()
    {
        var store = new ExpenseStore(TempPath());

        var error = Assert.Throws<ArgumentException>(() =>
            store.Add("Кофе", 0m, "Еда", new DateOnly(2026, 12, 1)));

        Assert.Contains("больше нуля", error.Message);
    }

    [Fact]
    public void Add_RejectsEmptyTitle()
    {
        var store = new ExpenseStore(TempPath());

        Assert.Throws<ArgumentException>(() =>
            store.Add("  ", 100m, "Еда", new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public void SaveAndLoad_PreservesCyrillic()
    {
        var path = TempPath();
        try
        {
            var store = new ExpenseStore(path);
            store.Add("Книга по C#", 1200m, "Учёба", new DateOnly(2026, 12, 3));

            var loaded = store.Load().Single();

            Assert.Equal("Книга по C#", loaded.Title);
            Assert.Equal("Учёба", loaded.Category);
            Assert.Equal(new DateOnly(2026, 12, 3), loaded.SpentAt);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string TempPath() =>
        Path.Combine(Path.GetTempPath(), $"expenses-{Guid.NewGuid():N}.json");
}
