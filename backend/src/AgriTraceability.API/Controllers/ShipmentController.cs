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
public sealed class ShipmentController(IShipmentService shipmentService) : ControllerBase
{
    [HttpPost("shipments")]
    public async Task<IActionResult> CreateShipment(
        [FromBody] CreateShipmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        var result = await shipmentService.CreateShipmentAsync(
            userId,
            request,
            cancellationToken);
        return result.Status switch
        {
            OperationStatus.Success => StatusCode(StatusCodes.Status201Created, result.Value),
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            OperationStatus.InvalidInput => UnprocessableEntity(),
            OperationStatus.Conflict => Conflict(),
            _ => throw new InvalidOperationException("Unexpected shipment result.")
        };
    }

    [HttpPost("shipments/{shipmentId:long}/batches/{batchId:long}/transported")]
    public async Task<IActionResult> CreateTransported(
        long shipmentId,
        long batchId,
        [FromBody] CreateTransportedEventRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        var result = await shipmentService.CreateTransportedEventAsync(
            userId,
            shipmentId,
            batchId,
            request,
            idempotencyKey,
            cancellationToken);
        return result.Status switch
        {
            OperationStatus.Success => StatusCode(StatusCodes.Status201Created, result.Value),
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            OperationStatus.InvalidInput => UnprocessableEntity(),
            OperationStatus.Conflict => Conflict(),
            _ => throw new InvalidOperationException("Unexpected transported event result.")
        };
    }

    private bool TryGetUserId(out long userId) =>
        long.TryParse(User.FindFirstValue("sub"), out userId);
}
