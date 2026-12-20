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

namespace socihr_backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ReportsController : AppControllerBase
{
    public ReportsController(AppDbContext db) : base(db) { }

    private async Task<List<string>?> GetEffectiveDeptFilterAsync(string? departmentsParam)
    {
        var deptName = await GetDeptNameRestrictionAsync();
        if (deptName != null)
        {
            return new List<string> { deptName };
        }
        if (!string.IsNullOrWhiteSpace(departmentsParam))
        {
            var list = departmentsParam
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .ToList();
            if (list.Count > 0) return list;
        }
        return null;
    }

    [HttpGet("excel")]
    public async Task<IActionResult> ExportExcel([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? departments = null)
    {
        var deptFilter = await GetEffectiveDeptFilterAsync(departments);
        var deptName = deptFilter?.Count == 1 ? deptFilter[0] : null;

        var staffQuery = _db.Staff.Where(s => !s.IsArchived);
        if (deptFilter != null) staffQuery = staffQuery.Where(s => deptFilter.Contains(s.Department));
        var staffList = await staffQuery.ToDictionaryAsync(s => s.StaffID);

        var ranking = await StaffRankingHelper.GetRankingMultiDept(_db, "top", null, from, to, deptFilter);

        var staffPerf = ranking.Select((d, idx) =>
        {
            var staff = staffList.TryGetValue(d.StaffID, out var s) ? s : null;
            var missed = d.Total - d.Completed;
            return new StaffPerformanceDto
            {
                Rank = idx + 1,
                StaffID = d.StaffID,
                FullName = d.FullName,
                Department = string.IsNullOrWhiteSpace(d.Department) || d.Department == "-" ? "No Department" : d.Department,
                Position = staff?.Position ?? "-",
                Status = staff?.Status ?? "Active",
                Completed = d.Completed,
                Missed = missed,
                Total = d.Total,
                CompletionRate = d.CompletionRate
            };
        }).ToList();

        var totalCompleted = staffPerf.Sum(s => s.Completed);
        var totalMissed = staffPerf.Sum(s => s.Missed);
        var totalExpected = totalCompleted + totalMissed;
        var overallRate = totalExpected > 0 ? Math.Round((double)totalCompleted / totalExpected * 100) : 0;

        var deptStatsList = ReportStatsQueries.BuildDepartmentStats(staffPerf);
        var platformStats = await ReportStatsQueries.GetPlatformStatsMultiDeptAsync(_db,from, to, deptFilter);
        var companyStats = await ReportStatsQueries.GetCompanyStatsMultiDeptAsync(_db,from, to, deptFilter);
        var dailyStats = await ReportStatsQueries.GetDailyStatsMultiDeptAsync(_db,from, to, deptFilter);

        var sessionQuery = _db.MonitoringSessions.AsQueryable();
        if (from.HasValue) sessionQuery = sessionQuery.Where(s => s.SessionDate >= DateOnly.FromDateTime(from.Value));
        if (to.HasValue) sessionQuery = sessionQuery.Where(s => s.SessionDate <= DateOnly.FromDateTime(to.Value));
        var monitoringSessions = await sessionQuery.OrderBy(s => s.SessionDate).ToListAsync();
        var sessionIds = monitoringSessions.Select(s => s.SessionID).ToList();
        var monEngQuery = _db.Engagements
            .AsNoTracking()
            .Include(e => e.Staff)
            .Include(e => e.Post).ThenInclude(p => p!.Platform)
            .Include(e => e.Post).ThenInclude(p => p!.Company)
            .Where(e => sessionIds.Contains(e.SessionID));
        if (deptFilter != null)
            monEngQuery = monEngQuery.Where(e => deptFilter.Contains(e.Staff!.Department));
        var monitoringEngagements = await monEngQuery.ToListAsync();

        var dateRange = $"{from?.ToString("dd/MM/yyyy") ?? "All"} - {to?.ToString("dd/MM/yyyy") ?? "All"}";
        var accentColors = new[] { "#1e40af", "#059669", "#d97706", "#7c3aed", "#dc2626" };

        using var workbook = new XLWorkbook();

        var ws1 = workbook.Worksheets.Add("Summary & Rankings");
        ws1.Cell(1, 1).Value = deptName != null ? $"SociHR — Performance & Engagement Summary ({deptName})" : "SociHR — Performance & Engagement Summary";
        ExcelStyles.StyleCell(ws1.Cell(1, 1), "#ffffff", "#1e40af", true, 18, XLBorderStyleValues.None);
        ws1.Cell(2, 1).Value = $"Period: {dateRange}";
        ExcelStyles.StyleCell(ws1.Cell(2, 1), "#ffffff", "#475569", false, 11, XLBorderStyleValues.None);
        ws1.Cell(3, 1).Value = $"Generated: {DateTime.Now:dd/MM/yyyy HH:mm}  •  System crafted by @syaakiirr";
        ExcelStyles.StyleCell(ws1.Cell(3, 1), "#ffffff", "#94a3b8", false, 9, XLBorderStyleValues.None);

        int curRow = 5;

        ExcelStyles.WriteSectionTitle(ws1, curRow, 1, "1. Performance Summary by Unit", "#4f46e5");
        var deptHeaders = new[] { "Unit", "Total Staff", "Completed Ticks", "Missed Ticks", "Expected Ticks", "Completion Rate (%)" };
        ExcelStyles.WriteTableHeader(ws1, curRow + 1, 1, deptHeaders, "#4f46e5", "#ffffff");
        curRow += 2;

        for (int i = 0; i < deptStatsList.Count; i++)
        {
            var d = deptStatsList[i];
            ExcelStyles.WriteDataRow(ws1, curRow, 1, new object[] { d.Department, d.StaffCount, d.Completed, d.Missed, d.Total, $"{d.Rate}%" }, "#f8fafc", "#ffffff", i % 2 == 0);
            var rColor = d.Rate >= 80 ? "#16a34a" : d.Rate >= 50 ? "#d97706" : "#dc2626";
            ws1.Cell(curRow, 6).Style.Font.FontColor = ExcelStyles.Html(rColor);
            ws1.Cell(curRow, 6).Style.Font.Bold = true;
            curRow++;
        }

        ExcelStyles.WriteDataRow(ws1, curRow, 1, new object[] { "OVERALL TOTAL", staffPerf.Count, totalCompleted, totalMissed, totalExpected, $"{overallRate}%" }, "#e0e7ff", "#e0e7ff", true);
        ws1.Cell(curRow, 1).Style.Font.Bold = true;
        ws1.Cell(curRow, 1).Style.Font.FontColor = ExcelStyles.Html("#312e81");
        ws1.Cell(curRow, 6).Style.Font.Bold = true;
        ws1.Cell(curRow, 6).Style.Font.FontColor = ExcelStyles.Html("#4338ca");
        curRow += 2;

        ExcelStyles.WriteSectionTitle(ws1, curRow, 1, "2. Overall Key Performance Indicators (KPIs)", "#1e40af");
        var kpiHeaders = new[] { "Total Staff", "Completed", "Missed", "Expected", "Overall Rate" };
        var kpiValues = new object[] { staffPerf.Count, totalCompleted, totalMissed, totalExpected, $"{overallRate}%" };
        var kpiColors = new[] { "#6366f1", "#16a34a", "#dc2626", "#d97706", "#7c3aed" };
        for (int i = 0; i < kpiHeaders.Length; i++)
        {
            var headerCell = ws1.Cell(curRow + 1, i + 1);
            headerCell.Value = kpiHeaders[i];
            ExcelStyles.StyleCell(headerCell, "#f1f5f9", "#475569", true, 9);
            headerCell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            var valCell = ws1.Cell(curRow + 2, i + 1);
            var kv = kpiValues[i];
            if (kv is string s) valCell.SetValue(s);
            else if (kv is int iv) valCell.SetValue(iv);
            else valCell.SetValue(kv?.ToString() ?? "");
            ExcelStyles.StyleCell(valCell, "#ffffff", kpiColors[i], true, 16);
            valCell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        }
        curRow += 4;

        ExcelStyles.WriteSectionTitle(ws1, curRow, 1, "3. Top 5 Performing Staff by Unit", "#059669");
        curRow++;

        var unitRankHeaders = new[] { "Unit Rank", "Overall Rank", "Staff Name", "Department", "Position", "Completed", "Expected", "Rate (%)" };
        foreach (var dept in deptStatsList)
        {
            ws1.Cell(curRow, 1).Value = $"▶ Unit: {dept.Department} (Avg Rate: {dept.Rate}%)";
            ws1.Cell(curRow, 1).Style.Font.Bold = true;
            ws1.Cell(curRow, 1).Style.Font.FontSize = 11;
            ws1.Cell(curRow, 1).Style.Font.FontColor = ExcelStyles.Html("#059669");
            curRow++;

            ExcelStyles.WriteTableHeader(ws1, curRow, 1, unitRankHeaders, "#059669", "#ffffff");
            curRow++;

            for (int i = 0; i < dept.Top5.Count; i++)
            {
                var s = dept.Top5[i];
                var overallRank = staffPerf.FindIndex(sp => sp.StaffID == s.StaffID) + 1;
                ExcelStyles.WriteDataRow(ws1, curRow, 1, new object[] { s.Rank, overallRank, s.FullName, s.Department, s.Position, s.Completed, s.Total, $"{s.CompletionRate}%" }, "#f0fdf4", "#ffffff", i % 2 == 0);
                ws1.Cell(curRow, 8).Style.Font.FontColor = ExcelStyles.Html("#059669");
                ws1.Cell(curRow, 8).Style.Font.Bold = true;
                curRow++;
            }
            curRow++;
        }

        ExcelStyles.WriteSectionTitle(ws1, curRow, 1, "4. Overall Top Performing Staff (Best 10)", "#16a34a");
        var overallRankHeaders = new[] { "Rank", "Staff Name", "Department", "Position", "Completed", "Expected", "Rate (%)" };
        ExcelStyles.WriteTableHeader(ws1, curRow + 1, 1, overallRankHeaders, "#16a34a", "#ffffff");
        curRow += 2;
        var top10 = staffPerf.Take(10).ToList();
        for (int i = 0; i < top10.Count; i++)
        {
            ExcelStyles.WriteDataRow(ws1, curRow, 1, new object[] { top10[i].Rank, top10[i].FullName, top10[i].Department, top10[i].Position, top10[i].Completed, top10[i].Total, $"{top10[i].CompletionRate}%" }, "#f0fdf4", "#ffffff", i % 2 == 0);
            ws1.Cell(curRow, 7).Style.Font.FontColor = ExcelStyles.Html("#16a34a");
            ws1.Cell(curRow, 7).Style.Font.Bold = true;
            curRow++;
        }
        curRow++;

        ExcelStyles.WriteSectionTitle(ws1, curRow, 1, "5. Overall Least Performing Staff (Bottom 10)", "#dc2626");
        ExcelStyles.WriteTableHeader(ws1, curRow + 1, 1, overallRankHeaders, "#dc2626", "#ffffff");
        curRow += 2;
        var bottom10 = staffPerf.AsEnumerable().Reverse().Take(10).Reverse().ToList();
        for (int i = 0; i < bottom10.Count; i++)
        {
            ExcelStyles.WriteDataRow(ws1, curRow, 1, new object[] { bottom10[i].Rank, bottom10[i].FullName, bottom10[i].Department, bottom10[i].Position, bottom10[i].Completed, bottom10[i].Total, $"{bottom10[i].CompletionRate}%" }, "#fef2f2", "#ffffff", i % 2 == 0);
            ws1.Cell(curRow, 7).Style.Font.FontColor = ExcelStyles.Html("#dc2626");
            ws1.Cell(curRow, 7).Style.Font.Bold = true;
            curRow++;
        }

        ws1.Columns().AdjustToContents();

        var ws2 = workbook.Worksheets.Add("All Staff Performance");
        ws2.Cell(1, 1).Value = "All Staff — Detailed Performance (Grouped by Unit)";
        ExcelStyles.StyleCell(ws2.Cell(1, 1), "#ffffff", "#7c3aed", true, 16, XLBorderStyleValues.None);
        ws2.Cell(2, 1).Value = $"Period: {dateRange}";
        ExcelStyles.StyleCell(ws2.Cell(2, 1), "#ffffff", "#475569", false, 11, XLBorderStyleValues.None);

        int s2Row = 4;
        var detailHeaders = new[] { "Unit Rank", "Overall Rank", "Name", "Department", "Position", "Status", "Completed", "Missed", "Expected", "Rate (%)" };

        foreach (var dept in deptStatsList)
        {
            ws2.Cell(s2Row, 1).Value = $"Unit: {dept.Department}  •  {dept.StaffCount} Staff  •  Completion Rate: {dept.Rate}% ({dept.Completed}/{dept.Total} Ticks)";
            ExcelStyles.StyleCell(ws2.Cell(s2Row, 1), "#f3e8ff", "#6b21a8", true, 11);
            ws2.Range(s2Row, 1, s2Row, 10).Merge();
            s2Row++;

            ExcelStyles.WriteTableHeader(ws2, s2Row, 1, detailHeaders, "#7c3aed", "#ffffff");
            s2Row++;

            var sortedDeptStaff = dept.AllStaff.OrderByDescending(s => s.CompletionRate).ThenByDescending(s => s.Completed).ToList();
            for (int i = 0; i < sortedDeptStaff.Count; i++)
            {
                var s = sortedDeptStaff[i];
                ExcelStyles.WriteDataRow(ws2, s2Row, 1, new object[] { i + 1, s.Rank, s.FullName, s.Department, s.Position, s.Status, s.Completed, s.Missed, s.Total, $"{s.CompletionRate}%" }, "#f8fafc", "#ffffff", i % 2 == 0);
                var rateColor = s.CompletionRate >= 80 ? "#16a34a" : s.CompletionRate >= 50 ? "#d97706" : "#dc2626";
                ws2.Cell(s2Row, 10).Style.Font.FontColor = ExcelStyles.Html(rateColor);
                ws2.Cell(s2Row, 10).Style.Font.Bold = true;
                s2Row++;
            }
            s2Row++;
        }

        ws2.Columns().AdjustToContents();

        var ws3 = workbook.Worksheets.Add("Platform & Company");
        ws3.Cell(1, 1).Value = "Platform & Company Engagement Breakdown";
        ExcelStyles.StyleCell(ws3.Cell(1, 1), "#ffffff", "#7c3aed", true, 16, XLBorderStyleValues.None);

        ExcelStyles.WriteSectionTitle(ws3, 3, 1, "Engagement Ticks by Platform", "#7c3aed");
        var platHeaders = new[] { "Platform", "Completed", "Missed", "Expected", "Rate (%)" };
        ExcelStyles.WriteTableHeader(ws3, 4, 1, platHeaders, "#7c3aed", "#ffffff");
        for (int i = 0; i < platformStats.Count; i++)
        {
            var r = 5 + i;
            var p = platformStats[i];
            ExcelStyles.WriteDataRow(ws3, r, 1, new object[] { p.Platform, p.Completed, p.Missed, p.Total, $"{p.Rate}%" }, "#f8fafc", "#ffffff", i % 2 == 0);
            var rateColor = p.Rate >= 80 ? "#16a34a" : p.Rate >= 50 ? "#d97706" : "#dc2626";
            ws3.Cell(r, 5).Style.Font.FontColor = ExcelStyles.Html(rateColor);
            ws3.Cell(r, 5).Style.Font.Bold = true;
        }

        var coTitleRow = 5 + Math.Max(platformStats.Count, 1) + 2;
        ExcelStyles.WriteSectionTitle(ws3, coTitleRow, 1, "Engagement Ticks by Company", "#7c3aed");
        var coHeaders = new[] { "Company", "Total Likes", "Total Comments", "Total Shares", "Completed", "Missed", "Expected", "Rate (%)" };
        ExcelStyles.WriteTableHeader(ws3, coTitleRow + 1, 1, coHeaders, "#7c3aed", "#ffffff");
        for (int i = 0; i < companyStats.Count; i++)
        {
            var r = coTitleRow + 2 + i;
            var c = companyStats[i];
            ExcelStyles.WriteDataRow(ws3, r, 1, new object[] { c.Company, c.Likes, c.Comments, c.Shares, c.Completed, c.Missed, c.Total, $"{c.Rate}%" }, "#f8fafc", "#ffffff", i % 2 == 0);
            var rateColor = c.Rate >= 80 ? "#16a34a" : c.Rate >= 50 ? "#d97706" : "#dc2626";
            ws3.Cell(r, 8).Style.Font.FontColor = ExcelStyles.Html(rateColor);
            ws3.Cell(r, 8).Style.Font.Bold = true;
        }

        ws3.Columns().AdjustToContents();

        var ws4 = workbook.Worksheets.Add("Daily Engagement");
        ws4.Cell(1, 1).Value = "Daily Engagement Breakdown";
        ExcelStyles.StyleCell(ws4.Cell(1, 1), "#ffffff", "#7c3aed", true, 16, XLBorderStyleValues.None);

        var dailyHeaders = new[] { "Date", "Sessions", "Completed", "Missed", "Expected", "Rate (%)" };
        ExcelStyles.WriteTableHeader(ws4, 3, 1, dailyHeaders, "#7c3aed", "#ffffff");
        if (dailyStats.Count == 0)
        {
            ws4.Cell(4, 1).Value = "No sessions found in this date range.";
            ExcelStyles.StyleCell(ws4.Cell(4, 1), "#ffffff", "#94a3b8", true, 10, XLBorderStyleValues.None);
        }
        else
        {
            for (int i = 0; i < dailyStats.Count; i++)
            {
                var r = 4 + i;
                var d = dailyStats[i];
                ExcelStyles.WriteDataRow(ws4, r, 1, new object[] { d.Date.ToString("dd/MM/yyyy"), d.SessionCount, d.Completed, d.Missed, d.Total, d.Rate / 100.0 }, "#f8fafc", "#ffffff", i % 2 == 0);
                ws4.Cell(r, 3).Style.Font.FontColor = ExcelStyles.Html("#16a34a");
                ws4.Cell(r, 4).Style.Font.FontColor = ExcelStyles.Html("#dc2626");
                ws4.Cell(r, 6).Style.NumberFormat.Format = "0.0%";
                ws4.Cell(r, 6).Style.Font.Bold = true;
            }

            var rateRange = ws4.Range(4, 6, 3 + dailyStats.Count, 6);
            rateRange.AddConditionalFormat().ColorScale()
                .LowestValue(ExcelStyles.Html("#eef2ff"))
                .Midpoint(XLCFContentType.Percent, "50", ExcelStyles.Html("#a5b4fc"))
                .HighestValue(ExcelStyles.Html("#6366f1"));
        }

        ws4.Columns().AdjustToContents();

        for (int sIdx = 0; sIdx < monitoringSessions.Count; sIdx++)
        {
            var session = monitoringSessions[sIdx];
            var sessionEngs = monitoringEngagements.Where(e => e.SessionID == session.SessionID).ToList();
            var rd = SessionReportBuilder.BuildReportData(session, sessionEngs);
            var accent = accentColors[sIdx % accentColors.Length];
            var sheetName = $"Session {sIdx + 1} - {session.SessionDate:yyyy-MM-dd}";
            if (sheetName.Length > 31) sheetName = sheetName[..31];

            var ws = workbook.Worksheets.Add(sheetName);

            ws.Cell(1, 1).Value = $"Monitoring Session — {session.SessionDate:dd MMMM yyyy}";
            ExcelStyles.StyleCell(ws.Cell(1, 1), accent, "#ffffff", true, 14, XLBorderStyleValues.None);
            ws.Range(1, 1, 1, 8).Merge();

            ws.Cell(2, 1).Value = $"Session {sIdx + 1} of {monitoringSessions.Count}";
            ExcelStyles.StyleCell(ws.Cell(2, 1), "#ffffff", "#64748b", false, 10, XLBorderStyleValues.None);

            var scRow = 4;
            var summaryCards = new[] {
                ("Total Likes", rd.TotalLikes.ToString(), "#3b82f6"),
                ("Total Comments", rd.TotalComments.ToString(), "#0ea5e9"),
                ("Total Shares", rd.TotalShares.ToString(), "#10b981")
            };
            for (int ci = 0; ci < summaryCards.Length; ci++)
            {
                var (label, val, color) = summaryCards[ci];
                var c = ws.Cell(scRow, ci * 2 + 1);
                c.Value = label;
                ExcelStyles.StyleCell(c, "#f8fafc", color, true, 10);
                c.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                var vc = ws.Cell(scRow + 1, ci * 2 + 1);
                vc.Value = int.TryParse(val, out var n) ? n : val;
                ExcelStyles.StyleCell(vc, "#ffffff", color, true, 18);
                vc.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            }

            int tableRow = scRow + 3;
            int col = 1;

            ws.Cell(tableRow, col).Value = "#";
            ExcelStyles.StyleCell(ws.Cell(tableRow, col), "#f1f5f9", "#475569", true, 8);
            ws.Range(tableRow, col, tableRow + 2, col).Merge();
            col++;

            ws.Cell(tableRow, col).Value = "Staff Name";
            ExcelStyles.StyleCell(ws.Cell(tableRow, col), "#f1f5f9", "#475569", true, 8);
            ws.Range(tableRow, col, tableRow + 2, col).Merge();
            col++;

            ws.Cell(tableRow, col).Value = "Dept";
            ExcelStyles.StyleCell(ws.Cell(tableRow, col), "#f1f5f9", "#475569", true, 8);
            ws.Range(tableRow, col, tableRow + 2, col).Merge();
            col++;

            int actionStartCol = col;

            int companyRow = tableRow;
            foreach (var coGroup in rd.CompanyGroups)
            {
                var cell = ws.Cell(companyRow, col);
                cell.Value = coGroup.Name;
                ExcelStyles.StyleCell(cell, "#dbeafe", "#1e40af", true, 10);
                cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                if (coGroup.Span > 1)
                    ws.Range(companyRow, col, companyRow, col + coGroup.Span - 1).Merge();
                col += coGroup.Span;
            }

            int reasonCol = col;
            ws.Cell(tableRow, reasonCol).Value = "Reason";
            ExcelStyles.StyleCell(ws.Cell(tableRow, reasonCol), "#fef3c7", "#92400e", true, 9);
            ws.Range(tableRow, reasonCol, tableRow + 2, reasonCol).Merge();

            col = actionStartCol;
            int platformRow = tableRow + 1;
            foreach (var platGroup in rd.PlatformGroups)
            {
                var cell = ws.Cell(platformRow, col);
                cell.Value = platGroup.PlatformName;
                ExcelStyles.StyleCell(cell, "#e0f2fe", "#0369a1", true, 9);
                cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                if (platGroup.Span > 1)
                    ws.Range(platformRow, col, platformRow, col + platGroup.Span - 1).Merge();
                col += platGroup.Span;
            }

            col = actionStartCol;
            int actionRow = tableRow + 2;
            foreach (var ac in rd.ActionColumns)
            {
                var cell = ws.Cell(actionRow, col);
                cell.Value = ac.ActionLabel;
                ExcelStyles.StyleCell(cell, "#f0fdf4", "#15803d", true, 8);
                cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                col++;
            }

            int dataRow = tableRow + 3;
            for (int ri = 0; ri < rd.StaffRows.Count; ri++)
            {
                var staffRow = rd.StaffRows[ri];
                var bg = ri % 2 == 0 ? "#ffffff" : "#f8fafc";

                int dc = 1;
                ws.Cell(dataRow, dc).Value = ri + 1;
                ExcelStyles.StyleCell(ws.Cell(dataRow, dc), bg, "#64748b", false, 8);
                ws.Cell(dataRow, dc).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                dc++;

                ws.Cell(dataRow, dc).Value = staffRow.StaffName;
                ExcelStyles.StyleCell(ws.Cell(dataRow, dc), bg, "#1e293b", true, 8);
                dc++;

                ws.Cell(dataRow, dc).Value = staffRow.Department;
                ExcelStyles.StyleCell(ws.Cell(dataRow, dc), bg, "#475569", false, 8);
                dc++;

                for (int ei = 0; ei < staffRow.EngagementValues.Count; ei++)
                {
                    if (staffRow.EngagementValues[ei])
                    {
                        ws.Cell(dataRow, dc).Value = "✓";
                        ws.Cell(dataRow, dc).Style.Font.FontColor = ExcelStyles.Html("#ffffff");
                        ws.Cell(dataRow, dc).Style.Fill.BackgroundColor = ExcelStyles.Html("#10b981");
                        ws.Cell(dataRow, dc).Style.Font.Bold = true;
                    }
                    else
                    {
                        ws.Cell(dataRow, dc).Value = "";
                        ws.Cell(dataRow, dc).Style.Fill.BackgroundColor = ExcelStyles.Html(bg);
                    }
                    ws.Cell(dataRow, dc).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    ws.Cell(dataRow, dc).Style.Border.SetLeftBorder(XLBorderStyleValues.Thin).Border.SetLeftBorderColor(ExcelStyles.Html("#cbd5e1"));
                    ws.Cell(dataRow, dc).Style.Border.SetRightBorder(XLBorderStyleValues.Thin).Border.SetRightBorderColor(ExcelStyles.Html("#cbd5e1"));
                    ws.Cell(dataRow, dc).Style.Border.SetTopBorder(XLBorderStyleValues.Thin).Border.SetTopBorderColor(ExcelStyles.Html("#cbd5e1"));
                    ws.Cell(dataRow, dc).Style.Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(ExcelStyles.Html("#cbd5e1"));
                    dc++;
                }

                ws.Cell(dataRow, reasonCol).Value = staffRow.Reason ?? "";
                ExcelStyles.StyleCell(ws.Cell(dataRow, reasonCol), bg, "#475569", false, 7);
                dataRow++;
            }

            var fRow = dataRow + 2;
            ws.Cell(fRow, 1).Value = "@syaakiirr";
            ExcelStyles.StyleCell(ws.Cell(fRow, 1), "#ffffff", "#94a3b8", false, 7, XLBorderStyleValues.None);
            ws.Cell(fRow + 1, 1).Value = $"Generated {DateTime.UtcNow:dd MMMM yyyy HH:mm:ss} UTC";
            ExcelStyles.StyleCell(ws.Cell(fRow + 1, 1), "#ffffff", "#9ca3af", false, 8, XLBorderStyleValues.None);

            ws.Columns().AdjustToContents();
        }

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        ms.Seek(0, SeekOrigin.Begin);

        Audit("report.exported", "excel performance report");
        await _db.SaveChangesAsync();
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SociHR_Performance_Report_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HttpPost("custom-excel")]
    public async Task<IActionResult> ExportCustomExcel([FromBody] CustomExcelReportRequest req)
    {
        var reqDepts = req.Departments != null && req.Departments.Count > 0 ? string.Join(",", req.Departments) : null;
        var deptFilter = await GetEffectiveDeptFilterAsync(reqDepts);
        var deptName = deptFilter?.Count == 1 ? deptFilter[0] : null;

        var staffQuery = _db.Staff.Where(s => !s.IsArchived);
        if (deptFilter != null) staffQuery = staffQuery.Where(s => deptFilter.Contains(s.Department));
        var staffList = await staffQuery.ToDictionaryAsync(s => s.StaffID);

        var ranking = await StaffRankingHelper.GetRankingMultiDept(_db, "top", null, req.DateFrom, req.DateTo, deptFilter);

        var staffPerf = ranking.Select((d, idx) =>
        {
            var staff = staffList.TryGetValue(d.StaffID, out var s) ? s : null;
            var missed = d.Total - d.Completed;
            return new StaffPerformanceDto
            {
                Rank = idx + 1,
                StaffID = d.StaffID,
                FullName = d.FullName,
                Department = string.IsNullOrWhiteSpace(d.Department) || d.Department == "-" ? "No Department" : d.Department,
                Position = staff?.Position ?? "-",
                Status = staff?.Status ?? "Active",
                Completed = d.Completed,
                Missed = missed,
                Total = d.Total,
                CompletionRate = d.CompletionRate
            };
        }).ToList();

        var totalCompleted = staffPerf.Sum(s => s.Completed);
        var totalMissed = staffPerf.Sum(s => s.Missed);
        var totalExpected = totalCompleted + totalMissed;
        var overallRate = totalExpected > 0 ? Math.Round((double)totalCompleted / totalExpected * 100) : 0;

        var deptStatsList = ReportStatsQueries.BuildDepartmentStats(staffPerf);
        var platformStats = req.IncludePlatformCompany ? await ReportStatsQueries.GetPlatformStatsAsync(_db,req.DateFrom, req.DateTo, deptName) : new List<PlatformStatDto>();
        var companyStats = req.IncludePlatformCompany ? await ReportStatsQueries.GetCompanyStatsAsync(_db,req.DateFrom, req.DateTo, deptName) : new List<CompanyStatDto>();
        var dailyStats = req.IncludeDaily ? await ReportStatsQueries.GetDailyStatsAsync(_db,req.DateFrom, req.DateTo, deptName) : new List<DailyStatDto>();

        List<MonitoringSession>? monitoringSessions = null;
        List<Engagement>? monitoringEngagements = null;
        if (req.IncludeMonitoringSessions)
        {
            var sessionQuery = _db.MonitoringSessions.AsQueryable();
            if (req.DateFrom.HasValue) sessionQuery = sessionQuery.Where(s => s.SessionDate >= DateOnly.FromDateTime(req.DateFrom.Value));
            if (req.DateTo.HasValue) sessionQuery = sessionQuery.Where(s => s.SessionDate <= DateOnly.FromDateTime(req.DateTo.Value));
            monitoringSessions = await sessionQuery.OrderBy(s => s.SessionDate).ToListAsync();
            var sids = monitoringSessions.Select(s => s.SessionID).ToList();
            var monEngQuery = _db.Engagements
                .AsNoTracking()
                .Include(e => e.Staff)
                .Include(e => e.Post).ThenInclude(p => p!.Platform)
                .Include(e => e.Post).ThenInclude(p => p!.Company)
                .Where(e => sids.Contains(e.SessionID));
            if (deptName != null)
                monEngQuery = monEngQuery.Where(e => e.Staff!.Department == deptName);
            monitoringEngagements = await monEngQuery.ToListAsync();
        }

        var dateRange = $"{req.DateFrom?.ToString("dd/MM/yyyy") ?? "All"} - {req.DateTo?.ToString("dd/MM/yyyy") ?? "All"}";
        var accentColors = new[] { "#1e40af", "#059669", "#d97706", "#7c3aed", "#dc2626" };

        using var workbook = new XLWorkbook();

        if (req.IncludeSummaryCards || req.IncludeStaffRanking)
        {
            var wsSum = workbook.Worksheets.Add("Summary & Rankings");
            wsSum.Cell(1, 1).Value = deptName != null ? $"SociHR — Custom Performance Report ({deptName})" : "SociHR — Custom Performance Report";
            ExcelStyles.StyleCell(wsSum.Cell(1, 1), "#ffffff", "#1e40af", true, 18, XLBorderStyleValues.None);
            wsSum.Cell(2, 1).Value = $"Period: {dateRange}";
            ExcelStyles.StyleCell(wsSum.Cell(2, 1), "#ffffff", "#475569", false, 11, XLBorderStyleValues.None);
            wsSum.Cell(3, 1).Value = $"Generated: {DateTime.Now:dd/MM/yyyy HH:mm}  •  System crafted by @syaakiirr";
            ExcelStyles.StyleCell(wsSum.Cell(3, 1), "#ffffff", "#94a3b8", false, 9, XLBorderStyleValues.None);

            int cRow = 5;

            if (req.IncludeSummaryCards)
            {
                ExcelStyles.WriteSectionTitle(wsSum, cRow, 1, "1. Performance Summary by Unit", "#4f46e5");
                var deptHeaders = new[] { "Unit ", "Total Staff", "Completed Ticks", "Missed Ticks", "Expected Ticks", "Completion Rate (%)" };
                ExcelStyles.WriteTableHeader(wsSum, cRow + 1, 1, deptHeaders, "#4f46e5", "#ffffff");
                cRow += 2;

                for (int i = 0; i < deptStatsList.Count; i++)
                {
                    var d = deptStatsList[i];
                    ExcelStyles.WriteDataRow(wsSum, cRow, 1, new object[] { d.Department, d.StaffCount, d.Completed, d.Missed, d.Total, $"{d.Rate}%" }, "#f8fafc", "#ffffff", i % 2 == 0);
                    var rColor = d.Rate >= 80 ? "#16a34a" : d.Rate >= 50 ? "#d97706" : "#dc2626";
                    wsSum.Cell(cRow, 6).Style.Font.FontColor = ExcelStyles.Html(rColor);
                    wsSum.Cell(cRow, 6).Style.Font.Bold = true;
                    cRow++;
                }

                ExcelStyles.WriteDataRow(wsSum, cRow, 1, new object[] { "OVERALL TOTAL", staffPerf.Count, totalCompleted, totalMissed, totalExpected, $"{overallRate}%" }, "#e0e7ff", "#e0e7ff", true);
                wsSum.Cell(cRow, 1).Style.Font.Bold = true;
                wsSum.Cell(cRow, 1).Style.Font.FontColor = ExcelStyles.Html("#312e81");
                wsSum.Cell(cRow, 6).Style.Font.Bold = true;
                wsSum.Cell(cRow, 6).Style.Font.FontColor = ExcelStyles.Html("#4338ca");
                cRow += 2;

                ExcelStyles.WriteSectionTitle(wsSum, cRow, 1, "2. Overall Key Performance Indicators (KPIs)", "#1e40af");
                var kpiHeaders = new[] { "Total Staff", "Completed", "Missed", "Expected", "Overall Rate" };
                var kpiValues = new object[] { staffPerf.Count, totalCompleted, totalMissed, totalExpected, $"{overallRate}%" };
                var kpiColors = new[] { "#6366f1", "#16a34a", "#dc2626", "#d97706", "#7c3aed" };
                for (int i = 0; i < kpiHeaders.Length; i++)
                {
                    var hc = wsSum.Cell(cRow + 1, i + 1);
                    hc.Value = kpiHeaders[i];
                    ExcelStyles.StyleCell(hc, "#f1f5f9", "#475569", true, 9);
                    hc.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    var vc = wsSum.Cell(cRow + 2, i + 1);
                    var kv = kpiValues[i];
                    if (kv is string s) vc.SetValue(s);
                    else if (kv is int iv) vc.SetValue(iv);
                    else vc.SetValue(kv?.ToString() ?? "");
                    ExcelStyles.StyleCell(vc, "#ffffff", kpiColors[i], true, 16);
                    vc.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                }
                cRow += 4;
            }

            if (req.IncludeStaffRanking)
            {
                ExcelStyles.WriteSectionTitle(wsSum, cRow, 1, "Top 5 Performing Staff by Unit", "#059669");
                cRow++;

                var unitRankHeaders = new[] { "Unit Rank", "Overall Rank", "Staff Name", "Department", "Position", "Completed", "Expected", "Rate (%)" };
                foreach (var dept in deptStatsList)
                {
                    wsSum.Cell(cRow, 1).Value = $"▶ Unit: {dept.Department} (Avg Rate: {dept.Rate}%)";
                    wsSum.Cell(cRow, 1).Style.Font.Bold = true;
                    wsSum.Cell(cRow, 1).Style.Font.FontSize = 11;
                    wsSum.Cell(cRow, 1).Style.Font.FontColor = ExcelStyles.Html("#059669");
                    cRow++;

                    ExcelStyles.WriteTableHeader(wsSum, cRow, 1, unitRankHeaders, "#059669", "#ffffff");
                    cRow++;

                    for (int i = 0; i < dept.Top5.Count; i++)
                    {
                        var s = dept.Top5[i];
                        var overallRank = staffPerf.FindIndex(sp => sp.StaffID == s.StaffID) + 1;
                        ExcelStyles.WriteDataRow(wsSum, cRow, 1, new object[] { s.Rank, overallRank, s.FullName, s.Department, s.Position, s.Completed, s.Total, $"{s.CompletionRate}%" }, "#f0fdf4", "#ffffff", i % 2 == 0);
                        wsSum.Cell(cRow, 8).Style.Font.FontColor = ExcelStyles.Html("#059669");
                        wsSum.Cell(cRow, 8).Style.Font.Bold = true;
                        cRow++;
                    }
                    cRow++;
                }

                ExcelStyles.WriteSectionTitle(wsSum, cRow, 1, "Overall Top Performing Staff (Best 10)", "#16a34a");
                var rankHeaders = new[] { "Rank", "Name", "Department", "Position", "Completed", "Expected", "Rate (%)" };
                ExcelStyles.WriteTableHeader(wsSum, cRow + 1, 1, rankHeaders, "#16a34a", "#ffffff");
                cRow += 2;
                var top10 = staffPerf.Take(10).ToList();
                for (int i = 0; i < top10.Count; i++)
                {
                    ExcelStyles.WriteDataRow(wsSum, cRow, 1, new object[] { top10[i].Rank, top10[i].FullName, top10[i].Department, top10[i].Position, top10[i].Completed, top10[i].Total, $"{top10[i].CompletionRate}%" }, "#f0fdf4", "#ffffff", i % 2 == 0);
                    wsSum.Cell(cRow, 7).Style.Font.FontColor = ExcelStyles.Html("#16a34a");
                    wsSum.Cell(cRow, 7).Style.Font.Bold = true;
                    cRow++;
                }
                cRow++;

                ExcelStyles.WriteSectionTitle(wsSum, cRow, 1, "Overall Least Performing Staff (Bottom 10)", "#dc2626");
                ExcelStyles.WriteTableHeader(wsSum, cRow + 1, 1, rankHeaders, "#dc2626", "#ffffff");
                cRow += 2;
                var bottom10 = staffPerf.AsEnumerable().Reverse().Take(10).Reverse().ToList();
                for (int i = 0; i < bottom10.Count; i++)
                {
                    ExcelStyles.WriteDataRow(wsSum, cRow, 1, new object[] { bottom10[i].Rank, bottom10[i].FullName, bottom10[i].Department, bottom10[i].Position, bottom10[i].Completed, bottom10[i].Total, $"{bottom10[i].CompletionRate}%" }, "#fef2f2", "#ffffff", i % 2 == 0);
                    wsSum.Cell(cRow, 7).Style.Font.FontColor = ExcelStyles.Html("#dc2626");
                    wsSum.Cell(cRow, 7).Style.Font.Bold = true;
                    cRow++;
                }
            }

            wsSum.Columns().AdjustToContents();
        }

        if (req.IncludeStaffTable)
        {
            var wsStaff = workbook.Worksheets.Add("All Staff Performance");
            wsStaff.Cell(1, 1).Value = "All Staff — Detailed Performance (Grouped by Unit)";
            ExcelStyles.StyleCell(wsStaff.Cell(1, 1), "#ffffff", "#7c3aed", true, 16, XLBorderStyleValues.None);
            wsStaff.Cell(2, 1).Value = $"Period: {dateRange}";
            ExcelStyles.StyleCell(wsStaff.Cell(2, 1), "#ffffff", "#475569", false, 11, XLBorderStyleValues.None);

            int sRow = 4;
            var detailHeaders = new[] { "Unit Rank", "Overall Rank", "Name", "Department", "Position", "Status", "Completed", "Missed", "Expected", "Rate (%)" };

            foreach (var dept in deptStatsList)
            {
                wsStaff.Cell(sRow, 1).Value = $"Unit: {dept.Department}  •  {dept.StaffCount} Staff  •  Completion Rate: {dept.Rate}% ({dept.Completed}/{dept.Total} Ticks)";
                ExcelStyles.StyleCell(wsStaff.Cell(sRow, 1), "#f3e8ff", "#6b21a8", true, 11);
                wsStaff.Range(sRow, 1, sRow, 10).Merge();
                sRow++;

                ExcelStyles.WriteTableHeader(wsStaff, sRow, 1, detailHeaders, "#7c3aed", "#ffffff");
                sRow++;

                var sortedDeptStaff = dept.AllStaff.OrderByDescending(s => s.CompletionRate).ThenByDescending(s => s.Completed).ToList();
                for (int i = 0; i < sortedDeptStaff.Count; i++)
                {
                    var s = sortedDeptStaff[i];
                    ExcelStyles.WriteDataRow(wsStaff, sRow, 1, new object[] { i + 1, s.Rank, s.FullName, s.Department, s.Position, s.Status, s.Completed, s.Missed, s.Total, $"{s.CompletionRate}%" }, "#f8fafc", "#ffffff", i % 2 == 0);
                    var rateColor = s.CompletionRate >= 80 ? "#16a34a" : s.CompletionRate >= 50 ? "#d97706" : "#dc2626";
                    wsStaff.Cell(sRow, 10).Style.Font.FontColor = ExcelStyles.Html(rateColor);
                    wsStaff.Cell(sRow, 10).Style.Font.Bold = true;
                    sRow++;
                }
                sRow++;
            }

            wsStaff.Columns().AdjustToContents();
        }

        if (req.IncludePlatformCompany)
        {
            var wsPC = workbook.Worksheets.Add("Platform & Company");
            wsPC.Cell(1, 1).Value = "Platform & Company Engagement Breakdown";
            ExcelStyles.StyleCell(wsPC.Cell(1, 1), "#ffffff", "#7c3aed", true, 16, XLBorderStyleValues.None);

            ExcelStyles.WriteSectionTitle(wsPC, 3, 1, "Engagement Ticks by Platform", "#7c3aed");
            var platHeaders = new[] { "Platform", "Completed", "Missed", "Expected", "Rate (%)" };
            ExcelStyles.WriteTableHeader(wsPC, 4, 1, platHeaders, "#7c3aed", "#ffffff");
            for (int i = 0; i < platformStats.Count; i++)
            {
                var r = 5 + i;
                var p = platformStats[i];
                ExcelStyles.WriteDataRow(wsPC, r, 1, new object[] { p.Platform, p.Completed, p.Missed, p.Total, $"{p.Rate}%" }, "#f8fafc", "#ffffff", i % 2 == 0);
                var rateColor = p.Rate >= 80 ? "#16a34a" : p.Rate >= 50 ? "#d97706" : "#dc2626";
                wsPC.Cell(r, 5).Style.Font.FontColor = ExcelStyles.Html(rateColor);
                wsPC.Cell(r, 5).Style.Font.Bold = true;
            }

            var coTitleRow = 5 + Math.Max(platformStats.Count, 1) + 2;
            ExcelStyles.WriteSectionTitle(wsPC, coTitleRow, 1, "Engagement Ticks by Company", "#7c3aed");
            var coHeaders = new[] { "Company", "Total Likes", "Total Comments", "Total Shares", "Completed", "Missed", "Expected", "Rate (%)" };
            ExcelStyles.WriteTableHeader(wsPC, coTitleRow + 1, 1, coHeaders, "#7c3aed", "#ffffff");
            for (int i = 0; i < companyStats.Count; i++)
            {
                var r = coTitleRow + 2 + i;
                var c = companyStats[i];
                ExcelStyles.WriteDataRow(wsPC, r, 1, new object[] { c.Company, c.Likes, c.Comments, c.Shares, c.Completed, c.Missed, c.Total, $"{c.Rate}%" }, "#f8fafc", "#ffffff", i % 2 == 0);
                var rateColor = c.Rate >= 80 ? "#16a34a" : c.Rate >= 50 ? "#d97706" : "#dc2626";
                wsPC.Cell(r, 8).Style.Font.FontColor = ExcelStyles.Html(rateColor);
                wsPC.Cell(r, 8).Style.Font.Bold = true;
            }

            wsPC.Columns().AdjustToContents();
        }

        if (req.IncludeDaily)
        {
            var wsDaily = workbook.Worksheets.Add("Daily Engagement");
            wsDaily.Cell(1, 1).Value = "Daily Engagement Breakdown";
            ExcelStyles.StyleCell(wsDaily.Cell(1, 1), "#ffffff", "#7c3aed", true, 16, XLBorderStyleValues.None);

            var dailyHeaders = new[] { "Date", "Sessions", "Completed", "Missed", "Expected", "Rate (%)" };
            ExcelStyles.WriteTableHeader(wsDaily, 3, 1, dailyHeaders, "#7c3aed", "#ffffff");
            if (dailyStats.Count == 0)
            {
                wsDaily.Cell(4, 1).Value = "No sessions found in this date range.";
                ExcelStyles.StyleCell(wsDaily.Cell(4, 1), "#ffffff", "#94a3b8", true, 10, XLBorderStyleValues.None);
            }
            else
            {
                for (int i = 0; i < dailyStats.Count; i++)
                {
                    var r = 4 + i;
                    var d = dailyStats[i];
                    ExcelStyles.WriteDataRow(wsDaily, r, 1, new object[] { d.Date.ToString("dd/MM/yyyy"), d.SessionCount, d.Completed, d.Missed, d.Total, d.Rate / 100.0 }, "#f8fafc", "#ffffff", i % 2 == 0);
                    wsDaily.Cell(r, 3).Style.Font.FontColor = ExcelStyles.Html("#16a34a");
                    wsDaily.Cell(r, 4).Style.Font.FontColor = ExcelStyles.Html("#dc2626");
                    wsDaily.Cell(r, 6).Style.NumberFormat.Format = "0.0%";
                    wsDaily.Cell(r, 6).Style.Font.Bold = true;
                }

                var rateRange = wsDaily.Range(4, 6, 3 + dailyStats.Count, 6);
                rateRange.AddConditionalFormat().ColorScale()
                    .LowestValue(ExcelStyles.Html("#eef2ff"))
                    .Midpoint(XLCFContentType.Percent, "50", ExcelStyles.Html("#a5b4fc"))
                    .HighestValue(ExcelStyles.Html("#6366f1"));
            }

            wsDaily.Columns().AdjustToContents();
        }

        if (req.IncludeMonitoringSessions && monitoringSessions != null && monitoringEngagements != null)
        {
            for (int sIdx = 0; sIdx < monitoringSessions.Count; sIdx++)
            {
                var session = monitoringSessions[sIdx];
                var sessionEngs = monitoringEngagements.Where(e => e.SessionID == session.SessionID).ToList();
                var rd = SessionReportBuilder.BuildReportData(session, sessionEngs);
                var accent = accentColors[sIdx % accentColors.Length];
                var sheetName = $"Session {sIdx + 1} - {session.SessionDate:yyyy-MM-dd}";
                if (sheetName.Length > 31) sheetName = sheetName[..31];

                var ws = workbook.Worksheets.Add(sheetName);

                ws.Cell(1, 1).Value = $"Monitoring Session — {session.SessionDate:dd MMMM yyyy}";
                ExcelStyles.StyleCell(ws.Cell(1, 1), accent, "#ffffff", true, 14, XLBorderStyleValues.None);
                ws.Range(1, 1, 1, 8).Merge();
                ws.Cell(2, 1).Value = $"Session {sIdx + 1} of {monitoringSessions.Count}";
                ExcelStyles.StyleCell(ws.Cell(2, 1), "#ffffff", "#64748b", false, 10, XLBorderStyleValues.None);

                int tblRow = 4;
                if (req.IncludeSummaryCards)
                {
                    var scRow = 4;
                    var summaryCards = new[] {
                        ("Total Likes", rd.TotalLikes.ToString(), "#3b82f6"),
                        ("Total Comments", rd.TotalComments.ToString(), "#0ea5e9"),
                        ("Total Shares", rd.TotalShares.ToString(), "#10b981")
                    };
                    for (int ci = 0; ci < summaryCards.Length; ci++)
                    {
                        var (label, val, color) = summaryCards[ci];
                        var c = ws.Cell(scRow, ci * 2 + 1);
                        c.Value = label;
                        ExcelStyles.StyleCell(c, "#f8fafc", color, true, 10);
                        c.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        var vc = ws.Cell(scRow + 1, ci * 2 + 1);
                        vc.Value = int.TryParse(val, out var n) ? n : val;
                        ExcelStyles.StyleCell(vc, "#ffffff", color, true, 18);
                        vc.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    }
                    tblRow = scRow + 3;
                }
                int cCol = 1;

                ws.Cell(tblRow, cCol).Value = "#";
                ExcelStyles.StyleCell(ws.Cell(tblRow, cCol), "#f1f5f9", "#475569", true, 8);
                ws.Range(tblRow, cCol, tblRow + 2, cCol).Merge();
                cCol++;

                ws.Cell(tblRow, cCol).Value = req.IncludeStaffPosition ? "Staff Name" : "Staff Name";
                ExcelStyles.StyleCell(ws.Cell(tblRow, cCol), "#f1f5f9", "#475569", true, 8);
                ws.Range(tblRow, cCol, tblRow + 2, cCol).Merge();
                cCol++;

                ws.Cell(tblRow, cCol).Value = req.IncludeStaffPosition ? "Position" : "Dept";
                ExcelStyles.StyleCell(ws.Cell(tblRow, cCol), "#f1f5f9", "#475569", true, 8);
                ws.Range(tblRow, cCol, tblRow + 2, cCol).Merge();
                cCol++;

                int actStart = cCol;
                foreach (var coGroup in rd.CompanyGroups)
                {
                    var cell = ws.Cell(tblRow, cCol);
                    cell.Value = coGroup.Name;
                    ExcelStyles.StyleCell(cell, "#dbeafe", "#1e40af", true, 10);
                    cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    if (coGroup.Span > 1)
                        ws.Range(tblRow, cCol, tblRow, cCol + coGroup.Span - 1).Merge();
                    cCol += coGroup.Span;
                }

                int rsnCol = cCol;
                if (req.IncludeReasonColumn)
                {
                    ws.Cell(tblRow, rsnCol).Value = "Reason";
                    ExcelStyles.StyleCell(ws.Cell(tblRow, rsnCol), "#fef3c7", "#92400e", true, 9);
                    ws.Range(tblRow, rsnCol, tblRow + 2, rsnCol).Merge();
                }

                cCol = actStart;
                foreach (var platGroup in rd.PlatformGroups)
                {
                    var cell = ws.Cell(tblRow + 1, cCol);
                    cell.Value = platGroup.PlatformName;
                    ExcelStyles.StyleCell(cell, "#e0f2fe", "#0369a1", true, 9);
                    cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    if (platGroup.Span > 1)
                        ws.Range(tblRow + 1, cCol, tblRow + 1, cCol + platGroup.Span - 1).Merge();
                    cCol += platGroup.Span;
                }

                cCol = actStart;
                foreach (var ac in rd.ActionColumns)
                {
                    var cell = ws.Cell(tblRow + 2, cCol);
                    cell.Value = ac.ActionLabel;
                    ExcelStyles.StyleCell(cell, "#f0fdf4", "#15803d", true, 8);
                    cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    cCol++;
                }

                int dRow = tblRow + 3;
                for (int ri = 0; ri < rd.StaffRows.Count; ri++)
                {
                    var staffRow = rd.StaffRows[ri];
                    var bg = ri % 2 == 0 ? "#ffffff" : "#f8fafc";

                    int dc = 1;
                    ws.Cell(dRow, dc).Value = ri + 1;
                    ExcelStyles.StyleCell(ws.Cell(dRow, dc), bg, "#64748b", false, 8);
                    ws.Cell(dRow, dc).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    dc++;

                    ws.Cell(dRow, dc).Value = staffRow.StaffName;
                    ExcelStyles.StyleCell(ws.Cell(dRow, dc), bg, "#1e293b", true, 8);
                    dc++;

                    ws.Cell(dRow, dc).Value = staffRow.Department;
                    ExcelStyles.StyleCell(ws.Cell(dRow, dc), bg, "#475569", false, 8);
                    dc++;

                    for (int ei = 0; ei < staffRow.EngagementValues.Count; ei++)
                    {
                        if (staffRow.EngagementValues[ei])
                        {
                            ws.Cell(dRow, dc).Value = "✓";
                            ws.Cell(dRow, dc).Style.Font.FontColor = ExcelStyles.Html("#ffffff");
                            ws.Cell(dRow, dc).Style.Fill.BackgroundColor = ExcelStyles.Html("#10b981");
                            ws.Cell(dRow, dc).Style.Font.Bold = true;
                        }
                        else
                        {
                            ws.Cell(dRow, dc).Value = "";
                            ws.Cell(dRow, dc).Style.Fill.BackgroundColor = ExcelStyles.Html(bg);
                        }
                        ws.Cell(dRow, dc).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        ws.Cell(dRow, dc).Style.Border.SetLeftBorder(XLBorderStyleValues.Thin).Border.SetLeftBorderColor(ExcelStyles.Html("#cbd5e1"));
                        ws.Cell(dRow, dc).Style.Border.SetRightBorder(XLBorderStyleValues.Thin).Border.SetRightBorderColor(ExcelStyles.Html("#cbd5e1"));
                        ws.Cell(dRow, dc).Style.Border.SetTopBorder(XLBorderStyleValues.Thin).Border.SetTopBorderColor(ExcelStyles.Html("#cbd5e1"));
                        ws.Cell(dRow, dc).Style.Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(ExcelStyles.Html("#cbd5e1"));
                        dc++;
                    }

                    if (req.IncludeReasonColumn)
                    {
                        ws.Cell(dRow, rsnCol).Value = staffRow.Reason ?? "";
                        ExcelStyles.StyleCell(ws.Cell(dRow, rsnCol), bg, "#475569", false, 7);
                    }
                    dRow++;
                }

                var ftrRow = dRow + 2;
                ws.Cell(ftrRow, 1).Value = "@syaakiirr";
                ExcelStyles.StyleCell(ws.Cell(ftrRow, 1), "#ffffff", "#94a3b8", false, 7, XLBorderStyleValues.None);
                ws.Cell(ftrRow + 1, 1).Value = $"Generated {DateTime.UtcNow:dd MMMM yyyy HH:mm:ss} UTC";
                ExcelStyles.StyleCell(ws.Cell(ftrRow + 1, 1), "#ffffff", "#9ca3af", false, 8, XLBorderStyleValues.None);

                ws.Columns().AdjustToContents();
            }
        }

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        ms.Seek(0, SeekOrigin.Begin);

        Audit("report.exported", "custom excel report");
        await _db.SaveChangesAsync();
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SociHR_Custom_Report_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HttpGet("pdf")]
    public async Task<IActionResult> ExportPdf(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] bool showCards = true,
        [FromQuery] bool showRanking = true,
        [FromQuery] bool showPlatformCompany = true,
        [FromQuery] bool showDaily = true,
        [FromQuery] bool showStaffTable = true,
        [FromQuery] bool showMonitoringSessions = true,
        [FromQuery] string? departments = null)
    {
        try
        {
        QuestPDF.Settings.License = LicenseType.Community;

        var deptFilter = await GetEffectiveDeptFilterAsync(departments);
        var deptName = deptFilter?.Count == 1 ? deptFilter[0] : null;

        var staffQuery = _db.Staff.Where(s => !s.IsArchived);
        if (deptFilter != null) staffQuery = staffQuery.Where(s => deptFilter.Contains(s.Department));
        var staffList = await staffQuery.ToDictionaryAsync(s => s.StaffID);

        var staffEngagementCounts = await _db.Engagements
            .AsNoTracking()
            .Where(e => !e.Staff!.IsArchived && !e.Session!.IsArchived)
            .Where(e => !from.HasValue || e.Session!.SessionDate >= DateOnly.FromDateTime(from.Value))
            .Where(e => !to.HasValue || e.Session!.SessionDate <= DateOnly.FromDateTime(to.Value))
            .GroupBy(e => e.StaffID)
            .Select(g => new {
                StaffID = g.Key,
                Likes = g.Count(e => e.IsLiked),
                Comments = g.Count(e => e.IsCommented),
                Shares = g.Count(e => e.IsShared)
            })
            .ToDictionaryAsync(g => g.StaffID);

        var ranking = await StaffRankingHelper.GetRankingMultiDept(_db, "top", null, from, to, deptFilter);

        var staffPerf = ranking.Select((d, idx) =>
        {
            var staff = staffList.TryGetValue(d.StaffID, out var s) ? s : null;
            var counts = staffEngagementCounts.TryGetValue(d.StaffID, out var c) ? c : null;
            var missed = d.Total - d.Completed;
            return new StaffPerformanceDto
            {
                Rank = idx + 1,
                StaffID = d.StaffID,
                FullName = d.FullName,
                Department = string.IsNullOrWhiteSpace(d.Department) || d.Department == "-" ? "No Department" : d.Department,
                Position = staff?.Position ?? "Staff",
                Status = staff?.Status ?? "Active",
                Likes = counts?.Likes ?? 0,
                Comments = counts?.Comments ?? 0,
                Shares = counts?.Shares ?? 0,
                Completed = d.Completed,
                Missed = missed,
                Total = d.Total,
                CompletionRate = d.CompletionRate
            };
        }).ToList();

        var totalCompleted = staffPerf.Sum(s => s.Completed);
        var totalMissed = staffPerf.Sum(s => s.Missed);
        var totalExpected = totalCompleted + totalMissed;
        var overallRate = totalExpected > 0 ? Math.Round((double)totalCompleted / totalExpected * 100) : 0;
        var totalLikes = staffPerf.Sum(s => s.Likes);
        var totalComments = staffPerf.Sum(s => s.Comments);
        var totalShares = staffPerf.Sum(s => s.Shares);

        var deptStatsList = ReportStatsQueries.BuildDepartmentStats(staffPerf);
        var platformStats = await ReportStatsQueries.GetPlatformStatsMultiDeptAsync(_db,from, to, deptFilter);
        var companyStats = await ReportStatsQueries.GetCompanyStatsMultiDeptAsync(_db,from, to, deptFilter);
        var dailyStats = await ReportStatsQueries.GetDailyStatsMultiDeptAsync(_db,from, to, deptFilter);

        List<MonitoringSession>? monitoringSessions = null;
        List<Engagement>? monitoringEngagements = null;
        if (showMonitoringSessions)
        {
            var sessionQuery = _db.MonitoringSessions.AsQueryable();
            if (from.HasValue) sessionQuery = sessionQuery.Where(s => s.SessionDate >= DateOnly.FromDateTime(from.Value));
            if (to.HasValue) sessionQuery = sessionQuery.Where(s => s.SessionDate <= DateOnly.FromDateTime(to.Value));
            monitoringSessions = await sessionQuery.OrderBy(s => s.SessionDate).ToListAsync();
            var sids = monitoringSessions.Select(s => s.SessionID).ToList();
            var monEngQuery = _db.Engagements
                .Include(e => e.Post).ThenInclude(p => p!.Platform)
                .Include(e => e.Post).ThenInclude(p => p!.Company)
                .Include(e => e.Staff)
                .Where(e => sids.Any(id => id == e.SessionID));
            if (deptFilter != null)
                monEngQuery = monEngQuery.Where(e => deptFilter.Contains(e.Staff!.Department));
            monitoringEngagements = await monEngQuery.ToListAsync();
        }

        string sessionDateTitle;
        if (monitoringSessions != null && monitoringSessions.Count == 1)
        {
            sessionDateTitle = $"Session: {monitoringSessions[0].SessionDate:dd MMMM yyyy}";
        }
        else if (monitoringSessions != null && monitoringSessions.Count > 1)
        {
            var firstDate = monitoringSessions.First().SessionDate;
            var lastDate = monitoringSessions.Last().SessionDate;
            sessionDateTitle = $"{firstDate:dd MMM yyyy} to {lastDate:dd MMM yyyy} ({monitoringSessions.Count} Sessions)";
        }
        else if (from.HasValue && to.HasValue)
        {
            if (from.Value.Date == to.Value.Date)
                sessionDateTitle = $"{from.Value:dd MMMM yyyy}";
            else
                sessionDateTitle = $"{from.Value:dd MMM yyyy} to {to.Value:dd MMM yyyy}";
        }
        else
        {
            sessionDateTitle = "All Recorded Sessions";
        }

        var pdf = Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(26);
                page.DefaultTextStyle(t => t.FontSize(9));

                page.Content().Column(col =>
                {
                    bool isFirstSection = true;

                    if (showMonitoringSessions && monitoringSessions != null && monitoringEngagements != null && monitoringSessions.Count > 0)
                    {
                        for (int sIdx = 0; sIdx < monitoringSessions.Count; sIdx++)
                        {
                            var session = monitoringSessions[sIdx];
                            var sessionEngs = monitoringEngagements.Where(e => e.SessionID == session.SessionID).ToList();
                            if (!sessionEngs.Any()) continue;

                            var rd = SessionReportBuilder.BuildReportData(session, sessionEngs);
                            if (deptFilter != null)
                            {
                                rd.StaffRows = rd.StaffRows.Where(r => deptFilter.Contains(r.Department)).ToList();
                            }
                            if (rd.StaffRows.Count == 0) continue;

                            if (deptFilter?.Count == 1)
                            {
                                if (sIdx > 0)
                                {
                                    col.Item().PageBreak();
                                }
                                else if (!isFirstSection)
                                {
                                    col.Item().PaddingTop(12);
                                }
                                isFirstSection = false;

                                col.Item().PaddingBottom(8).Background("#f8fafc").Border(1.5f).BorderColor("#2563eb").Padding(9).Row(r =>
                                {
                                    r.RelativeItem().Column(rc =>
                                    {
                                        rc.Item().Row(br =>
                                        {
                                            br.AutoItem().Background("#2563eb").PaddingHorizontal(8).PaddingVertical(3).Text(t =>
                                            {
                                                t.Span($"★ SESSION {sIdx + 1} OF {monitoringSessions.Count}").FontSize(8f).Bold().FontColor("#ffffff");
                                            });
                                            br.AutoItem().PaddingLeft(6).Background("#eff6ff").Border(1).BorderColor("#bfdbfe").PaddingHorizontal(8).PaddingVertical(3).Text(t =>
                                            {
                                                t.Span("Scope: ").FontSize(7.5f).FontColor("#1e40af");
                                                t.Span(deptName).FontSize(8f).Bold().FontColor("#1d4ed8");
                                            });
                                        });
                                        rc.Item().PaddingTop(4).Text($"Date: {session.SessionDate:dddd, dd MMMM yyyy}").FontSize(12.5f).Bold().FontColor("#0f172a");
                                    });
                                    r.ConstantItem(260).AlignRight().Column(rc =>
                                    {
                                        rc.Item().Text($"Staff Evaluated: {rd.StaffRows.Count}").FontSize(9f).Bold().FontColor("#0f172a");
                                        rc.Item().PaddingTop(2).Text($"Likes: {rd.TotalLikes}  |  Comments: {rd.TotalComments}  |  Shares: {rd.TotalShares}").FontSize(8f).FontColor("#475569");
                                    });
                                });

                                if (showCards)
                                {
                                    col.Item().PaddingBottom(6).Row(row =>
                                    {
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Likes", rd.TotalLikes.ToString(), "#2563eb", "#eff6ff"));
                                        row.ConstantItem(8);
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Comments", rd.TotalComments.ToString(), "#0284c7", "#f0f9ff"));
                                        row.ConstantItem(8);
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Shares", rd.TotalShares.ToString(), "#059669", "#f0fdf4"));
                                    });
                                }

                                if (showPlatformCompany && rd.CompanyStats.Count > 0)
                                {
                                    col.Item().EnsureSpace(110).PaddingBottom(6).Column(cc =>
                                    {
                                        cc.Item().PaddingBottom(2).Text($"Company Engagement Breakdown: {deptName} ({session.SessionDate:dd/MM/yyyy})").FontSize(9f).Bold().FontColor("#0f172a");
                                        cc.Item().Element(t => OverallPdfSections.RenderCompanyBreakdownTable(t, rd.CompanyStats));
                                    });
                                }

                                if (showPlatformCompany && rd.PlatformStats.Count > 0)
                                {
                                    col.Item().EnsureSpace(110).PaddingBottom(6).Column(pc =>
                                    {
                                        pc.Item().PaddingBottom(2).Text($"Platform Engagement Breakdown: {deptName} ({session.SessionDate:dd/MM/yyyy})").FontSize(9f).Bold().FontColor("#0f172a");
                                        pc.Item().Element(t => OverallPdfSections.RenderPlatformBreakdownTable(t, rd.PlatformStats));
                                    });
                                }

                                if (showRanking && rd.StaffRows.Count > 0)
                                {
                                    col.Item().EnsureSpace(120).PaddingTop(2).PaddingBottom(4).Column(c =>
                                    {
                                        c.Item().PaddingBottom(2).Text($"Top 5: {deptName} ({session.SessionDate:dd/MM/yyyy})").FontSize(9f).Bold().FontColor("#059669");
                                        c.Item().Element(t => OverallPdfSections.RenderSessionTop5Table(t, rd.StaffRows));
                                    });
                                }

                                if (showStaffTable && rd.StaffRows.Count > 0)
                                {
                                    col.Item().EnsureSpace(130).PaddingTop(6).PaddingBottom(4).Background("#f8fafc").Border(1).BorderColor("#cbd5e1").Padding(6).Row(r =>
                                    {
                                        r.RelativeItem().Text($"Staff Tick Detail: {deptName} ({session.SessionDate:dd/MM/yyyy})").FontSize(11).Bold().FontColor("#0f172a");
                                        r.ConstantItem(260).AlignRight().Text($"Scope: {deptName}  |  Total Staff: {rd.StaffRows.Count}").FontSize(8f).FontColor("#475569");
                                    });
                                    col.Item().PaddingTop(2).PaddingBottom(6).Element(t => OverallPdfSections.RenderSessionStaffTickTable(t, rd.StaffRows));
                                }

                                col.Item().EnsureSpace(160).PaddingTop(6).PaddingBottom(4).Background("#fffbeb").Border(1.5f).BorderColor("#d97706").Padding(7).Row(r =>
                                {
                                    r.RelativeItem().Row(tr =>
                                    {
                                        tr.AutoItem().Background("#d97706").PaddingHorizontal(7).PaddingVertical(2).Text(t =>
                                        {
                                            t.Span((deptName ?? "DEPARTMENT").ToUpper()).FontSize(8f).Bold().FontColor("#ffffff");
                                        });
                                        tr.AutoItem().PaddingLeft(8).Text(t =>
                                        {
                                            t.Span("Staff Engagement Matrix").FontSize(10.5f).Bold().FontColor("#78350f");
                                            t.Span($"  •  {session.SessionDate:dddd, dd MMMM yyyy}").FontSize(8.5f).FontColor("#92400e");
                                        });
                                    });
                                    r.ConstantItem(280).AlignRight().Text(t =>
                                    {
                                        t.Span($"Staff: ").FontSize(7.5f).FontColor("#78350f");
                                        t.Span($"{rd.StaffRows.Count}").FontSize(8f).Bold().FontColor("#78350f");
                                        t.Span($"  |  Likes: ").FontSize(7.5f).FontColor("#78350f");
                                        t.Span($"{rd.TotalLikes}").FontSize(8f).Bold().FontColor("#1e40af");
                                        t.Span($"  Comments: ").FontSize(7.5f).FontColor("#78350f");
                                        t.Span($"{rd.TotalComments}").FontSize(8f).Bold().FontColor("#0284c7");
                                        t.Span($"  Shares: ").FontSize(7.5f).FontColor("#78350f");
                                        t.Span($"{rd.TotalShares}").FontSize(8f).Bold().FontColor("#059669");
                                    });
                                });
                                col.Item().PaddingTop(2).PaddingBottom(6).Element(t => OverallPdfSections.RenderMonitoringTable(t, rd));
                            }
                            else
                            {
                                if (sIdx > 0)
                                {
                                    col.Item().PageBreak();
                                }
                                else if (!isFirstSection)
                                {
                                    col.Item().PaddingTop(12);
                                }
                                isFirstSection = false;

                                col.Item().PaddingBottom(8).Background("#f8fafc").Border(1.5f).BorderColor("#2563eb").Padding(9).Row(r =>
                                {
                                    r.RelativeItem().Column(rc =>
                                    {
                                        rc.Item().Row(br =>
                                        {
                                            br.AutoItem().Background("#2563eb").PaddingHorizontal(8).PaddingVertical(3).Text(t =>
                                            {
                                                t.Span($"★ SESSION {sIdx + 1} OF {monitoringSessions.Count}").FontSize(8f).Bold().FontColor("#ffffff");
                                            });
                                            br.AutoItem().PaddingLeft(6).Background("#eff6ff").Border(1).BorderColor("#bfdbfe").PaddingHorizontal(8).PaddingVertical(3).Text(t =>
                                            {
                                                t.Span("Scope: ").FontSize(7.5f).FontColor("#1e40af");
                                                t.Span("All Departments").FontSize(8f).Bold().FontColor("#1d4ed8");
                                            });
                                        });
                                        rc.Item().PaddingTop(4).Text($"Date: {session.SessionDate:dddd, dd MMMM yyyy}").FontSize(12.5f).Bold().FontColor("#0f172a");
                                    });
                                    r.ConstantItem(280).AlignRight().Column(rc =>
                                    {
                                        rc.Item().Text($"Staff Evaluated: {rd.StaffRows.Count}").FontSize(9f).Bold().FontColor("#0f172a");
                                        rc.Item().PaddingTop(2).Text($"Likes: {rd.TotalLikes}  |  Comments: {rd.TotalComments}  |  Shares: {rd.TotalShares}").FontSize(8f).FontColor("#475569");
                                    });
                                });

                                if (showCards)
                                {
                                    col.Item().PaddingBottom(6).Row(row =>
                                    {
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Likes", rd.TotalLikes.ToString(), "#2563eb", "#eff6ff"));
                                        row.ConstantItem(8);
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Comments", rd.TotalComments.ToString(), "#0284c7", "#f0f9ff"));
                                        row.ConstantItem(8);
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Shares", rd.TotalShares.ToString(), "#059669", "#f0fdf4"));
                                    });
                                }

                                var sessionDeptGroups = rd.StaffRows
                                    .GroupBy(r => string.IsNullOrWhiteSpace(r.Department) ? "No Department" : r.Department)
                                    .OrderBy(g => g.Key == "No Department" ? "ZZZ" : g.Key)
                                    .ToList();

                                foreach (var dGroup in sessionDeptGroups)
                                {
                                    var curDeptName = dGroup.Key;
                                    var curDeptStaff = dGroup.ToList();
                                    var curDeptEngs = sessionEngs.Where(e => (e.Staff?.Department ?? "No Department") == curDeptName).ToList();
                                    var deptRd = SessionReportBuilder.BuildReportData(session, curDeptEngs);
                                    bool hasUnitPreamble = (showPlatformCompany && (deptRd.CompanyStats.Count > 0 || deptRd.PlatformStats.Count > 0))
                                                        || (showRanking && curDeptStaff.Count > 0)
                                                        || (showStaffTable && curDeptStaff.Count > 0);

                                    if (hasUnitPreamble)
                                    {
                                        col.Item().EnsureSpace(150).PaddingTop(10).PaddingBottom(6).Background("#f8fafc").Border(1).BorderColor("#cbd5e1").Padding(6).Row(r =>
                                        {
                                            r.RelativeItem().Column(rc =>
                                            {
                                                rc.Item().Text($"Unit: {curDeptName}").FontSize(12).Bold().FontColor("#0f172a");
                                                rc.Item().PaddingTop(1).Text($"Session Date: {session.SessionDate:dddd, dd MMMM yyyy}").FontSize(7.5f).FontColor("#64748b");
                                            });
                                            r.ConstantItem(280).AlignRight().Column(rc =>
                                            {
                                                rc.Item().Text($"Staff: {deptRd.StaffRows.Count}").FontSize(8.5f).Bold().FontColor("#0f172a");
                                                rc.Item().PaddingTop(1).Text($"Likes: {deptRd.TotalLikes}  Comments: {deptRd.TotalComments}  Shares: {deptRd.TotalShares}").FontSize(7.5f).FontColor("#475569");
                                            });
                                        });
                                    }

                                    if (showPlatformCompany && deptRd.CompanyStats.Count > 0)
                                    {
                                        col.Item().EnsureSpace(110).PaddingBottom(6).Column(cc =>
                                        {
                                            cc.Item().PaddingBottom(2).Text($"Company Engagement Breakdown: {curDeptName} ({session.SessionDate:dd/MM/yyyy})").FontSize(9f).Bold().FontColor("#0f172a");
                                            cc.Item().Element(t => OverallPdfSections.RenderCompanyBreakdownTable(t, deptRd.CompanyStats));
                                        });
                                    }

                                    if (showPlatformCompany && deptRd.PlatformStats.Count > 0)
                                    {
                                        col.Item().EnsureSpace(110).PaddingBottom(6).Column(pc =>
                                        {
                                            pc.Item().PaddingBottom(2).Text($"Platform Engagement Breakdown: {curDeptName} ({session.SessionDate:dd/MM/yyyy})").FontSize(9f).Bold().FontColor("#0f172a");
                                            pc.Item().Element(t => OverallPdfSections.RenderPlatformBreakdownTable(t, deptRd.PlatformStats));
                                        });
                                    }

                                    if (showRanking && curDeptStaff.Count > 0)
                                    {
                                        col.Item().EnsureSpace(120).PaddingTop(2).PaddingBottom(4).Column(c =>
                                        {
                                            c.Item().PaddingBottom(2).Text($"Top 5: {curDeptName} ({session.SessionDate:dd/MM/yyyy})").FontSize(8.5f).Bold().FontColor("#059669");
                                            c.Item().Element(t => OverallPdfSections.RenderSessionTop5Table(t, curDeptStaff));
                                        });
                                    }

                                    if (showStaffTable && curDeptStaff.Count > 0)
                                    {
                                        col.Item().EnsureSpace(130).PaddingTop(6).PaddingBottom(4).Background("#f8fafc").Border(1).BorderColor("#cbd5e1").Padding(6).Row(r =>
                                        {
                                            r.RelativeItem().Text($"Staff Tick Detail: {curDeptName} ({session.SessionDate:dd/MM/yyyy})").FontSize(11).Bold().FontColor("#0f172a");
                                            r.ConstantItem(260).AlignRight().Text($"Department: {curDeptName}  |  Staff: {curDeptStaff.Count}").FontSize(8f).FontColor("#475569");
                                        });
                                        col.Item().PaddingTop(2).PaddingBottom(6).Element(t => OverallPdfSections.RenderSessionStaffTickTable(t, curDeptStaff));
                                    }

                                    col.Item().EnsureSpace(160).PaddingTop(hasUnitPreamble ? 6 : 10).PaddingBottom(4).Background("#fffbeb").Border(1.5f).BorderColor("#d97706").Padding(7).Row(r =>
                                    {
                                        r.RelativeItem().Row(tr =>
                                        {
                                            tr.AutoItem().Background("#d97706").PaddingHorizontal(7).PaddingVertical(2).Text(t =>
                                            {
                                                t.Span((curDeptName ?? "DEPARTMENT").ToUpper()).FontSize(8f).Bold().FontColor("#ffffff");
                                            });
                                            tr.AutoItem().PaddingLeft(8).Text(t =>
                                            {
                                                t.Span("Staff Engagement Matrix").FontSize(10.5f).Bold().FontColor("#78350f");
                                                t.Span($"  •  {session.SessionDate:dddd, dd MMMM yyyy}").FontSize(8.5f).FontColor("#92400e");
                                            });
                                        });
                                        r.ConstantItem(280).AlignRight().Text(t =>
                                        {
                                            t.Span($"Staff: ").FontSize(7.5f).FontColor("#78350f");
                                            t.Span($"{deptRd.StaffRows.Count}").FontSize(8f).Bold().FontColor("#78350f");
                                            t.Span($"  |  Likes: ").FontSize(7.5f).FontColor("#78350f");
                                            t.Span($"{deptRd.TotalLikes}").FontSize(8f).Bold().FontColor("#1e40af");
                                            t.Span($"  Comments: ").FontSize(7.5f).FontColor("#78350f");
                                            t.Span($"{deptRd.TotalComments}").FontSize(8f).Bold().FontColor("#0284c7");
                                            t.Span($"  Shares: ").FontSize(7.5f).FontColor("#78350f");
                                            t.Span($"{deptRd.TotalShares}").FontSize(8f).Bold().FontColor("#059669");
                                        });
                                    });
                                    col.Item().PaddingTop(2).PaddingBottom(8).Element(t => OverallPdfSections.RenderMonitoringTable(t, deptRd));
                                }
                            }
                        }
                    }

                    int sessionCount = monitoringSessions?.Count ?? 0;
                    bool isMonitoringOnly = showMonitoringSessions && !showCards && !showRanking && !showPlatformCompany && !showDaily && !showStaffTable;
                    bool shouldShowConsolidated = !isMonitoringOnly && (!showMonitoringSessions || sessionCount != 1);

                    if (shouldShowConsolidated)
                    {
                        if (showMonitoringSessions && monitoringSessions != null && monitoringSessions.Count > 0)
                        {
                            col.Item().PageBreak();
                        }
                        else if (!isFirstSection)
                        {
                            col.Item().PaddingTop(14);
                        }
                        isFirstSection = false;

                        if (deptName != null)
                        {
                            var singleDept = deptStatsList.FirstOrDefault();
                            if (singleDept != null)
                            {
                                col.Item().PaddingBottom(8).Row(r =>
                                {
                                    r.RelativeItem().Column(c =>
                                    {
                                        c.Item().Text($"SociHR Engagement Report ({singleDept.Department})").FontSize(15).Bold().FontColor("#0f172a");
                                        c.Item().PaddingTop(2).Row(sr =>
                                        {
                                            sr.AutoItem().Background("#f1f5f9").Border(1).BorderColor("#cbd5e1").PaddingHorizontal(6).PaddingVertical(2).Text(t =>
                                            {
                                                t.Span("Department: ").FontSize(8f).FontColor("#64748b");
                                                t.Span(singleDept.Department).FontSize(8.5f).Bold().FontColor("#0f172a");
                                            });
                                            sr.AutoItem().PaddingLeft(6).Background("#eff6ff").Border(1).BorderColor("#bfdbfe").PaddingHorizontal(6).PaddingVertical(2).Text(t =>
                                            {
                                                t.Span("Period: ").FontSize(8f).FontColor("#1d4ed8");
                                                t.Span(sessionDateTitle).FontSize(8.5f).Bold().FontColor("#1e40af");
                                            });
                                        });
                                        c.Item().PaddingTop(2).Text($"Generated: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(7.5f).FontColor("#94a3b8");
                                        c.Item().PaddingTop(1).Text("System crafted by @syaakiirr").FontSize(7.5f).FontColor("#94a3b8");
                                    });
                                    r.ConstantItem(240).Background("#f8fafc").Border(1).BorderColor("#e2e8f0").Padding(5).Column(c =>
                                    {
                                        c.Item().Row(cr => {
                                            cr.RelativeItem().Text("Active Staff:").FontSize(8f).FontColor("#64748b");
                                            cr.ConstantItem(60).AlignRight().Text(singleDept.StaffCount.ToString()).FontSize(8f).Bold();
                                        });
                                        c.Item().Row(cr => {
                                            cr.RelativeItem().Text("Completed Ticks:").FontSize(8f).FontColor("#16a34a");
                                            cr.ConstantItem(60).AlignRight().Text(singleDept.Completed.ToString()).FontSize(8f).Bold().FontColor("#16a34a");
                                        });
                                        c.Item().Row(cr => {
                                            cr.RelativeItem().Text("Missed Ticks:").FontSize(8f).FontColor("#dc2626");
                                            cr.ConstantItem(60).AlignRight().Text(singleDept.Missed.ToString()).FontSize(8f).Bold().FontColor("#dc2626");
                                        });
                                        c.Item().Row(cr => {
                                            cr.RelativeItem().Text("Overall Rate:").FontSize(8.5f).Bold().FontColor("#0f172a");
                                            cr.ConstantItem(60).AlignRight().Text($"{singleDept.Rate}%").FontSize(8.5f).Bold().FontColor("#0f172a");
                                        });
                                    });
                                });
                                col.Item().PaddingBottom(8).LineHorizontal(1).LineColor("#e2e8f0");

                                if (showCards)
                                {
                                    col.Item().PaddingBottom(8).Row(row =>
                                    {
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Staff", singleDept.StaffCount.ToString(), "#3b82f6", "#eff6ff"));
                                        row.ConstantItem(8);
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Likes", singleDept.Likes.ToString(), "#2563eb", "#eff6ff"));
                                        row.ConstantItem(8);
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Comments", singleDept.Comments.ToString(), "#0284c7", "#f0f9ff"));
                                        row.ConstantItem(8);
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Shares", singleDept.Shares.ToString(), "#059669", "#f0fdf4"));
                                        row.ConstantItem(8);
                                        row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Completion Rate", $"{singleDept.Rate}%", singleDept.Rate >= 80 ? "#16a34a" : singleDept.Rate >= 50 ? "#d97706" : "#dc2626", "#f8fafc"));
                                    });
                                }

                                if (showPlatformCompany && companyStats.Count > 0)
                                {
                                    col.Item().PaddingBottom(6).Column(c =>
                                    {
                                        c.Item().PaddingBottom(2).Text($"Company Engagement Breakdown ({singleDept.Department})").FontSize(9f).Bold().FontColor("#0f172a");
                                        c.Item().Element(t => OverallPdfSections.CompanyTable(t, companyStats));
                                    });
                                }
                                if (showPlatformCompany && platformStats.Count > 0)
                                {
                                    col.Item().PaddingBottom(6).Column(c =>
                                    {
                                        c.Item().PaddingBottom(2).Text($"Platform Engagement Breakdown ({singleDept.Department})").FontSize(9f).Bold().FontColor("#0f172a");
                                        c.Item().Element(t => OverallPdfSections.PlatformTable(t, platformStats));
                                    });
                                }

                                if (showRanking && singleDept.Top5.Count > 0)
                                {
                                    col.Item().PaddingBottom(6).Column(c =>
                                    {
                                        c.Item().PaddingBottom(2).Text($"Top 5 Performing Staff ({singleDept.Department})").FontSize(9.5f).Bold().FontColor("#059669");
                                        c.Item().Element(t => OverallPdfSections.RenderDepartmentTop5Table(t, singleDept.Top5));
                                    });
                                }

                                if (showStaffTable && singleDept.AllStaff.Count > 0)
                                {
                                    col.Item().PaddingTop(8).PaddingBottom(4).Background("#f8fafc").Border(1).BorderColor("#cbd5e1").Padding(6).Row(r =>
                                    {
                                        r.RelativeItem().Text($"Staff Engagement Ticks: {singleDept.Department}").FontSize(11).Bold().FontColor("#0f172a");
                                        r.ConstantItem(260).AlignRight().Text($"Total Staff: {singleDept.StaffCount}  |  Avg Rate: {singleDept.Rate}%").FontSize(8f).FontColor("#475569");
                                    });
                                    col.Item().PaddingTop(2).Element(t => OverallPdfSections.RenderDepartmentAllStaffTable(t, singleDept.AllStaff));
                                }
                            }
                        }
                        else
                        {
                            col.Item().PaddingBottom(8).Row(r =>
                            {
                                r.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("SociHR Enterprise Engagement Report").FontSize(15).Bold().FontColor("#0f172a");
                                    c.Item().PaddingTop(2).Row(sr =>
                                    {
                                        sr.AutoItem().Background("#f1f5f9").Border(1).BorderColor("#cbd5e1").PaddingHorizontal(6).PaddingVertical(2).Text(t =>
                                        {
                                            t.Span("Scope: ").FontSize(8f).FontColor("#64748b");
                                            t.Span("All Departments (Executive Master)").FontSize(8.5f).Bold().FontColor("#0f172a");
                                        });
                                        sr.AutoItem().PaddingLeft(6).Background("#eff6ff").Border(1).BorderColor("#bfdbfe").PaddingHorizontal(6).PaddingVertical(2).Text(t =>
                                        {
                                            t.Span("Period: ").FontSize(8f).FontColor("#1d4ed8");
                                            t.Span(sessionDateTitle).FontSize(8.5f).Bold().FontColor("#1e40af");
                                        });
                                    });
                                    c.Item().PaddingTop(2).Text($"Generated: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(7.5f).FontColor("#94a3b8");
                                    c.Item().PaddingTop(1).Text("System crafted by @syaakiirr").FontSize(7.5f).FontColor("#94a3b8");
                                });
                                r.ConstantItem(240).Background("#f8fafc").Border(1).BorderColor("#e2e8f0").Padding(5).Column(c =>
                                {
                                    c.Item().Row(cr => {
                                        cr.RelativeItem().Text("Total Active Staff:").FontSize(8f).FontColor("#64748b");
                                        cr.ConstantItem(60).AlignRight().Text(staffPerf.Count.ToString()).FontSize(8f).Bold();
                                    });
                                    c.Item().Row(cr => {
                                        cr.RelativeItem().Text("Completed Ticks:").FontSize(8f).FontColor("#16a34a");
                                        cr.ConstantItem(60).AlignRight().Text(totalCompleted.ToString()).FontSize(8f).Bold().FontColor("#16a34a");
                                    });
                                    c.Item().Row(cr => {
                                        cr.RelativeItem().Text("Missed Ticks:").FontSize(8f).FontColor("#dc2626");
                                        cr.ConstantItem(60).AlignRight().Text(totalMissed.ToString()).FontSize(8f).Bold().FontColor("#dc2626");
                                    });
                                    c.Item().Row(cr => {
                                        cr.RelativeItem().Text("Overall Rate:").FontSize(8.5f).Bold().FontColor("#0f172a");
                                        cr.ConstantItem(60).AlignRight().Text($"{overallRate}%").FontSize(8.5f).Bold().FontColor("#0f172a");
                                    });
                                });
                            });
                            col.Item().PaddingBottom(8).LineHorizontal(1).LineColor("#e2e8f0");

                            if (showCards)
                            {
                                col.Item().PaddingBottom(8).Row(row =>
                                {
                                    row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Staff", staffPerf.Count.ToString(), "#3b82f6", "#eff6ff"));
                                    row.ConstantItem(8);
                                    row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Likes", totalLikes.ToString(), "#2563eb", "#eff6ff"));
                                    row.ConstantItem(8);
                                    row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Comments", totalComments.ToString(), "#0284c7", "#f0f9ff"));
                                    row.ConstantItem(8);
                                    row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Shares", totalShares.ToString(), "#059669", "#f0fdf4"));
                                    row.ConstantItem(8);
                                    row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Overall Rate", $"{overallRate}%", overallRate >= 80 ? "#16a34a" : overallRate >= 50 ? "#d97706" : "#dc2626", "#f8fafc"));
                                });
                            }

                            col.Item().PaddingBottom(8).Column(c =>
                            {
                                c.Item().PaddingBottom(2).Text("Department Performance Breakdown").FontSize(10f).Bold().FontColor("#0f172a");
                                c.Item().Element(t => OverallPdfSections.RenderDepartmentSummaryComparisonTable(t, deptStatsList, staffPerf.Count, totalCompleted, totalMissed, totalExpected, overallRate, totalLikes, totalComments, totalShares));
                            });

                            if (showPlatformCompany && companyStats.Count > 0)
                            {
                                col.Item().PaddingBottom(6).Column(c =>
                                {
                                    c.Item().PaddingBottom(2).Text("Company Engagement Breakdown").FontSize(9f).Bold().FontColor("#0f172a");
                                    c.Item().Element(t => OverallPdfSections.CompanyTable(t, companyStats));
                                });
                            }
                            if (showPlatformCompany && platformStats.Count > 0)
                            {
                                col.Item().PaddingBottom(6).Column(c =>
                                {
                                    c.Item().PaddingBottom(2).Text("Platform Engagement Breakdown").FontSize(9f).Bold().FontColor("#0f172a");
                                    c.Item().Element(t => OverallPdfSections.PlatformTable(t, platformStats));
                                });
                            }

                            if (showRanking)
                            {
                                col.Item().PaddingTop(10).PaddingBottom(6).Background("#f8fafc").Border(1).BorderColor("#cbd5e1").Padding(6).Row(r =>
                                {
                                    r.RelativeItem().Text("Company-Wide Talent Rankings (All Departments)").FontSize(11).Bold().FontColor("#0f172a");
                                    r.ConstantItem(260).AlignRight().Text($"Total Evaluated: {staffPerf.Count} Staff").FontSize(8f).FontColor("#475569");
                                });

                                col.Item().PaddingBottom(8).Column(c =>
                                {
                                    c.Item().PaddingBottom(2).Text("Top Performing Staff (Best 10 - All Units)").FontSize(9.5f).Bold().FontColor("#16a34a");
                                    c.Item().Element(t => OverallPdfSections.RenderOverallTopStaffTable(t, staffPerf.Take(10).ToList()));
                                });

                                var bottom10 = staffPerf.AsEnumerable().Reverse().Take(10).Reverse().ToList();
                                if (bottom10.Count > 0 && staffPerf.Count > 10)
                                {
                                    col.Item().PaddingBottom(8).Column(c =>
                                    {
                                        c.Item().PaddingBottom(2).Text("Least Performing Staff (Bottom 10 - All Units)").FontSize(9.5f).Bold().FontColor("#dc2626");
                                        c.Item().Element(t => OverallPdfSections.RenderOverallBottomStaffTable(t, bottom10));
                                    });
                                }
                            }

                            for (int di = 0; di < deptStatsList.Count; di++)
                            {
                                var dept = deptStatsList[di];

                                col.Item().PaddingTop(10).PaddingBottom(6).Background("#f8fafc").Border(1).BorderColor("#cbd5e1").Padding(6).Row(r =>
                                {
                                    r.RelativeItem().Column(rc =>
                                    {
                                        rc.Item().Text($"Department Dossier: {dept.Department}").FontSize(12).Bold().FontColor("#0f172a");
                                        rc.Item().PaddingTop(1).Text($"Coverage: {sessionDateTitle}").FontSize(7.5f).FontColor("#64748b");
                                    });
                                    r.ConstantItem(280).AlignRight().Column(rc =>
                                    {
                                        rc.Item().Text($"{dept.StaffCount} Staff Evaluated  |  Avg Rate: {dept.Rate}%").FontSize(8.5f).Bold().FontColor("#0f172a");
                                        rc.Item().PaddingTop(1).Text($"Likes: {dept.Likes}  |  Comments: {dept.Comments}  |  Shares: {dept.Shares}  |  Ticks: {dept.Completed}/{dept.Total}").FontSize(7.5f).FontColor("#475569");
                                    });
                                });

                                col.Item().PaddingBottom(6).Row(row =>
                                {
                                    row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Staff Count", dept.StaffCount.ToString(), "#3b82f6", "#eff6ff"));
                                    row.ConstantItem(6);
                                    row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Likes", dept.Likes.ToString(), "#2563eb", "#eff6ff"));
                                    row.ConstantItem(6);
                                    row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Comments", dept.Comments.ToString(), "#0284c7", "#f0f9ff"));
                                    row.ConstantItem(6);
                                    row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Total Shares", dept.Shares.ToString(), "#059669", "#f0fdf4"));
                                    row.ConstantItem(6);
                                    row.RelativeItem().Element(c => OverallPdfSections.Card(c, "Completion Rate", $"{dept.Rate}%", dept.Rate >= 80 ? "#16a34a" : dept.Rate >= 50 ? "#d97706" : "#dc2626", "#f8fafc"));
                                });

                                if (showRanking && dept.Top5.Count > 0)
                                {
                                    col.Item().PaddingBottom(6).Column(c =>
                                    {
                                        c.Item().PaddingBottom(2).Text($"Top 5 Performing Staff: {dept.Department}").FontSize(9f).Bold().FontColor("#059669");
                                        c.Item().Element(t => OverallPdfSections.RenderDepartmentTop5Table(t, dept.Top5));
                                    });
                                }

                                if (showStaffTable && dept.AllStaff.Count > 0)
                                {
                                    col.Item().PaddingBottom(6).Column(c =>
                                    {
                                        c.Item().PaddingBottom(2).Text($"Staff Engagement Ticks: {dept.Department}").FontSize(9f).Bold().FontColor("#0f172a");
                                        c.Item().Element(t => OverallPdfSections.RenderDepartmentAllStaffTable(t, dept.AllStaff));
                                    });
                                }
                            }
                        }
                    }

                    if (showDaily && dailyStats.Count > 0)
                    {
                        col.Item().PaddingTop(10).PaddingBottom(4).Background("#f8fafc").Border(1).BorderColor("#cbd5e1").Padding(6).Row(r =>
                        {
                            r.RelativeItem().Text("Daily Engagement Activity Timeline").FontSize(11).Bold().FontColor("#0f172a");
                            r.ConstantItem(260).AlignRight().Text($"Total Days Recorded: {dailyStats.Count}").FontSize(8f).FontColor("#475569");
                        });
                        col.Item().PaddingTop(2).Element(t => OverallPdfSections.DailyTable(t, dailyStats));
                    }
                });

                page.Footer().PaddingTop(4).BorderTop(0.8f).BorderColor("#e2e8f0").Row(r =>
                {
                    r.RelativeItem().Text(t =>
                    {
                        t.Span("SociHR Performance Report").FontSize(7.5f).FontColor("#94a3b8");
                    });
                    r.ConstantItem(220).AlignRight().Text(t =>
                    {
                        t.Span("Page ").FontSize(7.5f).FontColor("#94a3b8");
                        t.CurrentPageNumber().FontSize(7.5f).FontColor("#64748b");
                        t.Span(" of ").FontSize(7.5f).FontColor("#94a3b8");
                        t.TotalPages().FontSize(7.5f).FontColor("#64748b");
                    });
                });
            });
        });

        var bytes = pdf.GeneratePdf();
        Audit("report.exported", "pdf report");
        await _db.SaveChangesAsync();
        return File(bytes, "application/pdf", $"SociHR_Report_{DateTime.Now:yyyyMMdd}.pdf");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message, type = ex.GetType().Name, stackTrace = ex.StackTrace });
        }
    }
}
