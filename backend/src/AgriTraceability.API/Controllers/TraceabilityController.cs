using AgriTraceability.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriTraceability.API.Controllers;

[ApiController]
[Route("api/v1/public")]
public sealed class TraceabilityController(
    IPublicTraceService publicTraceService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("qr/{publicCode}")]
    public async Task<IActionResult> GetByQr(
        [FromRoute] string publicCode,
        CancellationToken cancellationToken)
    {
        var result = await publicTraceService.GetByPublicCodeAsync(
            publicCode,
            cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }
}
