using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PR3_WPF.Models;
using PR3_WPF.Services;

namespace PR3_WPF.Views;

public partial class AdminWindow : Window
{
    private readonly ApiClient _api;
    private readonly ObservableCollection<ClotheListDto> _products = new();
    private readonly ObservableCollection<CategoryDto> _categories = new();
    private readonly ObservableCollection<PickupPointDto> _pickupPoints = new();
    private readonly ObservableCollection<OrderSummaryDto> _orders = new();

    private int? _selectedProductId;
    private int? _selectedCategoryId;
    private int? _selectedPickupPointId;
    private int? _selectedOrderId;
    private int? _selectedSizeId;
    private bool _isLoadingProduct;
    private bool _isLoadingCategory;
    private bool _isLoadingPickupPoint;
    private bool _isLoadingOrder;

    public AdminWindow(ApiClient api)
    {
        InitializeComponent();
        _api = api;

        ProductsGrid.ItemsSource = _products;
        CategoriesGrid.ItemsSource = _categories;
        PickupPointsGrid.ItemsSource = _pickupPoints;
        OrdersGrid.ItemsSource = _orders;

        OrderStatusComboBox.ItemsSource = new[]
        {
            new AdminOrderStatusOption { Code = "Placed", Name = "Оформлен" },
            new AdminOrderStatusOption { Code = "Processing", Name = "В обработке" },
            new AdminOrderStatusOption { Code = "Shipped", Name = "Передан в доставку" },
            new AdminOrderStatusOption { Code = "ReadyForPickup", Name = "Готов к выдаче" },
            new AdminOrderStatusOption { Code = "Received", Name = "Получен" },
            new AdminOrderStatusOption { Code = "Cancelled", Name = "Отменён" }
        };

        AdminLoginText.Text = _api.CurrentUser?.Login ?? "Администратор";
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync(LoadAllAsync, "Загрузка административной панели");
    }

    private async Task LoadAllAsync()
    {
        await LoadCategoriesAsync();
        await LoadProductsAsync();
        await LoadPickupPointsAsync();
        await LoadOrdersAsync();

        if (_products.Count > 0)
        {
            ReviewsProductComboBox.ItemsSource = _products;
            ReviewsProductComboBox.SelectedIndex = 0;
            await LoadReviewsForSelectedProductAsync();
        }
    }

    // -------------------- ТОВАРЫ --------------------

    private async Task LoadProductsAsync(int? selectId = null)
    {
        var products = await _api.GetAdminProductsAsync();
        _products.Clear();
        foreach (var product in products)
            _products.Add(product);

        if (selectId.HasValue)
        {
            var item = _products.FirstOrDefault(x => x.Id == selectId.Value);
            _isLoadingProduct = true;
            try
            {
                ProductsGrid.SelectedItem = item;
            }
            finally
            {
                _isLoadingProduct = false;
            }
        }

        StatusText.Text = $"Товаров в каталоге: {_products.Count}";
    }

    private async void RefreshProducts_Click(object sender, RoutedEventArgs e)
        => await RunSafeAsync(() => LoadProductsAsync(), "Загрузка товаров");

    private void NewProduct_Click(object sender, RoutedEventArgs e)
    {
        _selectedProductId = null;
        ProductsGrid.SelectedItem = null;
        ClearProductForm();
        StatusText.Text = "Новый товар. Заполните поля и нажмите «Сохранить товар».";
    }

