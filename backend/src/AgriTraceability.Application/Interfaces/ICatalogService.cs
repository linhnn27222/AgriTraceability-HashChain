using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface ICatalogService
{
    Task<CatalogResult<CatalogPage<ProductCategoryDto>>> GetCategoriesAsync(
        long userId,
        CatalogListQuery query,
        CancellationToken cancellationToken);

    Task<CatalogResult<ProductCategoryDto>> CreateCategoryAsync(
        long userId,
        CreateProductCategoryRequest request,
        CancellationToken cancellationToken);

    Task<CatalogResult<ProductCategoryDto>> UpdateCategoryAsync(
        long userId,
        long categoryId,
        UpdateProductCategoryRequest request,
        CancellationToken cancellationToken);

    Task<CatalogResult<CatalogPage<ProductDto>>> GetProductsAsync(
        long userId,
        CatalogListQuery query,
        CancellationToken cancellationToken);

    Task<CatalogResult<ProductDto>> GetProductAsync(
        long userId,
        long productId,
        CancellationToken cancellationToken);

    Task<CatalogResult<ProductDto>> CreateProductAsync(
        long userId,
        CreateProductRequest request,
        CancellationToken cancellationToken);

    Task<CatalogResult<ProductDto>> UpdateProductAsync(
        long userId,
        long productId,
        UpdateProductRequest request,
        CancellationToken cancellationToken);
}
