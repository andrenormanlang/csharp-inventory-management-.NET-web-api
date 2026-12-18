using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Data.Dtos
{
    /// <summary>Request body for creating or updating a category.</summary>
    public class CategoryDto
    {
        [Required, StringLength(100, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;
    }
}
