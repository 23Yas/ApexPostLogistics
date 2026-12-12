using System.ComponentModel.DataAnnotations;

namespace ApexPost.Api.DTOs.Products;

/// <summary>Fields required to create or update a product.</summary>
public sealed class SaveProductRequest
{
    /// <summary>Stock-keeping unit; immutable after creation.</summary>
    [Required(ErrorMessage = "SKU is required")]
    [RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9\-_]{2,49}$", ErrorMessage = "SKU must be 3-50 letters, numbers, hyphens or underscores")]
    public string Sku { get; init; } = string.Empty;

    /// <summary>Display name.</summary>
    [Required(ErrorMessage = "Product name is required")]
    [StringLength(200, ErrorMessage = "Product name cannot exceed 200 characters")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Product category.</summary>
    [Required(ErrorMessage = "Category is required")]
    public string Category { get; init; } = string.Empty;

    /// <summary>Unit price in the local currency.</summary>
    [Range(0, 100000, ErrorMessage = "Price must be between 0 and 100000")]
    public decimal Price { get; init; }

    /// <summary>Tax treatment category.</summary>
    [Required(ErrorMessage = "Tax category is required")]
    public string TaxCategory { get; init; } = string.Empty;
}
