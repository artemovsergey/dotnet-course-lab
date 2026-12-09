using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace ExpenseTracker.Avalonia;

public sealed record ExpenseDto(
    int Id,
    string Title,
    decimal Amount,
    string Category,
    DateOnly SpentAt)
{
    public string SpentAtText => SpentAt.ToString("dd.MM.yyyy");
    public string AmountText => Amount.ToString("N2") + " ₽";
}

public sealed record SummaryItemDto(string Category, decimal Amount, decimal Share)
{
    public string TotalText => Amount.ToString("N2") + " ₽";
    public string CountText => $"{(Share * 100):0.#}% от суммы";
}

public sealed record SummaryDto(
    decimal Total,
    IReadOnlyList<SummaryItemDto> ByCategory);

public sealed class ApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public ApiClient(string baseUrl)
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };
    }

    public async Task<IReadOnlyList<ExpenseDto>> GetExpensesAsync(string? category = null)
    {
        var url = string.IsNullOrWhiteSpace(category)
            ? "api/expenses"
            : $"api/expenses?category={Uri.EscapeDataString(category)}";
        return await _http.GetFromJsonAsync<List<ExpenseDto>>(url, JsonOptions) ?? [];
    }

    public async Task<SummaryDto> GetSummaryAsync()
        => await _http.GetFromJsonAsync<SummaryDto>("api/expenses/summary", JsonOptions)
           ?? new SummaryDto(0m, []);
}
