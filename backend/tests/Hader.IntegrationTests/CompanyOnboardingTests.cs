using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Hader.IntegrationTests;

public sealed class CompanyOnboardingTests
{
    private sealed class FakeEmailSender : IEmailSender
    {
        public List<(string To, string Subject, string Body)> Sent { get; } = [];

        public Task<bool> SendAsync(
            string toEmail,
            string subject,
            string plainTextBody,
            CancellationToken cancellationToken = default)
        {
            Sent.Add((toEmail, subject, plainTextBody));
            return Task.FromResult(true);
        }
    }

    private static async Task<string> LoginSuperAdminWebAsync(HttpClient client)
    {
        var initResp = await client.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("superadmin@hader.test", "SuperAdmin#123"));
        initResp.EnsureSuccessStatusCode();
        var init = (await initResp.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;

        if (init.NextStep == "CHANGE_PASSWORD")
        {
            using var chgReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/web/change-password")
            {
                Content = JsonContent.Create(new ChangePasswordRequest(null, "SuperStrong#999"))
            };
            chgReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", init.OnboardingToken);
            var chgResp = await client.SendAsync(chgReq);
            chgResp.EnsureSuccessStatusCode();

            var authResp = await client.PostAsJsonAsync(
                "/api/v1/auth/web/login",
                new LoginRequest("superadmin@hader.test", "SuperStrong#999"));
            authResp.EnsureSuccessStatusCode();
            var auth = (await authResp.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;
            return auth.Session!.AccessToken;
        }

        return init.Session!.AccessToken;
    }

    [Fact]
    public async Task PublicRegistration_Approval_DuplicatePrevention_And_BothAdminsCanLogin()
    {
        var emailSender = new FakeEmailSender();
        using var baseFactory = new TestWebApplicationFactory();
        using var factory = baseFactory.WithWebHostBuilder(b =>
        {
            b.ConfigureServices(services =>
            {
                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender>(emailSender);
            });
        });

        using var publicClient = factory.CreateClient();
        using var superClient = factory.CreateClient();

        // 1. Public submission with same email for primary and secondary fails validation
        var sameAdminResp = await publicClient.PostAsJsonAsync("/api/v1/public/company-registrations",
            new PublicCompanyRegistrationRequest(
                "Delta Tech",
                null,
                "hello@deltatech.test",
                "+201001112233",
                "Cairo, Egypt",
                "Software",
                null,
                "Omar Ali",
                "same@deltatech.test",
                null,
                "Mona Adel",
                "same@deltatech.test",
                null));
        Assert.Equal(HttpStatusCode.BadRequest, sameAdminResp.StatusCode);

        // 2. Valid public submission creates Pending request without activating a company
        var submitResp = await publicClient.PostAsJsonAsync("/api/v1/public/company-registrations",
            new PublicCompanyRegistrationRequest(
                "Delta Tech",
                "Delta Tech LLC",
                "hello@deltatech.test",
                "+201001112233",
                "Cairo, Egypt",
                "Software",
                "50 employees",
                "Omar Ali",
                "omar@deltatech.test",
                "+201000000001",
                "Mona Adel",
                "mona@deltatech.test",
                "+201000000002"));
        Assert.Equal(HttpStatusCode.Created, submitResp.StatusCode);
        var receipt = (await submitResp.Content.ReadFromJsonAsync<PublicCompanyRegistrationReceiptDto>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal(RegistrationRequestStatus.Pending, receipt.Status);

        // 3. Duplicate Pending submission is rejected
        var dupResp = await publicClient.PostAsJsonAsync("/api/v1/public/company-registrations",
            new PublicCompanyRegistrationRequest(
                "Delta Tech",
                null,
                "hello@deltatech.test",
                null, null, null, null,
                "Another Primary",
                "other1@deltatech.test",
                null,
                "Another Secondary",
                "other2@deltatech.test",
                null));
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

        // 4. Admins created on approval don't exist before approval -> login fails
        var preApprovalLogin = await publicClient.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("omar@deltatech.test", "Anything#123"));
        Assert.Equal(HttpStatusCode.Unauthorized, preApprovalLogin.StatusCode);

        // 5. Authenticate Super Admin and verify pending list & approval
        var superToken = await LoginSuperAdminWebAsync(superClient);
        superClient.SetBearer(superToken);

        var pendingPage = await superClient.GetFromJsonAsync<PagedResult<CompanyRegistrationRequestDto>>(
            "/api/v1/platform/registration-requests?status=Pending", TestWebApplicationFactory.JsonOptions);
        Assert.Contains(pendingPage!.Items, r => r.Id == receipt.Id);

        var approveResp = await superClient.PostAsJsonAsync(
            $"/api/v1/platform/registration-requests/{receipt.Id}/approve",
            new ApproveRegistrationRequest(TimeZoneId: "Africa/Cairo"));
        Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
        var provisioned = (await approveResp.Content.ReadFromJsonAsync<CompanyProvisionResultDto>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal(CompanyStatus.Active, provisioned.Company.Status);
        Assert.Equal(AdminTier.Primary, provisioned.PrimaryAdmin.AdminTier);
        Assert.Equal(AdminTier.Secondary, provisioned.SecondaryAdmin.AdminTier);
        Assert.True(provisioned.PrimaryAdmin.EmailDelivered);
        Assert.True(provisioned.SecondaryAdmin.EmailDelivered);
        Assert.Equal(2, emailSender.Sent.Count);

        // 6. Double approval is blocked with 409 Conflict
        var secondApprove = await superClient.PostAsJsonAsync(
            $"/api/v1/platform/registration-requests/{receipt.Id}/approve",
            new ApproveRegistrationRequest());
        Assert.Equal(HttpStatusCode.Conflict, secondApprove.StatusCode);

        // 7. Primary Admin can onboard & access Web Dashboard; Secondary Admin can onboard independently on Mobile
        using var primaryClient = factory.CreateClient();
        var primaryInit = await primaryClient.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("omar@deltatech.test", provisioned.PrimaryAdmin.TemporaryPassword));
        Assert.Equal(HttpStatusCode.OK, primaryInit.StatusCode);
        var primaryWeb = (await primaryInit.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal("CHANGE_PASSWORD", primaryWeb.NextStep);

        using (var chgReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/web/change-password")
        {
            Content = JsonContent.Create(new ChangePasswordRequest(null, "OmarStrong#123"))
        })
        {
            chgReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", primaryWeb.OnboardingToken);
            (await primaryClient.SendAsync(chgReq)).EnsureSuccessStatusCode();
        }

        var primaryLoginOk = await primaryClient.PostAsJsonAsync(
            "/api/v1/auth/web/login",
            new LoginRequest("omar@deltatech.test", "OmarStrong#123"));
        var primaryAuth = (await primaryLoginOk.Content.ReadFromJsonAsync<WebLoginResponse>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal(provisioned.Company.Id, primaryAuth.Session!.User.CompanyId);
        Assert.Equal(AdminTier.Primary, primaryAuth.Session.User.AdminTier);

        using var secondaryClient = factory.CreateClient();
        var (secondaryTokens, _) = await TestApiHelpers.OnboardUserAsync(
            secondaryClient,
            "mona@deltatech.test",
            provisioned.SecondaryAdmin.TemporaryPassword,
            "MonaStrong#123");
        Assert.Equal(UserRole.Admin, secondaryTokens.User.Role);
        Assert.Equal(provisioned.Company.Id, secondaryTokens.User.CompanyId);
        Assert.Equal(AdminTier.Secondary, secondaryTokens.User.AdminTier);
    }

    [Fact]
    public async Task ManualCreateCompany_And_RejectionFlow_EnforcePermissionsAndValidation()
    {
        var emailSender = new FakeEmailSender();
        using var baseFactory = new TestWebApplicationFactory();
        using var factory = baseFactory.WithWebHostBuilder(b =>
        {
            b.ConfigureServices(services =>
            {
                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender>(emailSender);
            });
        });

        using var client = factory.CreateClient();

        // Company Admin must NOT be allowed to call Platform endpoints
        var (companyAdminTokens, _) = await TestApiHelpers.OnboardUserAsync(
            client, "admin@hader.test", "AdminTemp#123", "CompanyAdmin#123");
        client.SetBearer(companyAdminTokens.AccessToken);

        var forbiddenCreate = await client.PostAsJsonAsync("/api/v1/platform/companies", new ManualCreateCompanyRequest(
            "Gamma Co",
            null,
            "info@gamma.test",
            null, null, null,
            new CompanyAdminProvisionInput("G1", "g1@gamma.test", null),
            new CompanyAdminProvisionInput("G2", "g2@gamma.test", null)));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        // Super Admin creates company manually with 2 admins
        using var superClient = factory.CreateClient();
        var superToken = await LoginSuperAdminWebAsync(superClient);
        superClient.SetBearer(superToken);

        var manualResp = await superClient.PostAsJsonAsync("/api/v1/platform/companies", new ManualCreateCompanyRequest(
            "Gamma Logistics",
            "Gamma Logistics SAE",
            "ops@gamma.test",
            "+201223334444",
            "Alexandria, Egypt",
            "Logistics",
            new CompanyAdminProvisionInput("Tarek Hassan", "tarek@gamma.test", null),
            new CompanyAdminProvisionInput("Nour Sami", "nour@gamma.test", null)));
        Assert.Equal(HttpStatusCode.Created, manualResp.StatusCode);
        var created = (await manualResp.Content.ReadFromJsonAsync<CompanyProvisionResultDto>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal("gamma-logistics", created.Company.Slug);
        Assert.Equal(CompanyStatus.Active, created.Company.Status);
        Assert.Equal(2, emailSender.Sent.Count);

        // Submit public request and reject it with a mandatory reason -> allows re-submission afterward
        using var pubClient = factory.CreateClient();
        var subResp = await pubClient.PostAsJsonAsync("/api/v1/public/company-registrations",
            new PublicCompanyRegistrationRequest(
                "Omega Foods",
                null,
                "hello@omega.test",
                null, null, null, null,
                "Ali", "ali@omega.test", null,
                "Sara", "sara@omega.test", null));
        Assert.Equal(HttpStatusCode.Created, subResp.StatusCode);
        var reqDto = (await subResp.Content.ReadFromJsonAsync<PublicCompanyRegistrationReceiptDto>(TestWebApplicationFactory.JsonOptions))!;

        var rejectResp = await superClient.PostAsJsonAsync(
            $"/api/v1/platform/registration-requests/{reqDto.Id}/reject",
            new RejectRequestDto("Incomplete legal registration details."));
        Assert.Equal(HttpStatusCode.OK, rejectResp.StatusCode);
        var rejected = (await rejectResp.Content.ReadFromJsonAsync<CompanyRegistrationRequestDto>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal(RegistrationRequestStatus.Rejected, rejected.Status);
        Assert.Equal("Incomplete legal registration details.", rejected.RejectionReason);

        // Re-submission for previously rejected company is permitted
        var resubmitResp = await pubClient.PostAsJsonAsync("/api/v1/public/company-registrations",
            new PublicCompanyRegistrationRequest(
                "Omega Foods",
                "Omega Foods SAE",
                "hello@omega.test",
                null, null, null, null,
                "Ali", "ali@omega.test", null,
                "Sara", "sara@omega.test", null));
        Assert.Equal(HttpStatusCode.Created, resubmitResp.StatusCode);
    }
}
