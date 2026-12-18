using System.Net.Http;
using System.Net.Http.Json;
using System.IO;
using PR3_WPF.Models;

namespace PR3_WPF.Services;

public sealed partial class ApiClient
{
    public async Task<CartResponseDto> AddCartItemAsync(
        int clothingSizeId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<CartResponseDto>(
            HttpMethod.Post,
            "api/Cart/items",
            new AddCartItemRequest
            {
                ClothingSizeId = clothingSizeId,
                Quantity = quantity
            },
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }

    public async Task<List<FavoriteResponseDto>> GetFavoritesAsync(
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<List<FavoriteResponseDto>>(
            HttpMethod.Get,
            "api/Favorites",
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }

    public async Task AddFavoriteAsync(int clotheId, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(
            HttpMethod.Post,
            $"api/Favorites/{clotheId}",
            body: null,
            requiresAuth: true,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task RemoveFavoriteAsync(int clotheId, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(
            HttpMethod.Delete,
            $"api/Favorites/{clotheId}",
            body: null,
            requiresAuth: true,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task<List<ReviewResponseDto>> GetProductReviewsAsync(
        int clotheId,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<List<ReviewResponseDto>>(
            HttpMethod.Get,
            $"api/Reviews/product/{clotheId}",
            requiresAuth: false,
            cancellationToken: cancellationToken);
    }

    public async Task<ReviewSummaryDto> GetProductReviewSummaryAsync(
        int clotheId,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<ReviewSummaryDto>(
            HttpMethod.Get,
            $"api/Reviews/product/{clotheId}/summary",
            requiresAuth: false,
            cancellationToken: cancellationToken);
    }

    public async Task<List<ReviewResponseDto>> GetMyReviewsAsync(
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<List<ReviewResponseDto>>(
            HttpMethod.Get,
            "api/Reviews/my",
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }

    public async Task<ReviewResponseDto> SaveReviewAsync(
        int clotheId,
        SaveReviewRequest request,
        bool updateExisting,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<ReviewResponseDto>(
            updateExisting ? HttpMethod.Put : HttpMethod.Post,
            $"api/Reviews/{clotheId}",
            request,
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }

    public Uri? GetProductImageUri(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || _httpClient.BaseAddress is null)
            return null;

        // В БД хранится имя файла или относительный путь. На клиенте
        // используем только имя файла, чтобы не допустить выхода из /images.
        var normalized = imagePath.Replace('\\', '/');
        var fileName = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        if (string.IsNullOrWhiteSpace(fileName) || fileName is "." or "..")
            return null;

        var escapedFileName = Uri.EscapeDataString(fileName);
        return new Uri(_httpClient.BaseAddress, $"images/{escapedFileName}");
    }

    public async Task<byte[]?> GetProductImageBytesAsync(
        string? imagePath,
        CancellationToken cancellationToken = default)
    {
        var uri = GetProductImageUri(imagePath);
        if (uri is null)
            return null;

        using var response = await _httpClient.GetAsync(uri, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }
}
