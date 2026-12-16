using System.Security.Claims;
using CompanyName.MyMeetings.Modules.UserAccess.Application.Authorization.GetUserPermissions;
using CompanyName.MyMeetings.Modules.UserAccess.Application.Contracts;
using Microsoft.AspNetCore.Authorization;

namespace CompanyName.MyMeetings.API.Configuration.Authorization
{
    internal class HasPermissionAuthorizationHandler : AuthorizationHandler<HasPermissionAuthorizationRequirement>
    {
        private readonly IUserAccessModule _userAccessModule;

        public HasPermissionAuthorizationHandler(IUserAccessModule userAccessModule)
        {
            _userAccessModule = userAccessModule;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            HasPermissionAuthorizationRequirement requirement)
        {
            if (context.Resource is not HttpContext httpContext ||
                context.User.Identity?.IsAuthenticated != true ||
                !Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
                httpContext.GetEndpoint() is not { } endpoint)
            {
                context.Fail();
                return;
            }

            var required = endpoint.Metadata.GetOrderedMetadata<HasPermissionAttribute>();
            if (required.Count == 0)
            {
                context.Fail();
                return;
            }

            var permissions = await _userAccessModule.ExecuteQueryAsync(new GetUserPermissionsQuery(userId));
            var granted = permissions.Select(permission => permission.Code).ToHashSet(StringComparer.Ordinal);

            if (required.All(permission => granted.Contains(permission.Name)))
            {
                context.Succeed(requirement);
            }
            else
            {
                context.Fail();
            }
        }
    }
}
