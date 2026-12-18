using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using PR3_WPF.Models;
using PR3_WPF.Services;

namespace PR3_WPF.Views;

public partial class CheckoutWindow : Window
{
    private const decimal DeliveryMinimum = 600m;

    private readonly ApiClient _api;
    private readonly ObservableCollection<PickupPointDto> _pickupPoints = new();
    private readonly bool _isBuyNow;
    private readonly BuyNowOrderRequest? _buyNowRequest;
    private readonly string? _buyNowProductName;
    private readonly decimal _buyNowEstimatedTotal;
    private CartResponseDto? _cart;
    private bool _isInitializing;

    // Оформление всей корзины.
    public CheckoutWindow(ApiClient api)
    {
        InitializeComponent();
        _api = api ?? throw new ArgumentNullException(nameof(api));
        PickupPointComboBox.ItemsSource = _pickupPoints;
    }

    // Покупка одного выбранного размера напрямую из карточки товара.
    public CheckoutWindow(
        ApiClient api,
        int clothingSizeId,
        int quantity,
        string productName,
        decimal unitPrice) : this(api)
    {
        if (clothingSizeId <= 0)
            throw new ArgumentOutOfRangeException(nameof(clothingSizeId));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        _isBuyNow = true;
        _buyNowRequest = new BuyNowOrderRequest
        {
            ClothingSizeId = clothingSizeId,
            Quantity = quantity
        };
        _buyNowProductName = productName;
        _buyNowEstimatedTotal = unitPrice * quantity;
        Title = "Покупка товара — PR3 Market";
        IntroText.Text = "Проверьте выбранный товар и выберите способ получения.";
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _isInitializing = true;
        try
        {
            ConfirmButton.IsEnabled = false;
            StatusText.Text = "Загружаем данные для оформления...";

            if (_isBuyNow)
            {
                CartSummaryItemsControl.Visibility = Visibility.Collapsed;
                DirectItemText.Visibility = Visibility.Visible;
                DirectItemText.Text = $"{_buyNowProductName}\nКоличество: {_buyNowRequest!.Quantity} шт.\nЦена за единицу: {_buyNowEstimatedTotal / _buyNowRequest.Quantity:N2} ₽";
                TotalPriceText.Text = $"{_buyNowEstimatedTotal:N2} ₽";
            }
            else
            {
                _cart = await _api.GetCartAsync();
                if (_cart.Items.Count == 0)
                {
                    StatusText.Text = "Корзина пуста. Добавьте товары перед оформлением заказа.";
                    CartSummaryItemsControl.ItemsSource = Array.Empty<CartItemResponseDto>();
                    ConfirmButton.IsEnabled = false;
                    return;
                }

                CartSummaryItemsControl.ItemsSource = _cart.Items;
                TotalPriceText.Text = $"{_cart.TotalPrice:N2} ₽";
                PriceNoticeText.Text = "Итоговая стоимость и наличие будут повторно проверены сервером при подтверждении заказа.";
            }

            var estimatedTotal = _isBuyNow ? _buyNowEstimatedTotal : _cart!.TotalPrice;
            DeliveryRadioButton.IsEnabled = estimatedTotal >= DeliveryMinimum;
            DeliveryRuleText.Text = estimatedTotal < DeliveryMinimum
                ? "При сумме заказа меньше 600 ₽ доступен только самовывоз из ПВЗ."
                : "При сумме заказа от 600 ₽ можно выбрать доставку по адресу или самовывоз.";

            try
            {
                var points = await _api.GetPickupPointsAsync();
                _pickupPoints.Clear();
                foreach (var point in points.Where(p => p.IsActive))
                    _pickupPoints.Add(point);
            }
            catch (Exception ex)
            {
                PickupPointsStatusText.Text = "Не удалось загрузить список ПВЗ: " + ex.Message;
            }

            PickupPointComboBox.SelectedIndex = _pickupPoints.Count > 0 ? 0 : -1;
            PickupRadioButton.IsEnabled = _pickupPoints.Count > 0;
            PickupPointsStatusText.Text = _pickupPoints.Count == 0
                ? "Нет доступных ПВЗ. Администратор должен добавить или активировать пункт выдачи."
                : $"Доступно пунктов выдачи: {_pickupPoints.Count}.";

            if (PickupRadioButton.IsEnabled)
                PickupRadioButton.IsChecked = true;
            else if (DeliveryRadioButton.IsEnabled)
                DeliveryRadioButton.IsChecked = true;
            else
            {
                PickupPanel.Visibility = Visibility.Visible;
                DeliveryPanel.Visibility = Visibility.Collapsed;
                ConfirmButton.IsEnabled = false;
                StatusText.Text = "Невозможно оформить заказ: нет активных ПВЗ, а стоимость заказа меньше 600 ₽.";
                return;
            }

            ApplyDeliveryMethodPanel();
            ConfirmButton.IsEnabled = true;
            StatusText.Text = "Проверьте способ получения и подтвердите заказ.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось подготовить оформление заказа.";
            ShowApiError(ex, "Оформление заказа");
            ConfirmButton.IsEnabled = false;
        }
        finally
        {
            _isInitializing = false;
        }
    }

