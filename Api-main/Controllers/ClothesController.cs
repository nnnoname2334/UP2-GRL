using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PR3_API.DTO;
using PR3_API.Models;

namespace PR3_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ClothesController : ControllerBase
    {
        private readonly PR3_API_DBContext _context;

        public ClothesController(PR3_API_DBContext context)
        {
            _context = context;
        }

        // Каталог доступен гостям и авторизованным пользователям.
        // Пример: GET /api/Clothes?search=hoodie&categoryId=2&minPrice=1000&maxPrice=5000
        [HttpGet]
        public async Task<ActionResult<List<ClotheListDto>>> GetAll(
            [FromQuery] string? search,
            [FromQuery] int? categoryId,
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] bool availableOnly = false)
        {
            if (minPrice < 0 || maxPrice < 0)
                return BadRequest("Цена не может быть отрицательной.");

            if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
                return BadRequest("Минимальная цена не может быть больше максимальной.");

            if (categoryId.HasValue && categoryId.Value <= 0)
                return BadRequest("Некорректный идентификатор категории.");

            IQueryable<Clothe> query = _context.Clothes.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var normalizedSearch = search.Trim();
                query = query.Where(c => c.Name.Contains(normalizedSearch) || c.Sku == normalizedSearch);
            }

            if (categoryId.HasValue)
                query = query.Where(c => c.CategoryId == categoryId.Value);

            if (minPrice.HasValue)
                query = query.Where(c => c.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(c => c.Price <= maxPrice.Value);

            // По умолчанию показываем и недоступные товары: пользователь должен
            // видеть каталог, но понимать, что товар нельзя купить.
            if (availableOnly)
            {
                query = query.Where(c => c.IsAvailable &&
                    c.ClothingSizes.Any(s => s.Quantity > 0));
            }

            var clothes = await query
                .OrderBy(c => c.Name)
                .Select(c => new ClotheListDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Sku = c.Sku,
                    Price = c.Price,
                    Description = c.Description,
                    CategoryId = c.CategoryId,
                    CategoryName = c.Category.Name,
                    ImagePath = c.ImagePath,
                    UnitsPerPack = c.UnitsPerPack,
                    IsAvailable = c.IsAvailable,
                    StockQuantity = c.ClothingSizes.Sum(s => (int?)s.Quantity) ?? 0,
                    CanBePurchased = c.IsAvailable && c.ClothingSizes.Any(s => s.Quantity > 0),
                    AverageRating = _context.Reviews
                        .Where(r => r.ClotheId == c.Id)
                        .Average(r => (double?)r.Rating) ?? 0,
                    ReviewCount = _context.Reviews.Count(r => r.ClotheId == c.Id)
                })
                .ToListAsync();

            return Ok(clothes);
        }

        // Совместимость со старым маршрутом поиска: GET /api/Clothes/search?name=...
        [HttpGet("search")]
        public async Task<ActionResult<List<ClotheListDto>>> Search([FromQuery] string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest("Введите название товара.");

            return await GetAll(name, null, null, null, false);
        }

        // Только товары, которые отмечены доступными и имеют положительный остаток.
        [HttpGet("available")]
        public async Task<ActionResult<List<ClotheListDto>>> AvailableClothes()
        {
            return await GetAll(null, null, null, null, true);
        }

        // Подробная информация о товаре, включая размеры и остатки.
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ClotheDetailsDto>> GetById(int id)
        {
            var clothing = await _context.Clothes
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => new ClotheDetailsDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Sku = c.Sku,
                    Price = c.Price,
                    Description = c.Description,
                    CategoryId = c.CategoryId,
                    CategoryName = c.Category.Name,
                    ImagePath = c.ImagePath,
                    UnitsPerPack = c.UnitsPerPack,
                    PurchaseCount = c.PurchaseCount,
                    IsAvailable = c.IsAvailable,
                    StockQuantity = c.ClothingSizes.Sum(s => (int?)s.Quantity) ?? 0,
                    CanBePurchased = c.IsAvailable && c.ClothingSizes.Any(s => s.Quantity > 0),
                    AverageRating = _context.Reviews
                        .Where(r => r.ClotheId == c.Id)
                        .Average(r => (double?)r.Rating) ?? 0,
                    ReviewCount = _context.Reviews.Count(r => r.ClotheId == c.Id),
                    Sizes = c.ClothingSizes
                        .OrderBy(s => s.NumericSize)
                        .Select(s => new ClothingSizeResponseDto
                        {
                            Id = s.Id,
                            LetterSize = s.LetterSize,
                            NumericSize = s.NumericSize,
                            Quantity = s.Quantity
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (clothing == null)
                return NotFound("Товар не найден.");

            return Ok(clothing);
        }

        // Получение размеров отдельным запросом.
        [HttpGet("{id:int}/sizes")]
        public async Task<ActionResult<List<ClothingSizeResponseDto>>> GetSizes(int id)
        {
            var clothingExists = await _context.Clothes.AnyAsync(c => c.Id == id);
            if (!clothingExists)
                return NotFound("Товар не найден.");

            var sizes = await _context.ClothingSizes
                .AsNoTracking()
                .Where(s => s.ClotheId == id)
                .OrderBy(s => s.NumericSize)
                .Select(s => new ClothingSizeResponseDto
                {
                    Id = s.Id,
                    LetterSize = s.LetterSize,
                    NumericSize = s.NumericSize,
                    Quantity = s.Quantity
                })
                .ToListAsync();

            return Ok(sizes);
        }

        // Добавление товара администратором.
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<ClotheDetailsDto>> Create(CreateClotheDto dto)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == dto.CategoryId && c.IsActive);

            if (category == null)
                return BadRequest("Категория не найдена или неактивна.");

            var clothing = new Clothe
            {
                Name = dto.Name.Trim(),
                Price = dto.Price,
                Description = dto.Description.Trim(),
                PurchaseCount = 0,
                CategoryId = dto.CategoryId,
                ImagePath = string.IsNullOrWhiteSpace(dto.ImagePath)
                    ? null
                    : dto.ImagePath.Trim(),
                UnitsPerPack = dto.UnitsPerPack,
                IsAvailable = dto.IsAvailable
            };

            _context.Clothes.Add(clothing);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = clothing.Id }, new
            {
                clothing.Id,
                clothing.Name,
                clothing.Price,
                clothing.CategoryId,
                clothing.ImagePath,
                clothing.IsAvailable
            });
        }

        // Редактирование товара администратором.
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, UpdateClotheDto dto)
        {
            var clothing = await _context.Clothes
                .FirstOrDefaultAsync(c => c.Id == id);

            if (clothing == null)
                return NotFound("Товар не найден.");

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == dto.CategoryId && c.IsActive);

            if (category == null)
                return BadRequest("Категория не найдена или неактивна.");

            clothing.Name = dto.Name.Trim();
            clothing.Price = dto.Price;
            clothing.Description = dto.Description.Trim();
            clothing.CategoryId = dto.CategoryId;
            clothing.ImagePath = string.IsNullOrWhiteSpace(dto.ImagePath)
                ? null
                : dto.ImagePath.Trim();
            clothing.UnitsPerPack = dto.UnitsPerPack;
            clothing.IsAvailable = dto.IsAvailable;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // Физически товар не удаляем, чтобы не нарушать историю заказов и отзывы.
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var clothing = await _context.Clothes
                .FirstOrDefaultAsync(c => c.Id == id);

            if (clothing == null)
                return NotFound("Товар не найден.");

            clothing.IsAvailable = false;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Изменение складского остатка конкретного размера.
        [Authorize(Roles = "Admin")]
        [HttpPut("sizes/{sizeId:int}")]
        public async Task<IActionResult> UpdateSizeQuantity(
            int sizeId,
            UpdateClothingSizeDto dto)
        {
            var size = await _context.ClothingSizes
                .FirstOrDefaultAsync(s => s.Id == sizeId);

            if (size == null)
                return NotFound("Размер не найден.");

            size.Quantity = dto.Quantity;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Количество успешно изменено.",
                sizeId = size.Id,
                newQuantity = size.Quantity
            });
        }

        // Отдельное управление доступностью товара.
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}/availability")]
        public async Task<IActionResult> UpdateAvailability(
            int id,
            UpdateClothingAvailabilityDto dto)
        {
            var clothing = await _context.Clothes
                .FirstOrDefaultAsync(c => c.Id == id);

            if (clothing == null)
                return NotFound("Товар не найден.");

            clothing.IsAvailable = dto.IsAvailable;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = dto.IsAvailable
                    ? "Товар возвращён в продажу."
                    : "Товар снят с продажи.",
                clothingId = clothing.Id,
                clothing.IsAvailable
            });
        }
    }
}
