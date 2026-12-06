using System.Security.Claims;
using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriTraceability.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/admin/late-event-requests")]
public sealed class AdminLateEventController(
    ILateEventService lateEventService) : ControllerBase
{
    [HttpPost("{requestId:long}/approval")]
    public async Task<IActionResult> Approve(
        long requestId,
        [FromBody] LateEventApprovalRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest();

        var result = await lateEventService.ApproveOrRejectAsync(
            userId,
            requestId,
            request,
            idempotencyKey,
            cancellationToken);
        return MapResult(result);
    }

    [HttpPost("{requestId:long}/rejection")]
    public async Task<IActionResult> Reject(
        long requestId,
        [FromBody] LateEventApprovalRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest();

        var rejection = new LateEventApprovalRequest("REJECT", request.Reason);
        var result = await lateEventService.ApproveOrRejectAsync(
            userId,
            requestId,
            rejection,
            idempotencyKey,
            cancellationToken);
        return MapResult(result);
    }

    private IActionResult MapResult(
        OperationResult<LateEventDecisionResponse> result) =>
        result.Status switch
        {
            OperationStatus.Success => Ok(result.Value),
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            OperationStatus.InvalidInput => UnprocessableEntity(),
            OperationStatus.Conflict => Conflict(),
            _ => throw new InvalidOperationException("Unexpected Late Event decision result.")
        };

    private bool TryGetUserId(out long userId) =>
        long.TryParse(User.FindFirstValue("sub"), out userId);
}
