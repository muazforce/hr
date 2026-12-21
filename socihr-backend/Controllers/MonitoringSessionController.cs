using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using socihr_backend.Data;
using socihr_backend.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SkiaSharp;
using socihr_backend.Helpers;
using ClosedXML.Excel;
using socihr_backend.Reports;

namespace socihr_backend.Controllers;

[Authorize(Roles = "SuperAdmin,DeptAdmin")]
[ApiController]
[Route("api/[controller]")]
public class MonitoringSessionController : AppControllerBase
{
    public MonitoringSessionController(AppDbContext db) : base(db) { }

    private Task<bool> HasOtherDepartmentTicksAsync(IQueryable<Engagement> engagements, string deptName) =>
        engagements.AnyAsync(e => (e.IsLiked || e.IsCommented || e.IsShared) &&
            (e.Staff!.Department == null || e.Staff.Department != deptName));

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeArchived = false)
    {
        var query = _db.MonitoringSessions.AsNoTracking().AsQueryable();
        
        if (!includeArchived)
            query = query.Where(s => !s.IsArchived);
        
        var sessions = await query
            .OrderByDescending(s => s.SessionDate)
            .ToListAsync();

        var sessionIds = sessions.Select(s => s.SessionID).ToList();
        var posts = await _db.SessionPosts
            .AsNoTracking()
            .Include(p => p.Platform)
            .Include(p => p.Company)
            .Where(p => sessionIds.Contains(p.SessionID))
            .ToListAsync();

        var result = sessions.Select(s => {
            var sessionPosts = posts.Where(p => p.SessionID == s.SessionID).ToList();
            return new
            {
                s.SessionID,
                s.SessionDate,
                s.CreatedBy,
                s.CreatedAt,
                s.IsArchived,
                s.ArchivedBy,
                s.ArchivedAt,
                Posts = sessionPosts.Select(p => new
                {
                    p.PostID,
                    p.PlatformID,
                    PlatformName = p.Platform!.PlatformName,
                    p.PostLink,
                    p.CompanyID,
                    CompanyName = p.Company != null ? p.Company.CompanyName : "No Company"
                }),
                Companies = sessionPosts
                    .Where(p => p.Company != null)
                    .Select(p => new
                    {
                        p.CompanyID,
                        CompanyName = p.Company!.CompanyName
                    })
                    .GroupBy(c => c.CompanyID)
                    .Select(g => g.First())
            };
        });

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var session = await _db.MonitoringSessions.AsNoTracking().FirstOrDefaultAsync(s => s.SessionID == id);
        if (session == null) return NotFound(new { message = "Session not found." });

        var posts = await _db.SessionPosts
            .AsNoTracking()
            .Include(p => p.Platform)
            .Include(p => p.Company)
            .Where(p => p.SessionID == id)
            .ToListAsync();

        return Ok(new
        {
            session.SessionID,
            session.SessionDate,
            session.CreatedBy,
            session.CreatedAt,
            Posts = posts.Select(p => new
            {
                p.PostID,
                p.PlatformID,
                PlatformName = p.Platform!.PlatformName,
                p.PostLink,
                p.CompanyID,
                CompanyName = p.Company != null ? p.Company.CompanyName : "No Company"
            }),
            Companies = posts
                .Where(p => p.Company != null)
                .Select(p => new
                {
                    p.CompanyID,
                    CompanyName = p.Company!.CompanyName
                })
                .GroupBy(c => c.CompanyID)
                .Select(g => g.First())
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSessionRequest req)
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var userId = userIdClaim != null ? Guid.Parse(userIdClaim) : Guid.Empty;

        var session = new MonitoringSession
        {
            SessionID = Guid.NewGuid(),
            SessionDate = req.SessionDate,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };
        _db.MonitoringSessions.Add(session);

        if (req.CompanyIDs != null && req.CompanyIDs.Count > 0 && req.Posts != null && req.Posts.Count > 0)
        {
            foreach (var companyId in req.CompanyIDs)
            {
                foreach (var postReq in req.Posts)
                {
                    var post = new SessionPost
                    {
                        PostID = Guid.NewGuid(),
                        SessionID = session.SessionID,
                        PlatformID = postReq.PlatformID,
                        CompanyID = companyId,
                        PostLink = ""
                    };
                    _db.SessionPosts.Add(post);
                }
            }
        }
        else if (req.Posts != null && req.Posts.Count > 0)
        {
            foreach (var postReq in req.Posts)
            {
                var post = new SessionPost
                {
                    PostID = Guid.NewGuid(),
                    SessionID = session.SessionID,
                    PlatformID = postReq.PlatformID,
                    CompanyID = null,
                    PostLink = ""
                };
                _db.SessionPosts.Add(post);
            }
        }

        await _db.SaveChangesAsync();

        var activeStaff = await _db.Staff.Where(s => s.Status == "Active" && !s.IsArchived).ToListAsync();
        
        var createdPosts = await _db.SessionPosts.Where(p => p.SessionID == session.SessionID).ToListAsync();

        foreach (var staff in activeStaff)
        {
            foreach (var post in createdPosts)
            {
                _db.Engagements.Add(new Engagement
                {
                    EngagementID = Guid.NewGuid(),
                    SessionID = session.SessionID,
                    PostID = post.PostID,
                    StaffID = staff.StaffID,
                    Status = "Missed"
                });
            }
        }

        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = session.SessionID }, new { session.SessionID });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSessionRequest req)
    {
        try
        {
            var session = await _db.MonitoringSessions.FindAsync(id);
            if (session == null) return NotFound(new { message = "Session not found." });

            session.SessionDate = req.SessionDate;

            var currentPosts = await _db.SessionPosts
                .Where(p => p.SessionID == id)
                .ToListAsync();

            var desiredPairs = new HashSet<(Guid? companyID, Guid platformID)>();
            if (req.CompanyIDs != null && req.CompanyIDs.Count > 0 && req.PlatformIDs != null && req.PlatformIDs.Count > 0)
            {
                foreach (var cId in req.CompanyIDs)
                    foreach (var pId in req.PlatformIDs)
                        desiredPairs.Add((cId, pId));
            }
            else if (req.PlatformIDs != null && req.PlatformIDs.Count > 0)
            {
                foreach (var pId in req.PlatformIDs)
                    desiredPairs.Add((null, pId));
            }

            var postsToRemove = currentPosts.Where(p =>
                !desiredPairs.Contains((p.CompanyID, p.PlatformID))).ToList();

            var currentPairs = currentPosts.Select(p => (p.CompanyID, p.PlatformID)).ToHashSet();
            var pairsToAdd = desiredPairs.Where(d => !currentPairs.Contains(d)).ToList();

            if (postsToRemove.Any())
            {
                var removePostIds = postsToRemove.Select(p => p.PostID).ToList();

                var deptName = await GetDeptNameRestrictionAsync();
                if (deptName != null && await HasOtherDepartmentTicksAsync(_db.Engagements.Where(e => removePostIds.Contains(e.PostID)), deptName))
                    return Denied("Cannot remove these posts: other departments have already recorded engagement on them. Ask a SuperAdmin.");

                var removeEngIds = await _db.Engagements
                    .Where(e => removePostIds.Contains(e.PostID))
                    .Select(e => e.EngagementID)
                    .ToListAsync();

                var audits = await _db.AuditTrails
                    .Where(a => removeEngIds.Contains(a.EngagementID))
                    .ToListAsync();
                _db.AuditTrails.RemoveRange(audits);

                var engsToRemove = await _db.Engagements
                    .Where(e => removePostIds.Contains(e.PostID))
                    .ToListAsync();
                _db.Engagements.RemoveRange(engsToRemove);
                _db.SessionPosts.RemoveRange(postsToRemove);
            }

            if (pairsToAdd.Any())
            {
                var activeStaff = await _db.Staff
                    .Where(s => s.Status == "Active" && !s.IsArchived)
                    .ToListAsync();

                foreach (var (companyID, platformID) in pairsToAdd)
                {
                    var post = new SessionPost
                    {
                        PostID = Guid.NewGuid(),
                        SessionID = id,
                        PlatformID = platformID,
                        CompanyID = companyID,
                        PostLink = ""
                    };
                    _db.SessionPosts.Add(post);

                    foreach (var staff in activeStaff)
                    {
                        _db.Engagements.Add(new Engagement
                        {
                            EngagementID = Guid.NewGuid(),
                            SessionID = id,
                            PostID = post.PostID,
                            StaffID = staff.StaffID,
                            Status = "Missed"
                        });
                    }
                }
            }

            await _db.SaveChangesAsync();

            var updatedPosts = await _db.SessionPosts
                .AsNoTracking()
                .Include(p => p.Platform)
                .Include(p => p.Company)
                .Where(p => p.SessionID == id)
                .ToListAsync();

            return Ok(new
            {
                session.SessionID,
                session.SessionDate,
                session.CreatedBy,
                session.CreatedAt,
                session.IsArchived,
                Posts = updatedPosts.Select(p => new
                {
                    p.PostID,
                    p.PlatformID,
                    PlatformName = p.Platform!.PlatformName,
                    p.PostLink,
                    p.CompanyID,
                    CompanyName = p.Company != null ? p.Company.CompanyName : "No Company"
                }),
                Companies = updatedPosts
                    .Where(p => p.Company != null)
                    .Select(p => new { p.CompanyID, CompanyName = p.Company!.CompanyName })
                    .GroupBy(c => c.CompanyID)
                    .Select(g => g.First())
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var session = await _db.MonitoringSessions.FindAsync(id);
            if (session == null) return NotFound(new { message = "Session not found." });

            var deptName = await GetDeptNameRestrictionAsync();
            if (deptName != null && await HasOtherDepartmentTicksAsync(_db.Engagements.Where(e => e.SessionID == id), deptName))
                return Denied("Cannot delete this session: other departments have already recorded engagement in it. Archive it or ask a SuperAdmin.");

            var engagementIds = await _db.Engagements
                .Where(e => e.SessionID == id)
                .Select(e => e.EngagementID)
                .ToListAsync();

            var audits = await _db.AuditTrails
                .Where(a => engagementIds.Contains(a.EngagementID))
                .ToListAsync();
            _db.AuditTrails.RemoveRange(audits);

            var engagements = await _db.Engagements
                .Where(e => e.SessionID == id)
                .ToListAsync();
            _db.Engagements.RemoveRange(engagements);

            var posts = await _db.SessionPosts
                .Where(p => p.SessionID == id)
                .ToListAsync();
            _db.SessionPosts.RemoveRange(posts);

            _db.MonitoringSessions.Remove(session);

            Audit("session.deleted", $"{session.SessionDate:yyyy-MM-dd} (+{engagements.Count} engagements)");
            await _db.SaveChangesAsync();
            return NoContent();
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> ArchiveSession(Guid id)
    {
        try
        {
            var session = await _db.MonitoringSessions.FindAsync(id);
            if (session == null)
                return NotFound(new { message = "Session not found." });

            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = userIdClaim != null ? Guid.Parse(userIdClaim) : Guid.Empty;

            session.IsArchived = true;
            session.ArchivedBy = userId;
            session.ArchivedAt = DateTime.UtcNow;

            Audit("session.archived", session.SessionDate.ToString("yyyy-MM-dd"));
            await _db.SaveChangesAsync();

            return Ok(new { message = "Session archived successfully." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost("{id:guid}/restore")]
    public async Task<IActionResult> RestoreSession(Guid id)
    {
        try
        {
            var session = await _db.MonitoringSessions.FindAsync(id);
            if (session == null)
                return NotFound(new { message = "Session not found." });

            session.IsArchived = false;
            session.ArchivedBy = null;
            session.ArchivedAt = null;

            Audit("session.restored", session.SessionDate.ToString("yyyy-MM-dd"));
            await _db.SaveChangesAsync();

            return Ok(new { message = "Session restored successfully." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpGet("archived")]
    public async Task<IActionResult> GetArchivedSessions()
    {
        try
        {
            var sessions = await _db.MonitoringSessions
                .Where(s => s.IsArchived)
                .OrderByDescending(s => s.ArchivedAt)
                .ToListAsync();

            var sessionIds = sessions.Select(s => s.SessionID).ToList();
            var posts = await _db.SessionPosts
                .Include(p => p.Platform)
                .Include(p => p.Company)
                .Where(p => sessionIds.Contains(p.SessionID))
                .ToListAsync();

            var result = sessions.Select(s => {
                var sessionPosts = posts.Where(p => p.SessionID == s.SessionID).ToList();
                return new
                {
                    s.SessionID,
                    s.SessionDate,
                    s.CreatedBy,
                    s.CreatedAt,
                    s.IsArchived,
                    s.ArchivedBy,
                    s.ArchivedAt,
                    Posts = sessionPosts.Select(p => new
                    {
                        p.PostID,
                        p.PlatformID,
                        PlatformName = p.Platform!.PlatformName,
                        p.PostLink,
                        p.CompanyID,
                        CompanyName = p.Company != null ? p.Company.CompanyName : "No Company"
                    }),
                    Companies = sessionPosts
                        .Where(p => p.Company != null)
                        .Select(p => new
                        {
                            p.CompanyID,
                            CompanyName = p.Company!.CompanyName
                        })
                        .GroupBy(c => c.CompanyID)
                        .Select(g => g.First())
                };
            });

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }
    [HttpPatch("posts/{postId:guid}/link")]
    public async Task<IActionResult> UpdatePostLink(Guid postId, [FromBody] UpdatePostLinkRequest req)
    {
        var post = await _db.SessionPosts.FindAsync(postId);
        if (post == null) return NotFound(new { message = "Post not found." });

        post.PostLink = req.PostLink?.Trim() ?? "";
        await _db.SaveChangesAsync();

        return Ok(new { post.PostID, post.PostLink });
    }

    [HttpPost("{sessionId:guid}/add-staff")]
    public async Task<IActionResult> AddStaffToSession(Guid sessionId, [FromBody] AddStaffToSessionRequest req)
    {
        var session = await _db.MonitoringSessions.FindAsync(sessionId);
        if (session == null) return NotFound(new { message = "Session not found." });

        var posts = await _db.SessionPosts.Where(p => p.SessionID == sessionId).ToListAsync();
        if (!posts.Any()) return BadRequest(new { message = "Session has no posts." });

        var existingStaffIds = await _db.Engagements
            .Where(e => e.SessionID == sessionId)
            .Select(e => e.StaffID)
            .Distinct()
            .ToListAsync();

        var deptName = await GetDeptNameRestrictionAsync();
        var staffIdsToAdd = req.StaffIds.Distinct().ToList();
        var validStaff = await _db.Staff
            .Where(s => staffIdsToAdd.Contains(s.StaffID) 
                        && s.Status == "Active" 
                        && !s.IsArchived
                        && (deptName == null || s.Department == deptName)
                        && !existingStaffIds.Contains(s.StaffID))
            .ToListAsync();

        if (!validStaff.Any()) return BadRequest(new { message = "No valid staff to add (either not active, archived, or already in session)." });

        foreach (var staff in validStaff)
        {
            foreach (var post in posts)
            {
                _db.Engagements.Add(new Engagement
                {
                    EngagementID = Guid.NewGuid(),
                    SessionID = sessionId,
                    PostID = post.PostID,
                    StaffID = staff.StaffID,
                    Status = "Missed"
                });
            }
        }

        await _db.SaveChangesAsync();

        return Ok(new 
        { 
            message = $"Successfully added {validStaff.Count} staff to the session.",
            addedStaffCount = validStaff.Count 
        });
    }

    [HttpDelete("{sessionId:guid}/staff/{staffId:guid}")]
    public async Task<IActionResult> RemoveStaffFromSession(Guid sessionId, Guid staffId)
    {
        var session = await _db.MonitoringSessions.FindAsync(sessionId);
        if (session == null) return NotFound(new { message = "Session not found." });

        var staff = await _db.Staff.FindAsync(staffId);
        if (staff == null) return NotFound(new { message = "Staff not found." });
        if (!await CanAccessDepartmentAsync(staff.Department))
            return Denied("You can only remove staff in your own department.");

        var engagements = await _db.Engagements
            .Where(e => e.SessionID == sessionId && e.StaffID == staffId)
            .ToListAsync();
        if (!engagements.Any()) return NotFound(new { message = $"{staff.FullName} is not in this session." });

        var engagementIds = engagements.Select(e => e.EngagementID).ToList();
        var audits = await _db.AuditTrails
            .Where(a => engagementIds.Contains(a.EngagementID))
            .ToListAsync();

        _db.AuditTrails.RemoveRange(audits);
        _db.Engagements.RemoveRange(engagements);
        Audit("RemoveStaffFromSession",
            $"Removed {staff.FullName} ({engagements.Count} engagements, {audits.Count} audit rows) from session {session.SessionDate:yyyy-MM-dd}.");
        await _db.SaveChangesAsync();

        return Ok(new
        {
            message = $"Removed {staff.FullName} from the session ({engagements.Count} records).",
            removedEngagements = engagements.Count
        });
    }

    [HttpPost("multi-report")]
    public async Task<IActionResult> GenerateMultiReportPdf([FromBody] MultiSessionReportRequest req)
    {
        try
        {
            if (req.SessionIDs == null || req.SessionIDs.Count == 0)
                return BadRequest(new { message = "No session IDs provided." });

            var sessions = await _db.MonitoringSessions
                .AsNoTracking()
                .Where(s => req.SessionIDs.Contains(s.SessionID))
                .OrderBy(s => s.SessionDate)
                .ToListAsync();

            if (sessions.Count == 0)
                return NotFound(new { message = "No sessions found." });

            var sessionIds = sessions.Select(s => s.SessionID).ToList();

            var deptName = await GetDeptNameRestrictionAsync();
            var engagements = await _db.Engagements
                .AsNoTracking()
                .Include(e => e.Staff)
                .Include(e => e.Post)
                .ThenInclude(p => p!.Platform)
                .Include(e => e.Post)
                .ThenInclude(p => p!.Company)
                .Where(e => sessionIds.Contains(e.SessionID) && (deptName == null || e.Staff!.Department == deptName))
                .ToListAsync();

            var pdf = SessionPdfReport.GenerateMultiPdfDocument(sessions, engagements);

            var fileName = $"combined-monitoring-report-{sessions.Count}-sessions.pdf";
            Audit("report.exported", $"multi-report pdf ({sessions.Count} sessions)");
            await _db.SaveChangesAsync();
            return File(pdf, "application/pdf", fileName);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    [HttpPost("custom-report")]
    public async Task<IActionResult> GenerateCustomReportPdf([FromBody] CustomReportRequest req)
    {
        try
        {
            if (req.SessionIDs == null || req.SessionIDs.Count == 0)
                return BadRequest(new { message = "No session IDs provided." });

            var query = _db.MonitoringSessions.AsNoTracking()
                .Where(s => req.SessionIDs.Contains(s.SessionID));

            if (req.DateFrom.HasValue)
                query = query.Where(s => s.SessionDate >= DateOnly.FromDateTime(req.DateFrom.Value));
            if (req.DateTo.HasValue)
                query = query.Where(s => s.SessionDate <= DateOnly.FromDateTime(req.DateTo.Value));

            var sessions = await query.OrderBy(s => s.SessionDate).ToListAsync();

            if (sessions.Count == 0)
                return NotFound(new { message = "No sessions found." });

            var sessionIds = sessions.Select(s => s.SessionID).ToList();

            var deptName = await GetDeptNameRestrictionAsync();
            var engQuery = _db.Engagements
                .AsNoTracking()
                .Include(e => e.Staff)
                .Include(e => e.Post)
                .ThenInclude(p => p!.Platform)
                .Include(e => e.Post)
                .ThenInclude(p => p!.Company)
                .Where(e => sessionIds.Contains(e.SessionID) && (deptName == null || e.Staff!.Department == deptName));

            var engagements = await engQuery.ToListAsync();

            if (req.SelectedCompanyIDs != null && req.SelectedCompanyIDs.Count > 0)
                engagements = engagements.Where(e => e.Post != null && req.SelectedCompanyIDs.Any(id => id == e.Post.CompanyID)).ToList();
            if (req.SelectedPlatformIDs != null && req.SelectedPlatformIDs.Count > 0)
                engagements = engagements.Where(e => e.Post != null && req.SelectedPlatformIDs.Any(id => id == e.Post.PlatformID)).ToList();

            var pdf = await SessionPdfReport.GenerateCustomReportPdf(_db, sessions, engagements, req, deptName);

            var fileName = $"custom-report-{sessions.Count}-sessions.pdf";
            Audit("report.exported", $"custom-report pdf ({sessions.Count} sessions)");
            await _db.SaveChangesAsync();
            return File(pdf, "application/pdf", fileName);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    [HttpGet("{id:guid}/report")]
    public async Task<IActionResult> GenerateReportPdf(Guid id)
    {
        try
        {
            var session = await _db.MonitoringSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SessionID == id);
            
            if (session == null)
                return NotFound(new { message = "Session not found." });

            var deptName = await GetDeptNameRestrictionAsync();
            var engagements = await _db.Engagements
                .AsNoTracking()
                .Include(e => e.Staff)
                .Include(e => e.Post)
                .ThenInclude(p => p!.Platform)
                .Include(e => e.Post)
                .ThenInclude(p => p!.Company)
                .Where(e => e.SessionID == id && (deptName == null || e.Staff!.Department == deptName))
                .ToListAsync();

            var reportData = SessionReportBuilder.BuildReportData(session, engagements);

            var pdf = SessionPdfReport.GeneratePdfDocument(reportData);

            Audit("report.exported", $"session report pdf ({session.SessionDate:yyyy-MM-dd})");
            await _db.SaveChangesAsync();
            return File(pdf, "application/pdf", $"monitoring-report-{session.SessionDate:yyyy-MM-dd}.pdf");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}/report-excel")]
    public async Task<IActionResult> GenerateReportExcel(Guid id)
    {
        try
        {
            var session = await _db.MonitoringSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SessionID == id);

            if (session == null)
                return NotFound(new { message = "Session not found." });

            var deptName = await GetDeptNameRestrictionAsync();
            var engagements = await _db.Engagements
                .AsNoTracking()
                .Include(e => e.Staff)
                .Include(e => e.Post).ThenInclude(p => p!.Platform)
                .Include(e => e.Post).ThenInclude(p => p!.Company)
                .Where(e => e.SessionID == id && (deptName == null || e.Staff!.Department == deptName))
                .ToListAsync();

            var reportData = SessionReportBuilder.BuildReportData(session, engagements);

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Session Report");
            SessionExcelReport.FillSessionSheet(ws, reportData, session, 1, 1);
            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            workbook.SaveAs(ms);
            ms.Seek(0, SeekOrigin.Begin);

            Audit("report.exported", $"session report excel ({session.SessionDate:yyyy-MM-dd})");
            await _db.SaveChangesAsync();
            return File(ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"monitoring-report-{session.SessionDate:yyyy-MM-dd}.xlsx");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("multi-report-excel")]
    public async Task<IActionResult> GenerateMultiReportExcel([FromBody] MultiSessionReportRequest req)
    {
        try
        {
            if (req.SessionIDs == null || req.SessionIDs.Count == 0)
                return BadRequest(new { message = "No session IDs provided." });

            var sessions = await _db.MonitoringSessions
                .AsNoTracking()
                .Where(s => req.SessionIDs.Contains(s.SessionID))
                .OrderBy(s => s.SessionDate)
                .ToListAsync();

            if (sessions.Count == 0)
                return NotFound(new { message = "No sessions found." });

            var sessionIds = sessions.Select(s => s.SessionID).ToList();

            var deptName = await GetDeptNameRestrictionAsync();
            var engagements = await _db.Engagements
                .AsNoTracking()
                .Include(e => e.Staff)
                .Include(e => e.Post).ThenInclude(p => p!.Platform)
                .Include(e => e.Post).ThenInclude(p => p!.Company)
                .Where(e => sessionIds.Contains(e.SessionID) && (deptName == null || e.Staff!.Department == deptName))
                .ToListAsync();

            using var workbook = new XLWorkbook();

            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                var sessionEngagements = engagements.Where(e => e.SessionID == session.SessionID).ToList();
                var reportData = SessionReportBuilder.BuildReportData(session, sessionEngagements);

                var sheetName = $"Session {i + 1} - {session.SessionDate:yyyy-MM-dd}";
                if (sheetName.Length > 31) sheetName = $"Session {i + 1} - {session.SessionDate:yyyy-MM-dd}";
                sheetName = sheetName[..Math.Min(sheetName.Length, 31)];

                var ws = workbook.Worksheets.Add(sheetName);
                SessionExcelReport.FillSessionSheet(ws, reportData, session, 1, 1);
                ws.Columns().AdjustToContents();
            }

            using var ms = new MemoryStream();
            workbook.SaveAs(ms);
            ms.Seek(0, SeekOrigin.Begin);

            var fileName = $"combined-monitoring-report-{sessions.Count}-sessions.xlsx";
            Audit("report.exported", $"multi-report excel ({sessions.Count} sessions)");
            await _db.SaveChangesAsync();
            return File(ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message, stackTrace = ex.StackTrace });
        }
    }
}
