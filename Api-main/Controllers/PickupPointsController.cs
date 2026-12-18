using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PR3_API.DTO;
using PR3_API.Models;

namespace PR3_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PickupPointsController : ControllerBase
    {
        private readonly PR3_API_DBContext _context;

        public PickupPointsController(PR3_API_DBContext context)
        {
            _context = context;
        }

        // GET /api/PickupPoints — активные ПВЗ доступны всем, в том числе гостям.
        [HttpGet]
        public async Task<ActionResult<List<PickupPointResponseDto>>> GetActive()
        {
            var points = await _context.PickupPoints
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .Select(p => new PickupPointResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Address = p.Address,
                    Phone = p.Phone,
                    IsActive = p.IsActive
                })
                .ToListAsync();

            return Ok(points);
        }

        // GET /api/PickupPoints/admin/all — все ПВЗ, включая отключённые.
        [Authorize(Roles = "Admin")]
        [HttpGet("admin/all")]
        public async Task<ActionResult<List<PickupPointResponseDto>>> GetAllForAdmin()
        {
            var points = await _context.PickupPoints
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .Select(p => new PickupPointResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Address = p.Address,
                    Phone = p.Phone,
                    IsActive = p.IsActive
                })
                .ToListAsync();

            return Ok(points);
        }

        // POST /api/PickupPoints — добавить ПВЗ.
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<PickupPointResponseDto>> Create(SavePickupPointDto dto)
        {
            var point = new PickupPoint
            {
                Name = dto.Name.Trim(),
                Address = dto.Address.Trim(),
                Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim(),
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.PickupPoints.Add(point);
            await _context.SaveChangesAsync();

            var response = Map(point);
            return CreatedAtAction(nameof(GetAllForAdmin), new { }, response);
        }

        // PUT /api/PickupPoints/5 — изменить данные и активность ПВЗ.
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<PickupPointResponseDto>> Update(
            int id,
            SavePickupPointDto dto)
        {
            var point = await _context.PickupPoints
                .FirstOrDefaultAsync(p => p.Id == id);

            if (point == null)
                return NotFound("ПВЗ не найден.");

            point.Name = dto.Name.Trim();
            point.Address = dto.Address.Trim();
            point.Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
            point.IsActive = dto.IsActive;

            await _context.SaveChangesAsync();
            return Ok(Map(point));
        }

        // DELETE /api/PickupPoints/5 — мягкое отключение, а не физическое удаление.
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Deactivate(int id)
        {
            var point = await _context.PickupPoints
                .FirstOrDefaultAsync(p => p.Id == id);

            if (point == null)
                return NotFound("ПВЗ не найден.");

            point.IsActive = false;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private static PickupPointResponseDto Map(PickupPoint point) => new()
        {
            Id = point.Id,
            Name = point.Name,
            Address = point.Address,
            Phone = point.Phone,
            IsActive = point.IsActive
        };
    }
}
