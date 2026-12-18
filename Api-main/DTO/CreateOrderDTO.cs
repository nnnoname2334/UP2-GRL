using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO
{
    public class CreateOrderDto
    {
        [Required]
        public List<CreateOrderItemDto> Items { get; set; } = new();
    }

    public class CreateOrderItemDto
    {
        [Required]
        public int ClothingSizeId { get; set; }

        [Range(1, 100)]
        public int Quantity { get; set; }
    }
}
