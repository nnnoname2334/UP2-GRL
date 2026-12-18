using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO
{
    public class AddCartItemDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Необходимо выбрать размер товара.")]
        public int ClothingSizeId { get; set; }

        [Range(1, 10000, ErrorMessage = "Количество должно быть от 1 до 10000.")]
        public int Quantity { get; set; } = 1;
    }

    public class UpdateCartItemDto
    {
        [Range(1, 10000, ErrorMessage = "Количество должно быть от 1 до 10000.")]
        public int Quantity { get; set; }
    }

    public class CartItemResponseDto
    {
        public int Id { get; set; }
        public int ClothingSizeId { get; set; }
        public int ClotheId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public decimal UnitPrice { get; set; }
        public string LetterSize { get; set; } = string.Empty;
        public int NumericSize { get; set; }
        public int Quantity { get; set; }
        public int AvailableQuantity { get; set; }
        public decimal LineTotal { get; set; }
        public bool CanBePurchased { get; set; }
    }

    public class CartResponseDto
    {
        public List<CartItemResponseDto> Items { get; set; } = new();
        public int TotalQuantity { get; set; }
        public decimal TotalPrice { get; set; }
    }

    // Используется, когда пользователь переносит товар из избранного в корзину.
    public class MoveFavoriteToCartDto : AddCartItemDto
    {
    }
}
