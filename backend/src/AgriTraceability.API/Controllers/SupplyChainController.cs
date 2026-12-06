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
public sealed class SupplyChainController(
    ITransferService transferService) : ControllerBase
{
    [HttpPost("transfers")]
    public async Task<IActionResult> CreateTransfer(
        [FromBody] CreateTransferRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var actorId))
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { code = "IDEMPOTENCY_KEY_REQUIRED" });

        var result = await transferService.CreateTransferAsync(
            actorId,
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
            _ => throw new InvalidOperationException("Unexpected transfer result.")
        };
    }

    [HttpPost("transfers/{transferRequestId:long}/lines/{transferLineId:long}/receipts")]
    public async Task<IActionResult> CreateReceipt(
        long transferRequestId,
        long transferLineId,
        [FromBody] CreateTransferReceiptRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var actorId))
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { code = "IDEMPOTENCY_KEY_REQUIRED" });

        var result = await transferService.CreateReceiptAsync(
            actorId,
            transferRequestId,
            transferLineId,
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
            _ => throw new InvalidOperationException("Unexpected receipt result.")
        };
    }

    private bool TryGetUserId(out long userId) =>
        long.TryParse(User.FindFirstValue("sub"), out userId);
}
