using System.Security.Claims;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriTraceability.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/catalog")]
public sealed class CatalogController(ICatalogService catalogService) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(
        [FromQuery] CatalogListQuery query,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await catalogService.GetCategoriesAsync(
            userId,
            query,
            cancellationToken);
        return result.Status switch
        {
            CatalogOperationStatus.Success => Ok(result.Value),
            CatalogOperationStatus.Forbidden => Forbid(),
            _ => throw new InvalidOperationException("Unexpected category list result.")
        };
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(
        CreateProductCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await catalogService.CreateCategoryAsync(
            userId,
            request,
            cancellationToken);
        return result.Status switch
        {
            CatalogOperationStatus.Success => StatusCode(
                StatusCodes.Status201Created,
                result.Value),
            CatalogOperationStatus.Forbidden => Forbid(),
            CatalogOperationStatus.Conflict => Conflict(new { code = result.ErrorCode }),
            CatalogOperationStatus.InvalidReference => UnprocessableEntity(
                new { code = result.ErrorCode }),
            _ => throw new InvalidOperationException("Unexpected category creation result.")
        };
    }

    [HttpPatch("categories/{categoryId:long}")]
    public async Task<IActionResult> UpdateCategory(
        long categoryId,
        UpdateProductCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await catalogService.UpdateCategoryAsync(
            userId,
            categoryId,
            request,
            cancellationToken);
        return result.Status switch
        {
            CatalogOperationStatus.Success => Ok(result.Value),
            CatalogOperationStatus.Forbidden => Forbid(),
            CatalogOperationStatus.NotFound => NotFound(),
            CatalogOperationStatus.Conflict => Conflict(new { code = result.ErrorCode }),
            CatalogOperationStatus.InvalidReference => UnprocessableEntity(
                new { code = result.ErrorCode }),
            _ => throw new InvalidOperationException("Unexpected category update result.")
        };
    }

    [HttpGet("products")]
    public async Task<IActionResult> GetProducts(
        [FromQuery] CatalogListQuery query,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await catalogService.GetProductsAsync(
            userId,
            query,
            cancellationToken);
        return result.Status switch
        {
            CatalogOperationStatus.Success => Ok(result.Value),
            CatalogOperationStatus.Forbidden => Forbid(),
            _ => throw new InvalidOperationException("Unexpected product list result.")
        };
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct(
        CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await catalogService.CreateProductAsync(
            userId,
            request,
            cancellationToken);
        return result.Status switch
        {
            CatalogOperationStatus.Success => CreatedAtAction(
                nameof(GetProduct),
                new { productId = result.Value!.ProductId },
                result.Value),
            CatalogOperationStatus.Forbidden => Forbid(),
            CatalogOperationStatus.Conflict => Conflict(new { code = result.ErrorCode }),
            CatalogOperationStatus.InvalidReference => UnprocessableEntity(
                new { code = result.ErrorCode }),
            _ => throw new InvalidOperationException("Unexpected product creation result.")
        };
    }

    [HttpGet("products/{productId:long}")]
    public async Task<IActionResult> GetProduct(
        long productId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await catalogService.GetProductAsync(
            userId,
            productId,
            cancellationToken);
        return result.Status switch
        {
            CatalogOperationStatus.Success => Ok(result.Value),
            CatalogOperationStatus.Forbidden => Forbid(),
            CatalogOperationStatus.NotFound => NotFound(),
            _ => throw new InvalidOperationException("Unexpected product query result.")
        };
    }

    [HttpPatch("products/{productId:long}")]
    public async Task<IActionResult> UpdateProduct(
        long productId,
        UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await catalogService.UpdateProductAsync(
            userId,
            productId,
            request,
            cancellationToken);
        return result.Status switch
        {
            CatalogOperationStatus.Success => Ok(result.Value),
            CatalogOperationStatus.Forbidden => Forbid(),
            CatalogOperationStatus.NotFound => NotFound(),
            CatalogOperationStatus.Conflict => Conflict(new { code = result.ErrorCode }),
            CatalogOperationStatus.InvalidReference => UnprocessableEntity(
                new { code = result.ErrorCode }),
            _ => throw new InvalidOperationException("Unexpected product update result.")
        };
    }

    private bool TryGetUserId(out long userId) =>
        long.TryParse(User.FindFirstValue("sub"), out userId);
}