    private void DeliveryMethod_Checked(object sender, RoutedEventArgs e)
    {
        if (!_isInitializing)
            ApplyDeliveryMethodPanel();
    }

    private void ApplyDeliveryMethodPanel()
    {
        var isPickup = PickupRadioButton.IsChecked == true;
        PickupPanel.Visibility = isPickup ? Visibility.Visible : Visibility.Collapsed;
        DeliveryPanel.Visibility = isPickup ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_api.IsAuthenticated)
        {
            MessageBox.Show("Сначала войдите в аккаунт.", "Авторизация",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var isPickup = PickupRadioButton.IsChecked == true;
        OrderCheckoutRequest checkout;

        if (isPickup)
        {
            if (PickupPointComboBox.SelectedItem is not PickupPointDto selectedPoint)
            {
                MessageBox.Show("Выберите пункт выдачи.", "Оформление заказа",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            checkout = new OrderCheckoutRequest
            {
                DeliveryMethod = "Pickup",
                PickupPointId = selectedPoint.Id,
                DeliveryAddress = null
            };
        }
        else
        {
            var address = DeliveryAddressTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(address))
            {
                MessageBox.Show("Укажите адрес доставки.", "Оформление заказа",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                DeliveryAddressTextBox.Focus();
                return;
            }

            checkout = new OrderCheckoutRequest
            {
                DeliveryMethod = "Delivery",
                DeliveryAddress = address,
                PickupPointId = null
            };
        }

        ConfirmButton.IsEnabled = false;
        StatusText.Text = "Оформляем заказ...";

        try
        {
            OrderCreatedDto result;
            if (_isBuyNow)
            {
                var request = new BuyNowOrderRequest
                {
                    ClothingSizeId = _buyNowRequest!.ClothingSizeId,
                    Quantity = _buyNowRequest.Quantity,
                    DeliveryMethod = checkout.DeliveryMethod,
                    DeliveryAddress = checkout.DeliveryAddress,
                    PickupPointId = checkout.PickupPointId
                };
                result = await _api.BuyNowAsync(request);
            }
            else
            {
                result = await _api.CreateOrderFromCartAsync(checkout);
            }

            MessageBox.Show(
                $"Заказ №{result.OrderId} успешно оформлен.\n" +
                $"Статус: {result.StatusLabel}\n" +
                $"Сумма: {result.TotalPrice:N2} ₽",
                "Заказ оформлен", MessageBoxButton.OK, MessageBoxImage.Information);

            DialogResult = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось оформить заказ. Проверьте данные и попробуйте ещё раз.";
            ShowApiError(ex, "Ошибка оформления заказа");
            ConfirmButton.IsEnabled = true;
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private static void ShowApiError(Exception exception, string caption)
    {
        var message = exception is ApiException apiException
            ? $"{apiException.Message}\n\nHTTP: {(int)apiException.StatusCode} {apiException.StatusCode}"
            : exception.Message;

        MessageBox.Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
