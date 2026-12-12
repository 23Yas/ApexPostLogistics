using ApexPost.Api.DTOs.Products;
using ApexPost.Core.Application.Interfaces;
using ApexPost.Core.Domain;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApexPost.Api.Controllers;

/// <summary>Authenticated CRUD endpoints for the product catalog.</summary>
[ApiController]
[ApiVersionNeutral]
[Route("api/products")]
[Authorize]
public sealed class ProductsController : ControllerBase
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes the controller with product storage and unit of work.</summary>
    public ProductsController(IProductRepository productRepository, IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Gets all products in the catalog.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ProductDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetProducts(CancellationToken cancellationToken)
    {
        var products = await _productRepository.GetAllAsync(cancellationToken);
        return Ok(products.Select(ToDto));
    }

    /// <summary>Gets one product by identifier.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetProduct(Guid id, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        return product is null ? ProductNotFound(id) : Ok(ToDto(product));
    }

    /// <summary>Creates a product.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDto>> CreateProduct(
        [FromBody] SaveProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryParseCategory(request.Category, out var category))
        {
            return InvalidCategory(request.Category);
        }

        if (!TryParseTaxCategory(request.TaxCategory, out var taxCategory))
        {
            return InvalidTaxCategory(request.TaxCategory);
        }

        var sku = new Sku(request.Sku.Trim());
        if (await _productRepository.GetBySkuAsync(sku, cancellationToken) is not null)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Conflict",
                Detail = $"A product with SKU '{sku}' already exists",
                Status = StatusCodes.Status409Conflict
            });
        }

        var product = new Product
        {
            Sku = sku,
            Name = request.Name.Trim(),
            Category = category,
            UnitPrice = new Money(request.Price),
            TaxCategory = taxCategory
        };

        await _productRepository.AddAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, ToDto(product));
    }

    /// <summary>Replaces editable product fields. SKU remains immutable.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> UpdateProduct(
        Guid id,
        [FromBody] SaveProductRequest request,
        CancellationToken cancellationToken)
    {
        var existing = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return ProductNotFound(id);
        }

        if (!TryParseCategory(request.Category, out var category))
        {
            return InvalidCategory(request.Category);
        }

        if (!TryParseTaxCategory(request.TaxCategory, out var taxCategory))
        {
            return InvalidTaxCategory(request.TaxCategory);
        }

        var updated = new Product
        {
            Id = existing.Id,
            Sku = existing.Sku,
            Name = request.Name.Trim(),
            Category = category,
            UnitPrice = new Money(request.Price),
            TaxCategory = taxCategory,
            CreatedAtUtc = existing.CreatedAtUtc,
            ModifiedAtUtc = DateTimeOffset.UtcNow
        };

        await _productRepository.UpdateAsync(updated, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(updated));
    }

    /// <summary>Deletes a product.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProduct(Guid id, CancellationToken cancellationToken)
    {
        var existing = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return ProductNotFound(id);
        }

        await _productRepository.DeleteAsync(id, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static ProductDto ToDto(Product product) => new()
    {
        Id = product.Id,
        Sku = product.Sku.Value,
        Name = product.Name,
        Category = product.Category.ToString(),
        Price = product.UnitPrice.Amount,
        TaxCategory = product.TaxCategory.ToString()
    };

    private static bool TryParseCategory(string value, out ProductCategory category)
        => Enum.TryParse(value, ignoreCase: true, out category) && Enum.IsDefined(typeof(ProductCategory), category);

    private static bool TryParseTaxCategory(string value, out TaxCategory taxCategory)
        => Enum.TryParse(value, ignoreCase: true, out taxCategory) && Enum.IsDefined(typeof(TaxCategory), taxCategory);

    private NotFoundObjectResult ProductNotFound(Guid id) => NotFound(new ProblemDetails
    {
        Title = "Not Found",
        Detail = $"Product '{id}' was not found",
        Status = StatusCodes.Status404NotFound
    });

    private BadRequestObjectResult InvalidCategory(string value) => BadRequest(new ProblemDetails
    {
        Title = "Bad Request",
        Detail = $"'{value}' is not a valid product category",
        Status = StatusCodes.Status400BadRequest
    });

    private BadRequestObjectResult InvalidTaxCategory(string value) => BadRequest(new ProblemDetails
    {
        Title = "Bad Request",
        Detail = $"'{value}' is not a valid tax category",
        Status = StatusCodes.Status400BadRequest
    });
}
