using System.Net;
using System.Net.Http.Json;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Enums;
using Hader.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Hader.IntegrationTests;

public sealed class NotificationFlowTests
{
    private sealed class FakePushSender : IPushNotificationSender
    {
        public List<(string Token, string Title, string Body)> Sent { get; } = [];
        public bool ThrowNext { get; set; }
        public bool ReturnUnregisteredNext { get; set; }

        public Task<PushSendResult> SendAsync(
            string fcmToken,
            string title,
            string body,
            IReadOnlyDictionary<string, string>? data = null,
            CancellationToken cancellationToken = default)
        {
            Sent.Add((fcmToken, title, body));
            if (ThrowNext)
            {
                ThrowNext = false;
                throw new HttpRequestException("Simulated FCM outage");
            }

            if (ReturnUnregisteredNext)
            {
                ReturnUnregisteredNext = false;
                return Task.FromResult(new PushSendResult(false, true));
            }

            return Task.FromResult(new PushSendResult(true, false));
        }
    }

    [Fact]
    public async Task Notifications_PushResilience_Idor_TokenCleanup_And_ReminderSchedule()
    {
        var pushSender = new FakePushSender();
        using var baseFactory = new TestWebApplicationFactory();
        using var factory = baseFactory.WithWebHostBuilder(b =>
        {
            b.ConfigureServices(services =>
            {
                services.RemoveAll<IPushNotificationSender>();
                services.AddSingleton<IPushNotificationSender>(pushSender);
            });
        });

        using var adminClient = factory.CreateClient();
        using var empClient = factory.CreateClient();

        var (adminTokens, adminDevice) = await TestApiHelpers.OnboardUserAsync(
            adminClient, "admin@hader.test", "AdminTemp#123", "NewAdminPass#999");

        using (adminDevice)
        {
            adminClient.SetBearer(adminTokens.AccessToken);

            // Register FCM token for admin
            var adminPushResp = await adminClient.PutAsJsonAsync("/api/v1/notifications/push-token",
                new RegisterPushTokenRequest("fcm-admin-token-1", DevicePlatform.Android));
            Assert.Equal(HttpStatusCode.NoContent, adminPushResp.StatusCode);

            // Create employee + leave balance + holiday
            var empResp = await adminClient.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
                "Nora Adel", "nora@hader.test", null, UserRole.Employee, "Analyst", "EmpTemp#123"));
            empResp.EnsureSuccessStatusCode();
            var emp = (await empResp.Content.ReadFromJsonAsync<EmployeeDetailDto>(TestWebApplicationFactory.JsonOptions))!;

            var balResp = await adminClient.PutAsJsonAsync($"/api/v1/admin/leave/balances/{emp.Id}?year=2026",
                new SetLeaveBalanceRequest(21m, 10m));
            balResp.EnsureSuccessStatusCode();

            var holidayResp = await adminClient.PostAsJsonAsync("/api/v1/admin/holidays",
                new CreateHolidayRequest(new DateOnly(2026, 12, 25), "Company Day"));
            holidayResp.EnsureSuccessStatusCode();

            var (empTokens, empDevice) = await TestApiHelpers.OnboardUserAsync(
                empClient, "nora@hader.test", "EmpTemp#123", "NewEmpPass#999");

