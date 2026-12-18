namespace PR3_WPF.Models;

public sealed class AdminSaveClotheRequest
{
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string? ImagePath { get; set; }
    public int UnitsPerPack { get; set; } = 1;
    public bool IsAvailable { get; set; } = true;
}

public sealed class AdminSaveCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AdminSavePickupPointRequest
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AdminUpdateQuantityRequest
{
    public int Quantity { get; set; }
}

public sealed class AdminUpdateAvailabilityRequest
{
    public bool IsAvailable { get; set; }
}

public sealed class AdminCreateSizeRequest
{
    public string LetterSize { get; set; } = string.Empty;
    public int NumericSize { get; set; }
    public int Quantity { get; set; }
}

public sealed class AdminUpdateOrderStatusRequest
{
    public string Status { get; set; } = string.Empty;
}

public sealed class ImageUploadResponseDto
{
    public string FileName { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public sealed class AdminOrderStatusOption
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public override string ToString() => Name;
}
