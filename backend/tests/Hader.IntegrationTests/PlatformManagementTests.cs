using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Domain.Enums;

namespace Hader.IntegrationTests;

public sealed class PlatformManagementTests
{
    private static async Task<string> LoginSuperAdminAsync(HttpClient client)
    {
        var initResp = await client.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("superadmin@hader.test", "SuperAdmin#123"));
        initResp.EnsureSuccessStatusCode();
        var init = (await initResp.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;

        using var chgReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/web/change-password")
        {
            Content = JsonContent.Create(new ChangePasswordRequest(null, "SuperStrong#999"))
        };
        chgReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", init.OnboardingToken);
        (await client.SendAsync(chgReq)).EnsureSuccessStatusCode();

        var authResp = await client.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("superadmin@hader.test", "SuperStrong#999"));
        authResp.EnsureSuccessStatusCode();
        var auth = (await authResp.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;
        return auth.Session!.AccessToken;
    }

    [Fact]
    public async Task SuperAdmin_Dashboard_Companies_SuspendActivate_AdminReset_And_Analytics()
    {
        using var factory = new TestWebApplicationFactory();
        using var superClient = factory.CreateClient();
        using var companyClient = factory.CreateClient();

        var superToken = await LoginSuperAdminAsync(superClient);
        superClient.SetBearer(superToken);

        // 1. Create a company manually with 2 admins
        var createResp = await superClient.PostAsJsonAsync("/api/v1/platform/companies", new ManualCreateCompanyRequest(
            "Nile Systems",
            "Nile Systems SAE",
            "hello@nile.test",
            "+201112223334",
            "Smart Village, Giza",
            "Technology",
            new CompanyAdminProvisionInput("Karim Nabil", "karim@nile.test", null),
            new CompanyAdminProvisionInput("Laila Tarek", "laila@nile.test", null)));
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var provisioned = (await createResp.Content.ReadFromJsonAsync<CompanyProvisionResultDto>(TestWebApplicationFactory.JsonOptions))!;
        var companyId = provisioned.Company.Id;

        // Adding a 3rd admin via secondary-admin endpoint is blocked
        var extraAdmin = await superClient.PostAsJsonAsync(
            $"/api/v1/platform/companies/{companyId}/secondary-admin",
            new CompanyAdminProvisionInput("Third Admin", "third@nile.test", null));
        Assert.Equal(HttpStatusCode.Conflict, extraAdmin.StatusCode);

        // 2. Dashboard reflects real counts
        var dash = await superClient.GetFromJsonAsync<PlatformDashboardDto>(
            "/api/v1/platform/dashboard", TestWebApplicationFactory.JsonOptions);
        Assert.NotNull(dash);
        Assert.Equal(2, dash!.TotalCompanies);
        Assert.Equal(2, dash.ActiveCompanies);

        // 3. Primary admin logs in on Web and adds 1 employee
        var pLogin1 = await companyClient.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("karim@nile.test", provisioned.PrimaryAdmin.TemporaryPassword));
        var pStep = (await pLogin1.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;
        using (var chg = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/web/change-password")
        {
            Content = JsonContent.Create(new ChangePasswordRequest(null, "KarimStrong#123"))
        })
        {
            chg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", pStep.OnboardingToken);
            (await companyClient.SendAsync(chg)).EnsureSuccessStatusCode();
        }
        var pLogin2 = await companyClient.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("karim@nile.test", "KarimStrong#123"));
        var pAuth = (await pLogin2.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;
        companyClient.SetBearer(pAuth.Session!.AccessToken);

        var empCreate = await companyClient.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
            "Hossam Adel",
            "hossam@nile.test",
            null,
            UserRole.Employee,
            "QA",
            "HossamTemp#123"));
        Assert.Equal(HttpStatusCode.Created, empCreate.StatusCode);

        // 4. Company detail shows 2 admins, 1 employee, trend & activity
        var detail = await superClient.GetFromJsonAsync<PlatformCompanyDetailDto>(
            $"/api/v1/platform/companies/{companyId}", TestWebApplicationFactory.JsonOptions);
        Assert.Equal(2, detail!.Administrators.Count);
        Assert.Equal(1, detail.TotalEmployees);
        Assert.Equal(7, detail.AttendanceTrend.Count);

        // 5. Update company profile & verify analytics
        var updResp = await superClient.PutAsJsonAsync($"/api/v1/platform/companies/{companyId}",
            new UpdateCompanyProfileRequest("Nile Cloud Systems", "Nile Cloud SAE", "contact@nile.test", "+201112223335", "Giza", "Cloud"));
        Assert.Equal(HttpStatusCode.OK, updResp.StatusCode);

        var analytics = await superClient.GetFromJsonAsync<PlatformAnalyticsDto>(
            "/api/v1/platform/analytics?days=14", TestWebApplicationFactory.JsonOptions);
        Assert.Equal(14, analytics!.DailyAttendanceTrend.Count);

        // 6. Suspend company -> existing Company Admin token fails immediately; Reactivate restores access
        var suspendResp = await superClient.PostAsJsonAsync(
            $"/api/v1/platform/companies/{companyId}/suspend",
            new CompanyStatusChangeRequest("Compliance review"));
        Assert.Equal(HttpStatusCode.OK, suspendResp.StatusCode);

        var blockedAfterSuspend = await companyClient.GetAsync("/api/v1/admin/dashboard");
        Assert.Equal(HttpStatusCode.Unauthorized, blockedAfterSuspend.StatusCode);

        var reactivateResp = await superClient.PostAsJsonAsync(
            $"/api/v1/platform/companies/{companyId}/activate",
            new CompanyStatusChangeRequest());
        Assert.Equal(HttpStatusCode.OK, reactivateResp.StatusCode);

        // Re-login Company Admin after reactivation succeeds cleanly
        var pReLogin = await companyClient.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("karim@nile.test", "KarimStrong#123"));
        Assert.Equal(HttpStatusCode.OK, pReLogin.StatusCode);
        var pReAuth = (await pReLogin.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;

        // 7. Administrator management: list, reset password, prevent deactivating last active admin
        var adminsPage = await superClient.GetFromJsonAsync<PagedResult<PlatformAdminSummaryDto>>(
            $"/api/v1/platform/administrators?companyId={companyId}", TestWebApplicationFactory.JsonOptions);
        Assert.Equal(2, adminsPage!.TotalCount);

        var resetResp = await superClient.PostAsJsonAsync(
            $"/api/v1/platform/administrators/{provisioned.SecondaryAdmin.UserId}/reset-password",
            new PlatformResetAdminPasswordRequest());
        Assert.Equal(HttpStatusCode.OK, resetResp.StatusCode);
        var resetDto = (await resetResp.Content.ReadFromJsonAsync<PlatformResetAdminPasswordResultDto>(TestWebApplicationFactory.JsonOptions))!;
        Assert.False(string.IsNullOrWhiteSpace(resetDto.TemporaryPassword));

        // Deactivate secondary admin succeeds, then deactivating primary (last active) fails with 422
        Assert.Equal(HttpStatusCode.OK,
            (await superClient.PatchAsJsonAsync(
                $"/api/v1/platform/administrators/{provisioned.SecondaryAdmin.UserId}/status",
                new UpdateEmployeeStatusRequest(false))).StatusCode);

        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await superClient.PatchAsJsonAsync(
                $"/api/v1/platform/administrators/{provisioned.PrimaryAdmin.UserId}/status",
                new UpdateEmployeeStatusRequest(false))).StatusCode);

        // 8. Activity, AuditLogs & Settings overview
        var logs = await superClient.GetFromJsonAsync<PagedResult<PlatformActivityItemDto>>(
            $"/api/v1/platform/audit-logs?companyId={companyId}", TestWebApplicationFactory.JsonOptions);
        Assert.True(logs!.TotalCount >= 4);

        var settings = await superClient.GetFromJsonAsync<PlatformSettingsOverviewDto>(
            "/api/v1/platform/settings", TestWebApplicationFactory.JsonOptions);
        Assert.True(settings!.DatabaseHealthy);
        Assert.Equal(2, settings.TotalCompanies);

        // 9. Company Admin token cannot access platform endpoints (403 Forbidden)
        companyClient.SetBearer(pReAuth.Session!.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await companyClient.GetAsync("/api/v1/platform/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await companyClient.GetAsync("/api/v1/platform/companies")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await companyClient.GetAsync("/api/v1/platform/analytics")).StatusCode);
    }
}
