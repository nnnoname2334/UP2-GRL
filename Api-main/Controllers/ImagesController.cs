using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PR3_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public sealed class ImagesController : ControllerBase
{
    private const long MaxFileSize = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private readonly IWebHostEnvironment _environment;

    public ImagesController(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    // POST /api/Images/upload — загрузка фотографии товара.
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileSize + 1024 * 64)]
    public async Task<ActionResult<ImageUploadResponseDto>> Upload([FromForm] IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Выберите файл изображения.");

        if (file.Length > MaxFileSize)
            return BadRequest("Размер изображения не должен превышать 5 МБ.");

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
            return BadRequest("Поддерживаются только JPG, JPEG, PNG и WEBP.");

        var expectedContentType = extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => string.Empty
        };

        if (!string.Equals(file.ContentType, expectedContentType, StringComparison.OrdinalIgnoreCase))
            return BadRequest("Тип файла не соответствует расширению изображения.");

        var webRoot = _environment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot))
            webRoot = Path.Combine(_environment.ContentRootPath, "wwwroot");

        var imagesDirectory = Path.Combine(webRoot, "images");
        Directory.CreateDirectory(imagesDirectory);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(imagesDirectory, fileName);

        await using (var output = System.IO.File.Create(fullPath))
        {
            await file.CopyToAsync(output);
        }

        return Ok(new ImageUploadResponseDto
        {
            FileName = fileName,
            ImagePath = fileName,
            Url = $"/images/{fileName}"
        });
    }
}

public sealed class ImageUploadResponseDto
{
    public string FileName { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}
