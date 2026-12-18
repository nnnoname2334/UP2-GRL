using System.Windows;
using PR3_WPF.Models;
using PR3_WPF.Services;

namespace PR3_WPF.Views;

public partial class OrderDetailsWindow : Window
{
    private readonly ApiClient _api;
    private readonly int _orderId;

    public OrderDetailsWindow(ApiClient api, int orderId)
    {
        InitializeComponent();
        _api = api ?? throw new ArgumentNullException(nameof(api));
        _orderId = orderId > 0 ? orderId : throw new ArgumentOutOfRangeException(nameof(orderId));
        OrderNumberText.Text = $"Заказ №{_orderId}";
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadDetailsAsync();
    }

    private async Task LoadDetailsAsync()
    {
        try
        {
            StatusMessageText.Text = "Загрузка подробностей заказа...";
            var details = await _api.GetMyOrderDetailsAsync(_orderId);
            DisplayDetails(details);
            StatusMessageText.Text = "Данные заказа загружены.";
        }
        catch (Exception ex)
        {
            StatusMessageText.Text = "Не удалось загрузить заказ.";
            ShowApiError(ex, "Подробности заказа");
        }
    }

    private void DisplayDetails(OrderDetailsDto details)
    {
        OrderNumberText.Text = $"Заказ №{details.Id}";
        OrderDateText.Text = details.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        StatusText.Text = string.IsNullOrWhiteSpace(details.StatusLabel)
            ? details.Status
            : details.StatusLabel;
        DeliveryMethodText.Text = details.DeliveryMethodLabel;
        TotalPriceText.Text = $"{details.TotalPrice:N2} ₽";
        TotalQuantityText.Text = $"Количество товаров: {details.TotalQuantity}";

        DeliveryDetailsText.Text = details.DeliveryMethod switch
        {
            "Delivery" => string.IsNullOrWhiteSpace(details.DeliveryAddress)
                ? "Адрес доставки не указан. Это может быть старый заказ."
                : $"Доставка по адресу:\n{details.DeliveryAddress}",
            "Pickup" => BuildPickupDescription(details),
            _ => "Способ получения не был сохранён для этого заказа."
        };

        OrderItemsControl.ItemsSource = details.Items;
    }

    private static string BuildPickupDescription(OrderDetailsDto details)
    {
        var name = details.PickupPointName;
        var address = details.PickupPointAddress;

        if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(address))
            return "Самовывоз из ПВЗ. Данные пункта выдачи для этого заказа не сохранены.";

        return $"Самовывоз из пункта выдачи:\n{name}\n{address}";
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private static void ShowApiError(Exception exception, string caption)
    {
        var message = exception is ApiException apiException
            ? $"{apiException.Message}\n\nHTTP: {(int)apiException.StatusCode} {apiException.StatusCode}"
            : exception.Message;

        MessageBox.Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
