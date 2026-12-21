using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using socihr_backend.Data;
using socihr_backend.Models;

namespace socihr_backend.Controllers;

[Authorize(Roles = "SuperAdmin,DeptAdmin")]
[ApiController]
[Route("api/[controller]")]
public class EngagementController : AppControllerBase
{
    private const string OtherDepartment = "You can only update staff in your own department.";

    public EngagementController(AppDbContext db) : base(db) { }

    [HttpGet]
    public async Task<IActionResult> GetBySession([FromQuery] Guid sessionId)
    {
        try
        {
            var deptName = await GetDeptNameRestrictionAsync();
            var engagements = await _db.Engagements
                .AsNoTracking()
                .Include(e => e.Staff)
                .Include(e => e.Post)
                    .ThenInclude(p => p!.Platform)
                .Include(e => e.Post)
                    .ThenInclude(p => p!.Company)
                .Where(e => e.SessionID == sessionId && (deptName == null || e.Staff!.Department == deptName))
                .ToListAsync();

            var result = engagements
                .Where(e => e.Staff != null && e.Post != null && e.Post.Platform != null)
                .Select(e => new
                {
                    e.EngagementID,
                    e.SessionID,
                    e.PostID,
                    e.StaffID,
                    StaffName = e.Staff!.FullName ?? "[deleted staff]",
                    Department = e.Staff!.Department ?? "-",
                    StaffType = e.Staff!.StaffType ?? "Permanent",
                    CompanyID = e.Post!.CompanyID,
                    CompanyName = e.Post!.Company != null ? e.Post.Company.CompanyName : "No Company",
                    PlatformID = e.Post!.PlatformID,
                    PlatformName = e.Post!.Platform!.PlatformName ?? "Unknown",
                    PostLink = e.Post!.PostLink ?? "",
                    e.Status,
                    e.IsLiked,
                    e.IsCommented,
                    e.IsShared,
                    e.Reason,
                    e.UpdatedBy,
                    e.UpdatedAt
                });

            return Ok(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GetBySession error: {ex}");
            return StatusCode(500, new { message = "Failed to load engagements." });
        }
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateStatusRequest req)
    {
        var engagement = await _db.Engagements.Include(e => e.Staff).FirstOrDefaultAsync(e => e.EngagementID == id);
        if (engagement == null) return NotFound(new { message = "Engagement not found." });
        if (!await CanAccessDepartmentAsync(engagement.Staff?.Department)) return Denied(OtherDepartment);

        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var userId = userIdClaim != null ? Guid.Parse(userIdClaim) : Guid.Empty;

        var audit = new AuditTrail
        {
            AuditID = Guid.NewGuid(),
            EngagementID = engagement.EngagementID,
            PreviousStatus = engagement.Status,
            NewStatus = req.Status,
            UpdatedBy = userId,
            UpdatedAt = DateTime.UtcNow
        };
        _db.AuditTrails.Add(audit);

        engagement.Status = req.Status;
        engagement.UpdatedBy = userId;
        engagement.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(new { engagement.EngagementID, engagement.Status });
    }

    [HttpPatch("{id:guid}/action")]
    public async Task<IActionResult> UpdateAction(Guid id, [FromBody] UpdateActionRequest req)
    {
        try
        {
            var engagement = await _db.Engagements
                .Include(e => e.Staff)
                .Include(e => e.Post).ThenInclude(p => p!.Platform)
                .FirstOrDefaultAsync(e => e.EngagementID == id);
            if (engagement == null) return NotFound(new { message = "Engagement not found." });
            if (!await CanAccessDepartmentAsync(engagement.Staff?.Department)) return Denied(OtherDepartment);

            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = userIdClaim != null ? Guid.Parse(userIdClaim) : Guid.Empty;

            var actionLower = req.Action.ToLower();

            switch (actionLower)
            {
                case "like":    engagement.IsLiked    = req.Value; break;
                case "comment": engagement.IsCommented = req.Value; break;
                case "share":   engagement.IsShared   = req.Value; break;
                default: return BadRequest(new { message = "Invalid action. Must be like, comment, or share." });
            }

            var prevStatus = engagement.Status;
            engagement.Status = (engagement.IsLiked && engagement.IsCommented && engagement.IsShared) ? "Completed" : "Missed";
            engagement.UpdatedBy = userId;
            engagement.UpdatedAt = DateTime.UtcNow;

            if (prevStatus != engagement.Status)
            {
                _db.AuditTrails.Add(new AuditTrail
                {
                    AuditID = Guid.NewGuid(),
                    EngagementID = engagement.EngagementID,
                    PreviousStatus = prevStatus,
                    NewStatus = engagement.Status,
                    UpdatedBy = userId,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
            return Ok(new
            {
                engagement.EngagementID,
                engagement.Status,
                engagement.IsLiked,
                engagement.IsCommented,
                engagement.IsShared
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"UpdateAction error: {ex}");
            return StatusCode(500, new { message = "Failed to update engagement." });
        }
    }

    [HttpPatch("{id:guid}/reason")]
    public async Task<IActionResult> UpdateReason(Guid id, [FromBody] UpdateReasonRequest req)
    {
        var engagement = await _db.Engagements.Include(e => e.Staff).FirstOrDefaultAsync(e => e.EngagementID == id);
        if (engagement == null) return NotFound(new { message = "Engagement not found." });
        if (!await CanAccessDepartmentAsync(engagement.Staff?.Department)) return Denied(OtherDepartment);

        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var userId = userIdClaim != null ? Guid.Parse(userIdClaim) : Guid.Empty;

        var trimmed = string.IsNullOrWhiteSpace(req.Reason) ? null : req.Reason.Trim();
        if (trimmed != null && trimmed.Length > 500) return BadRequest(new { message = "Reason must be at most 500 characters." });
        engagement.Reason = trimmed == null ? null : System.Net.WebUtility.HtmlEncode(trimmed);
        engagement.UpdatedBy = userId;
        engagement.UpdatedAt = DateTime.UtcNow;

        try { await _db.SaveChangesAsync(); } catch (DbUpdateException ex) when (ex.InnerException != null && ex.InnerException.Message.Contains("duplicate")) { return Conflict(new { message = "Duplicate engagement detected." }); }
        return Ok(new { engagement.EngagementID, engagement.Reason });
    }

    [HttpPost("bulk-update")]
    public async Task<IActionResult> BulkUpdateStatus([FromBody] BulkUpdateRequest req)
    {
        if (req.EngagementIDs == null || req.EngagementIDs.Count == 0)
            return BadRequest(new { message = "No engagement IDs provided." });

        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var userId = userIdClaim != null ? Guid.Parse(userIdClaim) : Guid.Empty;

        var engagements = await _db.Engagements
            .Include(e => e.Staff)
            .Include(e => e.Post).ThenInclude(p => p!.Platform)
            .Where(e => req.EngagementIDs.Contains(e.EngagementID))
            .ToListAsync();

        if (engagements.Count == 0)
            return NotFound(new { message = "No engagements found." });

        var deptName = await GetDeptNameRestrictionAsync();
        if (deptName != null && engagements.Any(e => e.Staff?.Department != deptName))
            return Denied(OtherDepartment);

        var now = DateTime.UtcNow;
        var audits = new List<AuditTrail>();

        foreach (var engagement in engagements)
        {
            audits.Add(new AuditTrail
            {
                AuditID = Guid.NewGuid(),
                EngagementID = engagement.EngagementID,
                PreviousStatus = engagement.Status,
                NewStatus = req.Status,
                UpdatedBy = userId,
                UpdatedAt = now
            });

            if (req.Status == "Completed")
            {
                engagement.IsLiked = true;
                engagement.IsCommented = true;
                engagement.IsShared = true;
            }
            else if (req.Status == "Missed")
            {
                engagement.IsLiked = false;
                engagement.IsCommented = false;
                engagement.IsShared = false;
            }

            engagement.Status = req.Status;
            engagement.UpdatedBy = userId;
            engagement.UpdatedAt = now;
        }

        _db.AuditTrails.AddRange(audits);
        await _db.SaveChangesAsync();

        return Ok(new { 
            message = $"Successfully updated {engagements.Count} engagement(s).",
            updatedCount = engagements.Count,
            status = req.Status
        });
    }
}
