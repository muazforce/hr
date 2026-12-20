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

namespace socihr_backend.Reports;

internal static class SessionReportBuilder
{
    internal static ReportData BuildReportData(MonitoringSession? session, List<Engagement> engagements)
    {
        var data = new ReportData
        {
            SessionDate = session != null ? session.SessionDate : DateOnly.FromDateTime(DateTime.Now),
            IsUnit = session == null
        };

        var platformOrder = new Dictionary<string, int> { { "Facebook", 0 }, { "Instagram", 1 }, { "TikTok", 2 } };
        var uniquePosts = engagements
            .Where(e => e.Post != null)
            .GroupBy(e => e.Post!.PostID)
            .Select(g => g.First().Post!)
            .OrderBy(p => (p.Company?.CompanyName ?? "").ToLower())
            .ThenBy(p => platformOrder.ContainsKey(p.Platform?.PlatformName ?? "") 
                ? platformOrder[p.Platform!.PlatformName] 
                : 99)
            .ToList();

        foreach (var post in uniquePosts)
        {
            var platform = post.Platform?.PlatformName?.ToLower() ?? "";
            var icon = platform == "instagram" ? "❤️" : "👍";

            foreach (var (action, label) in new[] { ("like", "Like"), ("comment", "Comment"), ("share", "Share") })
            {
                var actionIcon = action == "like" ? icon
                              : action == "comment" ? "💬"
                              : "🔁";

                data.ActionColumns.Add(new ColumnInfo
                {
                    PostID = post.PostID.ToString(),
                    PlatformName = post.Platform?.PlatformName ?? "Unknown",
                    CompanyID = post.Company?.CompanyID.ToString() ?? "",
                    CompanyName = post.Company?.CompanyName ?? "No Company",
                    Action = action,
                    ActionLabel = label,
                    ActionIcon = actionIcon,
                    PostLink = post.PostLink ?? ""
                });
            }
        }

        var companyGroups = new List<CompanyGroup>();
        foreach (var col in data.ActionColumns)
        {
            var lastCo = companyGroups.LastOrDefault();
            if (lastCo != null && lastCo.Name == col.CompanyName)
            {
                lastCo.Span++;
            }
            else
            {
                companyGroups.Add(new CompanyGroup { CompanyID = col.CompanyID, Name = col.CompanyName, Span = 1 });
            }
        }
        data.CompanyGroups = companyGroups;

        var platformGroups = new List<PlatformGroup>();
        foreach (var col in data.ActionColumns)
        {
            var lastPl = platformGroups.LastOrDefault();
            if (lastPl != null && lastPl.PostID == col.PostID)
            {
                lastPl.Span++;
            }
            else
            {
                platformGroups.Add(new PlatformGroup 
                { 
                    PostID = col.PostID,
                    PlatformName = col.PlatformName, 
                    PostLink = col.PostLink,
                    Span = 1 
                });
            }
        }
        data.PlatformGroups = platformGroups;

        var staffGroups = engagements
            .GroupBy(e => new { e.StaffID, e.Staff!.FullName, e.Staff.Department })
            .OrderBy(g => g.Key.FullName)
            .ToList();

        foreach (var group in staffGroups)
        {
            var firstEng = group.First();
            var row = new StaffRowData
            {
                StaffName = group.Key.FullName ?? "Unknown",
                Department = group.Key.Department ?? "N/A",
                Position = firstEng.Staff?.Position ?? "-",
                Likes = group.Count(e => e.IsLiked),
                Comments = group.Count(e => e.IsCommented),
                Shares = group.Count(e => e.IsShared)
            };

            row.Reason = group.FirstOrDefault(e => !string.IsNullOrEmpty(e.Reason))?.Reason;

            foreach (var col in data.ActionColumns)
            {
                var eng = group.FirstOrDefault(e => e.PostID.ToString() == col.PostID);
                bool value = false;

                if (eng != null)
                {
                    value = col.Action == "like" ? eng.IsLiked
                          : col.Action == "comment" ? eng.IsCommented
                          : col.Action == "share" ? eng.IsShared
                          : false;
                }

                row.EngagementValues.Add(value);

                if (value)
                {
                    if (col.Action == "like") data.TotalLikes++;
                    else if (col.Action == "comment") data.TotalComments++;
                    else if (col.Action == "share") data.TotalShares++;
                }
            }

            foreach (var eng in group)
            {
                var platformName = eng.Post?.Platform?.PlatformName ?? "";
                row.CompletedTicks += socihr_backend.Helpers.TickHelper.Ticked(platformName, eng.IsLiked, eng.IsCommented, eng.IsShared);
                row.TotalTicks += socihr_backend.Helpers.TickHelper.Expected(platformName);
            }

            data.StaffRows.Add(row);
        }

        data.StaffRows = data.StaffRows
            .OrderBy(r => r.Department)
            .ThenByDescending(r => r.CompletionRate)
            .ThenByDescending(r => r.CompletedTicks)
            .ThenByDescending(r => r.TotalTicks)
            .ThenBy(r => r.StaffName)
            .ToList();

        data.CompanyStats = engagements
            .Where(e => e.Post?.Company != null)
            .GroupBy(e => e.Post!.Company!.CompanyName)
            .Select(g => new CompanyEngagementStat
            {
                CompanyName = g.Key,
                Likes = g.Count(e => e.IsLiked),
                Comments = g.Count(e => e.IsCommented),
                Shares = g.Count(e => e.IsShared),
                CompletedTicks = g.Sum(e => socihr_backend.Helpers.TickHelper.Ticked(e.Post!.Platform!.PlatformName, e.IsLiked, e.IsCommented, e.IsShared)),
                TotalExpectedTicks = g.Sum(e => socihr_backend.Helpers.TickHelper.Expected(e.Post!.Platform!.PlatformName))
            })
            .OrderBy(c => c.CompanyName)
            .ToList();

        data.PlatformStats = engagements
            .Where(e => e.Post?.Platform != null)
            .GroupBy(e => e.Post!.Platform!.PlatformName)
            .Select(g => new PlatformEngagementStat
            {
                PlatformName = g.Key,
                Likes = g.Count(e => e.IsLiked),
                Comments = g.Count(e => e.IsCommented),
                Shares = g.Count(e => e.IsShared),
                CompletedTicks = g.Sum(e => socihr_backend.Helpers.TickHelper.Ticked(e.Post!.Platform!.PlatformName, e.IsLiked, e.IsCommented, e.IsShared)),
                TotalExpectedTicks = g.Sum(e => socihr_backend.Helpers.TickHelper.Expected(e.Post!.Platform!.PlatformName))
            })
            .OrderBy(p => p.PlatformName)
            .ToList();

        return data;
    }
}

