using System.Net;
using System.Net.Http;
using PR3_WPF.Models;

namespace PR3_WPF.Services;

public sealed partial class ApiClient
{
    public Task<List<PickupPointDto>> GetPickupPointsAsync(
        CancellationToken cancellationToken = default)
    {
        return SendAsync<List<PickupPointDto>>(
            HttpMethod.Get,
            "api/PickupPoints",
            requiresAuth: false,
            cancellationToken: cancellationToken);
    }

    public Task<OrderCreatedDto> CreateOrderFromCartAsync(
        OrderCheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<OrderCreatedDto>(
            HttpMethod.Post,
            "api/Orders/from-cart",
            request,
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }

    public Task<OrderCreatedDto> BuyNowAsync(
        BuyNowOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<OrderCreatedDto>(
            HttpMethod.Post,
            "api/Orders/buy-now",
            request,
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }
}
