using System.Text.Json.Serialization;

namespace PR3_WPF.Models;

public sealed class PickupPointDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsActive { get; set; }

    [JsonIgnore]
    public string DisplayName => $"{Name} — {Address}";
}

public class OrderCheckoutRequest
{
    public string DeliveryMethod { get; set; } = "Pickup";
    public string? DeliveryAddress { get; set; }
    public int? PickupPointId { get; set; }
}

public sealed class BuyNowOrderRequest : OrderCheckoutRequest
{
    public int ClothingSizeId { get; set; }
    public int Quantity { get; set; }
}

public sealed class OrderCreatedDto
{
    public string Message { get; set; } = string.Empty;
    public int OrderId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public string DeliveryMethod { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
}
