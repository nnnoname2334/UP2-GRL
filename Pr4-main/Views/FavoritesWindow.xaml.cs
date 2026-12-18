using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using PR3_WPF.Models;
using PR3_WPF.Services;

namespace PR3_WPF.Views;

public partial class FavoritesWindow : Window
{
    private readonly ApiClient _api;
    private readonly ObservableCollection<FavoriteResponseDto> _favorites = new();

    public FavoritesWindow(ApiClient api)
    {
        InitializeComponent();
        _api = api ?? throw new ArgumentNullException(nameof(api));
        FavoritesItemsControl.ItemsSource = _favorites;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) => await LoadFavoritesAsync();

    private async Task LoadFavoritesAsync()
    {
        try
        {
            StatusText.Text = "Загрузка избранного...";
            var items = await _api.GetFavoritesAsync();

            _favorites.Clear();
            foreach (var item in items)
                _favorites.Add(item);

            EmptyText.Visibility = _favorites.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            StatusText.Text = $"Сохранено товаров: {_favorites.Count}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось загрузить избранное.";
            ShowApiError(ex, "Избранное");
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await LoadFavoritesAsync();

    private async void RemoveFavoriteButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: FavoriteResponseDto favorite })
            return;

        try
        {
            await _api.RemoveFavoriteAsync(favorite.ClotheId);
            _favorites.Remove(favorite);
            EmptyText.Visibility = _favorites.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            StatusText.Text = "Товар удалён из избранного.";
        }
        catch (Exception ex)
        {
            ShowApiError(ex, "Удаление из избранного");
        }
    }

    private async void MoveToCartButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: FavoriteResponseDto favorite })
            return;

        try
        {
            var details = await _api.GetClotheDetailsAsync(favorite.ClotheId);
            var dialog = new MoveFavoriteToCartWindow(details, _api) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                await LoadFavoritesAsync();
                StatusText.Text = "Товар перенесён в корзину.";
            }
        }
        catch (Exception ex)
        {
            ShowApiError(ex, "Перенос в корзину");
        }
    }

    private async void DetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: FavoriteResponseDto favorite })
            return;

        try
        {
            var details = await _api.GetClotheDetailsAsync(favorite.ClotheId);
            var dialog = new ProductDetailsWindow(details, _api) { Owner = this };
            dialog.ShowDialog();
            await LoadFavoritesAsync();
        }
        catch (Exception ex)
        {
            ShowApiError(ex, "Информация о товаре");
        }
    }

    private async void FavoriteImage_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Image image ||
            image.DataContext is not FavoriteResponseDto favorite ||
            string.IsNullOrWhiteSpace(favorite.ImagePath))
            return;

        image.Loaded -= FavoriteImage_Loaded;
        try
        {
            var bytes = await _api.GetProductImageBytesAsync(favorite.ImagePath);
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
            // Фото может отсутствовать — оставляем заглушку.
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
