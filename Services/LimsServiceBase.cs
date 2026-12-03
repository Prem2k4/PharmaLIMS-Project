using PharmaLIMS.Data;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <summary>Business-rule violation surfaced to controllers as a user-friendly error.</summary>
public class LimsException : Exception
{
    public LimsException(string message) : base(message) { }
}

/// <summary>Helper for stamping the audit context on every unit of work.</summary>
public static class Audit
{
    public static void Set(IUnitOfWork uow, User? user, string? reason = null, string? ip = null)
        => uow.SetAuditContext(new AuditContextInfo
        {
            UserId = user?.Id,
            UserName = user?.Email,
            Reason = reason,
            IpAddress = ip
        });
}
