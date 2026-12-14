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

    public byte[] ExportPayrollRun(
        int year,
        int month,
        string companyName,
        IReadOnlyList<PayrollItemDto> items)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add($"Payroll-{year}-{month:D2}");

        sheet.Cell(1, 1).Value = $"{companyName} - Payroll Summary ({year}-{month:D2})";
        sheet.Range(1, 1, 1, 17).Merge().Style
            .Font.SetBold()
            .Font.SetFontSize(14);

        var headers = new[]
        {
            "Employee Name",
            "Email",
            "Currency",
            "Base Salary",
            "Expected Days",
            "Present Days",
            "Paid Leave Days",
            "Unpaid Leave Days",
            "Absent Days",
            "Late Minutes",
            "Overtime Minutes",
            "Late Deduction",
            "Absence Deduction",
            "Unpaid Deduction",
            "Overtime Amount",
            "Manual Bonus",
            "Manual Deduction",
            "Adjustment Reason",
            "Net Salary"
        };

        for (var col = 0; col < headers.Length; col++)
        {
            var cell = sheet.Cell(3, col + 1);
            cell.Value = headers[col];
            cell.Style.Font.SetBold();
            cell.Style.Fill.SetBackgroundColor(XLColor.LightSteelBlue);
        }

        var rowIdx = 4;
        foreach (var item in items)
        {
            sheet.Cell(rowIdx, 1).Value = item.EmployeeName;
            sheet.Cell(rowIdx, 2).Value = item.EmployeeEmail;
            sheet.Cell(rowIdx, 3).Value = item.Currency;
            sheet.Cell(rowIdx, 4).Value = item.BaseSalary;
            sheet.Cell(rowIdx, 5).Value = item.ExpectedWorkingDays;
            sheet.Cell(rowIdx, 6).Value = item.PresentDays;
            sheet.Cell(rowIdx, 7).Value = item.ApprovedPaidLeaveDays;
            sheet.Cell(rowIdx, 8).Value = item.UnpaidLeaveDays;
            sheet.Cell(rowIdx, 9).Value = item.AbsentDays;
            sheet.Cell(rowIdx, 10).Value = item.EffectiveLateMinutes;
            sheet.Cell(rowIdx, 11).Value = item.OvertimeMinutes;
            sheet.Cell(rowIdx, 12).Value = item.LateDeduction;
            sheet.Cell(rowIdx, 13).Value = item.AbsenceDeduction;
            sheet.Cell(rowIdx, 14).Value = item.UnpaidLeaveDeduction;
            sheet.Cell(rowIdx, 15).Value = item.OvertimeAmount;
            sheet.Cell(rowIdx, 16).Value = item.ManualBonus;
            sheet.Cell(rowIdx, 17).Value = item.ManualDeduction;
            sheet.Cell(rowIdx, 18).Value = item.ManualAdjustmentReason ?? "-";
            sheet.Cell(rowIdx, 19).Value = item.NetSalary;
            rowIdx++;
        }

        sheet.Range(4, 4, Math.Max(4, rowIdx - 1), 4).Style.NumberFormat.Format = "#,##0.00";
        sheet.Range(4, 12, Math.Max(4, rowIdx - 1), 17).Style.NumberFormat.Format = "#,##0.00";
        sheet.Range(4, 19, Math.Max(4, rowIdx - 1), 19).Style.NumberFormat.Format = "#,##0.00";
        sheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }
}
