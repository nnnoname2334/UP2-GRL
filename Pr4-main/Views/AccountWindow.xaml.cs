using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using PR3_WPF.Models;
using PR3_WPF.Services;

namespace PR3_WPF.Views;

public partial class AccountWindow : Window
{
    private readonly ApiClient _api;
    private readonly ObservableCollection<OrderSummaryDto> _orders = new();
    private bool _isLoading;

    public AccountWindow(ApiClient api)
    {
        InitializeComponent();
        _api = api ?? throw new ArgumentNullException(nameof(api));
        OrdersItemsControl.ItemsSource = _orders;

        var user = _api.CurrentUser;
        LoginText.Text = user?.Login ?? "Пользователь";
        RoleText.Text = user?.Role == "Admin" ? "Администратор" : "Покупатель";
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadOrdersAsync();
    }

    private string GetSelectedSort()
    {
        return (SortComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "oldest"
            ? "oldest"
            : "newest";
    }

    private async Task LoadOrdersAsync()
    {
        if (!_api.IsAuthenticated)
        {
            StatusText.Text = "Сеанс авторизации завершён. Войдите в аккаунт снова.";
            _orders.Clear();
            UpdateEmptyState();
            return;
        }

        _isLoading = true;
        try
        {
            StatusText.Text = "Загружаем историю заказов...";
            var orders = await _api.GetMyOrdersAsync(GetSelectedSort());

            _orders.Clear();
            foreach (var order in orders)
                _orders.Add(order);

            OrdersCountText.Text = FormatOrdersCount(_orders.Count);
            StatusText.Text = _orders.Count == 0
                ? "У вас пока нет оформленных заказов."
                : $"Найдено заказов: {_orders.Count}. Выберите заказ, чтобы посмотреть состав и способ получения.";

            UpdateEmptyState();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось загрузить историю заказов.";
            ShowApiError(ex, "История заказов");
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void UpdateEmptyState()
    {
        EmptyPanel.Visibility = _orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        OrdersItemsControl.Visibility = _orders.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private static string FormatOrdersCount(int count)
    {
        var mod10 = count % 10;
        var mod100 = count % 100;
        var word = mod10 == 1 && mod100 != 11
            ? "заказ"
            : mod10 is >= 2 and <= 4 && (mod100 < 12 || mod100 > 14)
                ? "заказа"
                : "заказов";
        return $"{count} {word}";
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadOrdersAsync();
    }

    private async void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && !_isLoading)
            await LoadOrdersAsync();
    }

    private void OrderDetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int orderId })
            return;

        var detailsWindow = new OrderDetailsWindow(_api, orderId) { Owner = this };
        detailsWindow.ShowDialog();
    }

    private static void ShowApiError(Exception exception, string caption)
    {
        var message = exception is ApiException apiException
            ? $"{apiException.Message}\n\nHTTP: {(int)apiException.StatusCode} {apiException.StatusCode}"
            : exception.Message;

        MessageBox.Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
