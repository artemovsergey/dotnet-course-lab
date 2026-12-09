using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ExpenseTracker.Avalonia;

public partial class MainWindow : Window
{
    private readonly ApiClient _api;
    private bool _ready;

    public MainWindow()
    {
        InitializeComponent();
        var baseUrl = Environment.GetEnvironmentVariable("EXPENSE_API_URL")
                      ?? "http://127.0.0.1:5199";
        _api = new ApiClient(baseUrl);
        ApiUrlText.Text = baseUrl;
        Opened += async (_, _) =>
        {
            _ready = true;
            await ReloadAsync();
        };
    }

    private string? SelectedCategory
    {
        get
        {
            if (CategoryFilter.SelectedItem is ComboBoxItem item
                && item.Content is string value
                && value != "Все категории")
            {
                return value;
            }
            return null;
        }
    }

    private async void OnFilterChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_ready)
        {
            await ReloadAsync();
        }
    }

    private async void OnRefreshClick(object? sender, RoutedEventArgs e)
        => await ReloadAsync();

    private async Task ReloadAsync()
    {
        try
        {
            RefreshButton.IsEnabled = false;
            StatusText.Text = "Загрузка…";

            var expenses = await _api.GetExpensesAsync(SelectedCategory);
            var summary = await _api.GetSummaryAsync();

            ExpensesList.ItemsSource = expenses;
            SummaryList.ItemsSource = summary.ByCategory
                .OrderByDescending(item => item.Amount)
                .ToList();

            TotalText.Text = summary.Total.ToString("N2") + " ₽";
            CountText.Text = expenses.Count.ToString();
            AverageText.Text = expenses.Count == 0
                ? "0,00 ₽"
                : (summary.Total / expenses.Count).ToString("N2") + " ₽";
            StatusText.Text = $"Данные API · {expenses.Count} строк · {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "API недоступен: " + ex.Message;
            TotalText.Text = "—";
            CountText.Text = "—";
            AverageText.Text = "—";
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }
}
