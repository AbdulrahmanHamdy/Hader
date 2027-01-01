using System.Net;
using System.Net.Http.Json;
using Hader.Application.DTOs;
using Hader.Domain.Enums;

namespace Hader.IntegrationTests;

public sealed class AttendanceFlowTests
{
    [Fact]
    public async Task EmployeeCheckIn_CheckOut_Geofence_ManualEdit_And_ExcelExport()
    {
        using var factory = new TestWebApplicationFactory();
        using var adminClient = factory.CreateClient();
        using var empClient = factory.CreateClient();

        var (adminTokens, adminDevice) = await TestApiHelpers.OnboardUserAsync(
            adminClient, "admin@hader.test", "AdminTemp#123", "NewAdminPass#999");

        using (adminDevice)
        {
            adminClient.SetBearer(adminTokens.AccessToken);
            var createEmp = await adminClient.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
                "Mona Hassan", "mona@hader.test", null, UserRole.Employee, "Designer", "EmpTemp#123"));
            createEmp.EnsureSuccessStatusCode();

            var (empTokens, empDevice) = await TestApiHelpers.OnboardUserAsync(
                empClient, "mona@hader.test", "EmpTemp#123", "NewEmpPass#999");

            using (empDevice)
            {
                // Advance 20 min -> 09:20 Cairo time (20 min late, past 15m grace); refresh expired 15m JWT
                factory.Clock.Advance(TimeSpan.FromMinutes(20));
                empTokens = await RefreshAsync(empClient, empTokens.RefreshToken);
                empClient.SetBearer(empTokens.AccessToken);

                // 1) Check-out before check-in fails
                var chOutEarly = await RequestAttendanceChallenge(empClient, ChallengePurpose.CheckOut);
                var earlyOutResp = await empClient.PostAsJsonAsync("/api/v1/attendance/check-out", new CheckAttendanceRequest(
                    chOutEarly.ChallengeId, empDevice.SignNonce(chOutEarly.Nonce), 30.044420m, 31.235712m, 10, false));
                Assert.Equal(HttpStatusCode.UnprocessableEntity, earlyOutResp.StatusCode);

                // 2) Outside geofence rejected
                var chOutside = await RequestAttendanceChallenge(empClient, ChallengePurpose.CheckIn);
                var outsideResp = await empClient.PostAsJsonAsync("/api/v1/attendance/check-in", new CheckAttendanceRequest(
                    chOutside.ChallengeId, empDevice.SignNonce(chOutside.Nonce), 30.050000m, 31.235712m, 10, false));
                Assert.Equal(HttpStatusCode.UnprocessableEntity, outsideResp.StatusCode);

                // 3) Mock location rejected
                var chMock = await RequestAttendanceChallenge(empClient, ChallengePurpose.CheckIn);
                var mockResp = await empClient.PostAsJsonAsync("/api/v1/attendance/check-in", new CheckAttendanceRequest(
                    chMock.ChallengeId, empDevice.SignNonce(chMock.Nonce), 30.044420m, 31.235712m, 10, true));
                Assert.Equal(HttpStatusCode.UnprocessableEntity, mockResp.StatusCode);

                // 4) Valid check-in succeeds
                var chIn = await RequestAttendanceChallenge(empClient, ChallengePurpose.CheckIn);
                var checkInResp = await empClient.PostAsJsonAsync("/api/v1/attendance/check-in", new CheckAttendanceRequest(
                    chIn.ChallengeId, empDevice.SignNonce(chIn.Nonce), 30.044500m, 31.235712m, 12, false));
                Assert.Equal(HttpStatusCode.Created, checkInResp.StatusCode);
                var checkedIn = (await checkInResp.Content.ReadFromJsonAsync<AttendanceDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(20, checkedIn.LateMinutes);

                // 5) Duplicate check-in fails
                var chDup = await RequestAttendanceChallenge(empClient, ChallengePurpose.CheckIn);
                var dupResp = await empClient.PostAsJsonAsync("/api/v1/attendance/check-in", new CheckAttendanceRequest(
                    chDup.ChallengeId, empDevice.SignNonce(chDup.Nonce), 30.044500m, 31.235712m, 12, false));
                Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

                // 6) Valid check-out after 8 hours succeeds (refresh expired 15m JWT for both employee & admin)
                factory.Clock.Advance(TimeSpan.FromHours(8));
                empTokens = await RefreshAsync(empClient, empTokens.RefreshToken);
                empClient.SetBearer(empTokens.AccessToken);
                adminTokens = await RefreshAsync(adminClient, adminTokens.RefreshToken);
                adminClient.SetBearer(adminTokens.AccessToken);

                var chOut = await RequestAttendanceChallenge(empClient, ChallengePurpose.CheckOut);
                var checkOutResp = await empClient.PostAsJsonAsync("/api/v1/attendance/check-out", new CheckAttendanceRequest(
                    chOut.ChallengeId, empDevice.SignNonce(chOut.Nonce), 30.044420m, 31.235712m, 15, false));
                checkOutResp.EnsureSuccessStatusCode();
                var checkedOut = (await checkOutResp.Content.ReadFromJsonAsync<AttendanceDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(480, checkedOut.WorkedMinutes);

                // 7) Admin manual edit requires reason & updates audit log
                var badEdit = await adminClient.PutAsJsonAsync(
                    $"/api/v1/admin/attendance/{checkedOut.Id}",
                    new ManualEditAttendanceRequest(checkedOut.CheckInUtc, checkedOut.CheckOutUtc, ""));
                Assert.Equal(HttpStatusCode.BadRequest, badEdit.StatusCode);

                var goodEdit = await adminClient.PutAsJsonAsync(
                    $"/api/v1/admin/attendance/{checkedOut.Id}",
                    new ManualEditAttendanceRequest(
                        checkedOut.CheckInUtc!.Value.AddMinutes(-20),
                        checkedOut.CheckOutUtc,
                        "Employee arrived on time; gate scanner delay."));
                goodEdit.EnsureSuccessStatusCode();
                var edited = (await goodEdit.Content.ReadFromJsonAsync<AttendanceDetailDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.True(edited.IsManuallyEdited);
                Assert.Equal(0, edited.LateMinutes);

                // 8) Excel export returns valid .xlsx package
                var exportResp = await adminClient.GetAsync("/api/v1/admin/reports/monthly/export?year=2026&month=12");
                exportResp.EnsureSuccessStatusCode();
                var bytes = await exportResp.Content.ReadAsByteArrayAsync();
                Assert.True(bytes.Length > 100);
                Assert.Equal((byte)'P', bytes[0]);
                Assert.Equal((byte)'K', bytes[1]);
            }
        }
    }

    private static async Task<ChallengeResponse> RequestAttendanceChallenge(HttpClient client, ChallengePurpose purpose)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/challenge", new CreateChallengeRequest(null, purpose));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<ChallengeResponse>(TestWebApplicationFactory.JsonOptions))!;
    }

