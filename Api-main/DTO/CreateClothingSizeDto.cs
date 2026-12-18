using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO;

public sealed class CreateClothingSizeDto
{
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string LetterSize { get; set; } = string.Empty;

    [Range(1, 500)]
    public int NumericSize { get; set; }

    [Range(0, 10000)]
    public int Quantity { get; set; }
}
