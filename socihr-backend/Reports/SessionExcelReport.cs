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

namespace socihr_backend.Reports;

internal static class SessionExcelReport
{
    internal static void FillSessionSheet(IXLWorksheet ws, ReportData data, MonitoringSession session, int startRow, int startCol)
    {
        static XLColor Html(string hex) => XLColor.FromHtml(hex);

        ws.Cell(startRow, startCol).Value = "Monitoring Session Report";
        ws.Cell(startRow, startCol).Style.Font.Bold = true;
        ws.Cell(startRow, startCol).Style.Font.FontSize = 16;
        ws.Cell(startRow, startCol).Style.Font.FontColor = Html("#1e40af");
        ws.Range(startRow, startCol, startRow, startCol + 2).Merge();
        ws.Cell(startRow + 1, startCol).Value = $"Date: {session.SessionDate:dd MMMM yyyy}";
        ws.Cell(startRow + 1, startCol).Style.Font.FontSize = 11;
        ws.Cell(startRow + 1, startCol).Style.Font.FontColor = Html("#475569");
        ws.Cell(startRow + 2, startCol).Value = "System crafted by @syaakiirr";
        ws.Cell(startRow + 2, startCol).Style.Font.FontSize = 8;
        ws.Cell(startRow + 2, startCol).Style.Font.FontColor = Html("#9ca3af");

        int cardRow = startRow + 4;
        var cards = new[] {
            ("Total Likes", data.TotalLikes.ToString(), "#3b82f6"),
            ("Total Comments", data.TotalComments.ToString(), "#0ea5e9"),
            ("Total Shares", data.TotalShares.ToString(), "#10b981")
        };
        for (int ci = 0; ci < cards.Length; ci++)
        {
            var (label, val, color) = cards[ci];
            var c = ws.Cell(cardRow, startCol + ci * 3);
            c.Value = label;
            c.Style.Font.Bold = true;
            c.Style.Font.FontSize = 10;
            c.Style.Font.FontColor = Html(color);
            c.Style.Fill.BackgroundColor = Html("#f8fafc");
            c = ws.Cell(cardRow + 1, startCol + ci * 3);
            c.Value = val;
            c.Style.Font.Bold = true;
            c.Style.Font.FontSize = 14;
            c.Style.Font.FontColor = Html(color);
        }

        int tableRow = cardRow + 3;
        if (data.CompanyStats.Count > 0)
        {
            ws.Cell(tableRow, startCol).Value = "Company Engagement Breakdown";
            ws.Cell(tableRow, startCol).Style.Font.Bold = true;
            ws.Cell(tableRow, startCol).Style.Font.FontSize = 11;
            ws.Cell(tableRow, startCol).Style.Font.FontColor = Html("#1e40af");

            var coHeaders = new[] { "Company", "Total Likes", "Total Comments", "Total Shares", "Completed", "Expected", "Rate (%)" };
            for (int i = 0; i < coHeaders.Length; i++)
            {
                var cell = ws.Cell(tableRow + 1, startCol + i);
                cell.Value = coHeaders[i];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontSize = 8.5f;
                cell.Style.Fill.BackgroundColor = Html("#1e40af");
                cell.Style.Font.FontColor = Html("#ffffff");
                cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            }

            for (int i = 0; i < data.CompanyStats.Count; i++)
            {
                var cs = data.CompanyStats[i];
                var r = tableRow + 2 + i;
                var bg = i % 2 == 0 ? "#ffffff" : "#f8fafc";

                ws.Cell(r, startCol).Value = cs.CompanyName;
                ws.Cell(r, startCol + 1).Value = cs.Likes;
                ws.Cell(r, startCol + 2).Value = cs.Comments;
                ws.Cell(r, startCol + 3).Value = cs.Shares;
                ws.Cell(r, startCol + 4).Value = cs.CompletedTicks;
                ws.Cell(r, startCol + 5).Value = cs.TotalExpectedTicks;
                ws.Cell(r, startCol + 6).Value = $"{cs.Rate}%";

                for (int c = 0; c < 7; c++)
                {
                    var cell = ws.Cell(r, startCol + c);
                    cell.Style.Fill.BackgroundColor = Html(bg);
                    cell.Style.Font.FontSize = 8.5f;
                    cell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(Html("#cbd5e1"));
                    if (c > 0) cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                }
                var rColor = cs.Rate >= 80 ? "#16a34a" : cs.Rate >= 50 ? "#d97706" : "#dc2626";
                ws.Cell(r, startCol + 6).Style.Font.FontColor = Html(rColor);
                ws.Cell(r, startCol + 6).Style.Font.Bold = true;
            }
            tableRow += 3 + data.CompanyStats.Count;
        }

        int col = startCol;

        ws.Cell(tableRow, col).Value = "#";
        StyleHeader(ws, tableRow, col, Html("#f1f5f9"), Html("#475569"), 7.5f);
        ws.Range(tableRow, col, tableRow + 2, col).Merge();

        col++;
        ws.Cell(tableRow, col).Value = "Staff Name";
        StyleHeader(ws, tableRow, col, Html("#f1f5f9"), Html("#475569"), 7.5f);
        ws.Range(tableRow, col, tableRow + 2, col).Merge();

        col++;
        ws.Cell(tableRow, col).Value = "Dept";
        StyleHeader(ws, tableRow, col, Html("#f1f5f9"), Html("#475569"), 7.5f);
        ws.Range(tableRow, col, tableRow + 2, col).Merge();

        int actionStartCol = col + 1;

        int companyRow = tableRow;
        int platformRow = tableRow + 1;
        int actionRow = tableRow + 2;

        foreach (var coGroup in data.CompanyGroups)
        {
            var cell = ws.Cell(companyRow, col + 1);
            cell.Value = coGroup.Name;
            StyleHeader(ws, companyRow, col + 1, Html("#dbeafe"), Html("#1e40af"), 9f);
            if (coGroup.Span > 1)
                ws.Range(companyRow, col + 1, companyRow, col + coGroup.Span).Merge();
            for (int s = 0; s < coGroup.Span; s++)
            {
                col++;
            }
        }

        col++;
        ws.Cell(tableRow, col).Value = "Reason";
        StyleHeader(ws, tableRow, col, Html("#fef3c7"), Html("#92400e"), 7.5f);
        ws.Range(tableRow, col, tableRow + 2, col).Merge();
        int reasonCol = col;

        col = actionStartCol;
        foreach (var platGroup in data.PlatformGroups)
        {
            var cell = ws.Cell(platformRow, col);
            cell.Value = platGroup.PlatformName;
            StyleHeader(ws, platformRow, col, Html("#e0f2fe"), Html("#0369a1"), 8f);
            if (platGroup.Span > 1)
                ws.Range(platformRow, col, platformRow, col + platGroup.Span - 1).Merge();
            col += platGroup.Span;
        }

        col = actionStartCol;
        foreach (var ac in data.ActionColumns)
        {
            ws.Cell(actionRow, col).Value = ac.ActionLabel;
            StyleHeader(ws, actionRow, col, Html("#f0fdf4"), Html("#15803d"), 6.5f);
            col++;
        }

        int dataRow = tableRow + 3;
        for (int ri = 0; ri < data.StaffRows.Count; ri++)
        {
            var staffRow = data.StaffRows[ri];
            var bgColor = ri % 2 == 0 ? Html("#ffffff") : Html("#f8fafc");

            int dc = startCol;
            ws.Cell(dataRow, dc).Value = ri + 1;
            StyleData(ws, dataRow, dc, bgColor, Html("#64748b"), 7);
            ws.Cell(dataRow, dc).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            dc++;
            ws.Cell(dataRow, dc).Value = staffRow.StaffName;
            StyleData(ws, dataRow, dc, bgColor, Html("#1e293b"), 7);
            ws.Cell(dataRow, dc).Style.Font.Bold = true;

            dc++;
            ws.Cell(dataRow, dc).Value = staffRow.Department;
            StyleData(ws, dataRow, dc, bgColor, Html("#475569"), 7);

            dc++;
            for (int ei = 0; ei < staffRow.EngagementValues.Count; ei++)
            {
                if (staffRow.EngagementValues[ei])
                {
                    ws.Cell(dataRow, dc).Value = "✓";
                    ws.Cell(dataRow, dc).Style.Font.FontColor = Html("#ffffff");
                    ws.Cell(dataRow, dc).Style.Fill.BackgroundColor = Html("#10b981");
                    ws.Cell(dataRow, dc).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    ws.Cell(dataRow, dc).Style.Font.Bold = true;
                }
                else
                {
                    ws.Cell(dataRow, dc).Value = "";
                }
                ws.Cell(dataRow, dc).Style.Border.SetLeftBorder(XLBorderStyleValues.Thin).Border.SetLeftBorderColor(Html("#cbd5e1"));
                ws.Cell(dataRow, dc).Style.Border.SetRightBorder(XLBorderStyleValues.Thin).Border.SetRightBorderColor(Html("#cbd5e1"));
                ws.Cell(dataRow, dc).Style.Border.SetTopBorder(XLBorderStyleValues.Thin).Border.SetTopBorderColor(Html("#cbd5e1"));
                ws.Cell(dataRow, dc).Style.Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(Html("#cbd5e1"));
                dc++;
            }

            ws.Cell(dataRow, reasonCol).Value = staffRow.Reason ?? "";
            StyleData(ws, dataRow, reasonCol, bgColor, Html("#475569"), 6);

            dataRow++;
        }

        int footerRow = dataRow + 2;
        ws.Cell(footerRow, startCol).Value = "@syaakiirr";
        ws.Cell(footerRow, startCol).Style.Font.FontColor = Html("#94a3b8");
        ws.Cell(footerRow, startCol).Style.Font.FontSize = 7;
        ws.Cell(footerRow + 1, startCol).Value = $"Generated {DateTime.UtcNow:dd MMMM yyyy HH:mm:ss} UTC";
        ws.Cell(footerRow + 1, startCol).Style.Font.FontColor = Html("#9ca3af");
        ws.Cell(footerRow + 1, startCol).Style.Font.FontSize = 8;
    }

