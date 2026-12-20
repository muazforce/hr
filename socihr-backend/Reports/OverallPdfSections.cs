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

internal static class OverallPdfSections
{
    internal static void RenderDepartmentSummaryComparisonTable(
        IContainer container,
        List<DepartmentStatDto> items,
        int totalStaff,
        int totalCompleted,
        int totalMissed,
        int totalExpected,
        double overallRate,
        int totalLikes,
        int totalComments,
        int totalShares)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.ConstantColumn(24);
                cd.RelativeColumn(3);
                cd.ConstantColumn(55);
                cd.ConstantColumn(50);
                cd.ConstantColumn(55);
                cd.ConstantColumn(50);
                cd.ConstantColumn(60);
                cd.ConstantColumn(50);
                cd.ConstantColumn(55);
                cd.ConstantColumn(55);
            });

            static IContainer HeaderCell(IContainer c) =>
                c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#0f172a").Padding(3).AlignCenter();

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("#");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Department / Unit");
                h.Cell().Element(HeaderCell).Text("Staff");
                h.Cell().Element(HeaderCell).Text("Likes 👍");
                h.Cell().Element(HeaderCell).Text("Comments 💬");
                h.Cell().Element(HeaderCell).Text("Shares 🔁");
                h.Cell().Element(HeaderCell).Text("Completed");
                h.Cell().Element(HeaderCell).Text("Missed");
                h.Cell().Element(HeaderCell).Text("Expected");
                h.Cell().Element(HeaderCell).Text("Rate (%)");
            });

            for (int i = 0; i < items.Count; i++)
            {
                var d = items[i];
                var bgColor = i % 2 == 1 ? "#f8fafc" : "#ffffff";

                static IContainer DataCell(IContainer c, string color) =>
                    c.Background(color).BorderBottom(1).BorderColor("#e2e8f0").Padding(3);

                var rateColor = d.Rate >= 80 ? Colors.Green.Darken1 : d.Rate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text((i + 1).ToString()).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).Text(d.Department).Bold().FontSize(7.5f).FontColor("#0f172a");
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.StaffCount.ToString()).Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.Likes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.Comments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.Shares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.Completed.ToString()).FontColor(Colors.Green.Medium).Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.Missed.ToString()).FontColor(Colors.Red.Medium).Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.Total.ToString()).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text($"{d.Rate}%").FontColor(rateColor).Bold().FontSize(7.5f);
            }

            static IContainer TotalCell(IContainer c) =>
                c.Background("#f1f5f9").BorderTop(1.5f).BorderColor("#94a3b8").BorderBottom(1.5f).BorderColor("#94a3b8").Padding(3);

            table.Cell().Element(TotalCell).AlignCenter().Text("").FontSize(7.5f);
            table.Cell().Element(TotalCell).Text("OVERALL TOTAL").Bold().FontSize(7.5f).FontColor("#0f172a");
            table.Cell().Element(TotalCell).AlignCenter().Text(totalStaff.ToString()).Bold().FontSize(7.5f).FontColor("#0f172a");
            table.Cell().Element(TotalCell).AlignCenter().Text(totalLikes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalComments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalShares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalCompleted.ToString()).Bold().FontColor(Colors.Green.Darken2).FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalMissed.ToString()).Bold().FontColor(Colors.Red.Darken2).FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalExpected.ToString()).Bold().FontColor("#0f172a").FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text($"{overallRate}%").Bold().FontColor(overallRate >= 80 ? Colors.Green.Darken1 : overallRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1).FontSize(7.5f);
        });
    }

    internal static void RenderDepartmentTop5Table(IContainer container, List<StaffPerformanceDto> top5)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.ConstantColumn(25);
                cd.RelativeColumn(3);
                cd.RelativeColumn(2);
                cd.ConstantColumn(50);
                cd.ConstantColumn(55);
                cd.ConstantColumn(50);
                cd.ConstantColumn(60);
                cd.ConstantColumn(60);
                cd.ConstantColumn(55);
            });

            static IContainer HeaderCell(IContainer c) => 
                c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#059669").Padding(3).AlignCenter();

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("#");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Staff Name");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Position");
                h.Cell().Element(HeaderCell).Text("Likes");
                h.Cell().Element(HeaderCell).Text("Comments");
                h.Cell().Element(HeaderCell).Text("Shares");
                h.Cell().Element(HeaderCell).Text("Completed");
                h.Cell().Element(HeaderCell).Text("Expected");
                h.Cell().Element(HeaderCell).Text("Rate (%)");
            });

            for (int i = 0; i < top5.Count; i++)
            {
                var s = top5[i];
                var bgColor = i % 2 == 1 ? "#f8fafc" : "#ffffff";
                var rateColor = s.CompletionRate >= 80 ? Colors.Green.Darken1 : s.CompletionRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                static IContainer DataCell(IContainer c, string color) =>
                    c.Background(color).BorderBottom(1).BorderColor("#e2e8f0").Padding(3);

                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text((i + 1).ToString()).Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).Text(s.FullName).Bold().FontSize(7.5f).FontColor("#0f172a");
                table.Cell().Element(c => DataCell(c, bgColor)).Text(s.Position).FontSize(7.5f).FontColor("#475569");
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Likes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Comments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Shares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Completed.ToString()).Bold().FontColor(Colors.Green.Medium).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Total.ToString()).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text($"{s.CompletionRate}%").FontColor(rateColor).Bold().FontSize(7.5f);
            }
        });
    }

    internal static void RenderDepartmentAllStaffTable(IContainer container, List<StaffPerformanceDto> allStaff)
    {
        var sorted = allStaff
            .OrderByDescending(s => s.CompletionRate)
            .ThenByDescending(s => s.Completed)
            .ThenBy(s => s.FullName)
            .ToList();

        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.ConstantColumn(25);
                cd.RelativeColumn(3);
                cd.RelativeColumn(2);
                cd.ConstantColumn(45);
                cd.ConstantColumn(45);
                cd.ConstantColumn(50);
                cd.ConstantColumn(45);
                cd.ConstantColumn(55);
                cd.ConstantColumn(45);
                cd.ConstantColumn(55);
                cd.ConstantColumn(50);
            });

            static IContainer HeaderCell(IContainer c) =>
                c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#0f172a").Padding(3).AlignCenter();

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("#");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Staff Name");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Position");
                h.Cell().Element(HeaderCell).Text("Status");
                h.Cell().Element(HeaderCell).Text("Likes");
                h.Cell().Element(HeaderCell).Text("Comments");
                h.Cell().Element(HeaderCell).Text("Shares");
                h.Cell().Element(HeaderCell).Text("Completed");
                h.Cell().Element(HeaderCell).Text("Missed");
                h.Cell().Element(HeaderCell).Text("Expected");
                h.Cell().Element(HeaderCell).Text("Rate (%)");
            });

            for (int i = 0; i < sorted.Count; i++)
            {
                var s = sorted[i];
                var bgColor = i % 2 == 1 ? "#f8fafc" : "#ffffff";
                var rateColor = s.CompletionRate >= 80 ? Colors.Green.Darken1 : s.CompletionRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                static IContainer DataCell(IContainer c, string color) =>
                    c.Background(color).BorderBottom(1).BorderColor("#e2e8f0").Padding(3);

                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text((i + 1).ToString()).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).Text(s.FullName).Bold().FontSize(7.5f).FontColor("#0f172a");
                table.Cell().Element(c => DataCell(c, bgColor)).Text(s.Position).FontSize(7.5f).FontColor("#475569");
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Status).FontSize(7f).FontColor("#64748b");
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Likes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Comments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Shares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Completed.ToString()).Bold().FontColor(Colors.Green.Medium).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Missed.ToString()).Bold().FontColor(Colors.Red.Medium).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Total.ToString()).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text($"{s.CompletionRate}%").FontColor(rateColor).Bold().FontSize(7.5f);
            }
        });
    }

    internal static void RenderOverallTopStaffTable(IContainer container, List<StaffPerformanceDto> items)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.ConstantColumn(25);
                cd.RelativeColumn(3);
                cd.RelativeColumn(2);
                cd.RelativeColumn(2);
                cd.ConstantColumn(45);
                cd.ConstantColumn(50);
                cd.ConstantColumn(45);
                cd.ConstantColumn(55);
                cd.ConstantColumn(55);
                cd.ConstantColumn(50);
            });

            static IContainer HeaderCell(IContainer c) => 
                c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#065f46").Padding(3).AlignCenter();

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("#");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Staff Name");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Department");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Position");
                h.Cell().Element(HeaderCell).Text("Likes");
                h.Cell().Element(HeaderCell).Text("Comments");
                h.Cell().Element(HeaderCell).Text("Shares");
                h.Cell().Element(HeaderCell).Text("Completed");
                h.Cell().Element(HeaderCell).Text("Expected");
                h.Cell().Element(HeaderCell).Text("Rate (%)");
            });

            for (int i = 0; i < items.Count; i++)
            {
                var s = items[i];
                var bgColor = i % 2 == 1 ? "#f8fafc" : "#ffffff";
                var rateColor = s.CompletionRate >= 80 ? Colors.Green.Darken1 : s.CompletionRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                static IContainer DataCell(IContainer c, string color) =>
                    c.Background(color).BorderBottom(1).BorderColor("#e2e8f0").Padding(3);

                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text((i + 1).ToString()).Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).Text(s.FullName).Bold().FontSize(7.5f).FontColor("#0f172a");
                table.Cell().Element(c => DataCell(c, bgColor)).Text(s.Department).FontSize(7.5f).FontColor("#1e293b");
                table.Cell().Element(c => DataCell(c, bgColor)).Text(s.Position).FontSize(7.5f).FontColor("#475569");
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Likes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Comments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Shares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Completed.ToString()).Bold().FontColor(Colors.Green.Medium).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Total.ToString()).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text($"{s.CompletionRate}%").FontColor(rateColor).Bold().FontSize(7.5f);
            }
        });
    }

    internal static void RenderOverallBottomStaffTable(IContainer container, List<StaffPerformanceDto> items)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.ConstantColumn(25);
                cd.RelativeColumn(3);
                cd.RelativeColumn(2);
                cd.RelativeColumn(2);
                cd.ConstantColumn(45);
                cd.ConstantColumn(50);
                cd.ConstantColumn(45);
                cd.ConstantColumn(55);
                cd.ConstantColumn(55);
                cd.ConstantColumn(50);
            });

            static IContainer HeaderCell(IContainer c) => 
                c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#991b1b").Padding(3).AlignCenter();

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("#");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Staff Name");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Department");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Position");
                h.Cell().Element(HeaderCell).Text("Likes");
                h.Cell().Element(HeaderCell).Text("Comments");
                h.Cell().Element(HeaderCell).Text("Shares");
                h.Cell().Element(HeaderCell).Text("Completed");
                h.Cell().Element(HeaderCell).Text("Expected");
                h.Cell().Element(HeaderCell).Text("Rate (%)");
            });

            for (int i = 0; i < items.Count; i++)
            {
                var s = items[i];
                var bgColor = i % 2 == 1 ? "#f8fafc" : "#ffffff";
                var rateColor = s.CompletionRate >= 80 ? Colors.Green.Darken1 : s.CompletionRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                static IContainer DataCell(IContainer c, string color) =>
                    c.Background(color).BorderBottom(1).BorderColor("#e2e8f0").Padding(3);

                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Rank.ToString()).Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).Text(s.FullName).Bold().FontSize(7.5f).FontColor("#0f172a");
                table.Cell().Element(c => DataCell(c, bgColor)).Text(s.Department).FontSize(7.5f).FontColor("#1e293b");
                table.Cell().Element(c => DataCell(c, bgColor)).Text(s.Position).FontSize(7.5f).FontColor("#475569");
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Likes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Comments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Shares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Completed.ToString()).Bold().FontColor(Colors.Green.Medium).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(s.Total.ToString()).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text($"{s.CompletionRate}%").FontColor(rateColor).Bold().FontSize(7.5f);
            }
        });
    }

    internal static void Card(IContainer container, string label, string value, string color, string? bgTint = null)
    {
        container
            .Background(bgTint ?? "#f8fafc")
            .Border(1)
            .BorderColor("#e2e8f0")
            .Row(row =>
            {
                row.ConstantItem(4).Background(color);
                
                row.RelativeItem().Padding(7).Column(c =>
                {
                    c.Item().Text(label.ToUpper()).FontSize(7f).FontColor("#64748b").Bold();
                    c.Item().PaddingTop(2).Text(value).FontSize(13f).Bold().FontColor(color);
                });
            });
    }

    internal static void PlatformTable(IContainer container, List<PlatformStatDto> items)
    {
        var totalCompleted = items.Sum(p => p.Completed);
        var totalMissed = items.Sum(p => p.Missed);
        var totalExpected = totalCompleted + totalMissed;
        var totalRate = totalExpected > 0 ? Math.Round((double)totalCompleted / totalExpected * 100) : 0;

        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.RelativeColumn(3);
                cd.ConstantColumn(85);
                cd.ConstantColumn(85);
                cd.ConstantColumn(85);
                cd.ConstantColumn(75);
            });

            static IContainer HeaderCell(IContainer c) =>
                c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#0f172a").Padding(3).AlignCenter();

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).AlignLeft().Text("Platform");
                h.Cell().Element(HeaderCell).Text("Completed");
                h.Cell().Element(HeaderCell).Text("Missed");
                h.Cell().Element(HeaderCell).Text("Expected");
                h.Cell().Element(HeaderCell).Text("Rate (%)");
            });

            for (int i = 0; i < items.Count; i++)
            {
                var p = items[i];
                var bgColor = i % 2 == 1 ? "#f8fafc" : "#ffffff";
                var rateColor = p.Rate >= 80 ? Colors.Green.Darken1 : p.Rate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                static IContainer DataCell(IContainer c, string color) =>
                    c.Background(color).BorderBottom(1).BorderColor("#e2e8f0").Padding(3);

                table.Cell().Element(c => DataCell(c, bgColor)).Text(p.Platform).Bold().FontSize(7.5f).FontColor("#0f172a");
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(p.Completed.ToString()).FontColor(Colors.Green.Medium).Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(p.Missed.ToString()).FontColor(Colors.Red.Medium).Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(p.Total.ToString()).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text($"{p.Rate}%").FontColor(rateColor).Bold().FontSize(7.5f);
            }

            static IContainer TotalCell(IContainer c) =>
                c.Background("#f1f5f9").BorderTop(1.5f).BorderColor("#94a3b8").BorderBottom(1.5f).BorderColor("#94a3b8").Padding(3);

            table.Cell().Element(TotalCell).Text("TOTAL").Bold().FontSize(7.5f).FontColor("#0f172a");
            table.Cell().Element(TotalCell).AlignCenter().Text(totalCompleted.ToString()).Bold().FontColor(Colors.Green.Darken2).FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalMissed.ToString()).Bold().FontColor(Colors.Red.Darken2).FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalExpected.ToString()).Bold().FontColor("#0f172a").FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text($"{totalRate}%").Bold().FontColor(totalRate >= 80 ? Colors.Green.Darken1 : totalRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1).FontSize(7.5f);
        });
    }

    internal static void CompanyTable(IContainer container, List<CompanyStatDto> items)
    {
        var totalLikes = items.Sum(c => c.Likes);
        var totalComments = items.Sum(c => c.Comments);
        var totalShares = items.Sum(c => c.Shares);
        var totalCompleted = items.Sum(c => c.Completed);
        var totalMissed = items.Sum(c => c.Missed);
        var totalExpected = totalCompleted + totalMissed;
        var totalRate = totalExpected > 0 ? Math.Round((double)totalCompleted / totalExpected * 100) : 0;

        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.RelativeColumn(3);
                cd.ConstantColumn(50);
                cd.ConstantColumn(55);
                cd.ConstantColumn(50);
                cd.ConstantColumn(60);
                cd.ConstantColumn(50);
                cd.ConstantColumn(55);
                cd.ConstantColumn(55);
            });

            static IContainer HeaderCell(IContainer c) =>
                c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#0f172a").Padding(3).AlignCenter();

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).AlignLeft().Text("Company");
                h.Cell().Element(HeaderCell).Text("Likes 👍");
                h.Cell().Element(HeaderCell).Text("Comments 💬");
                h.Cell().Element(HeaderCell).Text("Shares 🔁");
                h.Cell().Element(HeaderCell).Text("Completed");
                h.Cell().Element(HeaderCell).Text("Missed");
                h.Cell().Element(HeaderCell).Text("Expected");
                h.Cell().Element(HeaderCell).Text("Rate (%)");
            });

            for (int i = 0; i < items.Count; i++)
            {
                var co = items[i];
                var bgColor = i % 2 == 1 ? "#f8fafc" : "#ffffff";
                var rateColor = co.Rate >= 80 ? Colors.Green.Darken1 : co.Rate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                static IContainer DataCell(IContainer c, string color) =>
                    c.Background(color).BorderBottom(1).BorderColor("#e2e8f0").Padding(3);

                table.Cell().Element(c => DataCell(c, bgColor)).Text(co.Company).Bold().FontSize(7.5f).FontColor("#0f172a");
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(co.Likes.ToString()).FontColor("#2563eb").Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(co.Comments.ToString()).FontColor("#0284c7").Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(co.Shares.ToString()).FontColor("#059669").Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(co.Completed.ToString()).FontColor(Colors.Green.Medium).Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(co.Missed.ToString()).FontColor(Colors.Red.Medium).Bold().FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(co.Total.ToString()).FontSize(7.5f);
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text($"{co.Rate}%").FontColor(rateColor).Bold().FontSize(7.5f);
            }

            static IContainer TotalCell(IContainer c) =>
                c.Background("#f1f5f9").BorderTop(1.5f).BorderColor("#94a3b8").BorderBottom(1.5f).BorderColor("#94a3b8").Padding(3);

            table.Cell().Element(TotalCell).Text("TOTAL").Bold().FontSize(7.5f).FontColor("#0f172a");
            table.Cell().Element(TotalCell).AlignCenter().Text(totalLikes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalComments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalShares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalCompleted.ToString()).Bold().FontColor(Colors.Green.Darken2).FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalMissed.ToString()).Bold().FontColor(Colors.Red.Darken2).FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text(totalExpected.ToString()).Bold().FontColor("#0f172a").FontSize(7.5f);
            table.Cell().Element(TotalCell).AlignCenter().Text($"{totalRate}%").Bold().FontColor(totalRate >= 80 ? Colors.Green.Darken1 : totalRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1).FontSize(7.5f);
        });
    }

    internal static void DailyTable(IContainer container, List<DailyStatDto> items)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.RelativeColumn(2);
                cd.ConstantColumn(75);
                cd.ConstantColumn(85);
                cd.ConstantColumn(85);
                cd.ConstantColumn(85);
                cd.ConstantColumn(75);
            });

            static IContainer HeaderCell(IContainer c) =>
                c.DefaultTextStyle(t => t.Bold().FontColor(Colors.White)).Background("#1e1b4b").Padding(5);

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("Date");
                h.Cell().Element(HeaderCell).AlignCenter().Text("Sessions");
                h.Cell().Element(HeaderCell).AlignCenter().Text("Completed");
                h.Cell().Element(HeaderCell).AlignCenter().Text("Missed");
                h.Cell().Element(HeaderCell).AlignCenter().Text("Expected");
                h.Cell().Element(HeaderCell).AlignCenter().Text("Rate (%)");
            });

            for (int i = 0; i < items.Count; i++)
            {
                var d = items[i];
                var bgColor = i % 2 == 1 ? "#f8fafc" : "#ffffff";

                static IContainer DataCell(IContainer c, string color) =>
                    c.Background(color).BorderBottom(1).BorderColor("#e2e8f0").Padding(4);

                table.Cell().Element(c => DataCell(c, bgColor)).Text(d.Date.ToString("dd MMMM yyyy")).Bold();
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.SessionCount.ToString()).Bold();
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.Completed.ToString()).FontColor(Colors.Green.Medium).Bold();
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.Missed.ToString()).FontColor(Colors.Red.Medium).Bold();
                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(d.Total.ToString());

                var heatBg = RateHeatColor(d.Rate);
                var heatText = d.Rate >= 60 ? "#ffffff" : "#4338ca";
                table.Cell().Element(c => DataCell(c, heatBg)).AlignCenter().Text($"{d.Rate}%").FontColor(heatText).Bold();
            }
        });
    }

    internal static string RateHeatColor(double rate)
    {
        var t = Math.Clamp(rate / 100.0, 0, 1);
        int r1 = 0xee, g1 = 0xf2, b1 = 0xff;
        int r2 = 0x63, g2 = 0x66, b2 = 0xf1;
        int r = (int)(r1 + (r2 - r1) * t);
        int g = (int)(g1 + (g2 - g1) * t);
        int b = (int)(b1 + (b2 - b1) * t);
        return $"#{r:X2}{g:X2}{b:X2}";
    }

    internal static void RenderMonitoringTable(IContainer container, ReportData rd)
    {
        if (rd.ActionColumns.Count == 0 || rd.StaffRows.Count == 0) return;

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(16);
                columns.ConstantColumn(85);
                columns.ConstantColumn(45);
                foreach (var _ in rd.ActionColumns)
                    columns.RelativeColumn();
                columns.ConstantColumn(45);
            });

            table.Header(header =>
            {
                static IContainer HeaderBox(IContainer c, string bg) =>
                    c.Background(bg).Border(1).BorderColor("#cbd5e1").PaddingHorizontal(2).PaddingVertical(2).AlignCenter().AlignMiddle();

                header.Cell().RowSpan(3).Element(c => HeaderBox(c, "#f1f5f9")).Text("#").FontSize(7f).Bold().FontColor("#475569");
                header.Cell().RowSpan(3).Element(c => HeaderBox(c, "#f1f5f9")).Text("Staff Name").FontSize(7f).Bold().FontColor("#475569");
                header.Cell().RowSpan(3).Element(c => HeaderBox(c, "#f1f5f9")).Text("Dept").FontSize(7f).Bold().FontColor("#475569");

                foreach (var coGroup in rd.CompanyGroups)
                {
                    header.Cell().ColumnSpan((uint)coGroup.Span).Element(c => HeaderBox(c, "#dbeafe"))
                        .Text(t => t.Span(coGroup.Name).FontSize(7.5f).Bold().FontColor("#1e40af"));
                }

                header.Cell().RowSpan(3).Element(c => HeaderBox(c, "#fef3c7")).Text("Reason").FontSize(7f).Bold().FontColor("#92400e");

                foreach (var platGroup in rd.PlatformGroups)
                {
                    var cell = header.Cell().ColumnSpan((uint)platGroup.Span).Element(c => HeaderBox(c, "#e0f2fe"));
                    if (!string.IsNullOrEmpty(platGroup.PostLink))
                        cell.Hyperlink(platGroup.PostLink).Text(t => t.Span(platGroup.PlatformName).FontSize(6.5f).Bold().FontColor("#0369a1").Underline());
                    else
                        cell.Text(t => t.Span(platGroup.PlatformName).FontSize(6.5f).Bold().FontColor("#0369a1"));
                }

                foreach (var ac in rd.ActionColumns)
                {
                    header.Cell().Element(c => HeaderBox(c, "#f0fdf4"))
                        .Text(t => t.Span(ac.ActionLabel).FontSize(6.5f).Bold().FontColor("#15803d"));
                }
            });

            int rowNum = 1;
            foreach (var staffRow in rd.StaffRows)
            {
                var bgColor = rowNum % 2 == 0 ? "#f8fafc" : "#ffffff";

                static IContainer DataCell(IContainer c, string bg) =>
                    c.Background(bg).Border(1).BorderColor("#cbd5e1").PaddingHorizontal(2).PaddingVertical(2).AlignMiddle();

                table.Cell().Element(c => DataCell(c, bgColor)).AlignCenter().Text(rowNum.ToString()).FontSize(6.5f).FontColor("#64748b");
                table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.StaffName).FontSize(6.5f).Bold().FontColor("#1e293b"));
                table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.Department).FontSize(6.5f).FontColor("#475569"));

                static IContainer ActionCell(IContainer c, string bg) =>
                    c.Background(bg).Border(1).BorderColor("#cbd5e1").Padding(1).AlignMiddle();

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

                table.Cell().Element(c => DataCell(c, bgColor)).Text(t => t.Span(staffRow.Reason ?? "").FontSize(5.5f).FontColor("#475569"));
                rowNum++;
            }
        });
    }

    internal static void RenderCompanyBreakdownTable(IContainer container, List<CompanyEngagementStat> stats)
    {
        container.Table(ct =>
        {
            ct.ColumnsDefinition(cd =>
            {
                cd.RelativeColumn(3);
                cd.ConstantColumn(65);
                cd.ConstantColumn(65);
                cd.ConstantColumn(65);
                cd.ConstantColumn(75);
                cd.ConstantColumn(75);
                cd.ConstantColumn(65);
            });

            static IContainer HeaderCell(IContainer c) =>
                c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#0f172a").Padding(3).AlignCenter();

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

            int cRowIdx = 0;
            foreach (var cs in stats)
            {
                var cBg = cRowIdx++ % 2 == 1 ? "#f8fafc" : "#ffffff";
                var rate = cs.Rate;
                var rateColor = rate >= 80 ? Colors.Green.Darken1 : rate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                static IContainer CellStyle(IContainer c, string bg) =>
                    c.Background(bg).BorderBottom(1).BorderColor("#e2e8f0").Padding(3);

                ct.Cell().Element(c => CellStyle(c, cBg)).Text(cs.CompanyName).Bold().FontSize(7.5f);
                ct.Cell().Element(c => CellStyle(c, cBg)).AlignCenter().Text(cs.Likes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
                ct.Cell().Element(c => CellStyle(c, cBg)).AlignCenter().Text(cs.Comments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
                ct.Cell().Element(c => CellStyle(c, cBg)).AlignCenter().Text(cs.Shares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
                ct.Cell().Element(c => CellStyle(c, cBg)).AlignCenter().Text(cs.CompletedTicks.ToString()).Bold().FontColor(Colors.Green.Medium).FontSize(7.5f);
                ct.Cell().Element(c => CellStyle(c, cBg)).AlignCenter().Text(cs.TotalExpectedTicks.ToString()).FontSize(7.5f);
                ct.Cell().Element(c => CellStyle(c, cBg)).AlignCenter().Text($"{rate}%").Bold().FontColor(rateColor).FontSize(7.5f);
            }

            var sumLikes = stats.Sum(c => c.Likes);
            var sumComments = stats.Sum(c => c.Comments);
            var sumShares = stats.Sum(c => c.Shares);
            var sumCompleted = stats.Sum(c => c.CompletedTicks);
            var sumExpected = stats.Sum(c => c.TotalExpectedTicks);
            var overallCompRate = sumExpected > 0 ? Math.Round((double)sumCompleted / sumExpected * 100) : 0;
            var overallCompColor = overallCompRate >= 80 ? Colors.Green.Darken1 : overallCompRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

            static IContainer TotalCellStyle(IContainer c) =>
                c.Background("#f1f5f9").BorderTop(1.5f).BorderColor("#94a3b8").BorderBottom(1.5f).BorderColor("#94a3b8").Padding(3);

            ct.Cell().Element(TotalCellStyle).Text("Total").Bold().FontSize(7.5f).FontColor("#0f172a");
            ct.Cell().Element(TotalCellStyle).AlignCenter().Text(sumLikes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
            ct.Cell().Element(TotalCellStyle).AlignCenter().Text(sumComments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
            ct.Cell().Element(TotalCellStyle).AlignCenter().Text(sumShares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
            ct.Cell().Element(TotalCellStyle).AlignCenter().Text(sumCompleted.ToString()).Bold().FontColor(Colors.Green.Medium).FontSize(7.5f);
            ct.Cell().Element(TotalCellStyle).AlignCenter().Text(sumExpected.ToString()).Bold().FontSize(7.5f);
            ct.Cell().Element(TotalCellStyle).AlignCenter().Text($"{overallCompRate}%").Bold().FontColor(overallCompColor).FontSize(7.5f);
        });
    }

    internal static void RenderPlatformBreakdownTable(IContainer container, List<PlatformEngagementStat> stats)
    {
        container.Table(pt =>
        {
            pt.ColumnsDefinition(cd =>
            {
                cd.RelativeColumn(3);
                cd.ConstantColumn(65);
                cd.ConstantColumn(65);
                cd.ConstantColumn(65);
                cd.ConstantColumn(75);
                cd.ConstantColumn(75);
                cd.ConstantColumn(65);
            });

            static IContainer HeaderCell(IContainer c) =>
                c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#1e293b").Padding(3).AlignCenter();

            pt.Header(h =>
            {
                h.Cell().Element(HeaderCell).AlignLeft().Text("Platform");
                h.Cell().Element(HeaderCell).Text("Likes");
                h.Cell().Element(HeaderCell).Text("Comments");
                h.Cell().Element(HeaderCell).Text("Shares");
                h.Cell().Element(HeaderCell).Text("Completed");
                h.Cell().Element(HeaderCell).Text("Expected");
                h.Cell().Element(HeaderCell).Text("Rate (%)");
            });

            int pRowIdx = 0;
            foreach (var ps in stats)
            {
                var pBg = pRowIdx++ % 2 == 1 ? "#f8fafc" : "#ffffff";
                var rate = ps.Rate;
                var rateColor = rate >= 80 ? Colors.Green.Darken1 : rate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                static IContainer CellStyle(IContainer c, string bg) =>
                    c.Background(bg).BorderBottom(1).BorderColor("#e2e8f0").Padding(3);

                pt.Cell().Element(c => CellStyle(c, pBg)).Text(ps.PlatformName).Bold().FontSize(7.5f);
                pt.Cell().Element(c => CellStyle(c, pBg)).AlignCenter().Text(ps.Likes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
                pt.Cell().Element(c => CellStyle(c, pBg)).AlignCenter().Text(ps.Comments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
                pt.Cell().Element(c => CellStyle(c, pBg)).AlignCenter().Text(ps.Shares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
                pt.Cell().Element(c => CellStyle(c, pBg)).AlignCenter().Text(ps.CompletedTicks.ToString()).Bold().FontColor(Colors.Green.Medium).FontSize(7.5f);
                pt.Cell().Element(c => CellStyle(c, pBg)).AlignCenter().Text(ps.TotalExpectedTicks.ToString()).FontSize(7.5f);
                pt.Cell().Element(c => CellStyle(c, pBg)).AlignCenter().Text($"{rate}%").Bold().FontColor(rateColor).FontSize(7.5f);
            }

            var pSumLikes = stats.Sum(p => p.Likes);
            var pSumComments = stats.Sum(p => p.Comments);
            var pSumShares = stats.Sum(p => p.Shares);
            var pSumCompleted = stats.Sum(p => p.CompletedTicks);
            var pSumExpected = stats.Sum(p => p.TotalExpectedTicks);
            var pOverallRate = pSumExpected > 0 ? Math.Round((double)pSumCompleted / pSumExpected * 100) : 0;
            var pOverallColor = pOverallRate >= 80 ? Colors.Green.Darken1 : pOverallRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

            static IContainer TotalCellStyle(IContainer c) =>
                c.Background("#f1f5f9").BorderTop(1.5f).BorderColor("#94a3b8").BorderBottom(1.5f).BorderColor("#94a3b8").Padding(3);

            pt.Cell().Element(TotalCellStyle).Text("Total").Bold().FontSize(7.5f).FontColor("#0f172a");
            pt.Cell().Element(TotalCellStyle).AlignCenter().Text(pSumLikes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
            pt.Cell().Element(TotalCellStyle).AlignCenter().Text(pSumComments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
            pt.Cell().Element(TotalCellStyle).AlignCenter().Text(pSumShares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
            pt.Cell().Element(TotalCellStyle).AlignCenter().Text(pSumCompleted.ToString()).Bold().FontColor(Colors.Green.Medium).FontSize(7.5f);
            pt.Cell().Element(TotalCellStyle).AlignCenter().Text(pSumExpected.ToString()).Bold().FontSize(7.5f);
            pt.Cell().Element(TotalCellStyle).AlignCenter().Text($"{pOverallRate}%").Bold().FontColor(pOverallColor).FontSize(7.5f);
        });
    }

    internal static void RenderSessionTop5Table(IContainer container, List<StaffRowData> staffRows)
    {
        var top5 = staffRows
            .OrderByDescending(s => s.CompletionRate)
            .ThenByDescending(s => s.CompletedTicks)
            .Take(5)
            .ToList();
        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.ConstantColumn(25);
                cd.RelativeColumn(3);
                cd.RelativeColumn(2);
                cd.ConstantColumn(50);
                cd.ConstantColumn(55);
                cd.ConstantColumn(50);
                cd.ConstantColumn(65);
                cd.ConstantColumn(65);
                cd.ConstantColumn(55);
            });

            static IContainer HeaderCell(IContainer c) =>
                c.DefaultTextStyle(t => t.Bold().FontSize(7.5f).FontColor(Colors.White)).Background("#059669").Padding(3).AlignCenter();

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("#");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Staff Name");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Position");
                h.Cell().Element(HeaderCell).Text("Likes");
                h.Cell().Element(HeaderCell).Text("Comments");
                h.Cell().Element(HeaderCell).Text("Shares");
                h.Cell().Element(HeaderCell).Text("Completed");
                h.Cell().Element(HeaderCell).Text("Expected");
                h.Cell().Element(HeaderCell).Text("Rate (%)");
            });

            int rIdx = 0;
            foreach (var s in top5)
            {
                var bg = rIdx++ % 2 == 1 ? "#f8fafc" : "#ffffff";
                var rateColor = s.CompletionRate >= 80 ? Colors.Green.Darken1 : s.CompletionRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                static IContainer CellStyle(IContainer c, string bg) =>
                    c.Background(bg).BorderBottom(1).BorderColor("#e2e8f0").Padding(3);

                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(rIdx.ToString()).Bold().FontSize(7.5f);
                table.Cell().Element(c => CellStyle(c, bg)).Text(s.StaffName).Bold().FontSize(7.5f).FontColor("#0f172a");
                table.Cell().Element(c => CellStyle(c, bg)).Text(s.Position).FontSize(7.5f).FontColor("#475569");
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(s.Likes.ToString()).Bold().FontColor("#2563eb").FontSize(7.5f);
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(s.Comments.ToString()).Bold().FontColor("#0284c7").FontSize(7.5f);
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(s.Shares.ToString()).Bold().FontColor("#059669").FontSize(7.5f);
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(s.CompletedTicks.ToString()).Bold().FontColor(Colors.Green.Medium).FontSize(7.5f);
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(s.TotalTicks.ToString()).FontSize(7.5f);
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text($"{s.CompletionRate}%").Bold().FontColor(rateColor).FontSize(7.5f);
            }
        });
    }

    internal static void RenderSessionStaffTickTable(IContainer container, List<StaffRowData> staffRows)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.ConstantColumn(25);
                cd.RelativeColumn(3);
                cd.RelativeColumn(2);
                cd.ConstantColumn(50);
                cd.ConstantColumn(55);
                cd.ConstantColumn(50);
                cd.ConstantColumn(65);
                cd.ConstantColumn(65);
                cd.ConstantColumn(55);
            });

            static IContainer HeaderCell(IContainer c) =>
                c.DefaultTextStyle(t => t.Bold().FontSize(8f).FontColor(Colors.White)).Background("#0f172a").Padding(4).AlignCenter();

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("#");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Staff Name");
                h.Cell().Element(HeaderCell).AlignLeft().Text("Position");
                h.Cell().Element(HeaderCell).Text("Likes");
                h.Cell().Element(HeaderCell).Text("Comments");
                h.Cell().Element(HeaderCell).Text("Shares");
                h.Cell().Element(HeaderCell).Text("Completed");
                h.Cell().Element(HeaderCell).Text("Expected");
                h.Cell().Element(HeaderCell).Text("Rate (%)");
            });

            int rIdx = 0;
            foreach (var s in staffRows)
            {
                var bg = rIdx++ % 2 == 1 ? "#f8fafc" : "#ffffff";
                var rateColor = s.CompletionRate >= 80 ? Colors.Green.Darken1 : s.CompletionRate >= 50 ? Colors.Orange.Darken2 : Colors.Red.Darken1;

                static IContainer CellStyle(IContainer c, string bg) =>
                    c.Background(bg).BorderBottom(1).BorderColor("#e2e8f0").Padding(4);

                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(rIdx.ToString()).FontSize(8f);
                table.Cell().Element(c => CellStyle(c, bg)).Text(s.StaffName).Bold().FontSize(8f).FontColor("#0f172a");
                table.Cell().Element(c => CellStyle(c, bg)).Text(s.Position).FontSize(8f).FontColor("#475569");
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(s.Likes.ToString()).Bold().FontColor("#2563eb").FontSize(8f);
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(s.Comments.ToString()).Bold().FontColor("#0284c7").FontSize(8f);
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(s.Shares.ToString()).Bold().FontColor("#059669").FontSize(8f);
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(s.CompletedTicks.ToString()).Bold().FontColor(Colors.Green.Medium).FontSize(8f);
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(s.TotalTicks.ToString()).FontSize(8f);
                table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text($"{s.CompletionRate}%").Bold().FontColor(rateColor).FontSize(8f);
            }
        });
    }
}
