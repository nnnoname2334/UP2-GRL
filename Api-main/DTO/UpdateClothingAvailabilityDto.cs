using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO
{
    public class UpdateClothingAvailabilityDto
    {
        [Required]
        public bool IsAvailable { get; set; }
    }
}