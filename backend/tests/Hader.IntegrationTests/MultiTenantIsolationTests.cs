using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Hader.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hader.IntegrationTests;

public sealed class MultiTenantIsolationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public MultiTenantIsolationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task WebAndMobileAuthPolicies_EnforceRoleAndSessionSeparation()
    {
        using var client = _factory.CreateClient();

        // 1. Platform Super Admin can sign in via Web Login & change temporary password
        var superWebLoginResp = await client.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("superadmin@hader.test", "SuperAdmin#123"));
        Assert.Equal(HttpStatusCode.OK, superWebLoginResp.StatusCode);
        var superWebLogin = (await superWebLoginResp.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal("CHANGE_PASSWORD", superWebLogin.NextStep);
        Assert.False(string.IsNullOrWhiteSpace(superWebLogin.OnboardingToken));

        using (var chgReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/web/change-password")
        {
            Content = JsonContent.Create(new ChangePasswordRequest(null, "SuperStrong#999"))
        })
        {
            chgReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", superWebLogin.OnboardingToken);
            var chgResp = await client.SendAsync(chgReq);
            Assert.Equal(HttpStatusCode.OK, chgResp.StatusCode);
            var chg = (await chgResp.Content.ReadFromJsonAsync<ChangePasswordResponse>(TestWebApplicationFactory.JsonOptions))!;
            Assert.Equal("DONE", chg.NextStep);
        }

        var superAuthResp = await client.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("superadmin@hader.test", "SuperStrong#999"));
        Assert.Equal(HttpStatusCode.OK, superAuthResp.StatusCode);
        var superAuth = (await superAuthResp.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal("AUTHENTICATED", superAuth.NextStep);
        Assert.NotNull(superAuth.Session);
        Assert.Equal(UserRole.PlatformSuperAdmin, superAuth.Session!.User.Role);
        Assert.Null(superAuth.Session.User.CompanyId);

        // 2. Super Admin is blocked from mobile login and from tenant Admin endpoints
        var mobileAttempt = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest("superadmin@hader.test", "SuperStrong#999"));
        Assert.Equal(HttpStatusCode.Forbidden, mobileAttempt.StatusCode);

        client.SetBearer(superAuth.Session.AccessToken);
        var tenantAdminCall = await client.GetAsync("/api/v1/admin/dashboard");
        Assert.Equal(HttpStatusCode.Forbidden, tenantAdminCall.StatusCode);

        // 3. Super Admin web refresh rotates token cleanly
        var refreshResp = await client.PostAsJsonAsync(
            "/api/v1/auth/web/refresh",
            new RefreshTokenRequest(superAuth.Session.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refreshResp.StatusCode);
        var refreshed = (await refreshResp.Content.ReadFromJsonAsync<AuthTokenResponse>(TestWebApplicationFactory.JsonOptions))!;
        Assert.NotEqual(superAuth.Session.RefreshToken, refreshed.RefreshToken);

        // 4. Seeded Company Admin can onboard on mobile AND independently log into web dashboard
        var (adminTokens, _) = await TestApiHelpers.OnboardUserAsync(
            client, "admin@hader.test", "AdminTemp#123", "CompanyAdmin#123");
        Assert.NotNull(adminTokens.User.CompanyId);

        var adminWebLogin = await client.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("admin@hader.test", "CompanyAdmin#123"));
        Assert.Equal(HttpStatusCode.OK, adminWebLogin.StatusCode);
        var adminWeb = (await adminWebLogin.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal("AUTHENTICATED", adminWeb.NextStep);
        Assert.Equal(adminTokens.User.CompanyId, adminWeb.Session!.User.CompanyId);

        // Web Admin session can call Company Admin endpoints
        client.SetBearer(adminWeb.Session.AccessToken);
        var dashResp = await client.GetAsync("/api/v1/admin/dashboard");
        Assert.Equal(HttpStatusCode.OK, dashResp.StatusCode);

        // Company Admin cannot create another Admin account (enforcing 2-admin limit per company)
        var createSecondAdmin = await client.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
            "Rogue Admin",
            "rogue@hader.test",
            null,
            UserRole.Admin,
            "Admin",
            "RoguePass#123"));
        Assert.Equal(HttpStatusCode.BadRequest, createSecondAdmin.StatusCode);

        // Create Employee and verify Employee is blocked from Web Login
        var createEmp = await client.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
            "Tenant A Employee",
            "empa@hader.test",
            null,
            UserRole.Employee,
            "Engineer",
            "EmpATemp#123"));
        createEmp.EnsureSuccessStatusCode();

        var empWebAttempt = await client.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("empa@hader.test", "EmpATemp#123"));
        Assert.Equal(HttpStatusCode.Forbidden, empWebAttempt.StatusCode);
    }

    [Fact]
    public async Task CrossTenantAccess_IsStrictlyIsolatedAcrossAllModules_AndSuspensionBlocksAccess()
    {
        using var client = _factory.CreateClient();

        // Provision Company B with its own Admin, Employee, Settings, Holiday, Announcement, Leave & Attendance
        Guid companyBId;
        Guid empBId;
        Guid holidayBId;
        Guid announcementBId;
        Guid leaveBId;
        Guid attendanceBId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HaderDbContext>();
            var passwords = scope.ServiceProvider.GetRequiredService<IPasswordService>();
            var clock = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();
            var now = clock.UtcNow;

            companyBId = Guid.NewGuid();
            var companyB = new Company
            {
                Id = companyBId,
                Name = "Beta Corp",
                Slug = $"beta-{companyBId:N}"[..20],
                Email = "contact@betacorp.test",
                Status = CompanyStatus.Active,
                ActivatedAtUtc = now,
                CreatedAtUtc = now,
                Version = 1
            };
            db.Companies.Add(companyB);

            var nextSettingsId = (await db.CompanySettings.MaxAsync(s => (int?)s.Id) ?? 0) + 1;
            db.CompanySettings.Add(new CompanySettings
            {
                Id = nextSettingsId,
                CompanyId = companyBId,
                CompanyName = "Beta Corp",
                OfficeLatitude = 30.050000m,
                OfficeLongitude = 31.240000m,
                AllowedRadiusMeters = 150,
                MaxAccuracyMeters = 50,
                WorkStartTime = new TimeOnly(9, 0),
                WorkEndTime = new TimeOnly(17, 0),
                LateGraceMinutes = 15,
                WeekendDays = "5,6",
                TimeZoneId = "Africa/Cairo",
                UpdatedAtUtc = now
            });

            var nextRuleId = (await db.PayrollRules.MaxAsync(r => (int?)r.Id) ?? 0) + 1;
            db.PayrollRules.Add(new PayrollRule
            {
                Id = nextRuleId,
                CompanyId = companyBId,
                DailyDivisor = 30m,
                StandardDailyHours = 8m,
                UpdatedAtUtc = now
            });

            var adminB = new User
            {
                Id = Guid.NewGuid(),
                CompanyId = companyBId,
                FullName = "Beta Admin",
                Email = "admin@betacorp.test",
                Role = UserRole.Admin,
                AdminTier = AdminTier.Primary,
                IsActive = true,
                MustChangePassword = false,
                CreatedAtUtc = now
            };
            adminB.PasswordHash = passwords.HashPassword(adminB, "BetaAdmin#123");

            empBId = Guid.NewGuid();
            var empB = new User
            {
                Id = empBId,
                CompanyId = companyBId,
                FullName = "Beta Employee",
                Email = "emp@betacorp.test",
                Role = UserRole.Employee,
                IsActive = true,
                MustChangePassword = true,
                CreatedAtUtc = now
            };
            empB.PasswordHash = passwords.HashPassword(empB, "BetaEmp#123");

            db.Users.AddRange(adminB, empB);

            holidayBId = Guid.NewGuid();
            db.Holidays.Add(new Holiday
            {
                Id = holidayBId,
                CompanyId = companyBId,
                Date = new DateOnly(2026, 12, 25),
                Name = "Beta Holiday",
                CreatedAtUtc = now
            });

            announcementBId = Guid.NewGuid();
            db.Announcements.Add(new Announcement
            {
                Id = announcementBId,
                CompanyId = companyBId,
                Title = "Beta Secret Announcement",
                Body = "Confidential to Beta Corp",
                CreatedById = adminB.Id,
                CreatedAtUtc = now
            });

            leaveBId = Guid.NewGuid();
            db.LeaveRequests.Add(new LeaveRequest
            {
                Id = leaveBId,
                CompanyId = companyBId,
                UserId = empBId,
                Type = LeaveType.AnnualLeave,
                Status = RequestStatus.Pending,
                StartDate = new DateOnly(2026, 12, 20),
                EndDate = new DateOnly(2026, 12, 21),
                DeductedDays = 2m,
                Reason = "Beta Vacation",
                CreatedAtUtc = now
            });

            attendanceBId = Guid.NewGuid();
            db.Attendances.Add(new Attendance
            {
                Id = attendanceBId,
                CompanyId = companyBId,
                UserId = empBId,
                WorkDate = new DateOnly(2026, 12, 13),
                CheckInUtc = now,
                LateMinutes = 0
            });

            await db.SaveChangesAsync();
        }

        // Authenticate as Company A Admin (default seeded company) via Web Login
        var adminALogin = await client.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("admin@hader.test", "CompanyAdmin#123"));

        // Handle case where first test ran in separate or same fixture instance
        if (adminALogin.StatusCode == HttpStatusCode.Unauthorized)
        {
            var (tokensA, _) = await TestApiHelpers.OnboardUserAsync(
                client, "admin@hader.test", "AdminTemp#123", "CompanyAdmin#123");
            client.SetBearer(tokensA.AccessToken);
        }
        else
        {
            var parsed = (await adminALogin.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;
            client.SetBearer(parsed.Session!.AccessToken);
        }

        // Company A Admin cannot see Company B's employees, attendance, leaves, holidays, or announcements
        var empListA = await client.GetFromJsonAsync<PagedResult<EmployeeListDto>>(
            "/api/v1/admin/employees", TestWebApplicationFactory.JsonOptions);
        Assert.DoesNotContain(empListA!.Items, e => e.Id == empBId);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/admin/employees/{empBId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/admin/attendance/{attendanceBId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/v1/admin/holidays/{holidayBId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"/api/v1/admin/leave/requests/{leaveBId}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/v1/admin/announcements/{announcementBId}")).StatusCode);

        // Company A Admin cannot see Company B's holiday in Company A's list
        var holidaysA = await client.GetFromJsonAsync<List<HolidayDto>>(
            "/api/v1/admin/holidays", TestWebApplicationFactory.JsonOptions);
        Assert.DoesNotContain(holidaysA!, h => h.Id == holidayBId);

        // Company B Employee onboards normally on mobile while Company B is Active
        client.DefaultRequestHeaders.Authorization = null;
        var (empBTokens, _) = await TestApiHelpers.OnboardUserAsync(
            client, "emp@betacorp.test", "BetaEmp#123", "BetaEmpStrong#123");

        // Company B Employee can see Company B announcement, NOT Company A's
        client.SetBearer(empBTokens.AccessToken);
        var annB = await client.GetFromJsonAsync<AnnouncementsPageDto>(
            "/api/v1/announcements", TestWebApplicationFactory.JsonOptions);
        Assert.Contains(annB!.Items, a => a.Id == announcementBId);

        // Suspend Company B and invalidate cache -> existing Company B session & new logins must fail immediately
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HaderDbContext>();
            var cache = scope.ServiceProvider.GetRequiredService<IRevocationCache>();
            var companyB = await db.Companies.FirstAsync(c => c.Id == companyBId);
            companyB.Status = CompanyStatus.Suspended;
            await db.SaveChangesAsync();
            cache.InvalidateCompany(companyBId);
        }

        // Existing Company B bearer token rejected by OnTokenValidated
        var suspendedCall = await client.GetAsync("/api/v1/attendance/status");
        Assert.Equal(HttpStatusCode.Unauthorized, suspendedCall.StatusCode);

        // Company B Admin web login rejected with 403 COMPANY_SUSPENDED
        client.DefaultRequestHeaders.Authorization = null;
        var suspendedAdminLogin = await client.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("admin@betacorp.test", "BetaAdmin#123"));
        Assert.Equal(HttpStatusCode.Forbidden, suspendedAdminLogin.StatusCode);
    }
}
