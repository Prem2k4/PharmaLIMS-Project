using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using PharmaLIMS.Data;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;

namespace PharmaLIMS.Infrastructure;

/// <summary>
/// Base controller: stamps the audit context (user, IP) on every request and
/// exposes helpers for the current user and mandatory change reasons.
/// </summary>
public abstract class LimsController : Controller
{
    private readonly IUnitOfWork _uow;
    private AuditContextInfo? _audit;
    private User? _currentUser;
    private bool _userLoaded;

    protected LimsController(IUnitOfWork uow) => _uow = uow;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        _audit = new AuditContextInfo
        {
            UserId = CurrentUserId,
            UserName = User.Identity?.Name,
            IpAddress = IpAddress
        };
        _uow.SetAuditContext(_audit);
        base.OnActionExecuting(context);
    }

    private int? CurrentUserId
    {
        get
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out var id) ? id : null;
        }
    }

    protected string? IpAddress => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>Sets the mandatory reason captured into AuditTrail rows for this request.</summary>
    protected void SetAuditReason(string? reason)
    {
        if (_audit is not null) _audit.Reason = reason;
    }

    /// <summary>Loads the signed-in user (with role) once per request.</summary>
    protected async Task<User> CurrentUserAsync()
    {
        if (_userLoaded) return _currentUser!;
        _userLoaded = true;

        var userService = HttpContext.RequestServices.GetRequiredService<IUserService>();
        _currentUser = CurrentUserId is { } id
            ? await userService.GetWithRoleAsync(id)
            : null;

        if (_currentUser is null)
            throw new UnauthorizedAccessException("No authenticated user.");
        return _currentUser;
    }
}
