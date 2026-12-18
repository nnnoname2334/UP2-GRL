using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using PR3_WPF.Models;
using PR3_WPF.Services;

namespace PR3_WPF.Views;

public partial class ProductDetailsWindow : Window
{
    private readonly ClotheDetailsDto _product;
    private readonly ApiClient _api;
    private readonly ObservableCollection<ReviewResponseDto> _reviews = new();
    private ReviewResponseDto? _myReview;
    private bool _isFavorite;

    public ProductDetailsWindow(ClotheDetailsDto product, ApiClient api)
    {
        InitializeComponent();

        _product = product ?? throw new ArgumentNullException(nameof(product));
        _api = api ?? throw new ArgumentNullException(nameof(api));
        ReviewsItemsControl.ItemsSource = _reviews;

        ImagePlaceholder.Content = product;
        CategoryText.Text = $"{product.CategoryName}    /    {product.Sku}";
        NameText.Text = product.Name;
        PriceText.Text = $"{product.Price:N2} ₽";
        DescriptionText.Text = product.Description;
        AvailabilityText.Text = product.CanBePurchased
            ? $"В наличии: {product.StockQuantity} шт."
            : "Товар временно недоступен для покупки";
        AvailabilityText.Foreground = product.CanBePurchased
            ? System.Windows.Media.Brushes.ForestGreen
            : System.Windows.Media.Brushes.Firebrick;

        SizeComboBox.ItemsSource = product.Sizes;
        SizeComboBox.SelectedItem = product.Sizes.FirstOrDefault(s => s.Quantity > 0);
        AddToCartButton.IsEnabled = product.CanBePurchased && product.Sizes.Any(s => s.Quantity > 0);
        BuyNowButton.IsEnabled = product.CanBePurchased && product.Sizes.Any(s => s.Quantity > 0);
        AuthenticatedActionsPanel.Visibility = api.IsAuthenticated ? Visibility.Visible : Visibility.Collapsed;
        GuestActionsNote.Visibility = api.IsAuthenticated ? Visibility.Collapsed : Visibility.Visible;
        ReviewEditorBorder.Visibility = api.IsAuthenticated ? Visibility.Visible : Visibility.Collapsed;

        Loaded += ProductDetailsWindow_Loaded;
    }