    internal static void StyleHeader(IXLWorksheet ws, int row, int col, XLColor bg, XLColor fg, float fontSize)
    {
        var cell = ws.Cell(row, col);
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontSize = fontSize;
        cell.Style.Font.FontColor = fg;
        cell.Style.Fill.BackgroundColor = bg;
        cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        cell.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
        cell.Style.Border.SetLeftBorder(XLBorderStyleValues.Thin).Border.SetLeftBorderColor(XLColor.FromHtml("#cbd5e1"));
        cell.Style.Border.SetRightBorder(XLBorderStyleValues.Thin).Border.SetRightBorderColor(XLColor.FromHtml("#cbd5e1"));
        cell.Style.Border.SetTopBorder(XLBorderStyleValues.Thin).Border.SetTopBorderColor(XLColor.FromHtml("#cbd5e1"));
        cell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(XLColor.FromHtml("#cbd5e1"));
    }

    internal static void StyleData(IXLWorksheet ws, int row, int col, XLColor bg, XLColor fg, float fontSize)
    {
        var cell = ws.Cell(row, col);
        cell.Style.Font.FontSize = fontSize;
        cell.Style.Font.FontColor = fg;
        cell.Style.Fill.BackgroundColor = bg;
        cell.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
        cell.Style.Border.SetLeftBorder(XLBorderStyleValues.Thin).Border.SetLeftBorderColor(XLColor.FromHtml("#cbd5e1"));
        cell.Style.Border.SetRightBorder(XLBorderStyleValues.Thin).Border.SetRightBorderColor(XLColor.FromHtml("#cbd5e1"));
        cell.Style.Border.SetTopBorder(XLBorderStyleValues.Thin).Border.SetTopBorderColor(XLColor.FromHtml("#cbd5e1"));
        cell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(XLColor.FromHtml("#cbd5e1"));
    }
}
