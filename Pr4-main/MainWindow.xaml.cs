using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PR3_WPF.Models;
using PR3_WPF.Services;
using PR3_WPF.Views;

namespace PR3_WPF;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<ClotheListDto> _products = new();

    public MainWindow()
    {
        InitializeComponent();
        ProductsItemsControl.ItemsSource = _products;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadInitialDataAsync();
    }

    private async Task LoadInitialDataAsync()
    {
        try
        {
            CatalogStatusText.Text = "Загрузка категорий и товаров...";
            var categories = await App.Api.GetCategoriesAsync();

            CategoryComboBox.Items.Clear();
            CategoryComboBox.Items.Add(new CategoryFilterOption { Id = null, Name = "Все категории" });
            foreach (var category in categories)
            {
                CategoryComboBox.Items.Add(new CategoryFilterOption
                {
                    Id = category.Id,
                    Name = category.Name
                });
            }
            CategoryComboBox.SelectedIndex = 0;

            await RefreshCatalogAsync();
        }
        catch (Exception ex)
        {
            CatalogStatusText.Text = "Не удалось загрузить каталог.";
            ShowApiError(ex, "Подключение к API");
        }
    }

    private async Task RefreshCatalogAsync()
    {
        try
        {
            CatalogStatusText.Text = "Загрузка товаров...";

            var selectedCategory = CategoryComboBox.SelectedItem as CategoryFilterOption;
            var minPrice = ParseOptionalPrice(MinPriceTextBox.Text, "Минимальная цена");
            var maxPrice = ParseOptionalPrice(MaxPriceTextBox.Text, "Максимальная цена");

            if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
            {
                MessageBox.Show("Минимальная цена не может быть больше максимальной.",
                    "Проверка фильтров", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var clothes = await App.Api.GetClothesAsync(
                SearchTextBox.Text,
                selectedCategory?.Id,
                minPrice,
                maxPrice);

            _products.Clear();
            foreach (var item in clothes)
                _products.Add(item);

            CatalogStatusText.Text = $"Найдено товаров: {_products.Count}";
        }
        catch (FormatException ex)
        {
            CatalogStatusText.Text = "Проверьте параметры фильтрации.";
            MessageBox.Show(ex.Message, "Проверка цены", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            CatalogStatusText.Text = "Ошибка загрузки каталога.";
            ShowApiError(ex, "Каталог товаров");
        }
    }

    private static decimal? ParseOptionalPrice(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out var price) || price < 0)
            throw new FormatException($"Поле «{fieldName}» должно содержать неотрицательное число.");

        return price;
    }

    private async void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await RefreshCatalogAsync();
        }
        catch (FormatException ex)
        {
            MessageBox.Show(ex.Message, "Проверка цены", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void SearchTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await RefreshCatalogAsync();
    }

    private async void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        SortBox.SelectedIndex = 0;
        SearchTextBox.Clear();
        MinPriceTextBox.Clear();
        MaxPriceTextBox.Clear();
        CategoryComboBox.SelectedIndex = 0;
        await RefreshCatalogAsync();
    }

    private void SortChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProductsItemsControl?.ItemsSource is null) return;
        var view = System.Windows.Data.CollectionViewSource.GetDefaultView(_products);
        view.SortDescriptions.Clear();
        if (SortBox.SelectedIndex > 0)
            view.SortDescriptions.Add(new System.ComponentModel.SortDescription(nameof(ClotheListDto.Price),
                SortBox.SelectedIndex == 1 ? System.ComponentModel.ListSortDirection.Ascending :
                System.ComponentModel.ListSortDirection.Descending));
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await RefreshCatalogAsync();
    }

    private async void CatalogProductImage_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Image image ||
            image.DataContext is not ClotheListDto product ||
            string.IsNullOrWhiteSpace(product.ImagePath))
            return;

        image.Loaded -= CatalogProductImage_Loaded;
        try
        {
            var bytes = await App.Api.GetProductImageBytesAsync(product.ImagePath);
            if (bytes is null || bytes.Length == 0)
                return;

            using var stream = new System.IO.MemoryStream(bytes);
            var bitmap = new System.Windows.Media.Imaging.BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            image.Source = bitmap;
            if (image.Parent is Grid grid) grid.Children[0].Visibility = Visibility.Collapsed;
        }
        catch
        {
            // Нет фотографии или файл недоступен: в карточке останется заглушка.
        }
    }

    private async void DetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int productId })
            return;

        try
        {
            var details = await App.Api.GetClotheDetailsAsync(productId);
            var window = new ProductDetailsWindow(details, App.Api) { Owner = this };
            window.ShowDialog();
        }
        catch (Exception ex)
        {
            ShowApiError(ex, "Информация о товаре");
        }
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new LoginWindow { Owner = this };
        if (window.ShowDialog() == true)
            UpdateAuthenticationPanel();
    }

    private void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new RegisterWindow { Owner = this };
        window.ShowDialog();
    }

    private async void AdminPanelButton_Click(object sender, RoutedEventArgs e)
    {
        if (App.Api.CurrentUser?.Role != "Admin")
        {
            MessageBox.Show("Панель доступна только администратору.", "Доступ запрещён",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var window = new AdminWindow(App.Api) { Owner = this };
        window.ShowDialog();
        await RefreshCatalogAsync();
    }

    private void OpenAccountButton_Click(object sender, RoutedEventArgs e)
    {
        if (!App.Api.IsAuthenticated)
        {
            MessageBox.Show("Для просмотра личного кабинета войдите в аккаунт.", "Личный кабинет",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var window = new AccountWindow(App.Api) { Owner = this };
        window.ShowDialog();
    }

    private void OpenCartButton_Click(object sender, RoutedEventArgs e)
    {
        if (!App.Api.IsAuthenticated)
        {
            MessageBox.Show("Для просмотра корзины войдите в аккаунт.", "Корзина",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var window = new CartWindow(App.Api) { Owner = this };
        window.ShowDialog();
    }

    private void OpenFavoritesButton_Click(object sender, RoutedEventArgs e)
    {
        if (!App.Api.IsAuthenticated)
        {
            MessageBox.Show("Для просмотра избранного войдите в аккаунт.", "Избранное",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var window = new FavoritesWindow(App.Api) { Owner = this };
        window.ShowDialog();
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        App.Api.Logout();
        UpdateAuthenticationPanel();
        MessageBox.Show("Вы вышли из аккаунта.", "Авторизация", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void UpdateAuthenticationPanel()
    {
        var user = App.Api.CurrentUser;
        var isAuthenticated = App.Api.IsAuthenticated && user is not null;
        GuestPanel.Visibility = isAuthenticated ? Visibility.Collapsed : Visibility.Visible;
        UserPanel.Visibility = isAuthenticated ? Visibility.Visible : Visibility.Collapsed;

        AdminPanelButton.Visibility = isAuthenticated && user!.Role == "Admin"
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (isAuthenticated)
        {
            UserNameText.Text = user!.Login ?? "Пользователь";
            UserRoleText.Text = user.Role == "Admin" ? "Администратор" : "Покупатель";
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
