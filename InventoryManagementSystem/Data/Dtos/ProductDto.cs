using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Data.Dtos
{
    public class ProductDto
    {
        public int ProductId { get; set; }

        [Required, StringLength(200, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        // Matches the HasPrecision(18, 2) column configured in AppDbContext.
        [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        [StringLength(2000)]
        public string? Description { get; set; }

        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }

        [Range(1, int.MaxValue)]
        public int SupplierId { get; set; }
    }
}
