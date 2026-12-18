using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO
{
    public class RegisterDto
    {
        [Required]
        [StringLength(50, MinimumLength = 3)]
        public string Login { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Compare(nameof(Password),
            ErrorMessage = "Пароли не совпадают")]
        public string ConfirmPassword { get; set; } = string.Empty;

        // Необязательные контактные данные
        [Phone]
        public string? Phone { get; set; }

        [StringLength(255)]
        public string? DeliveryAddress { get; set; }
    }
}