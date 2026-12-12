namespace ApexPost.Api.DTOs.Products;

/// <summary>Public product catalog representation.</summary>
public sealed class ProductDto
{
    /// <summary>Unique product identifier.</summary>
    public Guid Id { get; init; }

    /// <summary>Stock-keeping unit.</summary>
    public string Sku { get; init; } = string.Empty;

    /// <summary>Display name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Product category.</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>Unit price in the local currency.</summary>
    public decimal Price { get; init; }

    /// <summary>Tax treatment category.</summary>
    public string TaxCategory { get; init; } = string.Empty;
}
