using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using socihr_backend.Data;
using socihr_backend.Helpers;
using socihr_backend.Models;
using socihr_backend.Reports;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace socihr_backend.Reports;

internal static class ReportStatsQueries
{
    internal static List<DepartmentStatDto> BuildDepartmentStats(List<StaffPerformanceDto> staffPerf)
    {
        var deptGroups = staffPerf
            .GroupBy(s => string.IsNullOrWhiteSpace(s.Department) || s.Department == "-" ? "No Department" : s.Department)
            .OrderBy(g => g.Key == "No Department" ? "ZZZ" : g.Key)
            .ToList();

        return deptGroups.Select(g =>
        {
            var staffInDept = g.ToList();
            var completed = staffInDept.Sum(s => s.Completed);
            var missed = staffInDept.Sum(s => s.Missed);
            var total = completed + missed;
            var rate = total > 0 ? Math.Round((double)completed / total * 100) : 0;
            var likes = staffInDept.Sum(s => s.Likes);
            var comments = staffInDept.Sum(s => s.Comments);
            var shares = staffInDept.Sum(s => s.Shares);

            var top5InDept = staffInDept
                .OrderByDescending(s => s.CompletionRate)
                .ThenByDescending(s => s.Completed)
                .ThenByDescending(s => s.Total)
                .ThenBy(s => s.FullName)
                .Take(5)
                .Select((s, idx) => new StaffPerformanceDto
                {
                    Rank = idx + 1,
                    StaffID = s.StaffID,
                    FullName = s.FullName,
                    Department = s.Department,
                    Position = s.Position,
                    Status = s.Status,
                    Likes = s.Likes,
                    Comments = s.Comments,
                    Shares = s.Shares,
                    Completed = s.Completed,
                    Missed = s.Missed,
                    Total = s.Total,
                    CompletionRate = s.CompletionRate
                })
                .ToList();

            return new DepartmentStatDto
            {
                Department = g.Key,
                StaffCount = staffInDept.Count,
                Likes = likes,
                Comments = comments,
                Shares = shares,
                Completed = completed,
                Missed = missed,
                Total = total,
                Rate = rate,
                Top5 = top5InDept,
                AllStaff = staffInDept
            };
        }).ToList();
    }

    internal static async Task<List<PlatformStatDto>> GetPlatformStatsAsync(AppDbContext db,DateTime? from, DateTime? to, string? deptName = null)
    {
        var query = db.Engagements
            .Include(e => e.Post).ThenInclude(p => p!.Platform)
            .Include(e => e.Session)
            .Include(e => e.Staff)
            .AsQueryable();

        if (deptName != null)
            query = query.Where(e => e.Staff!.Department == deptName);

        if (from.HasValue)
        {
            var fromDate = DateOnly.FromDateTime(from.Value);
            query = query.Where(e => e.Session!.SessionDate >= fromDate);
        }
        if (to.HasValue)
        {
            var toDate = DateOnly.FromDateTime(to.Value);
            query = query.Where(e => e.Session!.SessionDate <= toDate);
        }

        var engagements = await query.ToListAsync();

        return engagements
            .GroupBy(e => e.Post!.Platform!.PlatformName)
            .Select(g =>
            {
                var completed = g.Sum(e => TickHelper.Ticked(e.Post!.Platform!.PlatformName, e.IsLiked, e.IsCommented, e.IsShared));
                var total = g.Sum(e => TickHelper.Expected(e.Post!.Platform!.PlatformName));
                var missed = total - completed;
                return new PlatformStatDto
                {
                    Platform = g.Key,
                    Completed = completed,
                    Missed = missed,
                    Total = total,
                    Rate = total > 0 ? Math.Round((double)completed / total * 100) : 0
                };
            })
            .OrderByDescending(p => p.Total)
            .ToList();
    }

