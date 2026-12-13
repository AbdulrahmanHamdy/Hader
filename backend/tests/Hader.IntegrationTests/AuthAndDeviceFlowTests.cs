using System.Net;
using System.Net.Http.Json;
using Hader.Application.DTOs;
using Hader.Domain.Enums;

namespace Hader.IntegrationTests;

public sealed class AuthAndDeviceFlowTests
{
    [Fact]
    public async Task SeededAdmin_FirstLogin_OnboardingAndChallengeVerification_Succeeds()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var (tokens, device) = await TestApiHelpers.OnboardUserAsync(
            client,
            "admin@hader.test",
            "AdminTemp#123",
            "NewAdminPass#999");

        using (device)
        {
            Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));
            Assert.False(string.IsNullOrWhiteSpace(tokens.RefreshToken));
            Assert.Equal(UserRole.Admin, tokens.User.Role);
        }
    }

    [Fact]
    public async Task Challenge_Expired_And_Replay_AreRejected()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var (_, device) = await TestApiHelpers.OnboardUserAsync(
            client,
            "admin@hader.test",
            "AdminTemp#123",
            "NewAdminPass#999");

        using (device)
        {
            // Issue login challenge and let it expire (> 2 minutes)
            var chResp = await client.PostAsJsonAsync("/api/v1/auth/challenge", new CreateChallengeRequest("admin@hader.test", ChallengePurpose.Login));
            chResp.EnsureSuccessStatusCode();
            var challenge1 = (await chResp.Content.ReadFromJsonAsync<ChallengeResponse>(TestWebApplicationFactory.JsonOptions))!;

            factory.Clock.Advance(TimeSpan.FromMinutes(2).Add(TimeSpan.FromSeconds(5)));

            var expiredVerify = await client.PostAsJsonAsync(
                "/api/v1/auth/verify",
                new VerifyChallengeRequest(challenge1.ChallengeId, device.SignNonce(challenge1.Nonce)));
            Assert.Equal(HttpStatusCode.Unauthorized, expiredVerify.StatusCode);

            // Issue fresh challenge, verify once, then replay
            var chResp2 = await client.PostAsJsonAsync("/api/v1/auth/challenge", new CreateChallengeRequest("admin@hader.test", ChallengePurpose.Login));
            chResp2.EnsureSuccessStatusCode();
            var challenge2 = (await chResp2.Content.ReadFromJsonAsync<ChallengeResponse>(TestWebApplicationFactory.JsonOptions))!;

            var sig = device.SignNonce(challenge2.Nonce);
            var firstVerify = await client.PostAsJsonAsync("/api/v1/auth/verify", new VerifyChallengeRequest(challenge2.ChallengeId, sig));
            firstVerify.EnsureSuccessStatusCode();

            var replayVerify = await client.PostAsJsonAsync("/api/v1/auth/verify", new VerifyChallengeRequest(challenge2.ChallengeId, sig));
            Assert.Equal(HttpStatusCode.Conflict, replayVerify.StatusCode);
        }
    }

    [Fact]
    public async Task RefreshToken_ReuseDetection_RevokesEntireTokenFamily()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var (tokens, device) = await TestApiHelpers.OnboardUserAsync(
            client,
            "admin@hader.test",
            "AdminTemp#123",
            "NewAdminPass#999");

        using (device)
        {
            var rotateResp = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(tokens.RefreshToken));
            rotateResp.EnsureSuccessStatusCode();
            var rotated = (await rotateResp.Content.ReadFromJsonAsync<AuthTokenResponse>(TestWebApplicationFactory.JsonOptions))!;

            // Replay old refresh token -> triggers reuse detection
            var reuseResp = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(tokens.RefreshToken));
            Assert.Equal(HttpStatusCode.Unauthorized, reuseResp.StatusCode);

            // Newly rotated token from same family must also be revoked
            var followUpResp = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(rotated.RefreshToken));
            Assert.Equal(HttpStatusCode.Unauthorized, followUpResp.StatusCode);
        }
    }

    [Fact]
    public async Task AdminRecoveryCode_AllowsDeviceReRegistration_AndIsSingleUse()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var (tokens, oldDevice) = await TestApiHelpers.OnboardUserAsync(
            client,
            "admin@hader.test",
            "AdminTemp#123",
            "NewAdminPass#999");

        RecoveryCodesResponse codes;
        using (oldDevice)
        {
            client.SetBearer(tokens.AccessToken);
            var regenResp = await client.PostAsync("/api/v1/admin/recovery-codes/regenerate", null);
            regenResp.EnsureSuccessStatusCode();
            codes = (await regenResp.Content.ReadFromJsonAsync<RecoveryCodesResponse>(TestWebApplicationFactory.JsonOptions))!;
            Assert.Equal(8, codes.Codes.Count);
        }

        client.DefaultRequestHeaders.Authorization = null;
        var recoveryResp = await client.PostAsJsonAsync(
            "/api/v1/auth/recovery-login",
            new RecoveryLoginRequest("admin@hader.test", "NewAdminPass#999", codes.Codes[0]));
        recoveryResp.EnsureSuccessStatusCode();
        var recLogin = (await recoveryResp.Content.ReadFromJsonAsync<LoginResponse>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal("REGISTER_DEVICE", recLogin.NextStep);

        // Reusing the same recovery code must fail
        var reuseRecovery = await client.PostAsJsonAsync(
            "/api/v1/auth/recovery-login",
            new RecoveryLoginRequest("admin@hader.test", "NewAdminPass#999", codes.Codes[0]));
        Assert.Equal(HttpStatusCode.Unauthorized, reuseRecovery.StatusCode);
    }
}
