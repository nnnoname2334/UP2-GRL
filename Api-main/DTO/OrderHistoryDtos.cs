namespace PR3_API.DTO
{
    public class OrderItemHistoryDto
    {
        public int Id { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal { get; set; }
        public string LetterSize { get; set; } = string.Empty;
        public int NumericSize { get; set; }
    }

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
    }

    public class OrderDetailsDto : OrderSummaryDto
    {
        public string? DeliveryAddress { get; set; }
        public int? PickupPointId { get; set; }
        public string? PickupPointName { get; set; }
        public string? PickupPointAddress { get; set; }
        public List<OrderItemHistoryDto> Items { get; set; } = new();
    }
}
