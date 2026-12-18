using System.Text.Json.Serialization;

namespace PR3_WPF.Models;

public sealed class AddCartItemRequest
{
    public int ClothingSizeId { get; set; }
    public int Quantity { get; set; }
}

public sealed class CartItemResponseDto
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

public sealed class CartResponseDto
{
    public List<CartItemResponseDto> Items { get; set; } = new();
    public int TotalQuantity { get; set; }
    public decimal TotalPrice { get; set; }
}

public sealed class FavoriteResponseDto
{
    public int Id { get; set; }
    public int ClotheId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? ImagePath { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public int StockQuantity { get; set; }
    public bool CanBePurchased { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class SaveReviewRequest
{
    public int Rating { get; set; }
    public string Text { get; set; } = string.Empty;
}

public sealed class ReviewResponseDto
{
    public int Id { get; set; }
    public int ClotheId { get; set; }
    public int Rating { get; set; }
    public string Text { get; set; } = string.Empty;
    public string UserLogin { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    [JsonIgnore]
    public string RatingDisplay => new string('★', Math.Clamp(Rating, 0, 5)) + new string('☆', 5 - Math.Clamp(Rating, 0, 5));

    [JsonIgnore]
    public string CreatedAtDisplay => CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
}

public sealed class RatingCountDto
{
    public int Rating { get; set; }
    public int Count { get; set; }
}

public sealed class ReviewSummaryDto
{
    public int ClotheId { get; set; }
    public decimal AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public List<RatingCountDto> Distribution { get; set; } = new();
}