    private async void ProductDetailsWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadImageAsync();
        await LoadReviewsAsync();
        await LoadUserProductStateAsync();
    }

    private async Task LoadImageAsync()
    {
        if (string.IsNullOrWhiteSpace(_product.ImagePath))
            return;

        try
        {
            var bytes = await _api.GetProductImageBytesAsync(_product.ImagePath);
            if (bytes is null || bytes.Length == 0)
                return;

            using var stream = new MemoryStream(bytes);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();

            ProductImage.Source = bitmap;
            ImagePlaceholder.Visibility = Visibility.Collapsed;
        }
        catch
        {
            // Отсутствующее или недоступное изображение не должно мешать просмотру товара.
            ImagePlaceholder.Visibility = Visibility.Visible;
        }
    }

    private async Task LoadReviewsAsync()
    {
        try
        {
            var reviewsTask = _api.GetProductReviewsAsync(_product.Id);
            var summaryTask = _api.GetProductReviewSummaryAsync(_product.Id);
            await Task.WhenAll(reviewsTask, summaryTask);

            var reviews = await reviewsTask;
            var summary = await summaryTask;

            _reviews.Clear();
            foreach (var review in reviews)
                _reviews.Add(review);

            RatingText.Text = $"★ {summary.AverageRating:F2}";
            ReviewCountText.Text = $"{summary.ReviewCount} отзывов";
            ReviewsEmptyText.Visibility = _reviews.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            RatingDistributionText.Text = string.Join("     ", summary.Distribution
                .OrderByDescending(x => x.Rating)
                .Select(x => $"{x.Rating} ★ — {x.Count}"));
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось загрузить отзывы: " + ex.Message;
        }
    }

    private async Task LoadUserProductStateAsync()
    {
        if (!_api.IsAuthenticated)
            return;

        try
        {
            var favoritesTask = _api.GetFavoritesAsync();
            var myReviewsTask = _api.GetMyReviewsAsync();
            await Task.WhenAll(favoritesTask, myReviewsTask);

            _isFavorite = (await favoritesTask).Any(f => f.ClotheId == _product.Id);
            UpdateFavoriteButton();

            _myReview = (await myReviewsTask).FirstOrDefault(r => r.ClotheId == _product.Id);
            if (_myReview is not null)
            {
                ReviewEditorTitle.Text = "Изменить свой отзыв";
                MyReviewStatusText.Text = "Вы уже оставляли отзыв на этот товар. Можно изменить оценку и текст.";
                ReviewTextBox.Text = _myReview.Text;
                for (var i = 0; i < RatingComboBox.Items.Count; i++)
                {
                    if (RatingComboBox.Items[i] is ComboBoxItem item &&
                        int.TryParse(item.Tag?.ToString(), out var rating) && rating == _myReview.Rating)
                    {
                        RatingComboBox.SelectedIndex = i;
                        break;
                    }
                }
                SaveReviewButton.Content = "Сохранить изменения";
            }
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось загрузить личные данные: " + ex.Message;
        }
    }

    private void UpdateFavoriteButton()
    {
        FavoriteButton.Content = _isFavorite ? "Удалить из избранного" : "Добавить в избранное";
    }

    private async void AddToCartButton_Click(object sender, RoutedEventArgs e)
    {
        if (SizeComboBox.SelectedItem is not ClothingSizeDto selectedSize)
        {
            MessageBox.Show("Выберите размер товара.", "Корзина", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(QuantityTextBox.Text, out var quantity) || quantity < 1)
        {
            MessageBox.Show("Количество должно быть положительным целым числом.", "Корзина",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (quantity > selectedSize.Quantity)
        {
            MessageBox.Show($"На складе доступно только {selectedSize.Quantity} шт. выбранного размера.",
                "Недостаточно товара", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        AddToCartButton.IsEnabled = false;
        try
        {
            var cart = await _api.AddCartItemAsync(selectedSize.Id, quantity);
            StatusText.Text = $"В корзине: {cart.TotalQuantity} шт. на сумму {cart.TotalPrice:N2} ₽";
            MessageBox.Show("Товар добавлен в корзину.", "Корзина", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowApiError(ex, "Не удалось добавить товар в корзину");
        }
        finally
        {
            AddToCartButton.IsEnabled = _product.CanBePurchased && _product.Sizes.Any(s => s.Quantity > 0);
        }
    }

    private void BuyNowButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_api.IsAuthenticated)
        {
            MessageBox.Show("Для покупки необходимо войти в аккаунт.", "Авторизация",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (SizeComboBox.SelectedItem is not ClothingSizeDto selectedSize)
        {
            MessageBox.Show("Выберите размер товара.", "Покупка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(QuantityTextBox.Text, out var quantity) || quantity < 1)
        {
            MessageBox.Show("Количество должно быть положительным целым числом.", "Покупка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (quantity > selectedSize.Quantity)
        {
            MessageBox.Show($"На складе доступно только {selectedSize.Quantity} шт. выбранного размера.",
                "Недостаточно товара", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var checkoutWindow = new CheckoutWindow(
            _api,
            selectedSize.Id,
            quantity,
            _product.Name,
            _product.Price)
        {
            Owner = this
        };

        if (checkoutWindow.ShowDialog() == true)
            StatusText.Text = "Покупка оформлена.";
    }

    private async void FavoriteButton_Click(object sender, RoutedEventArgs e)
    {
        FavoriteButton.IsEnabled = false;
        try
        {
            if (_isFavorite)
            {
                await _api.RemoveFavoriteAsync(_product.Id);
                _isFavorite = false;
                StatusText.Text = "Товар удалён из избранного.";
            }
            else
            {
                await _api.AddFavoriteAsync(_product.Id);
                _isFavorite = true;
                StatusText.Text = "Товар добавлен в избранное.";
            }

            UpdateFavoriteButton();
        }
        catch (Exception ex)
        {
            ShowApiError(ex, "Избранное");
        }
        finally
        {
            FavoriteButton.IsEnabled = true;
        }
    }

    private async void SaveReviewButton_Click(object sender, RoutedEventArgs e)
    {
        var selectedRating = (RatingComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        if (!int.TryParse(selectedRating, out var rating) || rating is < 1 or > 5)
        {
            MessageBox.Show("Выберите оценку от 1 до 5.", "Отзыв", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var reviewText = ReviewTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(reviewText))
        {
            MessageBox.Show("Напишите текст отзыва.", "Отзыв", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (reviewText.Length > 2000)
        {
            MessageBox.Show("Отзыв не должен превышать 2000 символов.", "Отзыв", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SaveReviewButton.IsEnabled = false;
        try
        {
            await _api.SaveReviewAsync(
                _product.Id,
                new SaveReviewRequest { Rating = rating, Text = reviewText },
                updateExisting: _myReview is not null);

            MessageBox.Show(_myReview is null ? "Отзыв опубликован." : "Отзыв обновлён.",
                "Отзывы", MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadReviewsAsync();
            await LoadUserProductStateAsync();
        }
        catch (Exception ex)
        {
            ShowApiError(ex, "Не удалось сохранить отзыв");
        }
        finally
        {
            SaveReviewButton.IsEnabled = true;
        }
    }

    private static void ShowApiError(Exception exception, string caption)
    {
        var message = exception is ApiException apiException
            ? $"{apiException.Message}\n\nHTTP: {(int)apiException.StatusCode} {apiException.StatusCode}"
            : exception.Message;

        MessageBox.Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
