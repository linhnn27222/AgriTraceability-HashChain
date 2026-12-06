namespace AgriTraceability.Application.Interfaces;

public interface IAccessControlService
{
    Task<bool> HasOrganizationRoleAsync(
        long userId,
        long organizationId,
        string roleName,
        CancellationToken cancellationToken);

    Task<bool> HasOrganizationPermissionAsync(
        long userId,
        long organizationId,
        string permissionCode,
        CancellationToken cancellationToken);

    Task<bool> HasCatalogPermissionAsync(
        long userId,
        string permissionCode,
        bool administratorRequired,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<long>> GetOrganizationIdsWithPermissionAsync(
        long userId,
        string permissionCode,
        CancellationToken cancellationToken);

    Task<bool> HasBatchPermissionAsync(
        long userId,
        long batchId,
        string permissionCode,
        CancellationToken cancellationToken);

    Task<bool> HasBatchPermissionInOrganizationAsync(
        long userId,
        long batchId,
        long organizationId,
        string permissionCode,
        CancellationToken cancellationToken);
}
