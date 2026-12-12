using System.ComponentModel.DataAnnotations;

namespace Week7.Blazor.Client.Models;

public sealed class ProductDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "SKU is required.")]
    [RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9\-_]{2,49}$", ErrorMessage = "SKU must be 3-50 letters, numbers, hyphens or underscores.")]
    public string Sku { get; set; } = string.Empty;

    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(200, ErrorMessage = "Product name cannot exceed 200 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Category is required.")]
    public string Category { get; set; } = string.Empty;

    [Range(0, 100000, ErrorMessage = "Price must be between 0 and 100000.")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "Tax category is required.")]
    public string TaxCategory { get; set; } = string.Empty;
}