    internal static async Task<List<CompanyStatDto>> GetCompanyStatsAsync(AppDbContext db,DateTime? from, DateTime? to, string? deptName = null)
    {
        var companies = await db.Companies
            .OrderBy(c => c.CompanyName)
            .ToListAsync();

        var query = db.Engagements
            .Include(e => e.Post).ThenInclude(p => p!.Platform)
            .Include(e => e.Session)
            .Include(e => e.Staff)
            .Where(e => e.Post!.CompanyID != null)
            .AsQueryable();

        if (deptName != null)
            query = query.Where(e => e.Staff!.Department == deptName);

        if (from.HasValue)
        {
            var fromDate = DateOnly.FromDateTime(from.Value);
            query = query.Where(e => e.Session!.SessionDate >= fromDate);
        }
        if (to.HasValue)
        {
            var toDate = DateOnly.FromDateTime(to.Value);
            query = query.Where(e => e.Session!.SessionDate <= toDate);
        }

        var engagements = await query.ToListAsync();

        return companies.Select(company =>
        {
            var companyEngagements = engagements.Where(e => e.Post!.CompanyID == company.CompanyID).ToList();
            var likes = companyEngagements.Count(e => e.IsLiked);
            var comments = companyEngagements.Count(e => e.IsCommented);
            var shares = companyEngagements.Count(e => e.IsShared);
            var completed = companyEngagements.Sum(e => TickHelper.Ticked(e.Post!.Platform!.PlatformName, e.IsLiked, e.IsCommented, e.IsShared));
            var total = companyEngagements.Sum(e => TickHelper.Expected(e.Post!.Platform!.PlatformName));
            var missed = total - completed;
            return new CompanyStatDto
            {
                Company = company.CompanyName,
                Likes = likes,
                Comments = comments,
                Shares = shares,
                Completed = completed,
                Missed = missed,
                Total = total,
                Rate = total > 0 ? Math.Round((double)completed / total * 100) : 0
            };
        }).ToList();
    }

    internal static async Task<List<DailyStatDto>> GetDailyStatsAsync(AppDbContext db,DateTime? from, DateTime? to, string? deptName = null)
    {
        var sessionQuery = db.MonitoringSessions.AsQueryable();

        if (from.HasValue)
        {
            var fromDate = DateOnly.FromDateTime(from.Value);
            sessionQuery = sessionQuery.Where(s => s.SessionDate >= fromDate);
        }
        if (to.HasValue)
        {
            var toDate = DateOnly.FromDateTime(to.Value);
            sessionQuery = sessionQuery.Where(s => s.SessionDate <= toDate);
        }

        var sessions = await sessionQuery.OrderBy(s => s.SessionDate).ToListAsync();
        var sessionIds = sessions.Select(s => s.SessionID).ToList();

        var engQuery = db.Engagements
            .Include(e => e.Post).ThenInclude(p => p!.Platform)
            .Include(e => e.Staff)
            .Where(e => sessionIds.Contains(e.SessionID));

        if (deptName != null)
            engQuery = engQuery.Where(e => e.Staff!.Department == deptName);

        var engagements = await engQuery.ToListAsync();

        return sessions
            .GroupBy(s => s.SessionDate)
            .Select(g =>
            {
                var sIds = g.Select(s => s.SessionID).ToList();
                var eng = engagements.Where(e => sIds.Contains(e.SessionID)).ToList();
                var completed = eng.Sum(e => TickHelper.Ticked(e.Post!.Platform!.PlatformName, e.IsLiked, e.IsCommented, e.IsShared));
                var total = eng.Sum(e => TickHelper.Expected(e.Post!.Platform!.PlatformName));
                var missed = total - completed;
                return new DailyStatDto
                {
                    Date = g.Key,
                    SessionCount = g.Count(),
                    Completed = completed,
                    Missed = missed,
                    Total = total,
                    Rate = total > 0 ? Math.Round((double)completed / total * 100, 1) : 0
                };
            })
            .OrderBy(d => d.Date)
            .ToList();
    }

    internal static async Task<List<PlatformStatDto>> GetPlatformStatsMultiDeptAsync(AppDbContext db,DateTime? from, DateTime? to, List<string>? deptFilter = null)
    {
        var query = db.Engagements
            .Include(e => e.Post).ThenInclude(p => p!.Platform)
            .Include(e => e.Session)
            .Include(e => e.Staff)
            .AsQueryable();

        if (deptFilter != null && deptFilter.Count > 0)
            query = query.Where(e => deptFilter.Contains(e.Staff!.Department));

        if (from.HasValue)
        {
            var fromDate = DateOnly.FromDateTime(from.Value);
            query = query.Where(e => e.Session!.SessionDate >= fromDate);
        }
        if (to.HasValue)
        {
            var toDate = DateOnly.FromDateTime(to.Value);
            query = query.Where(e => e.Session!.SessionDate <= toDate);
        }

        var engagements = await query.ToListAsync();

        return engagements
            .GroupBy(e => e.Post!.Platform!.PlatformName)
            .Select(g =>
            {
                var completed = g.Sum(e => TickHelper.Ticked(e.Post!.Platform!.PlatformName, e.IsLiked, e.IsCommented, e.IsShared));
                var total = g.Sum(e => TickHelper.Expected(e.Post!.Platform!.PlatformName));
                var missed = total - completed;
                return new PlatformStatDto
                {
                    Platform = g.Key,
                    Completed = completed,
                    Missed = missed,
                    Total = total,
                    Rate = total > 0 ? Math.Round((double)completed / total * 100) : 0
                };
            })
            .OrderByDescending(p => p.Total)
            .ToList();
    }

