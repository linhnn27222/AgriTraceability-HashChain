using AgriTraceability.Application.Interfaces;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Authorization;

public sealed class AccessControlService(
    ApplicationDbContext context) : IAccessControlService
{
    public Task<bool> HasOrganizationRoleAsync(
        long userId,
        long organizationId,
        string roleName,
        CancellationToken cancellationToken)
    {
        return (
            from member in context.OrganizationMembers
            join assignment in context.UserOrganizationRoles
                on new { member.OrganizationId, member.UserId }
                equals new { assignment.OrganizationId, assignment.UserId }
            join role in context.Roles
                on assignment.RoleId equals role.RoleId
            join account in context.UserAccounts
                on member.UserId equals account.UserId
            join organization in context.Organizations
                on member.OrganizationId equals organization.OrganizationId
            where member.UserId == userId &&
                  member.OrganizationId == organizationId &&
                  member.MemberStatus == "ACTIVE" &&
                  assignment.IsActive &&
                  role.IsActive &&
                  account.Status == "ACTIVE" &&
                  role.RoleName == roleName &&
                  organization.Status == "ACTIVE"
            select assignment.UserOrganizationRoleId)
            .AnyAsync(cancellationToken);
    }

    public Task<bool> HasOrganizationPermissionAsync(
        long userId,
        long organizationId,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        return (
            from member in context.OrganizationMembers
            join assignment in context.UserOrganizationRoles
                on new { member.OrganizationId, member.UserId }
                equals new { assignment.OrganizationId, assignment.UserId }
            join role in context.Roles
                on assignment.RoleId equals role.RoleId
            join rolePermission in context.RolePermissions
                on role.RoleId equals rolePermission.RoleId
            join permission in context.Permissions
                on rolePermission.PermissionId equals permission.PermissionId
            join account in context.UserAccounts
                on member.UserId equals account.UserId
            join organization in context.Organizations
                on member.OrganizationId equals organization.OrganizationId
            where member.UserId == userId &&
                  member.OrganizationId == organizationId &&
                  member.MemberStatus == "ACTIVE" &&
                  assignment.IsActive &&
                  role.IsActive &&
                  account.Status == "ACTIVE" &&
                  permission.PermissionCode == permissionCode &&
                  organization.Status == "ACTIVE"
            select permission.PermissionId)
            .AnyAsync(cancellationToken);
    }

    public Task<bool> HasCatalogPermissionAsync(
        long userId,
        string permissionCode,
        bool administratorRequired,
        CancellationToken cancellationToken)
    {
        return (
            from member in context.OrganizationMembers
            join assignment in context.UserOrganizationRoles
                on new { member.OrganizationId, member.UserId }
                equals new { assignment.OrganizationId, assignment.UserId }
            join role in context.Roles
                on assignment.RoleId equals role.RoleId
            join rolePermission in context.RolePermissions
                on role.RoleId equals rolePermission.RoleId
            join permission in context.Permissions
                on rolePermission.PermissionId equals permission.PermissionId
            join account in context.UserAccounts
                on member.UserId equals account.UserId
            join organization in context.Organizations
                on member.OrganizationId equals organization.OrganizationId
            where member.UserId == userId &&
                  member.MemberStatus == "ACTIVE" &&
                  assignment.IsActive &&
                  role.IsActive &&
                  (!administratorRequired || role.RoleName == "Administrator") &&
                  account.Status == "ACTIVE" &&
                  permission.PermissionCode == permissionCode &&
                  organization.Status == "ACTIVE"
            select permission.PermissionId)
            .AnyAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<long>> GetOrganizationIdsWithPermissionAsync(
        long userId,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        return await (
            from member in context.OrganizationMembers
            join assignment in context.UserOrganizationRoles
                on new { member.OrganizationId, member.UserId }
                equals new { assignment.OrganizationId, assignment.UserId }
            join role in context.Roles
                on assignment.RoleId equals role.RoleId
            join rolePermission in context.RolePermissions
                on role.RoleId equals rolePermission.RoleId
            join permission in context.Permissions
                on rolePermission.PermissionId equals permission.PermissionId
            join account in context.UserAccounts
                on member.UserId equals account.UserId
            join organization in context.Organizations
                on member.OrganizationId equals organization.OrganizationId
            where member.UserId == userId &&
                  member.MemberStatus == "ACTIVE" &&
                  assignment.IsActive &&
                  role.IsActive &&
                  account.Status == "ACTIVE" &&
                  permission.PermissionCode == permissionCode &&
                  organization.Status == "ACTIVE"
            select member.OrganizationId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasBatchPermissionAsync(
        long userId,
        long batchId,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        var organizationId = await context.Batches
            .Where(batch => batch.BatchId == batchId)
            .Select(batch => (long?)batch.OrganizationId)
            .SingleOrDefaultAsync(cancellationToken);

        return organizationId.HasValue &&
               await HasOrganizationPermissionAsync(
                   userId,
                   organizationId.Value,
                   permissionCode,
                   cancellationToken);
    }

    public async Task<bool> HasBatchPermissionInOrganizationAsync(
        long userId,
        long batchId,
        long organizationId,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        var belongsToOrganization = await context.Batches.AnyAsync(
            batch => batch.BatchId == batchId &&
                     batch.OrganizationId == organizationId,
            cancellationToken);

        return belongsToOrganization &&
               await HasOrganizationPermissionAsync(
                   userId,
                   organizationId,
                   permissionCode,
                   cancellationToken);
    }
}
