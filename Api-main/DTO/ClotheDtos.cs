using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO
{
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

    public class ClotheDetailsDto : ClotheListDto
    {
        public int PurchaseCount { get; set; }
        public List<ClothingSizeResponseDto> Sizes { get; set; } = new();
    }

    public class ClothingSizeResponseDto
    {
        public int Id { get; set; }
        public string LetterSize { get; set; } = string.Empty;
        public int NumericSize { get; set; }
        public int Quantity { get; set; }
    }

    public class CreateClotheDto
    {
        [Required]
        [StringLength(200, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "100000000")]
        public decimal Price { get; set; }

        [Required]
        [StringLength(4000)]
        public string Description { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }

        [StringLength(500)]
        public string? ImagePath { get; set; }

        [Range(1, 1000)]
        public int UnitsPerPack { get; set; } = 1;

        public bool IsAvailable { get; set; } = true;
    }

    public class UpdateClotheDto : CreateClotheDto
    {
    }
}