    internal static async Task<List<CompanyStatDto>> GetCompanyStatsMultiDeptAsync(AppDbContext db,DateTime? from, DateTime? to, List<string>? deptFilter = null)
    {
        var companies = await db.Companies
            .OrderBy(c => c.CompanyName)
            .ToListAsync();

        var query = db.Engagements
            .Include(e => e.Post).ThenInclude(p => p!.Platform)
            .Include(e => e.Session)
            .Include(e => e.Staff)
            .Where(e => e.Post!.CompanyID != null)
            .AsQueryable();

        if (deptFilter != null && deptFilter.Count > 0)
            query = query.Where(e => deptFilter.Contains(e.Staff!.Department));

        if (from.HasValue)
        {
            var fromDate = DateOnly.FromDateTime(from.Value);
            query = query.Where(e => e.Session!.SessionDate >= fromDate);
        }
        if (to.HasValue)
        {
            var toDate = DateOnly.FromDateTime(to.Value);
            query = query.Where(e => e.Session!.SessionDate <= toDate);
        }

        var engagements = await query.ToListAsync();

        return companies.Select(company =>
        {
            var companyEngagements = engagements.Where(e => e.Post!.CompanyID == company.CompanyID).ToList();
            var likes = companyEngagements.Count(e => e.IsLiked);
            var comments = companyEngagements.Count(e => e.IsCommented);
            var shares = companyEngagements.Count(e => e.IsShared);
            var completed = companyEngagements.Sum(e => TickHelper.Ticked(e.Post!.Platform!.PlatformName, e.IsLiked, e.IsCommented, e.IsShared));
            var total = companyEngagements.Sum(e => TickHelper.Expected(e.Post!.Platform!.PlatformName));
            var missed = total - completed;
            return new CompanyStatDto
            {
                Company = company.CompanyName,
                Likes = likes,
                Comments = comments,
                Shares = shares,
                Completed = completed,
                Missed = missed,
                Total = total,
                Rate = total > 0 ? Math.Round((double)completed / total * 100) : 0
            };
        }).ToList();
    }

    internal static async Task<List<DailyStatDto>> GetDailyStatsMultiDeptAsync(AppDbContext db,DateTime? from, DateTime? to, List<string>? deptFilter = null)
    {
        var sessionQuery = db.MonitoringSessions.AsQueryable();

        if (from.HasValue)
        {
            var fromDate = DateOnly.FromDateTime(from.Value);
            sessionQuery = sessionQuery.Where(s => s.SessionDate >= fromDate);
        }
        if (to.HasValue)
        {
            var toDate = DateOnly.FromDateTime(to.Value);
            sessionQuery = sessionQuery.Where(s => s.SessionDate <= toDate);
        }

        var sessions = await sessionQuery.OrderBy(s => s.SessionDate).ToListAsync();
        var sessionIds = sessions.Select(s => s.SessionID).ToList();

        var engQuery = db.Engagements
            .Include(e => e.Post).ThenInclude(p => p!.Platform)
            .Include(e => e.Staff)
            .Where(e => sessionIds.Contains(e.SessionID));

        if (deptFilter != null && deptFilter.Count > 0)
            engQuery = engQuery.Where(e => deptFilter.Contains(e.Staff!.Department));

        var engagements = await engQuery.ToListAsync();

        return sessions
            .GroupBy(s => s.SessionDate)
            .Select(g =>
            {
                var sIds = g.Select(s => s.SessionID).ToList();
                var eng = engagements.Where(e => sIds.Contains(e.SessionID)).ToList();
                var completed = eng.Sum(e => TickHelper.Ticked(e.Post!.Platform!.PlatformName, e.IsLiked, e.IsCommented, e.IsShared));
                var total = eng.Sum(e => TickHelper.Expected(e.Post!.Platform!.PlatformName));
                var missed = total - completed;
                return new DailyStatDto
                {
                    Date = g.Key,
                    SessionCount = g.Count(),
                    Completed = completed,
                    Missed = missed,
                    Total = total,
                    Rate = total > 0 ? Math.Round((double)completed / total * 100, 1) : 0
                };
            })
            .OrderBy(d => d.Date)
            .ToList();
    }
}
