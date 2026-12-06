using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.IntegrationTests;

public sealed class ApplicationDbContextModelTests
{
    [Fact]
    public void Model_matches_confirmed_table_set_and_key_constraints()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer()
            .Options;

        using var context = new ApplicationDbContext(options);
        var entityTypes = context.Model.GetEntityTypes().ToArray();

        Assert.Equal(45, entityTypes.Length);
        Assert.Contains(entityTypes, entity => entity.GetTableName() == "IdempotencyRecord");

        var eventType = context.Model.FindEntityType(typeof(TraceabilityEvent))!;
        Assert.Contains(
            eventType.GetIndexes(),
            index => index.IsUnique &&
                     index.Properties.Select(property => property.Name)
                         .SequenceEqual(new[]
                         {
                             nameof(TraceabilityEvent.BatchId),
                             nameof(TraceabilityEvent.ChainSequence)
                         }));

        var batchType = context.Model.FindEntityType(typeof(Batch))!;
        var quantityProperty = batchType.FindProperty(nameof(Batch.InitialQuantity))!;
        Assert.Equal(18, quantityProperty.GetPrecision());
        Assert.Equal(3, quantityProperty.GetScale());

        var categoryType = context.Model.FindEntityType(typeof(ProductCategory))!;
        var defaultUnitProperty = categoryType.FindProperty(nameof(ProductCategory.DefaultUnitId))!;
        Assert.Equal(typeof(short?), defaultUnitProperty.ClrType);
        Assert.Contains(
            categoryType.GetForeignKeys(),
            foreignKey => foreignKey.Properties.Contains(defaultUnitProperty) &&
                          foreignKey.PrincipalEntityType.ClrType == typeof(UnitOfMeasure));

        var recallType = context.Model.FindEntityType(typeof(Recall))!;
        Assert.Contains(
            recallType.GetForeignKeys(),
            foreignKey => foreignKey.Properties.Any(property => property.Name == nameof(Recall.RecallScopeId)) &&
                          foreignKey.PrincipalEntityType.ClrType == typeof(RecallScope));
    }
}
