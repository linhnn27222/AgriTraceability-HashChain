using System.Security.Claims;
using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriTraceability.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
public sealed class QualityInspectionController(
    IStage4ProcessingService processingService) : ControllerBase
{
    [HttpPost("batches/{batchId:long}/quality-inspections")]
    public async Task<IActionResult> Create(
        long batchId,
        [FromBody] CreateQualityInspectionRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await processingService.CreateQualityInspectionAsync(
            userId,
            batchId,
            request,
            idempotencyKey,
            cancellationToken);
        return result.Status switch
        {
            OperationStatus.Success => StatusCode(
                StatusCodes.Status201Created,
                result.Value),
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            OperationStatus.InvalidInput => UnprocessableEntity(),
            OperationStatus.Conflict => Conflict(),
            _ => throw new InvalidOperationException("Unexpected quality inspection result.")
        };
    }

    private bool TryGetUserId(out long userId) =>
        long.TryParse(User.FindFirstValue("sub"), out userId);
}
