// Снимок кода из лекции для сверки. Не компилируется.

public sealed class Expense
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public decimal Amount { get; set; }
    public string Category { get; set; } = "";
    public DateOnly SpentAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public Expense Add(string title, decimal amount, string category,
    DateOnly spentAt)
{
    if (string.IsNullOrWhiteSpace(title))
        throw new ArgumentException(
            "Название не может быть пустым.", nameof(title));
    if (amount <= 0)
        throw new ArgumentException(
            "Сумма должна быть больше нуля.", nameof(amount));
    if (string.IsNullOrWhiteSpace(category))
        throw new ArgumentException(
            "Категория не может быть пустой.", nameof(category));

    var expenses = Load();
    var expense = new Expense
    {
        Id = expenses.Count == 0 ? 1 : expenses.Max(x => x.Id) + 1,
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

app.MapPost("/api/expenses", async (CreateExpenseRequest request,
    ExpenseDbContext db) =>
{
    var errors = Validate(request.Title, request.Amount, request.Category);
    if (errors.Count > 0)
        return Results.ValidationProblem(errors);

    var item = new Expense
    {
        Title = request.Title.Trim(),
        Amount = request.Amount,
        Category = request.Category.Trim(),
        SpentAt = request.SpentAt ?? DateOnly.FromDateTime(DateTime.Today),
        CreatedAt = DateTime.UtcNow
    };
    db.Expenses.Add(item);
    await db.SaveChangesAsync();

    var dto = new ExpenseDto(item.Id, item.Title, item.Amount,
        item.Category, item.SpentAt);
    return Results.Created($"/api/expenses/{item.Id}", dto);
});
