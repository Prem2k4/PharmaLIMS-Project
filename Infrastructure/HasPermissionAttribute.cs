using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PharmaLIMS.Data;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;

namespace PharmaLIMS.Infrastructure;

/// <summary>
/// Restricts an action to users whose role grants the given permission code
/// (e.g. [HasPermission("Samples.Accept")]).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class HasPermissionAttribute : Attribute, IAuthorizationFilter
{
    private readonly string _permission;

    public HasPermissionAttribute(string permission) => _permission = permission;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new ChallengeResult();
            return;
        }

        var userService = context.HttpContext.RequestServices.GetRequiredService<IUserService>();
        var userIdClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var userId))
        {
            context.Result = new ForbidResult();
            return;
        }

        // Synchronous-over-async is acceptable inside the filter pipeline here
        // because permission checks are single indexed queries.
        var allowed = userService.HasPermissionAsync(userId, _permission)
            .GetAwaiter().GetResult();

        if (!allowed)
            context.Result = new ForbidResult();
    }
}
