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
    public class CartController : ControllerBase
    {
        private readonly PR3_API_DBContext _context;

        public CartController(PR3_API_DBContext context)
        {
            _context = context;
        }

        // GET /api/Cart
        [HttpGet]
        public async Task<ActionResult<CartResponseDto>> GetMyCart()
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var cart = await _context.Carts
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null)
                return Ok(new CartResponseDto());

            return Ok(await BuildCartResponseAsync(cart.Id));
        }

        // POST /api/Cart/items
        [HttpPost("items")]
        public async Task<ActionResult<CartResponseDto>> AddItem(AddCartItemDto dto)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var selected = await (
                from size in _context.ClothingSizes
                join clothe in _context.Clothes on size.ClotheId equals clothe.Id
                where size.Id == dto.ClothingSizeId
                select new
                {
                    Size = size,
                    ClotheId = clothe.Id,
                    clothe.IsAvailable
                })
                .FirstOrDefaultAsync();

            if (selected == null)
                return NotFound("Выбранный размер товара не найден.");

            if (!selected.IsAvailable)
                return BadRequest("Товар снят с продажи и не может быть добавлен в корзину.");

            if (selected.Size.Quantity < dto.Quantity)
                return BadRequest($"Недостаточно товара на складе. Доступно: {selected.Size.Quantity}.");

            var cart = await GetOrCreateCartAsync(userId);
            var existingItem = await _context.CartItems.FirstOrDefaultAsync(i =>
                i.CartId == cart.Id && i.ClothingSizeId == dto.ClothingSizeId);

            var newQuantity = (existingItem?.Quantity ?? 0) + dto.Quantity;
            if (newQuantity > selected.Size.Quantity)
                return BadRequest($"Нельзя добавить такое количество. На складе доступно: {selected.Size.Quantity}, уже в корзине: {existingItem?.Quantity ?? 0}.");

            if (existingItem == null)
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
                existingItem.Quantity = newQuantity;
            }

            cart.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(await BuildCartResponseAsync(cart.Id));
        }

        // PUT /api/Cart/items/15
        [HttpPut("items/{itemId:int}")]
        public async Task<ActionResult<CartResponseDto>> UpdateItem(
            int itemId,
            UpdateCartItemDto dto)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart == null)
                return NotFound("Корзина не найдена.");

            var item = await _context.CartItems.FirstOrDefaultAsync(i =>
                i.Id == itemId && i.CartId == cart.Id);

            if (item == null)
                return NotFound("Позиция корзины не найдена.");

            var selected = await (
                from size in _context.ClothingSizes
                join clothe in _context.Clothes on size.ClotheId equals clothe.Id
                where size.Id == item.ClothingSizeId
                select new { Size = size, clothe.IsAvailable })
                .FirstOrDefaultAsync();

            if (selected == null)
                return BadRequest("Размер товара больше не существует.");

            if (!selected.IsAvailable)
                return BadRequest("Товар снят с продажи. Удалите его из корзины.");

            if (dto.Quantity > selected.Size.Quantity)
                return BadRequest($"Недостаточно товара на складе. Доступно: {selected.Size.Quantity}.");

            item.Quantity = dto.Quantity;
            cart.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(await BuildCartResponseAsync(cart.Id));
        }

        // DELETE /api/Cart/items/15
        [HttpDelete("items/{itemId:int}")]
        public async Task<ActionResult<CartResponseDto>> RemoveItem(int itemId)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart == null)
                return NotFound("Корзина не найдена.");

            var item = await _context.CartItems.FirstOrDefaultAsync(i =>
                i.Id == itemId && i.CartId == cart.Id);

            if (item == null)
                return NotFound("Позиция корзины не найдена.");

            _context.CartItems.Remove(item);
            cart.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(await BuildCartResponseAsync(cart.Id));
        }

        // DELETE /api/Cart — очистить корзину.
        [HttpDelete]
        public async Task<IActionResult> ClearCart()
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart == null)
                return NoContent();

            var items = await _context.CartItems
                .Where(i => i.CartId == cart.Id)
                .ToListAsync();

            _context.CartItems.RemoveRange(items);
            cart.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private async Task<Cart> GetOrCreateCartAsync(int userId)
        {
            var cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart != null)
                return cart;

            cart = new Cart
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Carts.Add(cart);
            await _context.SaveChangesAsync();
            return cart;
        }

        private async Task<CartResponseDto> BuildCartResponseAsync(int cartId)
        {
            var items = await (
                from item in _context.CartItems.AsNoTracking()
                join size in _context.ClothingSizes.AsNoTracking()
                    on item.ClothingSizeId equals size.Id
                join clothe in _context.Clothes.AsNoTracking()
                    on size.ClotheId equals clothe.Id
                where item.CartId == cartId
                orderby item.AddedAt descending
                select new CartItemResponseDto
                {
                    Id = item.Id,
                    ClothingSizeId = size.Id,
                    ClotheId = clothe.Id,
                    ProductName = clothe.Name,
                    ImagePath = clothe.ImagePath,
                    UnitPrice = clothe.Price,
                    LetterSize = size.LetterSize,
                    NumericSize = size.NumericSize,
                    Quantity = item.Quantity,
                    AvailableQuantity = size.Quantity,
                    LineTotal = clothe.Price * item.Quantity,
                    CanBePurchased = clothe.IsAvailable && size.Quantity >= item.Quantity
                })
                .ToListAsync();

            return new CartResponseDto
            {
                Items = items,
                TotalQuantity = items.Sum(i => i.Quantity),
                TotalPrice = items.Sum(i => i.LineTotal)
            };
        }

        private bool TryGetUserId(out int userId)
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            return int.TryParse(value, out userId);
        }
    }
}
