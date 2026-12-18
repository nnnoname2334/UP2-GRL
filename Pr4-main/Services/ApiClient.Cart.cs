using System.Net.Http;
using PR3_WPF.Models;

namespace PR3_WPF.Services;

public sealed partial class ApiClient
{
    public async Task<CartResponseDto> GetCartAsync(CancellationToken cancellationToken = default)
    {
        return await SendAsync<CartResponseDto>(
            HttpMethod.Get,
            "api/Cart",
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }

    public async Task<CartResponseDto> UpdateCartItemAsync(
        int itemId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<CartResponseDto>(
            HttpMethod.Put,
            $"api/Cart/items/{itemId}",
            new UpdateCartItemRequest { Quantity = quantity },
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }

    public async Task<CartResponseDto> RemoveCartItemAsync(
        int itemId,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<CartResponseDto>(
            HttpMethod.Delete,
            $"api/Cart/items/{itemId}",
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }

    public async Task ClearCartAsync(CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(
            HttpMethod.Delete,
            "api/Cart",
            body: null,
            requiresAuth: true,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task MoveFavoriteToCartAsync(
        int clotheId,
        int clothingSizeId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(
            HttpMethod.Post,
            $"api/Favorites/{clotheId}/move-to-cart",
            new AddCartItemRequest
            {
                ClothingSizeId = clothingSizeId,
                Quantity = quantity
            },
            requiresAuth: true,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);
    }
}

public sealed class UpdateCartItemRequest
{
    public int Quantity { get; set; }
}
