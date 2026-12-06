using Microsoft.AspNetCore.Authorization;

namespace AgriTraceability.API.Authorization;

public sealed record PermissionRequirement(string PermissionCode) : IAuthorizationRequirement;
