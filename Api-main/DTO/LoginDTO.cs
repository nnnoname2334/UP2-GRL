using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO
{
    public class LoginDto
    {
        [Required]
        public string Login { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }
}