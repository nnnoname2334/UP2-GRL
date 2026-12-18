namespace PR3_API.DTO
{
    public class FavoriteResponseDto
    {
        public int Id { get; set; }
        public int ClotheId { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string? ImagePath { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
        public int StockQuantity { get; set; }
        public bool CanBePurchased { get; set; }
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
