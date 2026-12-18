using System.Net.Http;
using PR3_WPF.Models;

namespace PR3_WPF.Services;

public sealed partial class ApiClient
{
    /// <summary>
    /// Получает историю заказов текущего пользователя.
    /// sort: newest — сначала новые; oldest — сначала старые.
    /// </summary>
    public Task<List<OrderSummaryDto>> GetMyOrdersAsync(
        string sort = "newest",
        CancellationToken cancellationToken = default)
    {
        if (sort is not ("newest" or "oldest"))
            throw new ArgumentOutOfRangeException(nameof(sort), "Допустимые значения: newest или oldest.");

        return SendAsync<List<OrderSummaryDto>>(
            HttpMethod.Get,
            $"api/Orders/my?sort={Uri.EscapeDataString(sort)}",
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Получает подробности заказа текущего пользователя.
    /// API проверяет, что заказ принадлежит авторизованному пользователю.
    /// </summary>
    public Task<OrderDetailsDto> GetMyOrderDetailsAsync(
        int orderId,
        CancellationToken cancellationToken = default)
    {
        if (orderId <= 0)
            throw new ArgumentOutOfRangeException(nameof(orderId));

        return SendAsync<OrderDetailsDto>(
            HttpMethod.Get,
            $"api/Orders/my/{orderId}",
            requiresAuth: true,
            cancellationToken: cancellationToken);
    }
}
