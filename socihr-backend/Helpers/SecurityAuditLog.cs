using socihr_backend.Data;
using socihr_backend.Models;

namespace socihr_backend.Helpers;

public static class SecurityAuditLog
{
    public static void Write(
        AppDbContext db,
        Microsoft.AspNetCore.Http.HttpContext http,
        Guid userId,
        string username,
        string action,
        string details)
    {
        var ip = http.Connection.RemoteIpAddress?.ToString() ?? "";
        db.SecurityAudits.Add(new SecurityAudit
        {
            AuditID = Guid.NewGuid(),
            UserID = userId,
            Username = username ?? "",
            Action = action,
            Details = details ?? "",
            IpAddress = ip,
            CreatedAt = DateTime.UtcNow
        });
    }
}
