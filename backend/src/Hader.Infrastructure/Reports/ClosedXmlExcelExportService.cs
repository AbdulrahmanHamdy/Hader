using ClosedXML.Excel;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;

namespace Hader.Infrastructure.Reports;

public sealed class ClosedXmlExcelExportService : IExcelExportService
{
    public byte[] ExportMonthlyReport(
        int year,
        int month,
        string companyName,
        IReadOnlyList<EmployeeMonthlyReportDto> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add($"{year}-{month:D2}");

        sheet.Cell(1, 1).Value = $"{companyName} - Monthly Attendance Report ({year}-{month:D2})";
        sheet.Range(1, 1, 1, 9).Merge().Style
            .Font.SetBold()
            .Font.SetFontSize(14);

        var headers = new[]
        {
            "Employee Name",
            "Email",
            "Job Title",
            "Expected Working Days",
            "Present Days",
            "Absent Days",
            "Late Minutes",
            "Worked Hours",
            "Missing Check-Out Days"
        };

        for (var col = 0; col < headers.Length; col++)
        {
            var cell = sheet.Cell(3, col + 1);
            cell.Value = headers[col];
            cell.Style.Font.SetBold();
            cell.Style.Fill.SetBackgroundColor(XLColor.LightSteelBlue);
        }

        var rowIdx = 4;
        foreach (var item in rows)
        {
            sheet.Cell(rowIdx, 1).Value = item.FullName;
            sheet.Cell(rowIdx, 2).Value = item.Email;
            sheet.Cell(rowIdx, 3).Value = item.JobTitle ?? "-";
            sheet.Cell(rowIdx, 4).Value = item.ExpectedWorkingDays;
            sheet.Cell(rowIdx, 5).Value = item.PresentDays;
            sheet.Cell(rowIdx, 6).Value = item.AbsentDays;
            sheet.Cell(rowIdx, 7).Value = item.LateMinutes;
            sheet.Cell(rowIdx, 8).Value = Math.Round(item.WorkedMinutes / 60.0, 2);
            sheet.Cell(rowIdx, 9).Value = item.MissingCheckOutDays;
            rowIdx++;
        }

        sheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }
}
