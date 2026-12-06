namespace AgriTraceability.Domain.Entities;

public sealed class Organization
{
    public long OrganizationId { get; set; }
    public string OrganizationCode { get; set; } = string.Empty;
    public string OrganizationName { get; set; } = string.Empty;
    public string OrganizationType { get; set; } = string.Empty;
    public string? AddressText { get; set; }
    public string? ContactInfo { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class Role
{
    public short RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemRole { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Permission
{
    public long PermissionId { get; set; }
    public string PermissionCode { get; set; } = string.Empty;
    public string PermissionName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class OrganizationMember
{
    public long OrganizationMemberId { get; set; }
    public long OrganizationId { get; set; }
    public long UserId { get; set; }
    public string MemberStatus { get; set; } = "ACTIVE";
    public DateTime JoinedAt { get; set; }
}

public sealed class UserOrganizationRole
{
    public long UserOrganizationRoleId { get; set; }
    public long OrganizationId { get; set; }
    public long UserId { get; set; }
    public short RoleId { get; set; }
    public bool IsActive { get; set; } = true;
    public long GrantedBy { get; set; }
    public DateTime GrantedAt { get; set; }
}

public sealed class RolePermission
{
    public short RoleId { get; set; }
    public long PermissionId { get; set; }
}

public sealed class RefreshToken
{
    public long RefreshTokenId { get; set; }
    public long UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public long? ReplacedByTokenId { get; set; }
}
