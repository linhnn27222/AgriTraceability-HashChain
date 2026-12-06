using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Catalog;

public sealed class CatalogService(
    ApplicationDbContext context,
    IAccessControlService accessControlService) : ICatalogService
{
    public async Task<CatalogResult<CatalogPage<ProductCategoryDto>>> GetCategoriesAsync(
        long userId,
        CatalogListQuery query,
        CancellationToken cancellationToken)
    {
        if (!await accessControlService.HasCatalogPermissionAsync(
                userId,
                "catalog.category.read",
                administratorRequired: false,
                cancellationToken))
        {
            return new(CatalogOperationStatus.Forbidden, null);
        }

        var categories = context.ProductCategories.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            categories = categories.Where(category =>
                category.CategoryCode.Contains(search) ||
                category.CategoryName.Contains(search) ||
                category.GroupName.Contains(search));
        }

        if (query.Status is not null)
        {
            categories = categories.Where(category => category.Status == query.Status);
        }

        var totalCount = await categories.CountAsync(cancellationToken);
        var items = await categories
            .OrderBy(category => category.CategoryName)
            .ThenBy(category => category.CategoryId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(category => new ProductCategoryDto(
                category.CategoryId,
                category.CategoryCode,
                category.CategoryName,
                category.GroupName,
                category.Description,
                category.DefaultUnitId,
                context.UnitsOfMeasure
                    .Where(unit => unit.UnitId == category.DefaultUnitId)
                    .Select(unit => unit.UnitCode)
                    .FirstOrDefault(),
                category.Status))
            .ToListAsync(cancellationToken);

        return new(
            CatalogOperationStatus.Success,
            new CatalogPage<ProductCategoryDto>(items, query.Page, query.PageSize, totalCount));
    }

    public async Task<CatalogResult<ProductCategoryDto>> CreateCategoryAsync(
        long userId,
        CreateProductCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(
                userId,
                "catalog.category.manage",
                cancellationToken))
        {
            return new(CatalogOperationStatus.Forbidden, null);
        }

        if (!HasText(request.CategoryCode) ||
            !HasText(request.CategoryName) ||
            !HasText(request.GroupName))
        {
            return new(CatalogOperationStatus.InvalidReference, null, "InvalidCategoryFields");
        }

        var code = request.CategoryCode.Trim();
        if (await context.ProductCategories.AnyAsync(
                category => category.CategoryCode == code,
                cancellationToken))
        {
            return new(CatalogOperationStatus.Conflict, null, "CategoryCodeAlreadyExists");
        }

        if (!await HasValidOptionalUnitAsync(request.DefaultUnitId, cancellationToken))
        {
            return new(CatalogOperationStatus.InvalidReference, null, "UnitNotFound");
        }

        var category = new ProductCategory
        {
            CategoryCode = code,
            CategoryName = request.CategoryName.Trim(),
            GroupName = request.GroupName.Trim(),
            Description = NormalizeOptionalText(request.Description),
            DefaultUnitId = request.DefaultUnitId,
            Status = "ACTIVE"
        };
        context.ProductCategories.Add(category);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            context.Entry(category).State = EntityState.Detached;
            return new(CatalogOperationStatus.Conflict, null, "CategoryCodeAlreadyExists");
        }

        return new(CatalogOperationStatus.Success, await MapCategoryAsync(category.CategoryId, cancellationToken));
    }

    public async Task<CatalogResult<ProductCategoryDto>> UpdateCategoryAsync(
        long userId,
        long categoryId,
        UpdateProductCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(
                userId,
                "catalog.category.manage",
                cancellationToken))
        {
            return new(CatalogOperationStatus.Forbidden, null);
        }

        var category = await context.ProductCategories
            .SingleOrDefaultAsync(item => item.CategoryId == categoryId, cancellationToken);
        if (category is null)
        {
            return new(CatalogOperationStatus.NotFound, null);
        }

        if (!HasText(request.CategoryCode) ||
            !HasText(request.CategoryName) ||
            !HasText(request.GroupName))
        {
            return new(CatalogOperationStatus.InvalidReference, null, "InvalidCategoryFields");
        }

        var code = request.CategoryCode.Trim();
        if (await context.ProductCategories.AnyAsync(
                item => item.CategoryId != categoryId && item.CategoryCode == code,
                cancellationToken))
        {
            return new(CatalogOperationStatus.Conflict, null, "CategoryCodeAlreadyExists");
        }

        if (!await HasValidOptionalUnitAsync(request.DefaultUnitId, cancellationToken))
        {
            return new(CatalogOperationStatus.InvalidReference, null, "UnitNotFound");
        }

        category.CategoryCode = code;
        category.CategoryName = request.CategoryName.Trim();
        category.GroupName = request.GroupName.Trim();
        category.Description = NormalizeOptionalText(request.Description);
        category.DefaultUnitId = request.DefaultUnitId;
        category.Status = request.Status;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return new(CatalogOperationStatus.Conflict, null, "CategoryCodeAlreadyExists");
        }

        return new(
            CatalogOperationStatus.Success,
            await MapCategoryAsync(category.CategoryId, cancellationToken));
    }

    public async Task<CatalogResult<CatalogPage<ProductDto>>> GetProductsAsync(
        long userId,
        CatalogListQuery query,
        CancellationToken cancellationToken)
    {
        if (!await accessControlService.HasCatalogPermissionAsync(
                userId,
                "catalog.product.read",
                administratorRequired: false,
                cancellationToken))
        {
            return new(CatalogOperationStatus.Forbidden, null);
        }

        var products =
            from product in context.Products.AsNoTracking()
            join category in context.ProductCategories.AsNoTracking()
                on product.CategoryId equals category.CategoryId
            join unit in context.UnitsOfMeasure.AsNoTracking()
                on product.UnitId equals unit.UnitId
            select new { product, category, unit };

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            products = products.Where(row =>
                row.product.ProductCode.Contains(search) ||
                row.product.ProductName.Contains(search) ||
                (row.product.Variety != null && row.product.Variety.Contains(search)));
        }

        if (query.Status is not null)
        {
            products = products.Where(row => row.product.Status == query.Status);
        }

        var totalCount = await products.CountAsync(cancellationToken);
        var items = await products
            .OrderBy(row => row.product.ProductName)
            .ThenBy(row => row.product.ProductId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(row => new ProductDto(
                row.product.ProductId,
                row.product.ProductCode,
                row.product.ProductName,
                row.product.CategoryId,
                row.category.CategoryName,
                row.product.Variety,
                row.product.Description,
                row.product.OriginText,
                row.product.UnitId,
                row.unit.UnitCode,
                row.product.Status))
            .ToListAsync(cancellationToken);

        return new(
            CatalogOperationStatus.Success,
            new CatalogPage<ProductDto>(items, query.Page, query.PageSize, totalCount));
    }

    public async Task<CatalogResult<ProductDto>> GetProductAsync(
        long userId,
        long productId,
        CancellationToken cancellationToken)
    {
        if (!await accessControlService.HasCatalogPermissionAsync(
                userId,
                "catalog.product.read",
                administratorRequired: false,
                cancellationToken))
        {
            return new(CatalogOperationStatus.Forbidden, null);
        }

        var product = await (
                from item in context.Products.AsNoTracking()
                join category in context.ProductCategories.AsNoTracking()
                    on item.CategoryId equals category.CategoryId
                join unit in context.UnitsOfMeasure.AsNoTracking()
                    on item.UnitId equals unit.UnitId
                where item.ProductId == productId
                select new ProductDto(
                    item.ProductId,
                    item.ProductCode,
                    item.ProductName,
                    item.CategoryId,
                    category.CategoryName,
                    item.Variety,
                    item.Description,
                    item.OriginText,
                    item.UnitId,
                    unit.UnitCode,
                    item.Status))
            .SingleOrDefaultAsync(cancellationToken);

        return product is null
            ? new(CatalogOperationStatus.NotFound, null)
            : new(CatalogOperationStatus.Success, product);
    }

    public async Task<CatalogResult<ProductDto>> CreateProductAsync(
        long userId,
        CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(
                userId,
                "catalog.product.manage",
                cancellationToken))
        {
            return new(CatalogOperationStatus.Forbidden, null);
        }

        if (!HasText(request.ProductCode) || !HasText(request.ProductName))
        {
            return new(CatalogOperationStatus.InvalidReference, null, "InvalidProductFields");
        }

        if (!await HasActiveCategoryAndUnitAsync(
                request.CategoryId,
                request.UnitId,
                cancellationToken))
        {
            return new(CatalogOperationStatus.InvalidReference, null, "ActiveCategoryOrUnitNotFound");
        }

        var code = request.ProductCode.Trim();
        if (await context.Products.AnyAsync(item => item.ProductCode == code, cancellationToken))
        {
            return new(CatalogOperationStatus.Conflict, null, "ProductCodeAlreadyExists");
        }

        var product = new Product
        {
            ProductCode = code,
            ProductName = request.ProductName.Trim(),
            CategoryId = request.CategoryId,
            Variety = NormalizeOptionalText(request.Variety),
            Description = NormalizeOptionalText(request.Description),
            OriginText = NormalizeOptionalText(request.OriginText),
            UnitId = request.UnitId,
            Status = "ACTIVE"
        };
        context.Products.Add(product);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            context.Entry(product).State = EntityState.Detached;
            return new(CatalogOperationStatus.Conflict, null, "ProductCodeAlreadyExists");
        }

        return new(CatalogOperationStatus.Success, await MapProductAsync(product.ProductId, cancellationToken));
    }

    public async Task<CatalogResult<ProductDto>> UpdateProductAsync(
        long userId,
        long productId,
        UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(
                userId,
                "catalog.product.manage",
                cancellationToken))
        {
            return new(CatalogOperationStatus.Forbidden, null);
        }

        var product = await context.Products
            .SingleOrDefaultAsync(item => item.ProductId == productId, cancellationToken);
        if (product is null)
        {
            return new(CatalogOperationStatus.NotFound, null);
        }

        if (!HasText(request.ProductCode) || !HasText(request.ProductName))
        {
            return new(CatalogOperationStatus.InvalidReference, null, "InvalidProductFields");
        }

        var categoryIsValid = await context.ProductCategories.AnyAsync(
            category => category.CategoryId == request.CategoryId &&
                        (request.CategoryId == product.CategoryId || category.Status == "ACTIVE"),
            cancellationToken);
        var unitExists = await context.UnitsOfMeasure.AnyAsync(
            unit => unit.UnitId == request.UnitId,
            cancellationToken);
        if (!categoryIsValid || !unitExists)
        {
            return new(CatalogOperationStatus.InvalidReference, null, "ActiveCategoryOrUnitNotFound");
        }

        var code = request.ProductCode.Trim();
        if (await context.Products.AnyAsync(
                item => item.ProductId != productId && item.ProductCode == code,
                cancellationToken))
        {
            return new(CatalogOperationStatus.Conflict, null, "ProductCodeAlreadyExists");
        }

        product.ProductCode = code;
        product.ProductName = request.ProductName.Trim();
        product.CategoryId = request.CategoryId;
        product.Variety = NormalizeOptionalText(request.Variety);
        product.Description = NormalizeOptionalText(request.Description);
        product.OriginText = NormalizeOptionalText(request.OriginText);
        product.UnitId = request.UnitId;
        product.Status = request.Status;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return new(CatalogOperationStatus.Conflict, null, "ProductCodeAlreadyExists");
        }

        return new(
            CatalogOperationStatus.Success,
            await MapProductAsync(product.ProductId, cancellationToken));
    }

    private Task<bool> CanManageAsync(
        long userId,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        return accessControlService.HasCatalogPermissionAsync(
            userId,
            permissionCode,
            administratorRequired: true,
            cancellationToken);
    }

    private Task<bool> HasValidOptionalUnitAsync(
        short? unitId,
        CancellationToken cancellationToken)
    {
        return unitId is null
            ? Task.FromResult(true)
            : context.UnitsOfMeasure.AnyAsync(
                unit => unit.UnitId == unitId,
                cancellationToken);
    }

    private async Task<bool> HasActiveCategoryAndUnitAsync(
        long categoryId,
        short unitId,
        CancellationToken cancellationToken)
    {
        var categoryIsActive = await context.ProductCategories.AnyAsync(
            category => category.CategoryId == categoryId && category.Status == "ACTIVE",
            cancellationToken);
        if (!categoryIsActive)
        {
            return false;
        }

        return await context.UnitsOfMeasure.AnyAsync(
            unit => unit.UnitId == unitId,
            cancellationToken);
    }

    private Task<ProductCategoryDto> MapCategoryAsync(
        long categoryId,
        CancellationToken cancellationToken)
    {
        return context.ProductCategories
            .Where(category => category.CategoryId == categoryId)
            .Select(category => new ProductCategoryDto(
                category.CategoryId,
                category.CategoryCode,
                category.CategoryName,
                category.GroupName,
                category.Description,
                category.DefaultUnitId,
                context.UnitsOfMeasure
                    .Where(unit => unit.UnitId == category.DefaultUnitId)
                    .Select(unit => unit.UnitCode)
                    .FirstOrDefault(),
                category.Status))
            .SingleAsync(cancellationToken);
    }

    private Task<ProductDto> MapProductAsync(
        long productId,
        CancellationToken cancellationToken)
    {
        return (
                from product in context.Products
                join category in context.ProductCategories
                    on product.CategoryId equals category.CategoryId
                join unit in context.UnitsOfMeasure
                    on product.UnitId equals unit.UnitId
                where product.ProductId == productId
                select new ProductDto(
                    product.ProductId,
                    product.ProductCode,
                    product.ProductName,
                    product.CategoryId,
                    category.CategoryName,
                    product.Variety,
                    product.Description,
                    product.OriginText,
                    product.UnitId,
                    unit.UnitCode,
                    product.Status))
            .SingleAsync(cancellationToken);
    }

    private static bool HasText(string? value) =>
        !string.IsNullOrWhiteSpace(value);

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
