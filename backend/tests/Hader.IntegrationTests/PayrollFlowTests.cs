using System.Net;
using System.Net.Http.Json;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Domain.Enums;

namespace Hader.IntegrationTests;

public sealed class PayrollFlowTests
{
    [Fact]
    public async Task Payroll_Rbac_Rules_Draft_Adjustments_LockSnapshot_AuditSanitization_And_Export()
    {
        using var factory = new TestWebApplicationFactory();
        using var adminClient = factory.CreateClient();
        using var emp1Client = factory.CreateClient();
        using var emp2Client = factory.CreateClient();

        var (adminTokens, adminDevice) = await TestApiHelpers.OnboardUserAsync(
            adminClient, "admin@hader.test", "AdminTemp#123", "NewAdminPass#999");

        using (adminDevice)
        {
            adminClient.SetBearer(adminTokens.AccessToken);

            // Create two employees
            var emp1Resp = await adminClient.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
                "Ziad Khaled", "ziad@hader.test", null, UserRole.Employee, "Engineer", "EmpTemp#123"));
            emp1Resp.EnsureSuccessStatusCode();
            var emp1 = (await emp1Resp.Content.ReadFromJsonAsync<EmployeeDetailDto>(TestWebApplicationFactory.JsonOptions))!;

            var emp2Resp = await adminClient.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
                "Mona Hany", "mona@hader.test", null, UserRole.Employee, "Designer", "EmpTemp#123"));
            emp2Resp.EnsureSuccessStatusCode();

            var (emp1Tokens, emp1Device) = await TestApiHelpers.OnboardUserAsync(
                emp1Client, "ziad@hader.test", "EmpTemp#123", "NewEmpPass#999");
            var (emp2Tokens, emp2Device) = await TestApiHelpers.OnboardUserAsync(
                emp2Client, "mona@hader.test", "EmpTemp#123", "NewEmpPass#999");

            using (emp1Device)
            using (emp2Device)
            {
                emp1Client.SetBearer(emp1Tokens.AccessToken);
                emp2Client.SetBearer(emp2Tokens.AccessToken);

                // 1) Employee cannot access admin payroll routes (403)
                var forbiddenRules = await emp1Client.GetAsync("/api/v1/admin/payroll/rules");
                Assert.Equal(HttpStatusCode.Forbidden, forbiddenRules.StatusCode);

                // 2) Admin sets configurable rules & salary for emp1 (secret salary 14400)
                var rulesResp = await adminClient.PutAsJsonAsync("/api/v1/admin/payroll/rules",
                    new UpdatePayrollRuleRequest(
                        DailyDivisor: 30m,
                        StandardDailyHours: 8m,
                        LateDeductionMode: LateDeductionMode.PerMinuteProportional,
                        LateDeductionValue: 1m,
                        AbsenceDeductionFactor: 1m,
                        UnpaidLeaveDeductionFactor: 1m,
                        OvertimeThresholdMinutes: 30,
                        OvertimeRateMultiplier: 1.5m));
                rulesResp.EnsureSuccessStatusCode();

                var secretSalary = 14400.00m;
                var salaryResp = await adminClient.PutAsJsonAsync($"/api/v1/admin/payroll/salaries/{emp1.Id}",
                    new SetSalaryProfileRequest(secretSalary, "EGP", new DateOnly(2026, 12, 1)));
                salaryResp.EnsureSuccessStatusCode();

                // Check AuditLogs do NOT expose exact salary amount
                var auditPage = (await adminClient.GetFromJsonAsync<PagedResult<AuditLogDto>>(
                    "/api/v1/admin/audit-logs?entity=SalaryProfile", TestWebApplicationFactory.JsonOptions))!;
                Assert.Single(auditPage.Items);
                Assert.DoesNotContain("14400", auditPage.Items[0].NewValue ?? string.Empty, StringComparison.Ordinal);

                // 3) Record check-in for emp1 (Clock is 2026-12-13 07:00 UTC = 09:00 Cairo)
                var chResp = await emp1Client.PostAsJsonAsync("/api/v1/auth/challenge",
                    new CreateChallengeRequest("ziad@hader.test", ChallengePurpose.CheckIn));
                chResp.EnsureSuccessStatusCode();
                var ch = (await chResp.Content.ReadFromJsonAsync<ChallengeResponse>(TestWebApplicationFactory.JsonOptions))!;
                var ciResp = await emp1Client.PostAsJsonAsync("/api/v1/attendance/check-in",
                    new CheckAttendanceRequest(ch.ChallengeId, emp1Device.SignNonce(ch.Nonce), 30.044420m, 31.235712m, 10, false));
                ciResp.EnsureSuccessStatusCode();

                // 4) Generate draft for 2026-12
                var genResp = await adminClient.PostAsync("/api/v1/admin/payroll/runs/2026/12/generate", null);
                genResp.EnsureSuccessStatusCode();
                var draft = (await genResp.Content.ReadFromJsonAsync<PayrollRunDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(PayrollRunStatus.Draft, draft.Status);
                var ziadItem = draft.Items.Single(i => i.UserId == emp1.Id);
                Assert.Equal(secretSalary, ziadItem.BaseSalary);

                // Draft is NOT visible to employee yet
                var empPayslipsDraft = (await emp1Client.GetFromJsonAsync<List<PayrollItemDto>>(
                    "/api/v1/payroll/me", TestWebApplicationFactory.JsonOptions))!;
                Assert.Empty(empPayslipsDraft);

                // 5) Adjustment requires reason when bonus/deduction > 0
                var invalidAdj = await adminClient.PutAsJsonAsync($"/api/v1/admin/payroll/items/{ziadItem.Id}/adjustment",
                    new AdjustPayrollItemRequest(500m, 0m, ""));
                Assert.Equal(HttpStatusCode.BadRequest, invalidAdj.StatusCode);

                var validAdj = await adminClient.PutAsJsonAsync($"/api/v1/admin/payroll/items/{ziadItem.Id}/adjustment",
                    new AdjustPayrollItemRequest(500m, 0m, "Spot recognition bonus"));
                validAdj.EnsureSuccessStatusCode();
                var adjusted = (await validAdj.Content.ReadFromJsonAsync<PayrollItemDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(ziadItem.NetSalary + 500m, adjusted.NetSalary);

                // 6) Lock payroll run -> snapshots freeze permanently
                var lockResp = await adminClient.PostAsync("/api/v1/admin/payroll/runs/2026/12/lock", null);
                lockResp.EnsureSuccessStatusCode();
                var locked = (await lockResp.Content.ReadFromJsonAsync<PayrollRunDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(PayrollRunStatus.Locked, locked.Status);
                var lockedNet = locked.Items.Single(i => i.UserId == emp1.Id).NetSalary;

                // Subsequent lock, regenerate, and adjustment return 409 Conflict
                Assert.Equal(HttpStatusCode.Conflict, (await adminClient.PostAsync("/api/v1/admin/payroll/runs/2026/12/lock", null)).StatusCode);
                Assert.Equal(HttpStatusCode.Conflict, (await adminClient.PostAsync("/api/v1/admin/payroll/runs/2026/12/generate", null)).StatusCode);
                Assert.Equal(HttpStatusCode.Conflict, (await adminClient.PutAsJsonAsync($"/api/v1/admin/payroll/items/{ziadItem.Id}/adjustment",
                    new AdjustPayrollItemRequest(100m, 0m, "Late attempt"))).StatusCode);

                // 7) Change salary & rules AFTER locking -> locked payslip snapshot MUST remain unchanged!
                await adminClient.PutAsJsonAsync($"/api/v1/admin/payroll/salaries/{emp1.Id}",
                    new SetSalaryProfileRequest(25000m, "USD", new DateOnly(2026, 12, 1)));
                await adminClient.PutAsJsonAsync("/api/v1/admin/payroll/rules",
                    new UpdatePayrollRuleRequest(22m, 8m, LateDeductionMode.None, 0m, 2m, 2m, 0, 2m));

                var lockedReload = (await adminClient.GetFromJsonAsync<PayrollRunDto>(
                    "/api/v1/admin/payroll/runs/2026/12", TestWebApplicationFactory.JsonOptions))!;
                var reloadedItem = lockedReload.Items.Single(i => i.UserId == emp1.Id);
                Assert.Equal(secretSalary, reloadedItem.BaseSalary);
                Assert.Equal("EGP", reloadedItem.Currency);
                Assert.Equal(lockedNet, reloadedItem.NetSalary);

                // 8) Employee views own locked payslip; cannot see emp1's from emp2
                var emp1Payslip = (await emp1Client.GetFromJsonAsync<PayrollItemDto>(
                    "/api/v1/payroll/me/2026/12", TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(lockedNet, emp1Payslip.NetSalary);

                var emp2Payslips = (await emp2Client.GetFromJsonAsync<List<PayrollItemDto>>(
                    "/api/v1/payroll/me", TestWebApplicationFactory.JsonOptions))!;
                Assert.DoesNotContain(emp2Payslips, p => p.UserId == emp1.Id);

                // 9) Excel export produces valid .xlsx (PK header)
                var exportResp = await adminClient.GetAsync("/api/v1/admin/payroll/runs/2026/12/export");
                exportResp.EnsureSuccessStatusCode();
                var xlsxBytes = await exportResp.Content.ReadAsByteArrayAsync();
                Assert.True(xlsxBytes.Length > 100);
                Assert.Equal((byte)'P', xlsxBytes[0]);
                Assert.Equal((byte)'K', xlsxBytes[1]);
            }
        }
    }
}
