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

    protected const string NoDepartment = "__no_department__";

    protected async Task<string?> GetDeptNameRestrictionAsync()
    {
        if (!User.IsInRole("DeptAdmin")) return null;
        if (!Guid.TryParse(User.FindFirst("DepartmentID")?.Value, out var deptId)) return NoDepartment;
        return await _db.Departments
            .Where(d => d.DepartmentID == deptId)
            .Select(d => d.DepartmentName)
            .FirstOrDefaultAsync() ?? NoDepartment;
    }

    protected async Task<bool> CanAccessDepartmentAsync(string? department)
    {
        var restriction = await GetDeptNameRestrictionAsync();
        return restriction == null || department == restriction;
    }

    protected ObjectResult Denied(string message) => StatusCode(403, new { message });
}
