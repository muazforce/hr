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

internal static class SessionPdfReport
{
    internal static byte[] GeneratePdfDocument(ReportData data)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A3.Landscape());
                page.Margin(16);
                page.PageColor(Colors.White);

                page.Header().PaddingBottom(10).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("MONITORING SESSION ENGAGEMENT REPORT").FontSize(16).Bold().FontColor("#1e1b4b");
                        c.Item().PaddingTop(2).Text($"System crafted by @syaakiirr").FontSize(8).FontColor("#94a3b8");
                    });
                    row.ConstantItem(320).AlignRight().Background("#eff6ff").Border(1.5f).BorderColor("#3b82f6").Padding(6).Column(c =>
                    {
                        c.Item().Text("MONITORING SESSION DATE").FontSize(8).Bold().FontColor("#1d4ed8").AlignCenter();
                        c.Item().PaddingTop(1).Text($"{data.SessionDate:dddd, dd MMMM yyyy}").FontSize(13).Bold().FontColor("#1e40af").AlignCenter();
                    });
                });

                page.Content().Column(col =>
                {
                    col.Item().PaddingBottom(12).Row(row =>
                    {
                        row.RelativeItem().Element(c => Card(c, "Total Likes", data.TotalLikes.ToString(), "#3b82f6"));
                        row.ConstantItem(12);
                        row.RelativeItem().Element(c => Card(c, "Total Comments", data.TotalComments.ToString(), "#0ea5e9"));
                        row.ConstantItem(12);
                        row.RelativeItem().Element(c => Card(c, "Total Shares", data.TotalShares.ToString(), "#10b981"));
                    });

                    if (data.CompanyStats.Count > 0)
                    {
                        col.Item().PaddingBottom(12).Column(cc =>
                        {
                            cc.Item().Text("Company Engagement Breakdown").FontSize(9.5f).Bold().FontColor("#1e40af");
                            cc.Item().PaddingTop(3).Table(ct =>
                            {
                                ct.ColumnsDefinition(cd =>
                                {
                                    cd.RelativeColumn(3);
                                    cd.ConstantColumn(75);
                                    cd.ConstantColumn(75);
                                    cd.ConstantColumn(75);
                                    cd.ConstantColumn(85);
                                    cd.ConstantColumn(85);
                                    cd.ConstantColumn(70);
                                });

                                static IContainer HeaderCell(IContainer c) =>
                                    c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#1e40af").Padding(3).AlignCenter();

                                ct.Header(h =>
                                {
                                    h.Cell().Element(HeaderCell).AlignLeft().Text("Company");
                                    h.Cell().Element(HeaderCell).Text("Likes");
                                    h.Cell().Element(HeaderCell).Text("Comments");
                                    h.Cell().Element(HeaderCell).Text("Shares");
                                    h.Cell().Element(HeaderCell).Text("Completed");
                                    h.Cell().Element(HeaderCell).Text("Expected");
                                    h.Cell().Element(HeaderCell).Text("Rate (%)");
                                });

                                for (int ci = 0; ci < data.CompanyStats.Count; ci++)
                                {
                                    var cs = data.CompanyStats[ci];
                                    var bg = ci % 2 == 1 ? "#f8fafc" : "#ffffff";

                                    static IContainer DataCell(IContainer c, string bgCol) =>
                                        c.Background(bgCol).BorderBottom(1).BorderColor("#cbd5e1").Padding(3).AlignCenter();

                                    ct.Cell().Element(c => DataCell(c, bg)).AlignLeft().Text(cs.CompanyName).Bold().FontSize(7.5f);
                                    ct.Cell().Element(c => DataCell(c, bg)).Text(cs.Likes.ToString()).FontColor("#2563eb").Bold().FontSize(7.5f);
                                    ct.Cell().Element(c => DataCell(c, bg)).Text(cs.Comments.ToString()).FontColor("#0284c7").Bold().FontSize(7.5f);
                                    ct.Cell().Element(c => DataCell(c, bg)).Text(cs.Shares.ToString()).FontColor("#059669").Bold().FontSize(7.5f);
                                    ct.Cell().Element(c => DataCell(c, bg)).Text(cs.CompletedTicks.ToString()).FontSize(7.5f);
                                    ct.Cell().Element(c => DataCell(c, bg)).Text(cs.TotalExpectedTicks.ToString()).FontSize(7.5f);
                                    var rateColor = cs.Rate >= 80 ? Colors.Green.Darken1 : cs.Rate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;
                                    ct.Cell().Element(c => DataCell(c, bg)).Text($"{cs.Rate}%").FontColor(rateColor).Bold().FontSize(7.5f);
                                }
                            });
                        });
                    }

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(18);
                            columns.ConstantColumn(115);

                            columns.ConstantColumn(65);
                            foreach (var _ in data.ActionColumns)
                            {
                                columns.RelativeColumn();
                            }

                            columns.ConstantColumn(50);
                        });

                        table.Header(header =>
                        {
                            static IContainer BaseHeader(IContainer container, string bg) =>
                                container.Background(bg).Border(1).BorderColor("#cbd5e1").Padding(4).AlignCenter().AlignMiddle();

                            header.Cell().RowSpan(3).Element(c => BaseHeader(c, "#f1f5f9")).Text("#").FontSize(7.5f).Bold().FontColor("#475569");
                            header.Cell().RowSpan(3).Element(c => BaseHeader(c, "#f1f5f9")).Text("Staff Name").FontSize(7.5f).Bold().FontColor("#475569");
                            header.Cell().RowSpan(3).Element(c => BaseHeader(c, "#f1f5f9")).Text("Dept").FontSize(7.5f).Bold().FontColor("#475569");

                            foreach (var coGroup in data.CompanyGroups)
                            {
                                header.Cell().ColumnSpan((uint)coGroup.Span).Element(c => BaseHeader(c, "#dbeafe"))
                                    .Text(t => t.Span(coGroup.Name).FontSize(9f).Bold().FontColor("#1e40af"));
                            }
                            
                            header.Cell().RowSpan(3).Element(c => BaseHeader(c, "#fef3c7")).Text("Reason").FontSize(7.5f).Bold().FontColor("#92400e");

                            foreach (var platGroup in data.PlatformGroups)
                            {
                                var cell = header.Cell().ColumnSpan((uint)platGroup.Span).Element(c => BaseHeader(c, "#e0f2fe"));
                                if (!string.IsNullOrEmpty(platGroup.PostLink))
                                {
                                    cell.Hyperlink(platGroup.PostLink).Text(t => t.Span(platGroup.PlatformName).FontSize(8f).Bold().FontColor("#0369a1").Underline());
                                }
                                else
                                {
                                    cell.Text(t => t.Span(platGroup.PlatformName).FontSize(8f).Bold().FontColor("#0369a1"));
                                }
                            }

                            foreach (var col in data.ActionColumns)
                            {
                                header.Cell().Element(c => BaseHeader(c, "#f0fdf4"))
                                    .Text(t => t.Span(col.ActionLabel).FontSize(6.5f).Bold().FontColor("#15803d").WrapAnywhere());
                            }
                        });

                        int rowNum = 1;
                        string lastDept = "";
                        uint totalCols1 = (uint)(3 + data.ActionColumns.Count + 1);

                        static IContainer DataCell(IContainer container, string bg) =>
                            container.Background(bg).Border(1).BorderColor("#cbd5e1").Padding(4).AlignMiddle();
                        static IContainer ActionCell(IContainer container, string bg) =>
                            container.Background(bg).Border(1).BorderColor("#cbd5e1").Padding(2).AlignMiddle();

                        foreach (var staffRow in data.StaffRows)
                        {
                            if (staffRow.Department != lastDept)
                            {
                                lastDept = staffRow.Department;
                                table.Cell().ColumnSpan(totalCols1)
                                    .Background("#e0e7ff").BorderBottom(1).BorderColor("#6366f1")
                                    .Padding(4).AlignMiddle()
                                    .Text(t =>
                                    {
                                        t.Span("▸  ").FontSize(7.5f).Bold().FontColor("#4338ca");
                                        t.Span(staffRow.Department.ToUpperInvariant()).FontSize(7.5f).Bold().FontColor("#3730a3");
                                    });
                            }

                            var bgColor = rowNum % 2 == 0 ? "#f8fafc" : "#ffffff";

                            table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(rowNum.ToString()).FontSize(7).FontColor("#64748b");
                            table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.StaffName).FontSize(7).Bold().FontColor("#1e293b"));
                            table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.Department).FontSize(7).FontColor("#475569"));

                            for (int i = 0; i < staffRow.EngagementValues.Count; i++)
                            {
                                var value = staffRow.EngagementValues[i];
                                var cell = table.Cell().Element(c => ActionCell(c, bgColor)).AlignCenter();
                                if (value)
                                {
                                    cell.AlignCenter().AlignMiddle()
                                        .Width(9).Height(9)
                                        .Background("#10b981")
                                        .Border(1).BorderColor("#059669")
                                        .Padding(1.5f)
                                        .Svg("""<svg viewBox="0 0 24 24" fill="none" stroke="#ffffff" stroke-width="4.5" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"/></svg>""");
                                }
                                else
                                {
                                    cell.Text("");
                                }
                            }

                            table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.Reason ?? "").FontSize(6).FontColor("#475569"));
                            rowNum++;
                        }
                    });
                });

                page.Footer().Column(f =>
                {
                    f.Item().AlignCenter().Text("@syaakiirr").FontSize(7).FontColor("#94a3b8");
                    f.Item().AlignCenter().Text(t =>
                    {
                        t.Span("Generated ").FontSize(8).FontColor("#9ca3af");
                        t.Span($"{DateTime.UtcNow:dd MMMM yyyy HH:mm:ss} UTC").FontSize(8).FontColor("#9ca3af");
                        t.Span("  •  Page ").FontSize(8).FontColor("#9ca3af");
                        t.CurrentPageNumber().FontSize(8).FontColor("#9ca3af");
                        t.Span(" of ").FontSize(8).FontColor("#9ca3af");
                        t.TotalPages().FontSize(8).FontColor("#9ca3af");
                    });
                });
            });
        });

        return document.GeneratePdf();
    }

    internal static byte[] GenerateMultiPdfDocument(List<MonitoringSession> sessions, List<Engagement> engagements)
    {
        int totalLikes = 0, totalComments = 0, totalShares = 0;
        foreach (var eng in engagements)
        {
            if (eng.IsLiked) totalLikes++;
            if (eng.IsCommented) totalComments++;
            if (eng.IsShared) totalShares++;
        }

        var accentColors = new[] { "#1e40af", "#059669", "#d97706", "#7c3aed", "#dc2626" };

        var sessionReports = sessions.Select((session, sIdx) => new
        {
            Session = session,
            Index = sIdx,
            Accent = accentColors[sIdx % accentColors.Length],
            ReportData = SessionReportBuilder.BuildReportData(session, engagements.Where(e => e.SessionID == session.SessionID).ToList())
        }).ToList();

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A3.Landscape());
                page.Margin(16);

                page.Header().Column(h =>
                {
                    h.Item().Background("#1e40af").Padding(8).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("COMBINED MONITORING REPORT").FontSize(15).Bold().FontColor("#ffffff");
                            c.Item().Text($"{sessions.Count} session(s)  •  System crafted by @syaakiirr").FontSize(8).FontColor("#bfdbfe");
                        });
                        row.ConstantItem(260).AlignRight().Column(c =>
                        {
                            c.Item().Text($"Total Likes: {totalLikes}  •  Comments: {totalComments}  •  Shares: {totalShares}").FontSize(8).Bold().FontColor("#bfdbfe");
                        });
                    });
                });

                page.Content().Column(mainCol =>
                {
                    foreach (var sr in sessionReports)
                    {
                        var reportData = sr.ReportData;
                        var accent = sr.Accent;

                        mainCol.Item().PaddingTop(sr.Index == 0 ? 10 : 16).Element(c =>
                            c.Background(accent).Padding(6).Row(row =>
                            {
                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().Text($"SESSION {sr.Index + 1} OF {sessions.Count}").FontSize(8).Bold().FontColor("#e0e7ff");
                                    col.Item().Text($"{sr.Session.SessionDate:dddd, dd MMMM yyyy}").FontSize(11).Bold().FontColor("#ffffff");
                                });
                                row.ConstantItem(200).AlignRight().Column(col =>
                                {
                                    col.Item().Text($"Likes: {reportData.TotalLikes}  Comments: {reportData.TotalComments}  Shares: {reportData.TotalShares}")
                                        .FontSize(8).FontColor("#e0e7ff");
                                });
                            }));

                        if (reportData.CompanyStats.Count > 0)
                        {
                            mainCol.Item().PaddingTop(6).PaddingBottom(6).Column(cc =>
                            {
                                cc.Item().Text("Company Engagement Breakdown").FontSize(9f).Bold().FontColor(accent);
                                cc.Item().PaddingTop(3).Table(ct =>
                                {
                                    ct.ColumnsDefinition(cd =>
                                    {
                                        cd.RelativeColumn(3);
                                        cd.ConstantColumn(65);
                                        cd.ConstantColumn(65);
                                        cd.ConstantColumn(65);
                                        cd.ConstantColumn(75);
                                        cd.ConstantColumn(75);
                                        cd.ConstantColumn(60);
                                    });

                                    static IContainer HeaderCell(IContainer c) =>
                                        c.DefaultTextStyle(t => t.Bold().FontSize(7f).FontColor(Colors.White)).Background("#334155").Padding(3).AlignCenter();

                                    ct.Header(h =>
                                    {
                                        h.Cell().Element(HeaderCell).AlignLeft().Text("Company");
                                        h.Cell().Element(HeaderCell).Text("Likes");
                                        h.Cell().Element(HeaderCell).Text("Comments");
                                        h.Cell().Element(HeaderCell).Text("Shares");
                                        h.Cell().Element(HeaderCell).Text("Completed");
                                        h.Cell().Element(HeaderCell).Text("Expected");
                                        h.Cell().Element(HeaderCell).Text("Rate (%)");
                                    });

                                    for (int ci = 0; ci < reportData.CompanyStats.Count; ci++)
                                    {
                                        var cs = reportData.CompanyStats[ci];
                                        var bg = ci % 2 == 1 ? "#f8fafc" : "#ffffff";

                                        static IContainer DataCell(IContainer c, string bgCol) =>
                                            c.Background(bgCol).BorderBottom(1).BorderColor("#e2e8f0").Padding(3).AlignCenter();

                                        ct.Cell().Element(c => DataCell(c, bg)).AlignLeft().Text(cs.CompanyName).Bold().FontSize(7f);
                                        ct.Cell().Element(c => DataCell(c, bg)).Text(cs.Likes.ToString()).FontColor("#2563eb").Bold().FontSize(7f);
                                        ct.Cell().Element(c => DataCell(c, bg)).Text(cs.Comments.ToString()).FontColor("#0284c7").Bold().FontSize(7f);
                                        ct.Cell().Element(c => DataCell(c, bg)).Text(cs.Shares.ToString()).FontColor("#059669").Bold().FontSize(7f);
                                        ct.Cell().Element(c => DataCell(c, bg)).Text(cs.CompletedTicks.ToString()).FontSize(7f);
                                        ct.Cell().Element(c => DataCell(c, bg)).Text(cs.TotalExpectedTicks.ToString()).FontSize(7f);
                                        var rateColor = cs.Rate >= 80 ? Colors.Green.Darken1 : cs.Rate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;
                                        ct.Cell().Element(c => DataCell(c, bg)).Text($"{cs.Rate}%").FontColor(rateColor).Bold().FontSize(7f);
                                    }
                                });
                            });
                        }

                        mainCol.Item().PaddingBottom(4).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(18);
                                columns.ConstantColumn(115);
                                columns.ConstantColumn(65);
                                foreach (var _ in reportData.ActionColumns)
                                    columns.RelativeColumn();
                                columns.ConstantColumn(50);
                            });

                            table.Header(header =>
                            {
                                static IContainer BaseHeader(IContainer container, string bg) =>
                                    container.Background(bg).Border(1).BorderColor("#cbd5e1").Padding(4).AlignCenter().AlignMiddle();

                                header.Cell().RowSpan(3).Element(c => BaseHeader(c, "#f1f5f9")).Text("#").FontSize(7.5f).Bold().FontColor("#475569");
                                header.Cell().RowSpan(3).Element(c => BaseHeader(c, "#f1f5f9")).Text("Staff Name").FontSize(7.5f).Bold().FontColor("#475569");
                                header.Cell().RowSpan(3).Element(c => BaseHeader(c, "#f1f5f9")).Text("Dept").FontSize(7.5f).Bold().FontColor("#475569");

                                foreach (var coGroup in reportData.CompanyGroups)
                                    header.Cell().ColumnSpan((uint)coGroup.Span).Element(c => BaseHeader(c, "#dbeafe"))
                                        .Text(t => t.Span(coGroup.Name).FontSize(9f).Bold().FontColor("#1e40af"));

                                header.Cell().RowSpan(3).Element(c => BaseHeader(c, "#fef3c7")).Text("Reason").FontSize(7.5f).Bold().FontColor("#92400e");

                                foreach (var platGroup in reportData.PlatformGroups)
                                {
                                    var cell = header.Cell().ColumnSpan((uint)platGroup.Span).Element(c => BaseHeader(c, "#e0f2fe"));
                                    if (!string.IsNullOrEmpty(platGroup.PostLink))
                                        cell.Hyperlink(platGroup.PostLink).Text(t => t.Span(platGroup.PlatformName).FontSize(8f).Bold().FontColor("#0369a1").Underline());
                                    else
                                        cell.Text(t => t.Span(platGroup.PlatformName).FontSize(8f).Bold().FontColor("#0369a1"));
                                }

                                foreach (var ac in reportData.ActionColumns)
                                    header.Cell().Element(c => BaseHeader(c, "#f0fdf4"))
                                        .Text(t => t.Span(ac.ActionLabel).FontSize(6.5f).Bold().FontColor("#15803d"));
                            });

                            int rowNum = 1;
                            string lastDeptM = "";
                            uint totalColsM = (uint)(3 + reportData.ActionColumns.Count + 1);

                            static IContainer DataCell(IContainer container, string bg) =>
                                container.Background(bg).Border(1).BorderColor("#cbd5e1").Padding(4).AlignMiddle();
                            static IContainer ActionCell(IContainer container, string bg) =>
                                container.Background(bg).Border(1).BorderColor("#cbd5e1").Padding(2).AlignMiddle();

                            foreach (var staffRow in reportData.StaffRows)
                            {
                                if (staffRow.Department != lastDeptM)
                                {
                                    lastDeptM = staffRow.Department;
                                    table.Cell().ColumnSpan(totalColsM)
                                        .Background("#e0e7ff").BorderBottom(1).BorderColor("#6366f1")
                                        .Padding(4).AlignMiddle()
                                        .Text(t =>
                                        {
                                            t.Span("▸  ").FontSize(7.5f).Bold().FontColor("#4338ca");
                                            t.Span(staffRow.Department.ToUpperInvariant()).FontSize(7.5f).Bold().FontColor("#3730a3");
                                        });
                                }

                                var bgColor = rowNum % 2 == 0 ? "#f8fafc" : "#ffffff";

                                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(rowNum.ToString()).FontSize(7).FontColor("#64748b");
                                table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.StaffName).FontSize(7).Bold().FontColor("#1e293b"));
                                table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.Department).FontSize(7).FontColor("#475569"));

                                for (int i = 0; i < staffRow.EngagementValues.Count; i++)
                                {
                                    var value = staffRow.EngagementValues[i];
                                    var cell = table.Cell().Element(c => ActionCell(c, bgColor)).AlignCenter();
                                    if (value)
                                    {
                                        cell.AlignCenter().AlignMiddle()
                                            .Width(9).Height(9)
                                            .Background("#10b981")
                                            .Border(1).BorderColor("#059669")
                                            .Padding(1.5f)
                                            .Svg("""<svg viewBox="0 0 24 24" fill="none" stroke="#ffffff" stroke-width="4.5" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"/></svg>""");
                                    }
                                    else
                                    {
                                        cell.Text("");
                                    }
                                }

                                table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.Reason ?? "").FontSize(6).FontColor("#475569"));
                                rowNum++;
                            }
                        });
                    }
                });

                page.Footer().Column(f =>
                {
                    f.Item().AlignCenter().Text("@syaakiirr").FontSize(7).FontColor("#94a3b8");
                    f.Item().AlignCenter().Text(t =>
                    {
                        t.Span("Generated ").FontSize(8).FontColor("#9ca3af");
                        t.Span($"{DateTime.UtcNow:dd MMMM yyyy HH:mm:ss} UTC").FontSize(8).FontColor("#9ca3af");
                        t.Span("  •  Page ").FontSize(8).FontColor("#9ca3af");
                        t.CurrentPageNumber().FontSize(8).FontColor("#9ca3af");
                        t.Span(" of ").FontSize(8).FontColor("#9ca3af");
                        t.TotalPages().FontSize(8).FontColor("#9ca3af");
                    });
                });
            });
        }).GeneratePdf();
    }

    internal static async Task<byte[]> GenerateCustomReportPdf(AppDbContext db,List<MonitoringSession> sessions, List<Engagement> engagements, CustomReportRequest req, string? deptName = null)
    {
        var accentColors = new[] { "#1e40af", "#059669", "#d97706", "#7c3aed", "#dc2626" };
        var dateLabel = "";
        if (req.DateFrom.HasValue || req.DateTo.HasValue)
            dateLabel = $"Period: {req.DateFrom:dd MMM yyyy} - {req.DateTo:dd MMM yyyy}";

        List<StaffRankingHelper.StaffRankingDto>? top10 = null;
        List<StaffRankingHelper.StaffRankingDto>? bottom10 = null;
        List<StaffRankingHelper.StaffRankingDto>? allStaff = null;
        if (req.IncludeStaffRanking || req.IncludePerformanceStaff)
        {
            var allRanked = await StaffRankingHelper.GetRanking(db, "top", null,
                req.DateFrom, req.DateTo, deptName);
            top10 = allRanked.Take(10).ToList();
            bottom10 = allRanked.OrderBy(r => r.CompletionRate).ThenBy(r => r.Completed).Take(10).ToList();
            if (req.IncludePerformanceStaff)
                allStaff = allRanked;
        }

        return Document.Create(container =>
        {
            for (int sIdx = 0; sIdx < sessions.Count; sIdx++)
            {
                var session = sessions[sIdx];
                var accent = accentColors[sIdx % accentColors.Length];
                var sessionEngagements = engagements.Where(e => e.SessionID == session.SessionID).ToList();
                var reportData = SessionReportBuilder.BuildReportData(session, sessionEngagements);

                container.Page(page =>
                {
                    page.Size(PageSizes.A3.Landscape());
                    page.Margin(16);

                    page.Header().Column(h =>
                    {
                        h.Item().Background(accent).Padding(8).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text($"MONITORING SESSION {sIdx + 1} OF {sessions.Count}").FontSize(10).Bold().FontColor("#e0e7ff");
                                c.Item().Text("CUSTOM MODULAR MONITORING REPORT").FontSize(15).Bold().FontColor("#ffffff");
                            });
                            row.ConstantItem(320).AlignRight().Column(c =>
                            {
                                c.Item().Text("MONITORING SESSION DATE").FontSize(8).Bold().FontColor("#e0e7ff");
                                c.Item().Text($"{session.SessionDate:dddd, dd MMMM yyyy}").FontSize(13).Bold().FontColor("#ffffff");
                            });
                        });
                        h.Item().PaddingTop(2).Row(row =>
                        {
                            row.RelativeItem().Text(string.IsNullOrEmpty(dateLabel) ? "System crafted by @syaakiirr" : $"Date Range: {dateLabel}  •  System crafted by @syaakiirr").FontSize(7.5f).FontColor("#9ca3af");
                        });
                    });

                    page.Content().Column(col =>
                    {
                        if (req.IncludeSummaryCards)
                        {
                            col.Item().PaddingBottom(12).Row(row =>
                            {
                                row.RelativeItem().Element(c => Card(c, "Total Likes", reportData.TotalLikes.ToString(), "#3b82f6"));
                                row.ConstantItem(12);
                                row.RelativeItem().Element(c => Card(c, "Total Comments", reportData.TotalComments.ToString(), "#0ea5e9"));
                                row.ConstantItem(12);
                                row.RelativeItem().Element(c => Card(c, "Total Shares", reportData.TotalShares.ToString(), "#10b981"));
                            });

                            if (reportData.CompanyStats.Count > 0)
                            {
                                col.Item().PaddingBottom(12).Column(cc =>
                                {
                                    cc.Item().Text("Company Engagement Breakdown").FontSize(9.5f).Bold().FontColor("#1e40af");
                                    cc.Item().PaddingTop(3).Table(ct =>
                                    {
                                        ct.ColumnsDefinition(cd =>
                                        {
                                            cd.RelativeColumn(3);
                                            cd.ConstantColumn(75);
                                            cd.ConstantColumn(75);
                                            cd.ConstantColumn(75);
                                            cd.ConstantColumn(85);
                                            cd.ConstantColumn(85);
                                            cd.ConstantColumn(70);
                                        });

                                        static IContainer HeaderCell(IContainer c) =>
                                            c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#1e40af").Padding(3).AlignCenter();

                                        ct.Header(h =>
                                        {
                                            h.Cell().Element(HeaderCell).AlignLeft().Text("Company");
                                            h.Cell().Element(HeaderCell).Text("Likes 👍");
                                            h.Cell().Element(HeaderCell).Text("Comments 💬");
                                            h.Cell().Element(HeaderCell).Text("Shares 🔁");
                                            h.Cell().Element(HeaderCell).Text("Completed");
                                            h.Cell().Element(HeaderCell).Text("Expected");
                                            h.Cell().Element(HeaderCell).Text("Rate (%)");
                                        });

                                        for (int ci = 0; ci < reportData.CompanyStats.Count; ci++)
                                        {
                                            var cs = reportData.CompanyStats[ci];
                                            var bg = ci % 2 == 1 ? "#f8fafc" : "#ffffff";

                                            static IContainer DataCell(IContainer c, string bgCol) =>
                                                c.Background(bgCol).BorderBottom(1).BorderColor("#cbd5e1").Padding(3).AlignCenter();

                                            ct.Cell().Element(c => DataCell(c, bg)).AlignLeft().Text(cs.CompanyName).Bold().FontSize(7.5f);
                                            ct.Cell().Element(c => DataCell(c, bg)).Text(cs.Likes.ToString()).FontColor("#2563eb").Bold().FontSize(7.5f);
                                            ct.Cell().Element(c => DataCell(c, bg)).Text(cs.Comments.ToString()).FontColor("#0284c7").Bold().FontSize(7.5f);
                                            ct.Cell().Element(c => DataCell(c, bg)).Text(cs.Shares.ToString()).FontColor("#059669").Bold().FontSize(7.5f);
                                            ct.Cell().Element(c => DataCell(c, bg)).Text(cs.CompletedTicks.ToString()).FontSize(7.5f);
                                            ct.Cell().Element(c => DataCell(c, bg)).Text(cs.TotalExpectedTicks.ToString()).FontSize(7.5f);
                                            var rateColor = cs.Rate >= 80 ? Colors.Green.Darken1 : cs.Rate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;
                                            ct.Cell().Element(c => DataCell(c, bg)).Text($"{cs.Rate}%").FontColor(rateColor).Bold().FontSize(7.5f);
                                        }
                                    });
                                });
                            }
                        }

                        if (req.IncludeMonitoringTable && reportData.StaffRows.Count > 0)
                        {
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(18);
                                    columns.ConstantColumn(115);
                                    columns.ConstantColumn(req.IncludeStaffPosition ? 55 : 65);

                                    foreach (var _ in reportData.ActionColumns)
                                        columns.RelativeColumn();

                                    if (req.IncludeReasonColumn)
                                        columns.ConstantColumn(50);
                                });

                                table.Header(header =>
                                {
                                    static IContainer BaseHeader(IContainer container, string bg) =>
                                        container.Background(bg).Border(1).BorderColor("#cbd5e1").Padding(4).AlignCenter().AlignMiddle();

                                    uint headerRowSpan = (uint)(req.IncludeReasonColumn ? 3 : 2);

                                    header.Cell().RowSpan(headerRowSpan).Element(c => BaseHeader(c, "#f1f5f9")).Text("#").FontSize(7.5f).Bold().FontColor("#475569");
                                    header.Cell().RowSpan(headerRowSpan).Element(c => BaseHeader(c, "#f1f5f9")).Text("Staff Name").FontSize(7.5f).Bold().FontColor("#475569");
                                    header.Cell().RowSpan(headerRowSpan).Element(c => BaseHeader(c, "#f1f5f9")).Text(req.IncludeStaffPosition ? "Position" : "Dept").FontSize(7.5f).Bold().FontColor("#475569");

                                    foreach (var coGroup in reportData.CompanyGroups)
                                    {
                                        header.Cell().ColumnSpan((uint)coGroup.Span).Element(c => BaseHeader(c, "#dbeafe"))
                                            .Text(t => t.Span(coGroup.Name).FontSize(9f).Bold().FontColor("#1e40af"));
                                    }

                                    if (req.IncludeReasonColumn)
                                        header.Cell().RowSpan(headerRowSpan).Element(c => BaseHeader(c, "#fef3c7")).Text("Reason").FontSize(7.5f).Bold().FontColor("#92400e");

                                    foreach (var platGroup in reportData.PlatformGroups)
                                    {
                                        var cell = header.Cell().ColumnSpan((uint)platGroup.Span).Element(c => BaseHeader(c, "#e0f2fe"));
                                        if (!string.IsNullOrEmpty(platGroup.PostLink))
                                            cell.Hyperlink(platGroup.PostLink).Text(t => t.Span(platGroup.PlatformName).FontSize(8f).Bold().FontColor("#0369a1").Underline());
                                        else
                                            cell.Text(t => t.Span(platGroup.PlatformName).FontSize(8f).Bold().FontColor("#0369a1"));
                                    }

                                    foreach (var ac in reportData.ActionColumns)
                                    {
                                        header.Cell().Element(c => BaseHeader(c, "#f0fdf4"))
                                            .Text(t => t.Span(ac.ActionLabel).FontSize(6.5f).Bold().FontColor("#15803d"));
                                    }
                                });

                                int rowNum = 1;
                                string lastDeptC = "";
                                uint totalColsC = (uint)(3 + reportData.ActionColumns.Count + (req.IncludeReasonColumn ? 1 : 0));

                                static IContainer DataCell(IContainer container, string bg) =>
                                    container.Background(bg).Border(1).BorderColor("#cbd5e1").Padding(4).AlignMiddle();
                                static IContainer ActionCell(IContainer container, string bg) =>
                                    container.Background(bg).Border(1).BorderColor("#cbd5e1").Padding(2).AlignMiddle();

                                foreach (var staffRow in reportData.StaffRows)
                                {
                                    if (staffRow.Department != lastDeptC)
                                    {
                                        lastDeptC = staffRow.Department;
                                        table.Cell().ColumnSpan(totalColsC)
                                            .Background("#e0e7ff").BorderBottom(1).BorderColor("#6366f1")
                                            .Padding(4).AlignMiddle()
                                            .Text(t =>
                                            {
                                                t.Span("▸  ").FontSize(7.5f).Bold().FontColor("#4338ca");
                                                t.Span(staffRow.Department.ToUpperInvariant()).FontSize(7.5f).Bold().FontColor("#3730a3");
                                            });
                                    }

                                    var bgColor = rowNum % 2 == 0 ? "#f8fafc" : "#ffffff";

                                    table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(rowNum.ToString()).FontSize(7).FontColor("#64748b");
                                    table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.StaffName).FontSize(7).Bold().FontColor("#1e293b"));
                                    table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.Department).FontSize(7).FontColor("#475569"));

                                    for (int i = 0; i < staffRow.EngagementValues.Count; i++)
                                    {
                                        var value = staffRow.EngagementValues[i];
                                        var cell = table.Cell().Element(c => ActionCell(c, bgColor)).AlignCenter();
                                        if (value)
                                        {
                                            cell.AlignCenter().AlignMiddle()
                                                .Width(9).Height(9)
                                                .Background("#10b981")
                                                .Border(1).BorderColor("#059669")
                                                .Padding(1.5f)
                                                .Svg("""<svg viewBox="0 0 24 24" fill="none" stroke="#ffffff" stroke-width="4.5" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"/></svg>""");
                                        }
                                        else
                                        {
                                            cell.Text("");
                                        }
                                    }

                                    if (req.IncludeReasonColumn)
                                        table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.Reason ?? "").FontSize(6).FontColor("#475569"));

                                    rowNum++;
                                }
                            });
                        }
                    });

                    page.Footer().Column(f =>
                    {
                        f.Item().AlignCenter().Text("@syaakiirr").FontSize(7).FontColor("#94a3b8");
                        f.Item().AlignCenter().Text(t =>
                        {
                            t.Span("Generated ").FontSize(8).FontColor("#9ca3af");
                            t.Span($"{DateTime.UtcNow:dd MMMM yyyy HH:mm:ss} UTC").FontSize(8).FontColor("#9ca3af");
                            t.Span("  •  Page ").FontSize(8).FontColor("#9ca3af");
                            t.CurrentPageNumber().FontSize(8).FontColor("#9ca3af");
                            t.Span(" of ").FontSize(8).FontColor("#9ca3af");
                            t.TotalPages().FontSize(8).FontColor("#9ca3af");
                        });
                    });
                });
            }

            if (req.IncludeStaffRanking && top10 != null && bottom10 != null)
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A3.Landscape());
                    page.Margin(16);

                    page.Header().Column(h =>
                    {
                        h.Item().Background("#1e40af").Padding(6).Row(row =>
                        {
                            row.RelativeItem().Text("STAFF RANKING").FontSize(11).Bold().FontColor("#ffffff");
                            if (!string.IsNullOrEmpty(dateLabel))
                                row.RelativeItem().AlignRight().Text(dateLabel).FontSize(11).Bold().FontColor("#ffffff");
                        });
                        h.Item().PaddingTop(4).Text("Top 10 Performers & Underperformers").FontSize(16).Bold().FontColor("#1e40af");
                    });

                    page.Content().Column(col =>
                    {
                        col.Item().PaddingBottom(16).Text("Top 10 Performers").FontSize(13).Bold().FontColor("#059669");
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(25); c.RelativeColumn(3); c.RelativeColumn(2); c.ConstantColumn(50);
                            });
                            table.Header(h =>
                            {
                                h.Cell().Background("#059669").Padding(4).Text("#").FontSize(8).Bold().FontColor("#ffffff");
                                h.Cell().Background("#059669").Padding(4).Text("Name").FontSize(8).Bold().FontColor("#ffffff");
                                h.Cell().Background("#059669").Padding(4).Text("Dept").FontSize(8).Bold().FontColor("#ffffff");
                                h.Cell().Background("#059669").Padding(4).AlignRight().Text("Rate").FontSize(8).Bold().FontColor("#ffffff");
                            });
                            foreach (var (s, i) in top10.Select((s, i) => (s, i)))
                            {
                                var bg = i % 2 == 0 ? "#f0fdf4" : "#ffffff";
                                table.Cell().Background(bg).Padding(3).Text((i + 1).ToString()).FontSize(7);
                                table.Cell().Background(bg).Padding(3).Text(s.FullName).FontSize(7).Bold();
                                table.Cell().Background(bg).Padding(3).Text(s.Department ?? "-").FontSize(7);
                                table.Cell().Background(bg).Padding(3).AlignRight().Text($"{s.CompletionRate}%").FontSize(7).Bold().FontColor("#059669");
                            }
                        });

                        col.Item().PaddingTop(16).PaddingBottom(16).Text("Bottom 10 Underperformers").FontSize(13).Bold().FontColor("#dc2626");
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(25); c.RelativeColumn(3); c.RelativeColumn(2); c.ConstantColumn(50);
                            });
                            table.Header(h =>
                            {
                                h.Cell().Background("#dc2626").Padding(4).Text("#").FontSize(8).Bold().FontColor("#ffffff");
                                h.Cell().Background("#dc2626").Padding(4).Text("Name").FontSize(8).Bold().FontColor("#ffffff");
                                h.Cell().Background("#dc2626").Padding(4).Text("Dept").FontSize(8).Bold().FontColor("#ffffff");
                                h.Cell().Background("#dc2626").Padding(4).AlignRight().Text("Rate").FontSize(8).Bold().FontColor("#ffffff");
                            });
                            foreach (var (s, i) in bottom10.Select((s, i) => (s, i)))
                            {
                                var bg = i % 2 == 0 ? "#fef2f2" : "#ffffff";
                                table.Cell().Background(bg).Padding(3).Text((i + 1).ToString()).FontSize(7);
                                table.Cell().Background(bg).Padding(3).Text(s.FullName).FontSize(7).Bold();
                                table.Cell().Background(bg).Padding(3).Text(s.Department ?? "-").FontSize(7);
                                table.Cell().Background(bg).Padding(3).AlignRight().Text($"{s.CompletionRate}%").FontSize(7).Bold().FontColor("#dc2626");
                            }
                        });

                        if (req.IncludePerformanceStaff && allStaff != null)
                        {
                            col.Item().PaddingTop(24).Text("All Staff Performance").FontSize(13).Bold().FontColor("#1e40af");
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(c =>
                                {
                                    c.ConstantColumn(25); c.RelativeColumn(2.5f); c.RelativeColumn(1.5f); c.ConstantColumn(50); c.ConstantColumn(50);
                                });
                                table.Header(h =>
                                {
                                    h.Cell().Background("#1e40af").Padding(4).Text("#").FontSize(8).Bold().FontColor("#ffffff");
                                    h.Cell().Background("#1e40af").Padding(4).Text("Name").FontSize(8).Bold().FontColor("#ffffff");
                                    h.Cell().Background("#1e40af").Padding(4).Text("Dept").FontSize(8).Bold().FontColor("#ffffff");
                                    h.Cell().Background("#1e40af").Padding(4).AlignRight().Text("Done").FontSize(8).Bold().FontColor("#ffffff");
                                    h.Cell().Background("#1e40af").Padding(4).AlignRight().Text("Rate").FontSize(8).Bold().FontColor("#ffffff");
                                });
                                foreach (var (s, i) in allStaff.Select((s, i) => (s, i)))
                                {
                                    var bg = i % 2 == 0 ? "#f8fafc" : "#ffffff";
                                    var rateColor = s.CompletionRate >= 80 ? "#059669" : s.CompletionRate >= 50 ? "#d97706" : "#dc2626";
                                    table.Cell().Background(bg).Padding(3).Text((i + 1).ToString()).FontSize(7);
                                    table.Cell().Background(bg).Padding(3).Text(s.FullName).FontSize(7).Bold();
                                    table.Cell().Background(bg).Padding(3).Text(s.Department ?? "-").FontSize(7);
                                    table.Cell().Background(bg).Padding(3).AlignRight().Text(s.Completed.ToString()).FontSize(7);
                                    table.Cell().Background(bg).Padding(3).AlignRight().Text($"{s.CompletionRate}%").FontSize(7).Bold().FontColor(rateColor);
                                }
                            });
                        }
                    });

                    page.Footer().Column(f =>
                    {
                        f.Item().AlignCenter().Text(t =>
                        {
                            t.Span("Generated ").FontSize(8).FontColor("#9ca3af");
                            t.Span($"{DateTime.UtcNow:dd MMMM yyyy HH:mm:ss} UTC").FontSize(8).FontColor("#9ca3af");
                            t.Span("  •  Page ").FontSize(8).FontColor("#9ca3af");
                            t.CurrentPageNumber().FontSize(8).FontColor("#9ca3af");
                            t.Span(" of ").FontSize(8).FontColor("#9ca3af");
                            t.TotalPages().FontSize(8).FontColor("#9ca3af");
                        });
                    });
                });
            }
        }).GeneratePdf();
    }

    internal static void Card(IContainer container, string label, string value, string color)
    {
        container
            .Background("#f8fafc")
            .Border(1)
            .BorderColor("#cbd5e1")
            .Row(row =>
            {
                row.ConstantItem(4).Background(color);
                row.RelativeItem().Padding(6).Column(c =>
                {
                    c.Item().Text(label).FontSize(8).FontColor("#64748b").Bold();
                    c.Item().Text(value).FontSize(12).Bold().FontColor(color);
                });
            });
    }
}
