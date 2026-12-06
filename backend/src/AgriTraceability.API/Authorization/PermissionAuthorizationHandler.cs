using AgriTraceability.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AgriTraceability.API.Authorization;

public sealed class PermissionAuthorizationHandler(
    IAccessControlService accessControlService,
    IHttpContextAccessor httpContextAccessor)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userIdValue = context.User.FindFirst("sub")?.Value;
        if (!long.TryParse(userIdValue, out var userId))
        {
            return;
        }

        var httpContext = context.Resource switch
        {
            HttpContext requestContext => requestContext,
            AuthorizationFilterContext filterContext => filterContext.HttpContext,
            _ => httpContextAccessor.HttpContext
        };
        if (httpContext is null)
        {
            return;
        }

        var batchIdValue = httpContext.Request.RouteValues["batchId"]?.ToString()
            ?? httpContext.Request.Query["batchId"].FirstOrDefault();
        var organizationIdValue = httpContext.Request.RouteValues["organizationId"]?.ToString()
            ?? httpContext.Request.Query["organizationId"].FirstOrDefault();

        bool allowed;
        if (long.TryParse(batchIdValue, out var batchId) &&
            long.TryParse(organizationIdValue, out var organizationId))
        {
            allowed = await accessControlService.HasBatchPermissionInOrganizationAsync(
                userId,
                batchId,
                organizationId,
                requirement.PermissionCode,
                httpContext.RequestAborted);
        }
        else if (long.TryParse(batchIdValue, out batchId))
        {
            allowed = await accessControlService.HasBatchPermissionAsync(
                userId,
                batchId,
                requirement.PermissionCode,
                httpContext.RequestAborted);
        }
        else if (long.TryParse(organizationIdValue, out organizationId))
        {
            allowed = await accessControlService.HasOrganizationPermissionAsync(
                userId,
                organizationId,
                requirement.PermissionCode,
                httpContext.RequestAborted);
        }
        else
        {
            return;
        }

        if (allowed)
        {
            context.Succeed(requirement);
        }
    }
}
