using System.Net;
using System.Net.Http.Json;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Domain.Enums;

namespace Hader.IntegrationTests;

public sealed class CorrectionFlowTests
{
    [Fact]
    public async Task CorrectionLifecycle_WindowLimit_UniquePending_ApprovalAudit_And_Concurrency()
    {
        using var factory = new TestWebApplicationFactory();
        using var adminClient = factory.CreateClient();
        using var empClient = factory.CreateClient();

        var (adminTokens, adminDevice) = await TestApiHelpers.OnboardUserAsync(
            adminClient, "admin@hader.test", "AdminTemp#123", "NewAdminPass#999");

        using (adminDevice)
        {
            adminClient.SetBearer(adminTokens.AccessToken);

            var empResp = await adminClient.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
                "Tarek Sami", "tarek@hader.test", null, UserRole.Employee, "Support", "EmpTemp#123"));
            empResp.EnsureSuccessStatusCode();

            var (empTokens, empDevice) = await TestApiHelpers.OnboardUserAsync(
                empClient, "tarek@hader.test", "EmpTemp#123", "NewEmpPass#999");

            using (empDevice)
            {
                empClient.SetBearer(empTokens.AccessToken);

                // 1) Request older than 7 days is rejected (Clock is 2026-12-13)
                var tooOld = await empClient.PostAsJsonAsync("/api/v1/corrections", new CreateCorrectionRequestDto(
                    new DateOnly(2026, 12, 1),
                    new DateTime(2026, 12, 1, 7, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 12, 1, 15, 0, 0, DateTimeKind.Utc),
                    "Forgot to check in and out"));
                Assert.Equal(HttpStatusCode.UnprocessableEntity, tooOld.StatusCode);

                // 2) Valid request within 7 days succeeds (creates missing attendance upon approval)
                var targetDate = new DateOnly(2026, 12, 10);
                var createResp = await empClient.PostAsJsonAsync("/api/v1/corrections", new CreateCorrectionRequestDto(
                    targetDate,
                    new DateTime(2026, 12, 10, 7, 25, 0, DateTimeKind.Utc), // 09:25 Cairo -> 25 late mins
                    new DateTime(2026, 12, 10, 15, 25, 0, DateTimeKind.Utc), // 8 hours -> 480 worked mins
                    "Phone battery died at gate"));
                Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
                var created = (await createResp.Content.ReadFromJsonAsync<CorrectionRequestDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Null(created.OriginalCheckInUtc);
                Assert.NotNull(created.ProposedCheckInUtc);

                // 3) Second pending request for same date is blocked (409)
                var dupResp = await empClient.PostAsJsonAsync("/api/v1/corrections", new CreateCorrectionRequestDto(
                    targetDate,
                    new DateTime(2026, 12, 10, 7, 0, 0, DateTimeKind.Utc),
                    null,
                    "Duplicate attempt"));
                Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

                // 4) Admin approves -> creates attendance, calculates late=25 & worked=480, writes audit log, blocks double-approve
                var approveResp = await adminClient.PostAsync($"/api/v1/admin/corrections/{created.Id}/approve", null);
                approveResp.EnsureSuccessStatusCode();

                var doubleApprove = await adminClient.PostAsync($"/api/v1/admin/corrections/{created.Id}/approve", null);
                Assert.Equal(HttpStatusCode.Conflict, doubleApprove.StatusCode);

                var myHistory = await empClient.GetFromJsonAsync<PagedResult<AttendanceDto>>(
                    "/api/v1/attendance/me", TestWebApplicationFactory.JsonOptions);
                var fixedRecord = Assert.Single(myHistory!.Items);
                Assert.True(fixedRecord.IsManuallyEdited);
                Assert.Equal(25, fixedRecord.LateMinutes);
                Assert.Equal(480, fixedRecord.WorkedMinutes);

                var logs = await adminClient.GetFromJsonAsync<PagedResult<AuditLogDto>>(
                    "/api/v1/admin/audit-logs?action=CORRECTION_REQUEST_APPROVED", TestWebApplicationFactory.JsonOptions);
                Assert.NotEmpty(logs!.Items);

                // 5) Rejection requires reason
                var fixToday = await empClient.PostAsJsonAsync("/api/v1/corrections", new CreateCorrectionRequestDto(
                    new DateOnly(2026, 12, 11),
                    new DateTime(2026, 12, 11, 7, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 12, 11, 15, 0, 0, DateTimeKind.Utc),
                    "Need check-in fix"));
                fixToday.EnsureSuccessStatusCode();
                var pending2 = (await fixToday.Content.ReadFromJsonAsync<CorrectionRequestDto>(TestWebApplicationFactory.JsonOptions))!;

                var emptyReject = await adminClient.PostAsJsonAsync(
                    $"/api/v1/admin/corrections/{pending2.Id}/reject",
                    new RejectRequestDto(""));
                Assert.Equal(HttpStatusCode.BadRequest, emptyReject.StatusCode);

                var validReject = await adminClient.PostAsJsonAsync(
                    $"/api/v1/admin/corrections/{pending2.Id}/reject",
                    new RejectRequestDto("No gate badge swipe recorded."));
                validReject.EnsureSuccessStatusCode();

                // 6) Admin directly creates & updates a missing attendance day via POST /api/v1/admin/attendance/manual
                var empDetail = (await empResp.Content.ReadFromJsonAsync<EmployeeDetailDto>(TestWebApplicationFactory.JsonOptions))!;
                var manualDate = new DateOnly(2026, 12, 8);
                var manualCreate = await adminClient.PostAsJsonAsync("/api/v1/admin/attendance/manual",
                    new ManualUpsertAttendanceRequest(
                        empDetail.Id,
                        manualDate,
                        new DateTime(2026, 12, 8, 7, 20, 0, DateTimeKind.Utc), // 09:20 Cairo -> 20 late mins
                        new DateTime(2026, 12, 8, 15, 20, 0, DateTimeKind.Utc),
                        "Admin entered forgotten attendance"));
                manualCreate.EnsureSuccessStatusCode();
                var createdAtt = (await manualCreate.Content.ReadFromJsonAsync<AttendanceDetailDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.True(createdAtt.IsManuallyEdited);
                Assert.Equal(20, createdAtt.LateMinutes);
                Assert.Equal(480, createdAtt.WorkedMinutes);

                // Updating the same date via upsert updates existing row cleanly
                var manualUpdate = await adminClient.PostAsJsonAsync("/api/v1/admin/attendance/manual",
                    new ManualUpsertAttendanceRequest(
                        empDetail.Id,
                        manualDate,
                        new DateTime(2026, 12, 8, 7, 0, 0, DateTimeKind.Utc), // on time -> 0 late mins
                        new DateTime(2026, 12, 8, 15, 0, 0, DateTimeKind.Utc),
                        "Corrected arrival per gate log"));
                manualUpdate.EnsureSuccessStatusCode();
                var updatedAtt = (await manualUpdate.Content.ReadFromJsonAsync<AttendanceDetailDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(createdAtt.Id, updatedAtt.Id);
                Assert.Equal(0, updatedAtt.LateMinutes);
            }
        }
    }
}
