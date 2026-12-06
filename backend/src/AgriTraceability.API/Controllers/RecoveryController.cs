using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AgriTraceability.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriTraceability.API.Controllers;

[ApiController]
[Authorize(Roles = "Administrator")]
[Route("api/v1/recovery")]
public sealed class RecoveryController(IRecoveryService recoveryService) : ControllerBase
{
    [HttpPost("begin")]
    public async Task<IActionResult> Begin(
        [FromBody] BeginRecoveryApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!long.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        var result = await recoveryService.BeginAsync(
            new BeginRecoveryRequest(userId, request.BackupReference),
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("{recoveryOperationId:long}/complete")]
    public async Task<IActionResult> Complete(
        long recoveryOperationId,
        [FromBody] CompleteRecoveryApiRequest request,
        CancellationToken cancellationToken)
    {
        var result = await recoveryService.CompleteAsync(
            new CompleteRecoveryRequest(recoveryOperationId, request.BatchIds),
            cancellationToken);
        return Ok(result);
    }
}

public sealed class BeginRecoveryApiRequest
{
    [Required]
    [MaxLength(500)]
    public string BackupReference { get; set; } = string.Empty;
}

public sealed class CompleteRecoveryApiRequest
{
    [Required]
    [MinLength(1)]
    public long[] BatchIds { get; set; } = [];
}
