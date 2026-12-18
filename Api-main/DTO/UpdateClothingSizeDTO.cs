using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO
{
    public class UpdateClothingSizeDto
    {
        [Range(0, 10000)]
        public int Quantity { get; set; }
    }
}