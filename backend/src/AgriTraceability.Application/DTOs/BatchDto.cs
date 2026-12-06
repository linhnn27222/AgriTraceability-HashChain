namespace AgriTraceability.Application.DTOs;

public sealed record BatchDto(
    long BatchId,
    string BatchCode,
    long ProductId,
    string ProductCode,
    string ProductName,
    long CategoryId,
    string CategoryName,
    long FarmId,
    string FarmName,
    long OrganizationId,
    DateTime? HarvestDate,
    decimal InitialQuantity,
    short UnitId,
    string UnitCode,
    string LifecycleStatus,
    string VerificationStatus,
    string RecallStatus,
    long CreatedBy,
    DateTime CreatedAt);
