namespace AgriTraceability.Application.DTOs;

public sealed record OrganizationRoleDto(
    long OrganizationId,
    string OrganizationName,
    IReadOnlyList<string> Roles);

public sealed record AuthenticatedUserDto(
    long UserId,
    string Email,
    string? Username,
    string FullName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<OrganizationRoleDto> Organizations);

public sealed record LoginResult(
    string AccessToken,
    DateTime ExpiresAt,
    string RefreshToken,
    AuthenticatedUserDto User);

public sealed record RefreshResult(
    string AccessToken,
    DateTime ExpiresAt,
    string RefreshToken);

public sealed record CreateAccountCommand(
    long OrganizationId,
    string Email,
    string? Username,
    string FullName,
    string InitialPassword,
    IReadOnlyList<short> RoleIds);

public sealed record AccountSummaryDto(
    long UserId,
    string Email,
    string? Username,
    string FullName,
    string Status,
    long OrganizationId,
    string OrganizationName,
    IReadOnlyList<string> Roles);

public enum AccountCreationStatus
{
    Created,
    NotAuthorized,
    OrganizationUnavailable,
    DuplicateEmail,
    DuplicateUsername,
    InvalidRoles
}

public sealed record AccountCreationResult(
    AccountCreationStatus Status,
    AccountSummaryDto? Account);
