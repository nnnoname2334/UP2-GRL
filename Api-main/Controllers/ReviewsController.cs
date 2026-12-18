using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PR3_API.DTO;
using PR3_API.Models;
using System.Security.Claims;

namespace PR3_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReviewsController : ControllerBase
    {
        private readonly PR3_API_DBContext _context;

        public ReviewsController(PR3_API_DBContext context)
        {
            _context = context;
        }

        // GET /api/Reviews/product/5
        // Список отзывов открыт гостям.
        [HttpGet("product/{clotheId:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<List<ReviewResponseDto>>> GetProductReviews(int clotheId)
        {
            var clotheExists = await _context.Clothes
                .AsNoTracking()
                .AnyAsync(c => c.Id == clotheId);

            if (!clotheExists)
                return NotFound("Товар не найден.");

            var reviews = await (
                from review in _context.Reviews.AsNoTracking()
                join user in _context.Users.AsNoTracking()
                    on review.UserId equals user.Id
                where review.ClotheId == clotheId
                orderby review.CreatedAt descending, review.Id descending
                select new ReviewResponseDto
                {
                    Id = review.Id,
                    ClotheId = review.ClotheId,
                    Rating = review.Rating,
                    Text = review.Text,
                    UserLogin = user.Login,
                    CreatedAt = review.CreatedAt,
                    UpdatedAt = review.UpdatedAt
                })
                .ToListAsync();

            return Ok(reviews);
        }

        // GET /api/Reviews/product/5/summary
        // Средняя оценка и распределение оценок от 1 до 5.
        [HttpGet("product/{clotheId:int}/summary")]
        [AllowAnonymous]
        public async Task<ActionResult<ReviewSummaryDto>> GetProductSummary(int clotheId)
        {
            var clotheExists = await _context.Clothes
                .AsNoTracking()
                .AnyAsync(c => c.Id == clotheId);

            if (!clotheExists)
                return NotFound("Товар не найден.");

            var groupedRatings = await _context.Reviews
                .AsNoTracking()
                .Where(r => r.ClotheId == clotheId)
                .GroupBy(r => r.Rating)
                .Select(group => new
                {
                    Rating = (int)group.Key,
                    Count = group.Count()
                })
                .ToListAsync();

            var reviewCount = groupedRatings.Sum(x => x.Count);
            var averageRating = reviewCount == 0
                ? 0m
                : decimal.Round(
                    groupedRatings.Sum(x => (decimal)x.Rating * x.Count) / reviewCount,
                    2);

            var distribution = Enumerable.Range(1, 5)
                .Select(rating => new RatingCountDto
                {
                    Rating = rating,
                    Count = groupedRatings
                        .Where(x => x.Rating == rating)
                        .Select(x => x.Count)
                        .FirstOrDefault()
                })
                .ToList();

            return Ok(new ReviewSummaryDto
            {
                ClotheId = clotheId,
                AverageRating = averageRating,
                ReviewCount = reviewCount,
                Distribution = distribution
            });
        }

        // GET /api/Reviews/my
        [HttpGet("my")]
        [Authorize(Roles = "User,Admin")]
        public async Task<ActionResult<List<ReviewResponseDto>>> GetMyReviews()
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var reviews = await (
                from review in _context.Reviews.AsNoTracking()
                join user in _context.Users.AsNoTracking()
                    on review.UserId equals user.Id
                where review.UserId == userId
                orderby review.CreatedAt descending
                select new ReviewResponseDto
                {
                    Id = review.Id,
                    ClotheId = review.ClotheId,
                    Rating = review.Rating,
                    Text = review.Text,
                    UserLogin = user.Login,
                    CreatedAt = review.CreatedAt,
                    UpdatedAt = review.UpdatedAt
                })
                .ToListAsync();

            return Ok(reviews);
        }

        // POST /api/Reviews/5
        // Один пользователь может оставить только один отзыв на товар.
        [HttpPost("{clotheId:int}")]
        [Authorize(Roles = "User,Admin")]
        public async Task<ActionResult<ReviewResponseDto>> CreateReview(
            int clotheId,
            SaveReviewDto dto)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var normalizedText = dto.Text?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedText))
                return BadRequest("Текст отзыва не может быть пустым.");

            var clotheExists = await _context.Clothes
                .AnyAsync(c => c.Id == clotheId);

            if (!clotheExists)
                return NotFound("Товар не найден.");

            var alreadyReviewed = await _context.Reviews.AnyAsync(r =>
                r.UserId == userId && r.ClotheId == clotheId);

            if (alreadyReviewed)
                return Conflict("Вы уже оставляли отзыв на этот товар. Используйте изменение отзыва.");

            var review = new Review
            {
                UserId = userId,
                ClotheId = clotheId,
                Rating = (byte)dto.Rating,
                Text = normalizedText,
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // В БД есть уникальное ограничение (UserId, ClotheId),
                // поэтому параллельный повторный запрос тоже не создаст дубль.
                return Conflict("Отзыв на этот товар уже существует.");
            }

            var login = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.Login)
                .FirstAsync();

            var response = new ReviewResponseDto
            {
                Id = review.Id,
                ClotheId = review.ClotheId,
                Rating = review.Rating,
                Text = review.Text,
                UserLogin = login,
                CreatedAt = review.CreatedAt,
                UpdatedAt = review.UpdatedAt
            };

            return CreatedAtAction(
                nameof(GetProductReviews),
                new { clotheId },
                response);
        }

        // PUT /api/Reviews/5
        // Пользователь может изменить только собственный отзыв на товар с ID 5.
        [HttpPut("{clotheId:int}")]
        [Authorize(Roles = "User,Admin")]
        public async Task<ActionResult<ReviewResponseDto>> UpdateMyReview(
            int clotheId,
            SaveReviewDto dto)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var normalizedText = dto.Text?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedText))
                return BadRequest("Текст отзыва не может быть пустым.");

            var review = await _context.Reviews.FirstOrDefaultAsync(r =>
                r.ClotheId == clotheId && r.UserId == userId);

            if (review == null)
                return NotFound("Ваш отзыв на этот товар не найден.");

            review.Rating = (byte)dto.Rating;
            review.Text = normalizedText;
            review.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var login = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.Login)
                .FirstAsync();

            return Ok(new ReviewResponseDto
            {
                Id = review.Id,
                ClotheId = review.ClotheId,
                Rating = review.Rating,
                Text = review.Text,
                UserLogin = login,
                CreatedAt = review.CreatedAt,
                UpdatedAt = review.UpdatedAt
            });
        }

        // DELETE /api/Reviews/admin/12
        // Удалять отзывы может только администратор.
        [HttpDelete("admin/{reviewId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteReview(int reviewId)
        {
            var review = await _context.Reviews
                .FirstOrDefaultAsync(r => r.Id == reviewId);

            if (review == null)
                return NotFound("Отзыв не найден.");

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool TryGetUserId(out int userId)
        {
            var userIdValue = User.FindFirst("sub")?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(userIdValue, out userId);
        }
    }
}
