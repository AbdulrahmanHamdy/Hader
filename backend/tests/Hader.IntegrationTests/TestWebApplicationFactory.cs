using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Enums;
using Hader.Infrastructure.Persistence;
using Hader.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Hader.IntegrationTests;

public sealed class MutableDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 13, 7, 0, 0, DateTimeKind.Utc); // 09:00 Africa/Cairo (Sunday)

    public void Advance(TimeSpan span) => UtcNow = UtcNow.Add(span);
}

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;
    private readonly string _privateStorageDir = Path.Combine(Path.GetTempPath(), $"hader-test-files-{Guid.NewGuid():N}");

    public MutableDateTimeProvider Clock { get; } = new();

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public TestWebApplicationFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "Hader.Api.Tests",
                ["Jwt:Audience"] = "Hader.Mobile.Tests",
                ["Jwt:SigningKey"] = "TestOnlySigningKey-MustBeAtLeast32CharsLong!",
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenDays"] = "14",
                ["Jwt:OnboardingTokenMinutes"] = "5",
                ["SeedAdmin:FullName"] = "Test Admin",
                ["SeedAdmin:Email"] = "admin@hader.test",
                ["SeedAdmin:TemporaryPassword"] = "AdminTemp#123",
                ["SeedPlatformAdmin:FullName"] = "Test Super Admin",
                ["SeedPlatformAdmin:Email"] = "superadmin@hader.test",
                ["SeedPlatformAdmin:TemporaryPassword"] = "SuperAdmin#123",
                ["PrivateStorage:RootPath"] = _privateStorageDir
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<HaderDbContext>>();
            services.RemoveAll<HaderDbContext>();
            services.RemoveAll<IDateTimeProvider>();

            services.AddSingleton<IDateTimeProvider>(Clock);
            services.AddDbContext<HaderDbContext>(options => options.UseSqlite(_connection));

            using var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<HaderDbContext>();
            db.Database.EnsureCreated();
            var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
            seeder.SeedAsync().GetAwaiter().GetResult();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
            if (Directory.Exists(_privateStorageDir))
            {
                Directory.Delete(_privateStorageDir, recursive: true);
            }
        }
    }
}

public sealed class DeviceKeySimulator : IDisposable
{
    private readonly ECDsa _ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    public string PublicKeySpkiBase64 => Convert.ToBase64String(_ecdsa.ExportSubjectPublicKeyInfo());

    public string SignNonce(string nonce)
    {
        var sig = _ecdsa.SignData(
            Encoding.UTF8.GetBytes(nonce),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.Rfc3279DerSequence);
        return Convert.ToBase64String(sig);
    }

    public void Dispose() => _ecdsa.Dispose();
}

public static class TestApiHelpers
{
    public static async Task<(AuthTokenResponse Tokens, DeviceKeySimulator Device)> OnboardUserAsync(
        HttpClient client,
        string email,
        string tempPassword,
        string newPassword,
        DevicePlatform platform = DevicePlatform.Android)
    {
        var loginResp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, tempPassword));
        loginResp.EnsureSuccessStatusCode();
        var login = (await loginResp.Content.ReadFromJsonAsync<LoginResponse>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal("CHANGE_PASSWORD", login.NextStep);

        using var changeReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/change-password")
        {
            Content = JsonContent.Create(new ChangePasswordRequest(null, newPassword))
        };
        changeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", login.OnboardingToken);
        var changeResp = await client.SendAsync(changeReq);
        changeResp.EnsureSuccessStatusCode();
        var change = (await changeResp.Content.ReadFromJsonAsync<ChangePasswordResponse>(TestWebApplicationFactory.JsonOptions))!;
        Assert.Equal("REGISTER_DEVICE", change.NextStep);

        var device = new DeviceKeySimulator();
        using var regReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/register-device")
        {
            Content = JsonContent.Create(new RegisterDeviceRequest(device.PublicKeySpkiBase64, platform, "Pixel 8"))
        };
        regReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", change.OnboardingToken);
        var regResp = await client.SendAsync(regReq);
        regResp.EnsureSuccessStatusCode();
        var reg = (await regResp.Content.ReadFromJsonAsync<RegisterDeviceResponse>(TestWebApplicationFactory.JsonOptions))!;

        using var verifyReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/verify")
        {
            Content = JsonContent.Create(new VerifyChallengeRequest(reg.ChallengeId, device.SignNonce(reg.Nonce)))
        };
        verifyReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", change.OnboardingToken);
        var verifyResp = await client.SendAsync(verifyReq);
        verifyResp.EnsureSuccessStatusCode();
        var tokens = (await verifyResp.Content.ReadFromJsonAsync<AuthTokenResponse>(TestWebApplicationFactory.JsonOptions))!;

        return (tokens, device);
    }

    public static void SetBearer(this HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
}
