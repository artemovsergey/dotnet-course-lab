namespace ExpenseTracker.Api;

public sealed record ExpenseDto(
    int Id,
    string Title,
    decimal Amount,
    string Category,
    DateOnly SpentAt);

public sealed record CreateExpenseRequest(
    string Title,
    decimal Amount,
    string Category,
    DateOnly? SpentAt);

public sealed record UpdateExpenseRequest(
    string Title,
    decimal Amount,
    string Category,
    DateOnly? SpentAt);

public sealed record CategoryTotal(string Category, decimal Amount, decimal Share);

public sealed record SummaryDto(decimal Total, IReadOnlyList<CategoryTotal> ByCategory);