internal class ReportData
{
    public DateOnly SessionDate { get; set; }
    public List<ColumnInfo> ActionColumns { get; set; } = new();
    public List<CompanyGroup> CompanyGroups { get; set; } = new();
    public List<PlatformGroup> PlatformGroups { get; set; } = new();
    public List<StaffRowData> StaffRows { get; set; } = new();
    public List<CompanyEngagementStat> CompanyStats { get; set; } = new();
    public List<PlatformEngagementStat> PlatformStats { get; set; } = new();
    public int TotalLikes { get; set; }
    public int TotalComments { get; set; }
    public int TotalShares { get; set; }
    public bool IsUnit { get; set; }
}

internal class CompanyEngagementStat
{
    public string CompanyName { get; set; } = "";
    public int Likes { get; set; }
    public int Comments { get; set; }
    public int Shares { get; set; }
    public int CompletedTicks { get; set; }
    public int TotalExpectedTicks { get; set; }
    public double Rate => TotalExpectedTicks > 0 ? Math.Round((double)CompletedTicks / TotalExpectedTicks * 100, 1) : 0;
}

internal class PlatformEngagementStat
{
    public string PlatformName { get; set; } = "";
    public int Likes { get; set; }
    public int Comments { get; set; }
    public int Shares { get; set; }
    public int CompletedTicks { get; set; }
    public int TotalExpectedTicks { get; set; }
    public double Rate => TotalExpectedTicks > 0 ? Math.Round((double)CompletedTicks / TotalExpectedTicks * 100, 1) : 0;
}

internal class ColumnInfo
{
    public string PostID { get; set; } = "";
    public string PlatformName { get; set; } = "";
    public string CompanyID { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string Action { get; set; } = "";
    public string ActionLabel { get; set; } = "";
    public string ActionIcon { get; set; } = "";
    public string PostLink { get; set; } = "";
}

internal class CompanyGroup
{
    public string CompanyID { get; set; } = "";
    public string Name { get; set; } = "";
    public int Span { get; set; }
}

internal class PlatformGroup
{
    public string PostID { get; set; } = "";
    public string PlatformName { get; set; } = "";
    public string PostLink { get; set; } = "";
    public int Span { get; set; }
}

internal class StaffRowData
{
    public string StaffName { get; set; } = "";
    public string Department { get; set; } = "";
    public string Position { get; set; } = "";
    public int Likes { get; set; }
    public int Comments { get; set; }
    public int Shares { get; set; }
    public List<bool> EngagementValues { get; set; } = new();
    public string? Reason { get; set; }
    public int CompletedTicks { get; set; }
    public int TotalTicks { get; set; }
    public double CompletionRate => TotalTicks > 0 ? Math.Round((double)CompletedTicks / TotalTicks * 100, 1) : 0;
}
