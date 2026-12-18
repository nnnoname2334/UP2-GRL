using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PR3_API.DTO;
using PR3_API.Models;

namespace PR3_API.Controllers;

[ApiController]
[Route("api/Clothes/{clotheId:int}/sizes")]
[Authorize(Roles = "Admin")]
public sealed class ClothingSizesController : ControllerBase
{
    private readonly PR3_API_DBContext _context;

    public ClothingSizesController(PR3_API_DBContext context)
    {
        _context = context;
    }

    // POST /api/Clothes/5/sizes — создание размера и начального остатка для товара.
    [HttpPost]
    public async Task<ActionResult<ClothingSizeResponseDto>> Create(
        int clotheId,
        CreateClothingSizeDto dto)
    {
        var clothingExists = await _context.Clothes.AnyAsync(c => c.Id == clotheId);
        if (!clothingExists)
            return NotFound("Товар не найден.");

        var letterSize = dto.LetterSize.Trim().ToUpperInvariant();
        var duplicate = await _context.ClothingSizes.AnyAsync(s =>
            s.ClotheId == clotheId &&
            s.LetterSize == letterSize &&
            s.NumericSize == dto.NumericSize);

        if (duplicate)
            return Conflict("Такой размер уже добавлен для этого товара.");

        var size = new ClothingSize
        {
            ClotheId = clotheId,
            LetterSize = letterSize,
            NumericSize = dto.NumericSize,
            Quantity = dto.Quantity
        };

        _context.ClothingSizes.Add(size);
        await _context.SaveChangesAsync();

        return Ok(new ClothingSizeResponseDto
        {
            Id = size.Id,
            LetterSize = size.LetterSize,
            NumericSize = size.NumericSize,
            Quantity = size.Quantity
        });
    }
}
