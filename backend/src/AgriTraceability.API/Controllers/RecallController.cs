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
public sealed class RecallController(IRecallService recallService) : ControllerBase
{
    [HttpPost("recalls")]
    public async Task<IActionResult> Create(
        [FromBody] CreateRecallRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { code = "IDEMPOTENCY_KEY_REQUIRED" });

        var result = await recallService.CreateAsync(
            userId,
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
            _ => throw new InvalidOperationException("Unexpected recall result.")
        };
    }

    private bool TryGetUserId(out long userId) =>
        long.TryParse(User.FindFirstValue("sub"), out userId);
}
