using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Domain.Enums;

namespace Hader.IntegrationTests;

public sealed class LeaveFlowTests
{
    [Fact]
    public async Task LeaveLifecycle_BalanceDeduction_Overlap_AttachmentSecurity_And_AbsenceExclusion()
    {
        using var factory = new TestWebApplicationFactory();
        using var adminClient = factory.CreateClient();
        using var empClient1 = factory.CreateClient();
        using var empClient2 = factory.CreateClient();

        var (adminTokens, adminDevice) = await TestApiHelpers.OnboardUserAsync(
            adminClient, "admin@hader.test", "AdminTemp#123", "NewAdminPass#999");

        using (adminDevice)
        {
            adminClient.SetBearer(adminTokens.AccessToken);

            // Create two employees
            var emp1Resp = await adminClient.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
                "Laila Noor", "laila@hader.test", null, UserRole.Employee, "Developer", "EmpTemp#123"));
            emp1Resp.EnsureSuccessStatusCode();
            var emp1 = (await emp1Resp.Content.ReadFromJsonAsync<EmployeeDetailDto>(TestWebApplicationFactory.JsonOptions))!;

            var emp2Resp = await adminClient.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
                "Ziad Adel", "ziad@hader.test", null, UserRole.Employee, "QA", "EmpTemp#123"));
            emp2Resp.EnsureSuccessStatusCode();

            // Set leave balance for Laila (5 annual, 3 sick)
            var balResp = await adminClient.PutAsJsonAsync(
                $"/api/v1/admin/leave/balances/{emp1.Id}?year=2026",
                new SetLeaveBalanceRequest(5m, 3m));
            balResp.EnsureSuccessStatusCode();

            // Add a holiday on 2026-12-15 (Tuesday)
            var holResp = await adminClient.PostAsJsonAsync("/api/v1/admin/holidays", new CreateHolidayRequest(
                new DateOnly(2026, 12, 15), "Test Holiday"));
            holResp.EnsureSuccessStatusCode();

            var (emp1Tokens, emp1Device) = await TestApiHelpers.OnboardUserAsync(
                empClient1, "laila@hader.test", "EmpTemp#123", "NewEmpPass#999");
            var (emp2Tokens, emp2Device) = await TestApiHelpers.OnboardUserAsync(
                empClient2, "ziad@hader.test", "EmpTemp#123", "NewEmpPass#999");

            using (emp1Device)
            using (emp2Device)
            {
                empClient1.SetBearer(emp1Tokens.AccessToken);
                empClient2.SetBearer(emp2Tokens.AccessToken);

                // 1) Reject fake PDF (invalid magic bytes)
                using var fakeForm = BuildLeaveMultipart(
                    LeaveType.SickLeave, "2026-12-14", "2026-12-16", null, "Flu rest",
                    new byte[] { 0x4D, 0x5A, 0x90, 0x00 }, "malware.pdf", "application/pdf");
                var badFileResp = await empClient1.PostAsync("/api/v1/leave/requests", fakeForm);
                Assert.Equal(HttpStatusCode.BadRequest, badFileResp.StatusCode);

                // 2) Submit valid annual leave from Sun 2026-12-14 to Thu 2026-12-17 (15th is holiday => 3 deducted days!)
                var pdfBytes = "%PDF-1.4\n%fake-valid-pdf-header"u8.ToArray();
                using var validForm = BuildLeaveMultipart(
                    LeaveType.AnnualLeave, "2026-12-14", "2026-12-17", null, "Family trip",
                    pdfBytes, "trip.pdf", "application/pdf");
                var createResp = await empClient1.PostAsync("/api/v1/leave/requests", validForm);
                Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
                var created = (await createResp.Content.ReadFromJsonAsync<LeaveRequestDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(3m, created.DeductedDays);
                Assert.True(created.HasAttachment);

                // 3) Overlapping request rejected
                using var overlapForm = BuildLeaveMultipart(
                    LeaveType.AnnualLeave, "2026-12-16", "2026-12-16", null, "Overlap",
                    null, null, null);
                var overlapResp = await empClient1.PostAsync("/api/v1/leave/requests", overlapForm);
                Assert.Equal(HttpStatusCode.Conflict, overlapResp.StatusCode);

                // 4) IDOR protection: Employee 2 cannot download Employee 1's attachment
                var idorResp = await empClient2.GetAsync($"/api/v1/leave/requests/{created.Id}/attachment");
                Assert.Equal(HttpStatusCode.Forbidden, idorResp.StatusCode);

                // Owner & Admin can download attachment
                var ownerFileResp = await empClient1.GetAsync($"/api/v1/leave/requests/{created.Id}/attachment");
                ownerFileResp.EnsureSuccessStatusCode();
                var adminFileResp = await adminClient.GetAsync($"/api/v1/leave/requests/{created.Id}/attachment");
                adminFileResp.EnsureSuccessStatusCode();

                // 5) Admin approves leave -> balance deducted (5 - 3 = 2 remaining) & second approval blocked (409)
                var approveResp = await adminClient.PostAsync($"/api/v1/admin/leave/requests/{created.Id}/approve", null);
                approveResp.EnsureSuccessStatusCode();
                var doubleApproveResp = await adminClient.PostAsync($"/api/v1/admin/leave/requests/{created.Id}/approve", null);
                Assert.Equal(HttpStatusCode.Conflict, doubleApproveResp.StatusCode);

                var myBalAfterApprove = await empClient1.GetFromJsonAsync<LeaveBalanceDto>(
                    "/api/v1/leave/balance?year=2026", TestWebApplicationFactory.JsonOptions);
                Assert.Equal(2m, myBalAfterApprove!.AnnualRemainingDays);

                // 6) Admin cancels approved leave -> balance restored back to 5
                var cancelAdminResp = await adminClient.PostAsJsonAsync(
                    $"/api/v1/admin/leave/requests/{created.Id}/cancel",
                    new CancelApprovedLeaveDto("Trip postponed"));
                cancelAdminResp.EnsureSuccessStatusCode();

                var myBalAfterCancel = await empClient1.GetFromJsonAsync<LeaveBalanceDto>(
                    "/api/v1/leave/balance?year=2026", TestWebApplicationFactory.JsonOptions);
                Assert.Equal(5m, myBalAfterCancel!.AnnualRemainingDays);

                // 7) Late arrival permission cancels matching late minutes on check-in
                using var permForm = BuildLeaveMultipart(
                    LeaveType.LateArrivalPermission, "2026-12-13", "2026-12-13", 60, "Doctor appointment",
                    null, null, null);
                var permCreateResp = await empClient1.PostAsync("/api/v1/leave/requests", permForm);
                Assert.Equal(HttpStatusCode.Created, permCreateResp.StatusCode);
                var permCreated = (await permCreateResp.Content.ReadFromJsonAsync<LeaveRequestDto>(TestWebApplicationFactory.JsonOptions))!;

                var permApprove = await adminClient.PostAsync($"/api/v1/admin/leave/requests/{permCreated.Id}/approve", null);
                permApprove.EnsureSuccessStatusCode();

                // Advance 45 min (09:45 local) -> within 60m permission -> LateMinutes must be 0
                factory.Clock.Advance(TimeSpan.FromMinutes(45));
                var refreshEmp1 = await empClient1.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(emp1Tokens.RefreshToken));
                refreshEmp1.EnsureSuccessStatusCode();
                emp1Tokens = (await refreshEmp1.Content.ReadFromJsonAsync<AuthTokenResponse>(TestWebApplicationFactory.JsonOptions))!;
                empClient1.SetBearer(emp1Tokens.AccessToken);

                var chResp = await empClient1.PostAsJsonAsync("/api/v1/auth/challenge", new CreateChallengeRequest(null, ChallengePurpose.CheckIn));
                chResp.EnsureSuccessStatusCode();
                var ch = (await chResp.Content.ReadFromJsonAsync<ChallengeResponse>(TestWebApplicationFactory.JsonOptions))!;

                var checkInResp = await empClient1.PostAsJsonAsync("/api/v1/attendance/check-in", new CheckAttendanceRequest(
                    ch.ChallengeId, emp1Device.SignNonce(ch.Nonce), 30.044420m, 31.235712m, 10, false));
                Assert.Equal(HttpStatusCode.Created, checkInResp.StatusCode);
                var att = (await checkInResp.Content.ReadFromJsonAsync<AttendanceDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(0, att.LateMinutes);
            }
        }
    }

    private static MultipartFormDataContent BuildLeaveMultipart(
        LeaveType type,
        string startDate,
        string endDate,
        int? permissionMinutes,
        string reason,
        byte[]? fileBytes,
        string? fileName,
        string? contentType)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(type.ToString()), "Type" },
            { new StringContent(startDate), "StartDate" },
            { new StringContent(endDate), "EndDate" },
            { new StringContent(reason), "Reason" }
        };

        if (permissionMinutes.HasValue)
        {
            form.Add(new StringContent(permissionMinutes.Value.ToString()), "PermissionMinutes");
        }

        if (fileBytes is not null && fileName is not null && contentType is not null)
        {
            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
            form.Add(fileContent, "Attachment", fileName);
        }

        return form;
    }
}
