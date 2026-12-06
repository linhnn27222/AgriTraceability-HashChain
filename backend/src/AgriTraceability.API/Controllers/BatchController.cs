using System.Security.Claims;
using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriTraceability.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/batches")]
public sealed class BatchController(
    IBatchService batchService,
    IBatchWriteService batchWriteService,
    IStage4EventGateService eventGateService,
    ILateEventService lateEventService,
    IIntegrityVerificationService integrityVerificationService,
    IAccessControlService accessControlService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateBatch(
        [FromBody] CreateBatchRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await batchWriteService.CreateBatchAsync(
            userId,
            request,
            cancellationToken);
        return result.Status switch
        {
            OperationStatus.Success => Created(
                $"/api/v1/batches/{result.Value!.BatchId}",
                result.Value),
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            OperationStatus.InvalidInput => UnprocessableEntity(),
            OperationStatus.Conflict => Conflict(),
            OperationStatus.ServiceUnavailable => StatusCode(
                StatusCodes.Status503ServiceUnavailable),
            _ => throw new InvalidOperationException("Unexpected Batch creation result.")
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetBatches(
        [FromQuery] BatchListQuery query,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await batchService.GetBatchesAsync(userId, query, cancellationToken);
        return Map(result.Status, result.Value);
    }

    [HttpGet("{batchId:long}")]
    public async Task<IActionResult> GetBatch(
        long batchId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await batchService.GetBatchAsync(userId, batchId, cancellationToken);
        return Map(result.Status, result.Value);
    }

    [HttpGet("{batchId:long}/events")]
    public async Task<IActionResult> GetEvents(
        long batchId,
        [FromQuery] BatchEventListQuery query,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await batchService.GetBatchEventsAsync(
            userId,
            batchId,
            query,
            cancellationToken);
        return Map(result.Status, result.Value);
    }

    [HttpPost("{batchId:long}/events")]
    public async Task<IActionResult> CreateEvent(
        long batchId,
        [FromBody] CreateBusinessEventRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await eventGateService.RejectUnapprovedEventTypeAsync(
            batchId,
            userId,
            request,
            idempotencyKey,
            cancellationToken);
        return result.Status switch
        {
            OperationStatus.Success => StatusCode(StatusCodes.Status422UnprocessableEntity, result.Value),
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            OperationStatus.InvalidInput => StatusCode(StatusCodes.Status422UnprocessableEntity, result.Value),
            _ => throw new InvalidOperationException("Unexpected event gate result.")
        };
    }

    [HttpPost("{batchId:long}/late-event-requests")]
    public async Task<IActionResult> CreateLateEvent(
        long batchId,
        [FromBody] CreateLateEventRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await lateEventService.SubmitAsync(
            batchId,
            userId,
            request,
            idempotencyKey,
            cancellationToken);
        return result.Status switch
        {
            OperationStatus.Success => StatusCode(StatusCodes.Status202Accepted, result.Value),
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            OperationStatus.InvalidInput => StatusCode(
                StatusCodes.Status422UnprocessableEntity,
                new
                {
                    code = "LATE_EVENT_APPROVAL_GATE_REQUIRED",
                    eventType = request.EventType,
                    message = "No unapproved Late Event payload may create a Pending request."
                }),
            OperationStatus.Conflict => Conflict(),
            _ => throw new InvalidOperationException("Unexpected Late Event result.")
        };
    }

    [HttpPost("{batchId:long}/qr")]
    public async Task<IActionResult> CreateOrGetQr(
        long batchId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await batchWriteService.CreateOrGetQrAsync(
            userId,
            batchId,
            cancellationToken);
        return result.Status switch
        {
            OperationStatus.Success when result.Value!.Created =>
                StatusCode(StatusCodes.Status201Created, result.Value.Qr),
            OperationStatus.Success => Ok(result.Value!.Qr),
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            OperationStatus.InvalidInput => BadRequest(),
            OperationStatus.Conflict => Conflict(),
            OperationStatus.ServiceUnavailable => StatusCode(
                StatusCodes.Status503ServiceUnavailable),
            _ => throw new InvalidOperationException("Unexpected QR creation result.")
        };
    }

    [HttpPost("{batchId:long}/verify")]
    public async Task<IActionResult> Verify(
        long batchId,
        [FromQuery] long? fromSequence,
        [FromQuery] long? toSequence,
        [FromQuery] bool checkpointRequired,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        if (!await accessControlService.HasBatchPermissionAsync(
                userId,
                batchId,
                "batch.read",
                cancellationToken))
            return Forbid();

        var result = await integrityVerificationService.VerifyAsync(
            new VerifyBatchRequest(
                batchId,
                userId,
                fromSequence,
                toSequence,
                checkpointRequired),
            cancellationToken);

        return Ok(result);
    }

    private IActionResult Map<T>(OperationStatus status, T? value) =>
        status switch
        {
            OperationStatus.Success => Ok(value),
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            OperationStatus.InvalidInput => BadRequest(new
            {
                code = "InvalidTimeFilter",
                message = "Times must use UTC and the start time must not be later than the end time."
            }),
            _ => throw new InvalidOperationException("Unexpected batch query result.")
        };

    private bool TryGetUserId(out long userId) =>
        long.TryParse(User.FindFirstValue("sub"), out userId);
}