    [Fact]
    public async Task DbReloadedAttendanceTimestamps_AlwaysSerializeWithUtcZSuffix_AndCalculateCairoWorkDateAndLateness()
    {
        using var factory = new TestWebApplicationFactory();
        // Start on 2027-01-01 07:00 UTC (09:00 Africa/Cairo) before issuing tokens
        factory.Clock.Advance(new DateTime(2027, 1, 1, 7, 0, 0, DateTimeKind.Utc) - factory.Clock.UtcNow);
        using var adminClient = factory.CreateClient();
        using var empClient = factory.CreateClient();

        var (adminTokens, adminDevice) = await TestApiHelpers.OnboardUserAsync(
            adminClient, "admin@hader.test", "AdminTemp#123", "NewAdminPass#999");

        using (adminDevice)
        {
            adminClient.SetBearer(adminTokens.AccessToken);
            var createEmp = await adminClient.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
                "Tarek Nour", "tarek@hader.test", null, UserRole.Employee, "Analyst", "EmpTemp#123"));
            createEmp.EnsureSuccessStatusCode();

            var (empTokens, empDevice) = await TestApiHelpers.OnboardUserAsync(
                empClient, "tarek@hader.test", "EmpTemp#123", "NewEmpPass#999");

            using (empDevice)
            {
                // Advance 5h 35m -> 2027-01-01 12:35 UTC == 14:35 Africa/Cairo (335m after 09:00 Cairo)
                factory.Clock.Advance(TimeSpan.FromHours(5) + TimeSpan.FromMinutes(35));
                empTokens = await RefreshAsync(empClient, empTokens.RefreshToken);
                empClient.SetBearer(empTokens.AccessToken);
                adminTokens = await RefreshAsync(adminClient, adminTokens.RefreshToken);
                adminClient.SetBearer(adminTokens.AccessToken);

                var chIn = await RequestAttendanceChallenge(empClient, ChallengePurpose.CheckIn);
                var checkInResp = await empClient.PostAsJsonAsync("/api/v1/attendance/check-in", new CheckAttendanceRequest(
                    chIn.ChallengeId, empDevice.SignNonce(chIn.Nonce), 30.044500m, 31.235712m, 10, false));
                Assert.Equal(HttpStatusCode.Created, checkInResp.StatusCode);

                // Query DB-reloaded endpoints and verify JSON timestamps keep trailing 'Z'
                var statusJson = await empClient.GetStringAsync("/api/v1/attendance/status");
                Assert.Contains("\"checkInUtc\":\"2027-01-01T12:35:00Z\"", statusJson);
                Assert.Contains("\"workDate\":\"2027-01-01\"", statusJson);

                var historyJson = await empClient.GetStringAsync("/api/v1/attendance/me");
                Assert.Contains("\"checkInUtc\":\"2027-01-01T12:35:00Z\"", historyJson);

                var adminListJson = await adminClient.GetStringAsync("/api/v1/admin/attendance");
                Assert.Contains("\"checkInUtc\":\"2027-01-01T12:35:00Z\"", adminListJson);

                var checkedInDto = (await checkInResp.Content.ReadFromJsonAsync<AttendanceDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(new DateOnly(2027, 1, 1), checkedInDto.WorkDate);
                Assert.Equal(335, checkedInDto.LateMinutes);
                Assert.Equal(DateTimeKind.Utc, checkedInDto.CheckInUtc!.Value.Kind);
            }
        }
    }

    private static async Task<AuthTokenResponse> RefreshAsync(HttpClient client, string refreshToken)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(refreshToken));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<AuthTokenResponse>(TestWebApplicationFactory.JsonOptions))!;
    }
}
