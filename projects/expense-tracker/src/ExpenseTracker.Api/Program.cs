using System.Text.Encodings.Web;
using ExpenseTracker.Api;
using ExpenseTracker.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ExpenseDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")
                      ?? "Data Source=expenses.db"));

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ExpenseDbContext>();
    db.Database.EnsureCreated();
    if (!db.Expenses.Any())
    {
        db.Expenses.AddRange(DbInitializer.SeedExpenses());
        db.SaveChanges();
    }
}

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "ExpenseTracker API v1");
    options.DocumentTitle = "ExpenseTracker API";
});
app.UseCors();

app.MapGet("/", () => Results.Redirect("/swagger"))
    .ExcludeFromDescription();

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "expense-tracker-api",
    time = DateTimeOffset.UtcNow
}))
.WithTags("Служебные")
.WithSummary("Проверка живости API");

var expenses = app.MapGroup("/api/expenses").WithTags("Расходы");

expenses.MapGet("/", async (
    ExpenseDbContext db,
    string? category,
    DateOnly? from,
    DateOnly? to) =>
{
    var query = db.Expenses.AsNoTracking().AsQueryable();
    if (!string.IsNullOrWhiteSpace(category))
    {
        query = query.Where(x => x.Category == category);
    }

    if (from is not null)
    {
        query = query.Where(x => x.SpentAt >= from);
    }

    if (to is not null)
    {
        query = query.Where(x => x.SpentAt <= to);
    }

    var items = await query
        .OrderByDescending(x => x.SpentAt)
        .ThenByDescending(x => x.Id)
        .Select(x => new ExpenseDto(x.Id, x.Title, x.Amount, x.Category, x.SpentAt))
        .ToListAsync();

    return Results.Ok(items);
})
.WithSummary("Список расходов")
.WithDescription("Фильтры: category, from, to (yyyy-MM-dd).");

expenses.MapGet("/{id:int}", async (int id, ExpenseDbContext db) =>
{
    var item = await db.Expenses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
    return item is null
        ? Results.NotFound(new { message = $"Расход #{id} не найден" })
        : Results.Ok(new ExpenseDto(item.Id, item.Title, item.Amount, item.Category, item.SpentAt));
})
.WithSummary("Один расход по идентификатору");

expenses.MapPost("/", async (CreateExpenseRequest request, ExpenseDbContext db) =>
{
    var errors = Validate(request.Title, request.Amount, request.Category);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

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

    var dto = new ExpenseDto(item.Id, item.Title, item.Amount, item.Category, item.SpentAt);
    return Results.Created($"/api/expenses/{item.Id}", dto);
})
.WithSummary("Создать расход");

expenses.MapPut("/{id:int}", async (int id, UpdateExpenseRequest request, ExpenseDbContext db) =>
{
    var errors = Validate(request.Title, request.Amount, request.Category);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    var item = await db.Expenses.FindAsync(id);
    if (item is null)
    {
        return Results.NotFound(new { message = $"Расход #{id} не найден" });
    }

    item.Title = request.Title.Trim();
    item.Amount = request.Amount;
    item.Category = request.Category.Trim();
    item.SpentAt = request.SpentAt ?? item.SpentAt;
    await db.SaveChangesAsync();

    return Results.Ok(new ExpenseDto(item.Id, item.Title, item.Amount, item.Category, item.SpentAt));
})
.WithSummary("Изменить расход");

expenses.MapDelete("/{id:int}", async (int id, ExpenseDbContext db) =>
{
    var item = await db.Expenses.FindAsync(id);
    if (item is null)
    {
        return Results.NotFound(new { message = $"Расход #{id} не найден" });
    }

    db.Expenses.Remove(item);
    await db.SaveChangesAsync();
    return Results.NoContent();
})
.WithSummary("Удалить расход");

expenses.MapGet("/summary", async (ExpenseDbContext db) =>
{
    var rows = await db.Expenses.AsNoTracking().ToListAsync();
    var total = rows.Sum(x => x.Amount);
    var byCategory = rows
        .GroupBy(x => x.Category)
        .Select(g => new CategoryTotal(
            g.Key,
            g.Sum(x => x.Amount),
            total == 0 ? 0 : Math.Round(g.Sum(x => x.Amount) / total, 4)))
        .OrderByDescending(x => x.Amount)
        .ToList();

    return Results.Ok(new SummaryDto(total, byCategory));
})
.WithSummary("Итоги по категориям");

app.Run();

static Dictionary<string, string[]> Validate(string title, decimal amount, string category)
{
    var errors = new Dictionary<string, string[]>();
    if (string.IsNullOrWhiteSpace(title))
    {
        errors["title"] = ["Название не может быть пустым."];
    }

    if (amount <= 0)
    {
        errors["amount"] = ["Сумма должна быть больше нуля."];
    }

    if (string.IsNullOrWhiteSpace(category))
    {
        errors["category"] = ["Категория не может быть пустой."];
    }

    return errors;
}

public partial class Program;
