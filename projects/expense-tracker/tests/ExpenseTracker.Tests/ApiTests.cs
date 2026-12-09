using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ExpenseTracker.Tests;

public sealed class ApiTests
{
    [Fact]
    public async Task Health_ReturnsOk()
    {
        using var app = new ApiFactory();
        var client = app.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("ok", body);
    }

    [Fact]
    public async Task List_ReturnsSeededExpenses()
    {
        using var app = new ApiFactory();
        var client = app.CreateClient();

        var items = await client.GetFromJsonAsync<List<ExpenseDto>>("/api/expenses");

        Assert.NotNull(items);
        Assert.NotEmpty(items);
        Assert.Contains(items, x => x.Category == "Еда");
    }

    [Fact]
    public async Task Create_ReturnsCreatedAndAppearsInList()
    {
        using var app = new ApiFactory();
        var client = app.CreateClient();
        var request = new CreateExpenseRequest("Чай", 150m, "Еда", new DateOnly(2026, 12, 7));

        var response = await client.PostAsJsonAsync("/api/expenses", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ExpenseDto>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);

        var items = await client.GetFromJsonAsync<List<ExpenseDto>>("/api/expenses");
        Assert.Contains(items!, x => x.Id == created.Id && x.Title == "Чай");
    }

    [Fact]
    public async Task Create_WithEmptyTitle_ReturnsValidationProblem()
    {
        using var app = new ApiFactory();
        var client = app.CreateClient();
        var request = new CreateExpenseRequest(" ", 150m, "Еда", null);

        var response = await client.PostAsJsonAsync("/api/expenses", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("title", body);
    }

    [Fact]
    public async Task MissingExpense_ReturnsNotFound()
    {
        using var app = new ApiFactory();
        var client = app.CreateClient();

        var response = await client.GetAsync("/api/expenses/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Summary_ReturnsTotalAndCategories()
    {
        using var app = new ApiFactory();
        var client = app.CreateClient();

        var summary = await client.GetFromJsonAsync<SummaryDto>("/api/expenses/summary");

        Assert.NotNull(summary);
        Assert.True(summary.Total > 0);
        Assert.NotEmpty(summary.ByCategory);
        Assert.Equal(1m, summary.ByCategory.Sum(x => x.Share), 2);
    }

    private sealed class ApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbPath =
            Path.Combine(Path.GetTempPath(), $"expenses-api-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = $"Data Source={_dbPath}"
                });
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (File.Exists(_dbPath))
            {
                File.Delete(_dbPath);
            }
        }
    }
}
