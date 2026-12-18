using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PR3_API.DTO;
using PR3_API.Models;
using System.Security.Claims;

namespace PR3_API.Controllers
{
    [ApiController]
    [Authorize(Roles = "User,Admin")]
    [Route("api/[controller]")]
    public class FavoritesController : ControllerBase
    {
        private readonly PR3_API_DBContext _context;

        public FavoritesController(PR3_API_DBContext context)
        {
            _context = context;
        }

        // GET /api/Favorites
        [HttpGet]
        public async Task<ActionResult<List<FavoriteResponseDto>>> GetMyFavorites()
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var favorites = await (
                from favorite in _context.Favorites.AsNoTracking()
                join clothe in _context.Clothes.AsNoTracking()
                    on favorite.ClotheId equals clothe.Id
                join category in _context.Categories.AsNoTracking()
                    on clothe.CategoryId equals category.Id
                where favorite.UserId == userId
                orderby favorite.CreatedAt descending
                select new FavoriteResponseDto
                {
                    Id = favorite.Id,
                    ClotheId = clothe.Id,
                    Name = clothe.Name,
                    Price = clothe.Price,
                    ImagePath = clothe.ImagePath,
                    CategoryId = category.Id,
                    CategoryName = category.Name,
                    IsAvailable = clothe.IsAvailable,
                    StockQuantity = _context.ClothingSizes
                        .Where(s => s.ClotheId == clothe.Id)
                        .Sum(s => (int?)s.Quantity) ?? 0,
                    CanBePurchased = clothe.IsAvailable && _context.ClothingSizes
                        .Any(s => s.ClotheId == clothe.Id && s.Quantity > 0),
                    AverageRating = _context.Reviews
                        .Where(r => r.ClotheId == clothe.Id)
                        .Average(r => (double?)r.Rating) ?? 0,
                    ReviewCount = _context.Reviews.Count(r => r.ClotheId == clothe.Id),
                    CreatedAt = favorite.CreatedAt
                })
                .ToListAsync();

            return Ok(favorites);
        }

        // POST /api/Favorites/12
        [HttpPost("{clotheId:int}")]
        public async Task<IActionResult> Add(int clotheId)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var clotheExists = await _context.Clothes.AnyAsync(c => c.Id == clotheId);
            if (!clotheExists)
                return NotFound("Товар не найден.");

            var alreadyAdded = await _context.Favorites.AnyAsync(f =>
                f.UserId == userId && f.ClotheId == clotheId);

            if (alreadyAdded)
                return Conflict("Этот товар уже находится в избранном.");

            _context.Favorites.Add(new Favorite
            {
                UserId = userId,
                ClotheId = clotheId,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return Ok(new { message = "Товар добавлен в избранное.", clotheId });
        }

        // DELETE /api/Favorites/12
        [HttpDelete("{clotheId:int}")]
        public async Task<IActionResult> Remove(int clotheId)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var favorite = await _context.Favorites.FirstOrDefaultAsync(f =>
                f.UserId == userId && f.ClotheId == clotheId);

            if (favorite == null)
                return NotFound("Товар не найден в избранном.");

            _context.Favorites.Remove(favorite);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST /api/Favorites/12/move-to-cart
        // Размер обязателен: один товар может иметь несколько складских остатков.
        [HttpPost("{clotheId:int}/move-to-cart")]
        public async Task<IActionResult> MoveToCart(
            int clotheId,
            MoveFavoriteToCartDto dto)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var favorite = await _context.Favorites.FirstOrDefaultAsync(f =>
                f.UserId == userId && f.ClotheId == clotheId);

            if (favorite == null)
                return NotFound("Товар не найден в избранном.");

            var selected = await (
                from size in _context.ClothingSizes
                join clothe in _context.Clothes on size.ClotheId equals clothe.Id
                where size.Id == dto.ClothingSizeId && clothe.Id == clotheId
                select new
                {
                    Size = size,
                    clothe.IsAvailable
                })
                .FirstOrDefaultAsync();

            if (selected == null)
                return BadRequest("Выбранный размер не принадлежит указанному товару.");

            if (!selected.IsAvailable)
                return BadRequest("Товар снят с продажи и не может быть куплен.");

            if (dto.Quantity > selected.Size.Quantity)
                return BadRequest($"Недостаточно товара на складе. Доступно: {selected.Size.Quantity}.");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
                if (cart == null)
                {
                    cart = new Cart
                    {
                        UserId = userId,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    _context.Carts.Add(cart);
                    await _context.SaveChangesAsync();
                }

                var cartItem = await _context.CartItems.FirstOrDefaultAsync(i =>
                    i.CartId == cart.Id && i.ClothingSizeId == dto.ClothingSizeId);

                var newQuantity = (cartItem?.Quantity ?? 0) + dto.Quantity;
                if (newQuantity > selected.Size.Quantity)
                {
                    await transaction.RollbackAsync();
                    return BadRequest($"В корзине уже есть этот размер. На складе доступно: {selected.Size.Quantity}, в корзине: {cartItem?.Quantity ?? 0}.");
                }

                if (cartItem == null)
                {
                    _context.CartItems.Add(new CartItem
                    {
                        CartId = cart.Id,
                        ClothingSizeId = dto.ClothingSizeId,
                        Quantity = dto.Quantity,
                        AddedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    cartItem.Quantity = newQuantity;
                }

                cart.UpdatedAt = DateTime.UtcNow;
                _context.Favorites.Remove(favorite);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Товар перенесён из избранного в корзину.",
                    clotheId,
                    clothingSizeId = dto.ClothingSizeId,
                    quantity = newQuantity
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private bool TryGetUserId(out int userId)
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            return int.TryParse(value, out userId);
        }
    }
}
