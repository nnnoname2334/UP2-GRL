using System.ComponentModel.DataAnnotations;

namespace PR3_API.DTO
{
    public class SaveReviewDto
    {
        [Range(1, 5, ErrorMessage = "Оценка должна быть от 1 до 5.")]
        public int Rating { get; set; }

        [Required(ErrorMessage = "Текст отзыва обязателен.")]
        [StringLength(2000, MinimumLength = 1,
            ErrorMessage = "Отзыв должен содержать не более 2000 символов.")]
        public string Text { get; set; } = string.Empty;
    }

    public class ReviewResponseDto
    {
        public int Id { get; set; }
        public int ClotheId { get; set; }
        public int Rating { get; set; }
        public string Text { get; set; } = string.Empty;
        public string UserLogin { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class RatingCountDto
    {
        public int Rating { get; set; }
        public int Count { get; set; }
    }

    public class ReviewSummaryDto
    {
        public int ClotheId { get; set; }
        public decimal AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public List<RatingCountDto> Distribution { get; set; } = new();
    }
}
