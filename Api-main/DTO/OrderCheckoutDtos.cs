using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO
{
    /// <summary>
    /// Общие данные получения заказа.
    /// DeliveryMethod принимает только Delivery или Pickup.
    /// </summary>
    public class OrderCheckoutDto
    {
        [Required]
        [RegularExpression("^(Delivery|Pickup)$", ErrorMessage = "Способ получения должен быть Delivery или Pickup.")]
        public string DeliveryMethod { get; set; } = "Pickup";

        [StringLength(500)]
        public string? DeliveryAddress { get; set; }

        public int? PickupPointId { get; set; }
    }

    /// <summary>Оформление одного товара напрямую.</summary>
    public class BuyNowOrderDto : OrderCheckoutDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Необходимо выбрать размер товара.")]
        public int ClothingSizeId { get; set; }

        [Range(1, 10000, ErrorMessage = "Количество должно быть от 1 до 10000.")]
        public int Quantity { get; set; } = 1;
    }

    public class OrderCreatedDto
    {
        public string Message { get; set; } = string.Empty;
        public int OrderId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; } = string.Empty;
        public string StatusLabel { get; set; } = string.Empty;
        public string DeliveryMethod { get; set; } = string.Empty;
        public decimal TotalPrice { get; set; }
    }
}
