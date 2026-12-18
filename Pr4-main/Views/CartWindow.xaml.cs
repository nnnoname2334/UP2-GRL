using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using PR3_WPF.Models;
using PR3_WPF.Services;

namespace PR3_WPF.Views;

public partial class CartWindow : Window
{
    private readonly ApiClient _api;
    private readonly ObservableCollection<CartItemResponseDto> _items = new();

    public CartWindow(ApiClient api)
    {
        InitializeComponent();
        _api = api ?? throw new ArgumentNullException(nameof(api));
        CartItemsControl.ItemsSource = _items;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) => await LoadCartAsync();

    private async Task LoadCartAsync()
    {
        try
        {
            StatusText.Text = "Загрузка корзины...";
            var cart = await _api.GetCartAsync();
            ApplyCart(cart);
            StatusText.Text = cart.Items.Count == 0
                ? "В корзине пока нет товаров."
                : $"Позиций: {cart.Items.Count}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось загрузить корзину.";
            ShowApiError(ex, "Корзина");
        }
    }

    private void ApplyCart(CartResponseDto cart)
    {
        _items.Clear();
        foreach (var item in cart.Items)
            _items.Add(item);

        EmptyText.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        TotalQuantityText.Text = $"Товаров: {cart.TotalQuantity}";
        TotalPriceText.Text = $"{cart.TotalPrice:N2} ₽";
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await LoadCartAsync();

    private async void CheckoutButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_api.IsAuthenticated)
        {
            MessageBox.Show("Для оформления заказа необходимо войти в аккаунт.", "Авторизация",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_items.Count == 0)
        {
            MessageBox.Show("Корзина пуста.", "Оформление заказа",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var checkoutWindow = new CheckoutWindow(_api) { Owner = this };
        if (checkoutWindow.ShowDialog() == true)
        {
            await LoadCartAsync();
            StatusText.Text = "Заказ оформлен. Корзина обновлена.";
        }
    }

    private async void UpdateQuantityButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: CartItemResponseDto item })
            return;

        if (item.Quantity < 1)
        {
            MessageBox.Show("Количество должно быть не меньше 1.", "Корзина",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (item.Quantity > item.AvailableQuantity)
        {
            MessageBox.Show($"На складе доступно только {item.AvailableQuantity} шт.", "Недостаточно товара",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var cart = await _api.UpdateCartItemAsync(item.Id, item.Quantity);
            ApplyCart(cart);
            StatusText.Text = "Количество обновлено.";
        }
        catch (Exception ex)
        {
            ShowApiError(ex, "Изменение количества");
            await LoadCartAsync();
        }
    }

    private async void RemoveItemButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: CartItemResponseDto item })
            return;

        try
        {
            var cart = await _api.RemoveCartItemAsync(item.Id);
            ApplyCart(cart);
            StatusText.Text = "Товар удалён из корзины.";
        }
        catch (Exception ex)
        {
            ShowApiError(ex, "Удаление товара");
        }
    }

    private async void ClearCartButton_Click(object sender, RoutedEventArgs e)
    {
        if (_items.Count == 0)
            return;

        var answer = MessageBox.Show("Удалить все товары из корзины?", "Очистка корзины",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
            return;

        try
        {
            await _api.ClearCartAsync();
            ApplyCart(new CartResponseDto());
            StatusText.Text = "Корзина очищена.";
        }
        catch (Exception ex)
        {
            ShowApiError(ex, "Очистка корзины");
        }
    }

    private async void CartImage_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Image image ||
            image.DataContext is not CartItemResponseDto item ||
            string.IsNullOrWhiteSpace(item.ImagePath))
            return;

        image.Loaded -= CartImage_Loaded;
        try
        {
            var bytes = await _api.GetProductImageBytesAsync(item.ImagePath);
            if (bytes is null || bytes.Length == 0)
                return;

            using var stream = new MemoryStream(bytes);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            image.Source = bitmap;
        }
        catch
        {
            // Отсутствие фото не мешает работе корзины.
        }
    }

    private static void ShowApiError(Exception exception, string caption)
    {
        var message = exception is ApiException apiException
            ? $"{apiException.Message}\n\nHTTP: {(int)apiException.StatusCode} {apiException.StatusCode}"
            : exception.Message;

        MessageBox.Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