    private async void ProductsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingProduct || ProductsGrid.SelectedItem is not ClotheListDto product)
            return;

        await RunSafeAsync(() => LoadProductDetailsAsync(product.Id), "Загрузка товара");
    }

    private async Task LoadProductDetailsAsync(int id)
    {
        _isLoadingProduct = true;
        try
        {
            var product = await _api.GetAdminProductDetailsAsync(id);
            _selectedProductId = product.Id;
            ProductNameTextBox.Text = product.Name;
            ProductPriceTextBox.Text = product.Price.ToString("0.##", CultureInfo.CurrentCulture);
            ProductDescriptionTextBox.Text = product.Description;
            ProductCategoryComboBox.SelectedValue = product.CategoryId;
            ProductImagePathTextBox.Text = product.ImagePath ?? string.Empty;
            UnitsPerPackTextBox.Text = product.UnitsPerPack.ToString(CultureInfo.InvariantCulture);
            ProductAvailableCheckBox.IsChecked = product.IsAvailable;

            SizesGrid.ItemsSource = product.Sizes;
            _selectedSizeId = null;
            SizeLetterTextBox.Clear();
            SizeNumericTextBox.Clear();
            SizeQuantityTextBox.Clear();
            StatusText.Text = $"Выбран товар: {product.Name} (ID {product.Id})";
        }
        finally
        {
            _isLoadingProduct = false;
        }
    }

    private void ClearProductForm()
    {
        ProductNameTextBox.Clear();
        ProductPriceTextBox.Clear();
        ProductDescriptionTextBox.Clear();
        ProductCategoryComboBox.SelectedIndex = _categories.Count > 0 ? 0 : -1;
        ProductImagePathTextBox.Clear();
        UnitsPerPackTextBox.Text = "1";
        ProductAvailableCheckBox.IsChecked = true;
        SizesGrid.ItemsSource = null;
        _selectedSizeId = null;
        SizeLetterTextBox.Clear();
        SizeNumericTextBox.Clear();
        SizeQuantityTextBox.Clear();
    }

    private async void SaveProduct_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(ProductNameTextBox.Text))
                throw new InvalidOperationException("Введите название товара.");
            if (string.IsNullOrWhiteSpace(ProductDescriptionTextBox.Text))
                throw new InvalidOperationException("Введите описание товара.");
            if (!decimal.TryParse(ProductPriceTextBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var price) || price < 0)
                throw new InvalidOperationException("Укажите корректную неотрицательную цену.");
            if (ProductCategoryComboBox.SelectedValue is not int categoryId || categoryId <= 0)
                throw new InvalidOperationException("Выберите категорию товара.");
            if (!int.TryParse(UnitsPerPackTextBox.Text, out var unitsPerPack) || unitsPerPack < 1)
                throw new InvalidOperationException("Количество в упаковке должно быть не меньше 1.");

            var request = new AdminSaveClotheRequest
            {
                Name = ProductNameTextBox.Text.Trim(),
                Price = price,
                Description = ProductDescriptionTextBox.Text.Trim(),
                CategoryId = categoryId,
                ImagePath = string.IsNullOrWhiteSpace(ProductImagePathTextBox.Text)
                    ? null : ProductImagePathTextBox.Text.Trim(),
                UnitsPerPack = unitsPerPack,
                IsAvailable = ProductAvailableCheckBox.IsChecked == true
            };

            if (_selectedProductId.HasValue)
            {
                await _api.UpdateProductAsync(_selectedProductId.Value, request);
                var id = _selectedProductId.Value;
                await LoadProductsAsync(id);
                await LoadProductDetailsAsync(id);
                MessageBox.Show("Изменения товара сохранены.", "Товары", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                var newId = await _api.CreateProductAsync(request);
                await LoadProductsAsync(newId);
                await LoadProductDetailsAsync(newId);
                MessageBox.Show("Товар создан. Теперь добавьте необходимые размеры и остатки.",
                    "Товары", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }, "Сохранение товара");
    }

    private async void DeactivateProduct_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedProductId.HasValue)
        {
            MessageBox.Show("Сначала выберите товар.", "Товары", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var answer = MessageBox.Show("Снять выбранный товар с продажи? История заказов и отзывы сохранятся.",
            "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
            return;

        await RunSafeAsync(async () =>
        {
            await _api.DeactivateProductAsync(_selectedProductId.Value);
            await LoadProductsAsync(_selectedProductId);
            await LoadProductDetailsAsync(_selectedProductId.Value);
        }, "Снятие товара с продажи");
    }

    private async void UploadProductImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите фотографию товара",
            Filter = "Изображения (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != true)
            return;

        await RunSafeAsync(async () =>
        {
            var result = await _api.UploadProductImageAsync(dialog.FileName);
            ProductImagePathTextBox.Text = result.ImagePath;
            StatusText.Text = $"Изображение загружено: {result.FileName}";
        }, "Загрузка изображения");
    }

    private void SizesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SizesGrid.SelectedItem is not ClothingSizeDto size)
            return;

        _selectedSizeId = size.Id;
        SizeLetterTextBox.Text = size.LetterSize;
        SizeNumericTextBox.Text = size.NumericSize.ToString(CultureInfo.InvariantCulture);
        SizeQuantityTextBox.Text = size.Quantity.ToString(CultureInfo.InvariantCulture);
    }

    private async void AddSize_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedProductId.HasValue)
        {
            MessageBox.Show("Сначала сохраните и выберите товар.", "Размеры", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        await RunSafeAsync(async () =>
        {
            var letter = SizeLetterTextBox.Text.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(letter))
                throw new InvalidOperationException("Введите буквенный размер, например S, M или XL.");
            if (!int.TryParse(SizeNumericTextBox.Text, out var numericSize) || numericSize <= 0)
                throw new InvalidOperationException("Числовой размер должен быть положительным целым числом.");
            if (!int.TryParse(SizeQuantityTextBox.Text, out var quantity) || quantity < 0)
                throw new InvalidOperationException("Остаток должен быть целым неотрицательным числом.");

            await _api.CreateClothingSizeAsync(_selectedProductId.Value,
                new AdminCreateSizeRequest { LetterSize = letter, NumericSize = numericSize, Quantity = quantity });
            await LoadProductDetailsAsync(_selectedProductId.Value);
            StatusText.Text = "Размер добавлен.";
        }, "Добавление размера");
    }

    private async void SaveSizeQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedSizeId.HasValue)
        {
            MessageBox.Show("Выберите существующий размер в таблице.", "Остатки", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        await RunSafeAsync(async () =>
        {
            if (!int.TryParse(SizeQuantityTextBox.Text, out var quantity) || quantity < 0)
                throw new InvalidOperationException("Остаток должен быть целым неотрицательным числом.");

            await _api.UpdateClothingSizeQuantityAsync(_selectedSizeId.Value, quantity);
            if (_selectedProductId.HasValue)
            {
                await LoadProductsAsync(_selectedProductId);
                await LoadProductDetailsAsync(_selectedProductId.Value);
            }
            StatusText.Text = "Складской остаток обновлён.";
        }, "Изменение остатка");
    }

    // -------------------- КАТЕГОРИИ --------------------

    private async Task LoadCategoriesAsync()
    {
        var categories = await _api.GetAdminCategoriesAsync();
        _categories.Clear();
        foreach (var category in categories)
            _categories.Add(category);

        ProductCategoryComboBox.ItemsSource = _categories;
        if (_categories.Count > 0 && ProductCategoryComboBox.SelectedIndex < 0)
            ProductCategoryComboBox.SelectedIndex = 0;
        StatusText.Text = $"Категорий: {_categories.Count}";
    }

    private async void RefreshCategories_Click(object sender, RoutedEventArgs e)
        => await RunSafeAsync(LoadCategoriesAsync, "Загрузка категорий");

    private void NewCategory_Click(object sender, RoutedEventArgs e)
    {
        _selectedCategoryId = null;
        CategoriesGrid.SelectedItem = null;
        CategoryNameTextBox.Clear();
        CategoryDescriptionTextBox.Clear();
        CategoryActiveCheckBox.IsChecked = true;
    }

    private void CategoriesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingCategory || CategoriesGrid.SelectedItem is not CategoryDto category)
            return;

        _selectedCategoryId = category.Id;
        CategoryNameTextBox.Text = category.Name;
        CategoryDescriptionTextBox.Text = category.Description ?? string.Empty;
        CategoryActiveCheckBox.IsChecked = category.IsActive;
    }

    private async void SaveCategory_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(CategoryNameTextBox.Text))
                throw new InvalidOperationException("Введите название категории.");

            var request = new AdminSaveCategoryRequest
            {
                Name = CategoryNameTextBox.Text.Trim(),
                Description = string.IsNullOrWhiteSpace(CategoryDescriptionTextBox.Text)
                    ? null : CategoryDescriptionTextBox.Text.Trim(),
                IsActive = CategoryActiveCheckBox.IsChecked == true
            };

            if (_selectedCategoryId.HasValue)
                await _api.UpdateCategoryAsync(_selectedCategoryId.Value, request);
            else
                await _api.CreateCategoryAsync(request);

            await LoadCategoriesAsync();
            StatusText.Text = "Категория сохранена.";
        }, "Сохранение категории");
    }

    private async void DeactivateCategory_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedCategoryId.HasValue)
        {
            MessageBox.Show("Выберите категорию.", "Категории", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MessageBox.Show("Деактивировать выбранную категорию?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        await RunSafeAsync(async () =>
        {
            await _api.DeactivateCategoryAsync(_selectedCategoryId.Value);
            _selectedCategoryId = null;
            await LoadCategoriesAsync();
            NewCategory_Click(this, new RoutedEventArgs());
        }, "Деактивация категории");
    }

    // -------------------- ПВЗ --------------------

    private async Task LoadPickupPointsAsync()
    {
        var points = await _api.GetAdminPickupPointsAsync();
        _pickupPoints.Clear();
        foreach (var point in points)
            _pickupPoints.Add(point);
        StatusText.Text = $"Пунктов выдачи: {_pickupPoints.Count}";
    }

    private async void RefreshPickupPoints_Click(object sender, RoutedEventArgs e)
        => await RunSafeAsync(LoadPickupPointsAsync, "Загрузка ПВЗ");

    private void NewPickupPoint_Click(object sender, RoutedEventArgs e)
    {
        _selectedPickupPointId = null;
        PickupPointsGrid.SelectedItem = null;
        PickupNameTextBox.Clear();
        PickupAddressTextBox.Clear();
        PickupPhoneTextBox.Clear();
        PickupActiveCheckBox.IsChecked = true;
    }

    private void PickupPointsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingPickupPoint || PickupPointsGrid.SelectedItem is not PickupPointDto point)
            return;

        _selectedPickupPointId = point.Id;
        PickupNameTextBox.Text = point.Name;
        PickupAddressTextBox.Text = point.Address;
        PickupPhoneTextBox.Text = point.Phone ?? string.Empty;
        PickupActiveCheckBox.IsChecked = point.IsActive;
    }

    private async void SavePickupPoint_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(PickupNameTextBox.Text) || string.IsNullOrWhiteSpace(PickupAddressTextBox.Text))
                throw new InvalidOperationException("Заполните название и адрес ПВЗ.");

            var request = new AdminSavePickupPointRequest
            {
                Name = PickupNameTextBox.Text.Trim(),
                Address = PickupAddressTextBox.Text.Trim(),
                Phone = string.IsNullOrWhiteSpace(PickupPhoneTextBox.Text) ? null : PickupPhoneTextBox.Text.Trim(),
                IsActive = PickupActiveCheckBox.IsChecked == true
            };

            if (_selectedPickupPointId.HasValue)
                await _api.UpdatePickupPointAsync(_selectedPickupPointId.Value, request);
            else
                await _api.CreatePickupPointAsync(request);

            await LoadPickupPointsAsync();
            StatusText.Text = "Пункт выдачи сохранён.";
        }, "Сохранение ПВЗ");
    }

    private async void DeactivatePickupPoint_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedPickupPointId.HasValue)
        {
            MessageBox.Show("Выберите пункт выдачи.", "ПВЗ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MessageBox.Show("Деактивировать выбранный ПВЗ? Он перестанет отображаться покупателям.",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        await RunSafeAsync(async () =>
        {
            await _api.DeactivatePickupPointAsync(_selectedPickupPointId.Value);
            _selectedPickupPointId = null;
            await LoadPickupPointsAsync();
            NewPickupPoint_Click(this, new RoutedEventArgs());
        }, "Деактивация ПВЗ");
    }

    // -------------------- ЗАКАЗЫ --------------------

    private async Task LoadOrdersAsync()
    {
        var orders = await _api.GetAdminOrdersAsync();
        _orders.Clear();
        foreach (var order in orders)
            _orders.Add(order);
        StatusText.Text = $"Заказов: {_orders.Count}";
    }

    private async void RefreshOrders_Click(object sender, RoutedEventArgs e)
        => await RunSafeAsync(LoadOrdersAsync, "Загрузка заказов");

    private async void OrdersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingOrder || OrdersGrid.SelectedItem is not OrderSummaryDto order)
            return;

        await RunSafeAsync(() => LoadOrderDetailsAsync(order.Id), "Загрузка заказа");
    }

    private async Task LoadOrderDetailsAsync(int id)
    {
        _isLoadingOrder = true;
        try
        {
            var order = await _api.GetAdminOrderDetailsAsync(id);
            _selectedOrderId = order.Id;
            OrderDetailsItemsGridSet(order.Items);
            OrderDetailsText.Text =
                $"Заказ №{order.Id}\n" +
                $"Покупатель: {order.CustomerLogin ?? "не указан"} (ID {order.UserId})\n" +
                $"Дата: {order.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}\n" +
                $"Статус: {order.StatusLabel}\n" +
                $"Получение: {order.DeliveryMethodLabel}\n" +
                $"Адрес: {order.DeliveryAddress ?? "—"}\n" +
                $"ПВЗ: {order.PickupPointName ?? "—"} {order.PickupPointAddress ?? string.Empty}\n" +
                $"Итого: {order.TotalPrice:N2} ₽";
            OrderStatusComboBox.SelectedValue = order.Status;
            StatusText.Text = $"Выбран заказ №{order.Id}";
        }
        finally
        {
            _isLoadingOrder = false;
        }
    }

    private void OrderDetailsItemsGridSet(List<OrderItemHistoryDto> items)
    {
        OrderItemsGrid.ItemsSource = items;
    }

    private async void UpdateOrderStatus_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedOrderId.HasValue)
        {
            MessageBox.Show("Сначала выберите заказ.", "Заказы", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (OrderStatusComboBox.SelectedValue is not string status || string.IsNullOrWhiteSpace(status))
        {
            MessageBox.Show("Выберите новый статус.", "Заказы", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        await RunSafeAsync(async () =>
        {
            await _api.UpdateAdminOrderStatusAsync(_selectedOrderId.Value, status);
            await LoadOrdersAsync();
            await LoadOrderDetailsAsync(_selectedOrderId.Value);
            MessageBox.Show("Статус заказа обновлён.", "Заказы", MessageBoxButton.OK, MessageBoxImage.Information);
        }, "Изменение статуса заказа");
    }

    // -------------------- ОТЗЫВЫ --------------------

    private async void LoadReviews_Click(object sender, RoutedEventArgs e)
        => await RunSafeAsync(LoadReviewsForSelectedProductAsync, "Загрузка отзывов");

    private async Task LoadReviewsForSelectedProductAsync()
    {
        if (ReviewsProductComboBox.SelectedItem is not ClotheListDto product)
        {
            ReviewsGrid.ItemsSource = null;
            return;
        }

        var reviews = await _api.GetProductReviewsAsync(product.Id);
        ReviewsGrid.ItemsSource = reviews;
        StatusText.Text = $"Отзывов на товар «{product.Name}»: {reviews.Count}";
    }

    private async void DeleteReview_Click(object sender, RoutedEventArgs e)
    {
        if (ReviewsGrid.SelectedItem is not ReviewResponseDto review)
        {
            MessageBox.Show("Выберите отзыв для удаления.", "Отзывы", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MessageBox.Show($"Удалить отзыв пользователя {review.UserLogin} с оценкой {review.Rating}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        await RunSafeAsync(async () =>
        {
            await _api.DeleteAdminReviewAsync(review.Id);
            await LoadReviewsForSelectedProductAsync();
            MessageBox.Show("Отзыв удалён.", "Отзывы", MessageBoxButton.OK, MessageBoxImage.Information);
        }, "Удаление отзыва");
    }

    // -------------------- ОБЩИЕ МЕТОДЫ --------------------

    private async Task RunSafeAsync(Func<Task> action, string operation)
    {
        try
        {
            StatusText.Text = operation + "...";
            await action();
        }
        catch (Exception ex)
        {
            var message = ex is ApiException apiException
                ? $"{apiException.Message}\n\nHTTP: {(int)apiException.StatusCode} {apiException.StatusCode}"
                : ex.Message;
            StatusText.Text = operation + " — ошибка";
            MessageBox.Show(message, operation, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
