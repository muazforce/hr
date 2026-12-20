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

internal static class ExcelStyles
{
    internal static XLColor Html(string hex) => XLColor.FromHtml(hex);

    internal static void StyleCell(IXLCell cell, string bg, string fg, bool bold, float size, XLBorderStyleValues border = XLBorderStyleValues.Thin)
    {
        cell.Style.Font.Bold = bold;
        cell.Style.Font.FontSize = size;
        cell.Style.Font.FontColor = Html(fg);
        cell.Style.Fill.BackgroundColor = Html(bg);
        cell.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
        if (border != XLBorderStyleValues.None)
        {
            cell.Style.Border.SetLeftBorder(border).Border.SetLeftBorderColor(Html("#cbd5e1"));
            cell.Style.Border.SetRightBorder(border).Border.SetRightBorderColor(Html("#cbd5e1"));
            cell.Style.Border.SetTopBorder(border).Border.SetTopBorderColor(Html("#cbd5e1"));
            cell.Style.Border.SetBottomBorder(border).Border.SetBottomBorderColor(Html("#cbd5e1"));
        }
    }

    internal static void WriteSectionTitle(IXLWorksheet ws, int row, int col, string title, string color)
    {
        ws.Cell(row, col).Value = title;
        ws.Cell(row, col).Style.Font.Bold = true;
        ws.Cell(row, col).Style.Font.FontSize = 13;
        ws.Cell(row, col).Style.Font.FontColor = Html(color);
    }

    internal static void WriteTableHeader(IXLWorksheet ws, int row, int startCol, string[] headers, string bg, string fg)
    {
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(row, startCol + i);
            cell.Value = headers[i];
            StyleCell(cell, bg, fg, true, 10);
            cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        }
    }

    internal static void WriteDataRow(IXLWorksheet ws, int row, int startCol, object[] values, string evenBg, string oddBg, bool isEven)
    {
        var bg = isEven ? evenBg : oddBg;
        for (int i = 0; i < values.Length; i++)
        {
            var cell = ws.Cell(row, startCol + i);
            if (values[i] is string s)
                cell.SetValue(s);
            else if (values[i] is int iv)
                cell.SetValue(iv);
            else if (values[i] is double dv)
                cell.SetValue(dv);
            else
                cell.SetValue(values[i]?.ToString() ?? "");
            StyleCell(cell, bg, "#1e293b", false, 9);
            if (i == 0) cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        }
    }
}
