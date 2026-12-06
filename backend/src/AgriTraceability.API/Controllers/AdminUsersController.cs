using System.ComponentModel.DataAnnotations;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriTraceability.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/admin/users")]
public sealed class AdminUsersController(
    IAccountManagementService accountManagementService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(AccountSummaryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        [FromBody] CreateAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!long.TryParse(User.FindFirst("sub")?.Value, out var actorUserId))
        {
            return Unauthorized();
        }

        var result = await accountManagementService.CreateAsync(
            new CreateAccountCommand(
                request.OrganizationId,
                request.Email,
                request.Username,
                request.FullName,
                request.InitialPassword,
                request.RoleIds),
            actorUserId,
            cancellationToken);

        return result.Status switch
        {
            AccountCreationStatus.Created =>
                Created("/api/v1/admin/users", result.Account),
            AccountCreationStatus.NotAuthorized => Forbid(),
            AccountCreationStatus.OrganizationUnavailable => NotFound(),
            AccountCreationStatus.DuplicateEmail or AccountCreationStatus.DuplicateUsername =>
                Conflict(),
            AccountCreationStatus.InvalidRoles => UnprocessableEntity(),
            _ => throw new InvalidOperationException(
                $"Unhandled account creation status: {result.Status}.")
        };
    }
}

public sealed class CreateAccountRequest
{
    [Range(1, long.MaxValue)]
    public long OrganizationId { get; init; }

    [Required]
    [EmailAddress]
    [StringLength(255)]
    public string Email { get; init; } = string.Empty;

    [StringLength(100)]
    public string? Username { get; init; }

    [Required]
    [StringLength(255, MinimumLength = 1)]
    public string FullName { get; init; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string InitialPassword { get; init; } = string.Empty;

    [Required]
    [MinLength(1)]
    public short[] RoleIds { get; init; } = [];
}