            using (empDevice)
            {
                empClient.SetBearer(empTokens.AccessToken);

                var empPushResp = await empClient.PutAsJsonAsync("/api/v1/notifications/push-token",
                    new RegisterPushTokenRequest("fcm-emp-token-1", DevicePlatform.Android));
                Assert.Equal(HttpStatusCode.NoContent, empPushResp.StatusCode);

                // Simulate FCM failure when employee submits leave request -> main op still succeeds
                pushSender.ThrowNext = true;
                var leaveForm = new MultipartFormDataContent
                {
                    { new StringContent(nameof(LeaveType.AnnualLeave)), "Type" },
                    { new StringContent("2026-12-21"), "StartDate" },
                    { new StringContent("2026-12-22"), "EndDate" },
                    { new StringContent("Personal medical checkup"), "Reason" }
                };
                var leaveResp = await empClient.PostAsync("/api/v1/leave/requests", leaveForm);
                Assert.Equal(HttpStatusCode.Created, leaveResp.StatusCode);
                var createdLeave = (await leaveResp.Content.ReadFromJsonAsync<LeaveRequestDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.Single(pushSender.Sent);

                // Admin sees unread notification
                var adminNotifs = (await adminClient.GetFromJsonAsync<NotificationsPageDto>(
                    "/api/v1/notifications", TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(1, adminNotifs.UnreadCount);
                Assert.Equal(NotificationType.LeaveSubmitted, adminNotifs.Items[0].Type);

                // IDOR check: employee cannot mark admin's notification as read
                var idorResp = await empClient.PostAsync($"/api/v1/notifications/{adminNotifs.Items[0].Id}/read", null);
                Assert.Equal(HttpStatusCode.NotFound, idorResp.StatusCode);

                // Admin marks notification as read
                var markReadResp = await adminClient.PostAsync($"/api/v1/notifications/{adminNotifs.Items[0].Id}/read", null);
                markReadResp.EnsureSuccessStatusCode();
                var adminAfterRead = (await adminClient.GetFromJsonAsync<NotificationsPageDto>(
                    "/api/v1/notifications?unreadOnly=true", TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(0, adminAfterRead.UnreadCount);
                Assert.Empty(adminAfterRead.Items);

                // Admin approves leave -> employee gets notification & push
                var approveResp = await adminClient.PostAsync($"/api/v1/admin/leave/requests/{createdLeave.Id}/approve", null);
                approveResp.EnsureSuccessStatusCode();

                // Second request rejected with sensitive reason -> push must NOT contain rejection reason
                var leaveForm2 = new MultipartFormDataContent
                {
                    { new StringContent(nameof(LeaveType.UnpaidLeave)), "Type" },
                    { new StringContent("2026-12-28"), "StartDate" },
                    { new StringContent("2026-12-28"), "EndDate" },
                    { new StringContent("Trip"), "Reason" }
                };
                var leaveResp2 = await empClient.PostAsync("/api/v1/leave/requests", leaveForm2);
                leaveResp2.EnsureSuccessStatusCode();
                var createdLeave2 = (await leaveResp2.Content.ReadFromJsonAsync<LeaveRequestDto>(TestWebApplicationFactory.JsonOptions))!;

                var sensitiveReason = "CONFIDENTIAL_HR_INVESTIGATION";
                var rejectResp = await adminClient.PostAsJsonAsync(
                    $"/api/v1/admin/leave/requests/{createdLeave2.Id}/reject",
                    new RejectRequestDto(sensitiveReason));
                rejectResp.EnsureSuccessStatusCode();

                var empNotifs = (await empClient.GetFromJsonAsync<NotificationsPageDto>(
                    "/api/v1/notifications", TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(2, empNotifs.UnreadCount);
                Assert.DoesNotContain(pushSender.Sent, s => s.Body.Contains(sensitiveReason, StringComparison.Ordinal));
                Assert.DoesNotContain(empNotifs.Items, n => n.Body.Contains(sensitiveReason, StringComparison.Ordinal));

                // Mark all read
                var readAllResp = await empClient.PostAsync("/api/v1/notifications/read-all", null);
                readAllResp.EnsureSuccessStatusCode();
                var empNotifsAfter = (await empClient.GetFromJsonAsync<NotificationsPageDto>(
                    "/api/v1/notifications", TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(0, empNotifsAfter.UnreadCount);

                // Reminder schedule contains holiday & approved leave dates
                var schedule = (await empClient.GetFromJsonAsync<ReminderScheduleDto>(
                    "/api/v1/notifications/reminder-schedule", TestWebApplicationFactory.JsonOptions))!;
                Assert.Contains(new DateOnly(2026, 12, 25), schedule.HolidayDates);
                Assert.Contains(new DateOnly(2026, 12, 21), schedule.ApprovedLeaveDates);
                Assert.Contains(new DateOnly(2026, 12, 22), schedule.ApprovedLeaveDates);
                Assert.DoesNotContain(new DateOnly(2026, 12, 28), schedule.ApprovedLeaveDates);

                // Re-login employee and trigger a correction submission while push returns Unregistered -> deletes stale admin token
                pushSender.ReturnUnregisteredNext = true;
                var corrCreateResp = await empClient.PostAsJsonAsync("/api/v1/corrections", new CreateCorrectionRequestDto(
                    new DateOnly(2026, 12, 11),
                    new DateTime(2026, 12, 11, 7, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 12, 11, 15, 0, 0, DateTimeKind.Utc),
                    "System test correction"));
                Assert.Equal(HttpStatusCode.Created, corrCreateResp.StatusCode);

                // Logout deletes device push token for employee
                var logoutResp = await empClient.PostAsJsonAsync("/api/v1/auth/logout", new LogoutRequest(empTokens.RefreshToken));
                Assert.Equal(HttpStatusCode.NoContent, logoutResp.StatusCode);

                using (var scope = factory.Services.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<HaderDbContext>();
                    var empTokenCount = await db.PushTokens.CountAsync(t => t.UserId == emp.Id);
                    var adminTokenCount = await db.PushTokens.CountAsync(t => t.UserId != emp.Id);
                    Assert.Equal(0, empTokenCount);
                    Assert.Equal(0, adminTokenCount);
                }
            }
        }
    }
}
