using System.Security.Claims;
using Hospital.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Hospital.Infrastructure.Auth;


public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}


public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        const string prefix = "Permission:";

        if (!policyName.StartsWith(
            prefix, StringComparison.Ordinal))
        {
            return await base.GetPolicyAsync(policyName);
        }

        var permission = policyName[prefix.Length..];

        if (string.IsNullOrWhiteSpace(permission))
            return null;

        return new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(
                new PermissionRequirement(permission))
            .Build();
    }
}


public sealed class PermissionAuthorizationHandler(IPermissionRepository repository) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return;

        var userIdValue = context.User.FindFirst(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue?.Value, out var userId))
            return;

        var hasPermission =
            await repository.HasPermissionAsync(
                userId,
                requirement.Permission);

        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}