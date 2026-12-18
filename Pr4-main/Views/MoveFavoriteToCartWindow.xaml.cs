using System.Windows;
using System.Windows.Controls;
using PR3_WPF.Models;
using PR3_WPF.Services;

namespace PR3_WPF.Views;

public partial class MoveFavoriteToCartWindow : Window
{
    private readonly ClotheDetailsDto _product;
    private readonly ApiClient _api;

    public MoveFavoriteToCartWindow(ClotheDetailsDto product, ApiClient api)
    {
        InitializeComponent();
        _product = product ?? throw new ArgumentNullException(nameof(product));
        _api = api ?? throw new ArgumentNullException(nameof(api));

        ProductNameText.Text = product.Name;
        ProductPriceText.Text = $"{product.Price:N2} ₽";

        var availableSizes = product.Sizes.Where(size => size.Quantity > 0).ToList();
        SizeComboBox.ItemsSource = availableSizes;
        SizeComboBox.SelectedItem = availableSizes.FirstOrDefault();

        if (!product.IsAvailable || !product.CanBePurchased || availableSizes.Count == 0)
        {
            StatusText.Text = "Товар сейчас недоступен или отсутствует на складе.";
            MoveButton.IsEnabled = false;
        }
    }

    private void SizeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SizeComboBox.SelectedItem is ClothingSizeDto size)
            StatusText.Text = $"Доступно на складе: {size.Quantity} шт.";
    }

    private async void MoveButton_Click(object sender, RoutedEventArgs e)
    {
        if (SizeComboBox.SelectedItem is not ClothingSizeDto selectedSize)
        {
            StatusText.Text = "Выберите размер.";
            return;
        }

        if (!int.TryParse(QuantityTextBox.Text, out var quantity) || quantity < 1)
        {
            StatusText.Text = "Количество должно быть положительным целым числом.";
            return;
        }

        if (quantity > selectedSize.Quantity)
        {
            StatusText.Text = $"На складе доступно только {selectedSize.Quantity} шт.";
            return;
        }

        MoveButton.IsEnabled = false;
        try
        {
            await _api.MoveFavoriteToCartAsync(_product.Id, selectedSize.Id, quantity);
            MessageBox.Show("Товар перенесён в корзину, а из избранного удалён.",
                "Избранное", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            var message = ex is ApiException apiException
                ? $"{apiException.Message}\n\nHTTP: {(int)apiException.StatusCode} {apiException.StatusCode}"
                : ex.Message;
            StatusText.Text = message;
            MoveButton.IsEnabled = true;
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
