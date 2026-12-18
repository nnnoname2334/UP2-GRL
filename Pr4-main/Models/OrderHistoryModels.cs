using System.Text.Json.Serialization;

namespace PR3_WPF.Models;

// DTO соответствует OrderSummaryDto из API.
public class OrderSummaryDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string? CustomerLogin { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public string? DeliveryMethod { get; set; }
    public string DeliveryMethodLabel { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public int TotalQuantity { get; set; }

    [JsonIgnore]
    public string CreatedAtDisplay => CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");

    [JsonIgnore]
    public string TotalPriceDisplay => $"{TotalPrice:N2} ₽";

    [JsonIgnore]
    public string ItemsCountDisplay => $"Товаров: {TotalQuantity}";
}

// DTO соответствует OrderItemHistoryDto из API.
public sealed class OrderItemHistoryDto
{
    public int Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
    public string LetterSize { get; set; } = string.Empty;
    public int NumericSize { get; set; }

    [JsonIgnore]
    public string SizeDisplay => $"{LetterSize} ({NumericSize})";
}

// DTO соответствует OrderDetailsDto из API.
public sealed class OrderDetailsDto : OrderSummaryDto
{
    public string? DeliveryAddress { get; set; }
    public int? PickupPointId { get; set; }
    public string? PickupPointName { get; set; }
    public string? PickupPointAddress { get; set; }
    public List<OrderItemHistoryDto> Items { get; set; } = new();
}
