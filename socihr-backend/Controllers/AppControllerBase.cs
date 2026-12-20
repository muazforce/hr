using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using socihr_backend.Data;
using socihr_backend.Helpers;

namespace socihr_backend.Controllers;

public abstract class AppControllerBase : ControllerBase
{
    protected readonly AppDbContext _db;

    protected AppControllerBase(AppDbContext db) => _db = db;

    protected Guid CurrentUserId
    {
        get
        {
            var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return id != null ? Guid.Parse(id) : Guid.Empty;
        }
    }

    protected string CurrentUserName => User.FindFirst(ClaimTypes.Name)?.Value ?? "";

    protected void Audit(string action, string details) =>
        SecurityAuditLog.Write(_db, HttpContext, CurrentUserId, CurrentUserName, action, details);

    protected Guid? GetDeptIdRestriction()
    {
        if (!User.IsInRole("DeptAdmin")) return null;
        var claim = User.FindFirst("DepartmentID")?.Value;
        return claim != null ? Guid.Parse(claim) : null;
    }

    protected async Task<string?> GetDeptNameRestrictionAsync()
    {
        var deptId = GetDeptIdRestriction();
        if (!deptId.HasValue) return null;
        return await _db.Departments
            .Where(d => d.DepartmentID == deptId)
            .Select(d => d.DepartmentName)
            .FirstOrDefaultAsync();
    }
}
