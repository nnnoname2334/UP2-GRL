using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PR3_API.DTO;
using PR3_API.Models;

namespace PR3_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly PR3_API_DBContext _context;

        public CategoriesController(PR3_API_DBContext context)
        {
            _context = context;
        }

        // Гость и авторизованный пользователь видят только активные категории.
        [HttpGet]
        public async Task<ActionResult<List<CategoryResponseDto>>> GetActive()
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new CategoryResponseDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    IsActive = c.IsActive
                })
                .ToListAsync();

            return Ok(categories);
        }

        // Администратор видит также неактивные категории.
        [Authorize(Roles = "Admin")]
        [HttpGet("admin/all")]
        public async Task<ActionResult<List<CategoryResponseDto>>> GetAllForAdmin()
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryResponseDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    IsActive = c.IsActive
                })
                .ToListAsync();

            return Ok(categories);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<CategoryResponseDto>> GetById(int id)
        {
            var category = await _context.Categories
                .AsNoTracking()
                .Where(c => c.Id == id && c.IsActive)
                .Select(c => new CategoryResponseDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    IsActive = c.IsActive
                })
                .FirstOrDefaultAsync();

            if (category == null)
                return NotFound("Категория не найдена.");

            return Ok(category);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<CategoryResponseDto>> Create(CreateCategoryDto dto)
        {
            var name = dto.Name.Trim();
            var alreadyExists = await _context.Categories
                .AnyAsync(c => c.Name == name);

            if (alreadyExists)
                return Conflict("Категория с таким названием уже существует.");

            var category = new Category
            {
                Name = name,
                Description = string.IsNullOrWhiteSpace(dto.Description)
                    ? null
                    : dto.Description.Trim(),
                IsActive = true
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            var result = new CategoryResponseDto
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                IsActive = category.IsActive
            };

            return CreatedAtAction(nameof(GetById), new { id = category.Id }, result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, UpdateCategoryDto dto)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
                return NotFound("Категория не найдена.");

            var name = dto.Name.Trim();
            var duplicateExists = await _context.Categories
                .AnyAsync(c => c.Id != id && c.Name == name);

            if (duplicateExists)
                return Conflict("Другая категория с таким названием уже существует.");

            category.Name = name;
            category.Description = string.IsNullOrWhiteSpace(dto.Description)
                ? null
                : dto.Description.Trim();
            category.IsActive = dto.IsActive;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // Категории, связанные с товарами, не удаляем физически.
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Deactivate(int id)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
                return NotFound("Категория не найдена.");

            category.IsActive = false;
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
