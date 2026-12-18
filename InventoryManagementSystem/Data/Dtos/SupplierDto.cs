using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Data.Dtos
{
    /// <summary>Request body for creating or updating a supplier.</summary>
    public class SupplierDto
    {
        [Required, StringLength(200, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(500, MinimumLength = 1)]
        public string Address { get; set; } = string.Empty;

        // Digits plus the usual separators; allows "+1 (555) 123-4567" and extensions like "x12".
        [Required, StringLength(30, MinimumLength = 5)]
        [RegularExpression(@"^[0-9+()\-.\sxX]+$", ErrorMessage = "Phone may only contain digits, spaces and + ( ) - . x")]
        public string Phone { get; set; } = string.Empty;
    }
}
