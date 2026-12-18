using System.Text.Json.Serialization; 

namespace PR3_WPF.Models;

public sealed class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public sealed class CategoryFilterOption
{
    public int? Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class ClotheListDto
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public int UnitsPerPack { get; set; }
    public bool IsAvailable { get; set; }
    public int StockQuantity { get; set; }
    public bool CanBePurchased { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
}

public sealed class ClotheDetailsDto : ClotheListDto
{
    public int PurchaseCount { get; set; }
    public List<ClothingSizeDto> Sizes { get; set; } = new();
}

public sealed class ClothingSizeDto
{
    public int Id { get; set; }
    public string LetterSize { get; set; } = string.Empty;
    public int NumericSize { get; set; }
    public int Quantity { get; set; }

    [JsonIgnore]
    public string DisplayName => $"{LetterSize} ({NumericSize}) — в наличии: {Quantity}";
}

public sealed class LoginRequest
{
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class LoginResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = "Bearer";
}

public sealed class RegisterRequest
{
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? DeliveryAddress { get; set; }
}

public sealed class CurrentUserDto
{
    public string? Id { get; set; }
    public string? Login { get; set; }
    public string? Role { get; set; }
}