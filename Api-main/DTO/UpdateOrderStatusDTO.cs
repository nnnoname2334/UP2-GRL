using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO
{
    public class UpdateOrderStatusDto
    {
        [Required]
        public string Status { get; set; } = string.Empty;
    }
}