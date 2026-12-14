using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Hader.Application.DTOs;
using Hader.Domain.Enums;

namespace Hader.IntegrationTests;

public sealed class AnnouncementFlowTests
{
    private static readonly byte[] MinimalPng =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
    ];

    private static readonly byte[] MinimalPdf =
    [
        0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34
    ];

    [Fact]
    public async Task Announcements_Rbac_ImageValidation_PinOrder_Expiry_ReadTracking_And_Delete()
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
                "Hana Omar", "hana@hader.test", null, UserRole.Employee, "HR", "EmpTemp#123"));
            empResp.EnsureSuccessStatusCode();

            var (empTokens, empDevice) = await TestApiHelpers.OnboardUserAsync(
                empClient, "hana@hader.test", "EmpTemp#123", "NewEmpPass#999");

            using (empDevice)
            {
                empClient.SetBearer(empTokens.AccessToken);

                // 1) Employee cannot create announcements (403)
                var forbiddenForm = new MultipartFormDataContent
                {
                    { new StringContent("Unauthorized"), "Title" },
                    { new StringContent("Body text"), "Body" },
                    { new StringContent("false"), "IsPinned" }
                };
                var rbacResp = await empClient.PostAsync("/api/v1/admin/announcements", forbiddenForm);
                Assert.Equal(HttpStatusCode.Forbidden, rbacResp.StatusCode);

                // 2) Admin upload of PDF as announcement image is rejected (only JPG/PNG allowed)
                var invalidImageForm = new MultipartFormDataContent
                {
                    { new StringContent("Bad Image"), "Title" },
                    { new StringContent("Trying PDF in image endpoint"), "Body" },
                    { new StringContent("false"), "IsPinned" }
                };
                var pdfContent = new ByteArrayContent(MinimalPdf);
                pdfContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
                invalidImageForm.Add(pdfContent, "Image", "doc.pdf");
                var badResp = await adminClient.PostAsync("/api/v1/admin/announcements", invalidImageForm);
                Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);

                // 3) Admin creates regular announcement first, then pinned announcement with valid PNG
                var regularForm = new MultipartFormDataContent
                {
                    { new StringContent("Holiday Notice"), "Title" },
                    { new StringContent("Office closed next Friday."), "Body" },
                    { new StringContent("false"), "IsPinned" },
                    { new StringContent(factory.Clock.UtcNow.AddDays(2).ToString("O")), "ExpiresAtUtc" }
                };
                var regularCreate = await adminClient.PostAsync("/api/v1/admin/announcements", regularForm);
                Assert.Equal(HttpStatusCode.Created, regularCreate.StatusCode);
                var regular = (await regularCreate.Content.ReadFromJsonAsync<AnnouncementDto>(TestWebApplicationFactory.JsonOptions))!;

                var pinnedForm = new MultipartFormDataContent
                {
                    { new StringContent("Safety Policy Update"), "Title" },
                    { new StringContent("Please review updated safety guidelines."), "Body" },
                    { new StringContent("true"), "IsPinned" }
                };
                var pngContent = new ByteArrayContent(MinimalPng);
                pngContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                pinnedForm.Add(pngContent, "Image", "policy.png");
                var pinnedCreate = await adminClient.PostAsync("/api/v1/admin/announcements", pinnedForm);
                Assert.Equal(HttpStatusCode.Created, pinnedCreate.StatusCode);
                var pinned = (await pinnedCreate.Content.ReadFromJsonAsync<AnnouncementDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.True(pinned.HasImage);

                // Employee received push/in-app notification for announcements
                var notifs = (await empClient.GetFromJsonAsync<NotificationsPageDto>(
                    "/api/v1/notifications", TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(2, notifs.UnreadCount);
                Assert.Contains(notifs.Items, n => n.Type == NotificationType.AnnouncementPublished);

                // 4) Employee lists announcements -> pinned comes first, unreadCount = 2
                var list = (await empClient.GetFromJsonAsync<AnnouncementsPageDto>(
                    "/api/v1/announcements", TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(2, list.TotalCount);
                Assert.Equal(2, list.UnreadCount);
                Assert.Equal(pinned.Id, list.Items[0].Id);
                Assert.False(list.Items[0].IsRead);

                // 5) Image download includes nosniff and PNG bytes
                var imgResp = await empClient.GetAsync($"/api/v1/announcements/{pinned.Id}/image");
                imgResp.EnsureSuccessStatusCode();
                Assert.Equal("nosniff", imgResp.Headers.GetValues("X-Content-Type-Options").Single());
                var bytes = await imgResp.Content.ReadAsByteArrayAsync();
                Assert.Equal(MinimalPng, bytes);

                // 6) Employee marks pinned read -> unreadCount becomes 1
                var readResp = await empClient.PostAsync($"/api/v1/announcements/{pinned.Id}/read", null);
                readResp.EnsureSuccessStatusCode();
                var afterRead = (await empClient.GetFromJsonAsync<AnnouncementsPageDto>(
                    "/api/v1/announcements", TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(1, afterRead.UnreadCount);
                Assert.True(afterRead.Items[0].IsRead);

                // 7) Advance clock past regular expiry (and refresh 15-min access tokens) -> hidden from employees, visible in admin
                factory.Clock.Advance(TimeSpan.FromDays(3));
                var empRefreshResp = await empClient.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(empTokens.RefreshToken));
                empRefreshResp.EnsureSuccessStatusCode();
                var empRefreshed = (await empRefreshResp.Content.ReadFromJsonAsync<AuthTokenResponse>(TestWebApplicationFactory.JsonOptions))!;
                empClient.SetBearer(empRefreshed.AccessToken);

                var adminRefreshResp = await adminClient.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(adminTokens.RefreshToken));
                adminRefreshResp.EnsureSuccessStatusCode();
                var adminRefreshed = (await adminRefreshResp.Content.ReadFromJsonAsync<AuthTokenResponse>(TestWebApplicationFactory.JsonOptions))!;
                adminClient.SetBearer(adminRefreshed.AccessToken);

                var afterExpiryEmp = (await empClient.GetFromJsonAsync<AnnouncementsPageDto>(
                    "/api/v1/announcements", TestWebApplicationFactory.JsonOptions))!;
                Assert.Single(afterExpiryEmp.Items);
                Assert.Equal(0, afterExpiryEmp.UnreadCount);

                var adminList = (await adminClient.GetFromJsonAsync<AnnouncementsPageDto>(
                    "/api/v1/admin/announcements?includeExpired=true", TestWebApplicationFactory.JsonOptions))!;
                Assert.Equal(2, adminList.TotalCount);
                Assert.Contains(adminList.Items, a => a.Id == regular.Id && a.IsExpired);

                // 8) Admin updates pinned (remove image + unpin) then deletes it
                var updateForm = new MultipartFormDataContent
                {
                    { new StringContent("Updated Title"), "Title" },
                    { new StringContent("Updated Body"), "Body" },
                    { new StringContent("false"), "IsPinned" },
                    { new StringContent("true"), "RemoveImage" }
                };
                var updResp = await adminClient.PutAsync($"/api/v1/admin/announcements/{pinned.Id}", updateForm);
                updResp.EnsureSuccessStatusCode();
                var updated = (await updResp.Content.ReadFromJsonAsync<AnnouncementDto>(TestWebApplicationFactory.JsonOptions))!;
                Assert.False(updated.HasImage);
                Assert.False(updated.IsPinned);

                var delResp = await adminClient.DeleteAsync($"/api/v1/admin/announcements/{pinned.Id}");
                Assert.Equal(HttpStatusCode.NoContent, delResp.StatusCode);

                var empAfterDelete = (await empClient.GetFromJsonAsync<AnnouncementsPageDto>(
                    "/api/v1/announcements", TestWebApplicationFactory.JsonOptions))!;
                Assert.Empty(empAfterDelete.Items);
            }
        }
    }
}
