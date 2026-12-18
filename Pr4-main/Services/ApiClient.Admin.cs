using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PR3_WPF.Models;
using System.IO;
using System.Net.Http;

namespace PR3_WPF.Services;

public sealed partial class ApiClient
{
    public Task<List<ClotheListDto>> GetAdminProductsAsync(CancellationToken cancellationToken = default)
        => SendAsync<List<ClotheListDto>>(HttpMethod.Get, "api/Clothes", requiresAuth: true,
            cancellationToken: cancellationToken);

    public Task<ClotheDetailsDto> GetAdminProductDetailsAsync(int id, CancellationToken cancellationToken = default)
        => SendAsync<ClotheDetailsDto>(HttpMethod.Get, $"api/Clothes/{id}", requiresAuth: true,
            cancellationToken: cancellationToken);

    public async Task<int> CreateProductAsync(AdminSaveClotheRequest request, CancellationToken cancellationToken = default)
    {
        var result = await SendAsync<JsonElement>(HttpMethod.Post, "api/Clothes", request,
            requiresAuth: true, cancellationToken: cancellationToken);

        if (TryGetInt32(result, "id", out var id) || TryGetInt32(result, "Id", out id))
            return id;

        throw new ApiException(System.Net.HttpStatusCode.OK,
            "Товар создан, но API не вернул его идентификатор. Обновите список товаров.");
    }

    public async Task UpdateProductAsync(int id, AdminSaveClotheRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Put, $"api/Clothes/{id}", request,
            requiresAuth: true, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task DeactivateProductAsync(int id, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Delete, $"api/Clothes/{id}", null,
            requiresAuth: true, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task SetProductAvailabilityAsync(int id, bool isAvailable, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Put, $"api/Clothes/{id}/availability",
            new AdminUpdateAvailabilityRequest { IsAvailable = isAvailable }, requiresAuth: true, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task UpdateClothingSizeQuantityAsync(int sizeId, int quantity, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Put, $"api/Clothes/sizes/{sizeId}",
            new AdminUpdateQuantityRequest { Quantity = quantity }, requiresAuth: true, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task CreateClothingSizeAsync(int clotheId, AdminCreateSizeRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Post, $"api/Clothes/{clotheId}/sizes",
            request, requiresAuth: true, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public Task<List<CategoryDto>> GetAdminCategoriesAsync(CancellationToken cancellationToken = default)
        => SendAsync<List<CategoryDto>>(HttpMethod.Get, "api/Categories/admin/all", requiresAuth: true,
            cancellationToken: cancellationToken);

    public Task<CategoryDto> CreateCategoryAsync(AdminSaveCategoryRequest request, CancellationToken cancellationToken = default)
        => SendAsync<CategoryDto>(HttpMethod.Post, "api/Categories", request, requiresAuth: true,
            cancellationToken: cancellationToken);

    public async Task UpdateCategoryAsync(int id, AdminSaveCategoryRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Put, $"api/Categories/{id}", request,
            requiresAuth: true, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task DeactivateCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Delete, $"api/Categories/{id}", null,
            requiresAuth: true, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public Task<List<PickupPointDto>> GetAdminPickupPointsAsync(CancellationToken cancellationToken = default)
        => SendAsync<List<PickupPointDto>>(HttpMethod.Get, "api/PickupPoints/admin/all", requiresAuth: true,
            cancellationToken: cancellationToken);

    public Task<PickupPointDto> CreatePickupPointAsync(AdminSavePickupPointRequest request, CancellationToken cancellationToken = default)
        => SendAsync<PickupPointDto>(HttpMethod.Post, "api/PickupPoints", request, requiresAuth: true,
            cancellationToken: cancellationToken);

    public Task<PickupPointDto> UpdatePickupPointAsync(int id, AdminSavePickupPointRequest request, CancellationToken cancellationToken = default)
        => SendAsync<PickupPointDto>(HttpMethod.Put, $"api/PickupPoints/{id}", request, requiresAuth: true,
            cancellationToken: cancellationToken);

    public async Task DeactivatePickupPointAsync(int id, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Delete, $"api/PickupPoints/{id}", null,
            requiresAuth: true, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public Task<List<OrderSummaryDto>> GetAdminOrdersAsync(string? status = null, CancellationToken cancellationToken = default)
    {
        var url = "api/Orders/admin";
        if (!string.IsNullOrWhiteSpace(status))
            url += "?status=" + Uri.EscapeDataString(status);

        return SendAsync<List<OrderSummaryDto>>(HttpMethod.Get, url, requiresAuth: true,
            cancellationToken: cancellationToken);
    }

    public Task<OrderDetailsDto> GetAdminOrderDetailsAsync(int id, CancellationToken cancellationToken = default)
        => SendAsync<OrderDetailsDto>(HttpMethod.Get, $"api/Orders/admin/{id}", requiresAuth: true,
            cancellationToken: cancellationToken);

    public async Task UpdateAdminOrderStatusAsync(int id, string status, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Put, $"api/Orders/{id}/status",
            new AdminUpdateOrderStatusRequest { Status = status }, requiresAuth: true, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task DeleteAdminReviewAsync(int reviewId, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Delete, $"api/Reviews/admin/{reviewId}", null,
            requiresAuth: true, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task<ImageUploadResponseDto> UploadProductImageAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(AccessToken))
            throw new ApiException(System.Net.HttpStatusCode.Unauthorized, "Сначала войдите под администратором.");
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Выбранный файл не найден.", filePath);

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/Images/upload");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        using var form = new MultipartFormDataContent();
        await using var stream = File.OpenRead(filePath);
        using var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(GetImageContentType(filePath));
        form.Add(fileContent, "file", Path.GetFileName(filePath));
        request.Content = form;

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var uploaded = await response.Content.ReadFromJsonAsync<ImageUploadResponseDto>(_jsonOptions, cancellationToken);
        return uploaded ?? throw new ApiException(response.StatusCode, "API не вернул путь к загруженному изображению.");
    }

    private static string GetImageContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "application/octet-stream"
    };

    private static bool TryGetInt32(JsonElement element, string propertyName, out int value)
    {
        value = 0;
        return element.ValueKind == JsonValueKind.Object &&
               element.TryGetProperty(propertyName, out var property) &&
               property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out value);
    }
}
