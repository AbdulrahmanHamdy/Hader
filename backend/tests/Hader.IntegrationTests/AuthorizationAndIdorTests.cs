using System.Net;
using System.Net.Http.Json;
using Hader.Application.DTOs;
using Hader.Domain.Enums;

namespace Hader.IntegrationTests;

public sealed class AuthorizationAndIdorTests
{
    [Fact]
    public async Task Rbac_EmployeeCannotAccessAdmin_AdminCannotCheckIn()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        // Unauthenticated blocked
        var unauth = await client.GetAsync("/api/v1/attendance/status");
        Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

        var (adminTokens, adminDevice) = await TestApiHelpers.OnboardUserAsync(
            client, "admin@hader.test", "AdminTemp#123", "NewAdminPass#999");

        using (adminDevice)
        {
            client.SetBearer(adminTokens.AccessToken);

            // Admin blocked from employee attendance endpoint
            var adminCheckStatus = await client.GetAsync("/api/v1/attendance/status");
            Assert.Equal(HttpStatusCode.Forbidden, adminCheckStatus.StatusCode);

            // Create an employee
            var empResp = await client.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
                "Sara Ahmed", "sara@hader.test", null, UserRole.Employee, "Engineer", "EmpTemp#123"));
            empResp.EnsureSuccessStatusCode();
        }

        client.DefaultRequestHeaders.Authorization = null;
        var (empTokens, empDevice) = await TestApiHelpers.OnboardUserAsync(
            client, "sara@hader.test", "EmpTemp#123", "NewEmpPass#999");

        using (empDevice)
        {
            client.SetBearer(empTokens.AccessToken);

            // Employee blocked from admin endpoints
            var adminDashboard = await client.GetAsync("/api/v1/admin/dashboard");
            Assert.Equal(HttpStatusCode.Forbidden, adminDashboard.StatusCode);

            var adminEmployees = await client.GetAsync("/api/v1/admin/employees");
            Assert.Equal(HttpStatusCode.Forbidden, adminEmployees.StatusCode);

            var empStatus = await client.GetAsync("/api/v1/attendance/status");
            empStatus.EnsureSuccessStatusCode();
        }
    }

    [Fact]
    public async Task DeactivatingEmployee_ImmediatelyRevokesAccessAndRefreshTokens()
    {
        using var factory = new TestWebApplicationFactory();
        using var adminClient = factory.CreateClient();
        using var empClient = factory.CreateClient();

        var (adminTokens, adminDevice) = await TestApiHelpers.OnboardUserAsync(
            adminClient, "admin@hader.test", "AdminTemp#123", "NewAdminPass#999");

        Guid empId;
        using (adminDevice)
        {
            adminClient.SetBearer(adminTokens.AccessToken);
            var createResp = await adminClient.PostAsJsonAsync("/api/v1/admin/employees", new CreateEmployeeRequest(
                "Omar Ali", "omar@hader.test", null, UserRole.Employee, "Analyst", "EmpTemp#123"));
            createResp.EnsureSuccessStatusCode();
            var created = (await createResp.Content.ReadFromJsonAsync<EmployeeDetailDto>(TestWebApplicationFactory.JsonOptions))!;
            empId = created.Id;

            var (empTokens, empDevice) = await TestApiHelpers.OnboardUserAsync(
                empClient, "omar@hader.test", "EmpTemp#123", "NewEmpPass#999");

            using (empDevice)
            {
                empClient.SetBearer(empTokens.AccessToken);
                var okBefore = await empClient.GetAsync("/api/v1/attendance/status");
                okBefore.EnsureSuccessStatusCode();

                // Admin deactivates employee
                var deactivateResp = await adminClient.PatchAsJsonAsync(
                    $"/api/v1/admin/employees/{empId}/status",
                    new UpdateEmployeeStatusRequest(false));
                deactivateResp.EnsureSuccessStatusCode();

                // Existing access token must be rejected immediately
                var blockedAfter = await empClient.GetAsync("/api/v1/attendance/status");
                Assert.Equal(HttpStatusCode.Unauthorized, blockedAfter.StatusCode);

                // Refresh token must also be revoked
                var refreshBlocked = await empClient.PostAsJsonAsync(
                    "/api/v1/auth/refresh",
                    new RefreshTokenRequest(empTokens.RefreshToken));
                Assert.Equal(HttpStatusCode.Unauthorized, refreshBlocked.StatusCode);
            }
        }
    }
}
