using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hader.Application.Common;
using Hader.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hader.Infrastructure.Notifications;

public sealed class FcmPushNotificationSender : IPushNotificationSender
{
    private const string MessagingScope = "https://www.googleapis.com/auth/firebase.messaging";
    private const string TokenEndpoint = "https://oauth2.googleapis.com/token";

    private readonly HttpClient _httpClient;
    private readonly FirebaseOptions _options;
    private readonly ILogger<FcmPushNotificationSender> _logger;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    private string? _cachedAccessToken;
    private DateTimeOffset _cachedTokenExpiry = DateTimeOffset.MinValue;
    private (string ProjectId, string ClientEmail, string PrivateKey)? _resolvedCreds;
    private bool _credsLoaded;

    public FcmPushNotificationSender(
        HttpClient httpClient,
        IOptions<FirebaseOptions> options,
        ILogger<FcmPushNotificationSender> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<PushSendResult> SendAsync(
        string fcmToken,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fcmToken))
        {
            return new PushSendResult(false, false);
        }

        var creds = ResolveCredentials();
        if (creds is null)
        {
            _logger.LogDebug("Firebase push skipped because Firebase credentials are not configured.");
            return new PushSendResult(false, false);
        }

        try
        {
            var accessToken = await GetAccessTokenAsync(creds.Value, cancellationToken);
            if (string.IsNullOrEmpty(accessToken))
            {
                return new PushSendResult(false, false);
            }

            var endpoint = $"https://fcm.googleapis.com/v1/projects/{Uri.EscapeDataString(creds.Value.ProjectId)}/messages:send";
            var payload = new
            {
                message = new
                {
                    token = fcmToken,
                    notification = new { title, body },
                    data = data ?? new Dictionary<string, string>(),
                    android = new { priority = "high" }
                }
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return new PushSendResult(true, false);
            }

            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await _tokenLock.WaitAsync(cancellationToken);
                try
                {
                    _cachedAccessToken = null;
                    _cachedTokenExpiry = DateTimeOffset.MinValue;
                }
                finally
                {
                    _tokenLock.Release();
                }
            }

            var isUnregistered = response.StatusCode == HttpStatusCode.NotFound
                || responseBody.Contains("UNREGISTERED", StringComparison.OrdinalIgnoreCase);

            _logger.LogWarning(
                "FCM send returned status {StatusCode}. Unregistered={IsUnregistered}",
                (int)response.StatusCode,
                isUnregistered);

            return new PushSendResult(false, isUnregistered);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Unexpected exception while sending FCM push notification.");
            return new PushSendResult(false, false);
        }
    }

    private (string ProjectId, string ClientEmail, string PrivateKey)? ResolveCredentials()
    {
        if (_credsLoaded)
        {
            return _resolvedCreds;
        }

        string? projectId = _options.ProjectId;
        string? clientEmail = _options.ClientEmail;
        string? privateKey = _options.PrivateKey;

        if (!string.IsNullOrWhiteSpace(_options.ServiceAccountPath))
        {
            var fullPath = Path.IsPathRooted(_options.ServiceAccountPath)
                ? _options.ServiceAccountPath
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, _options.ServiceAccountPath));

            if (File.Exists(fullPath))
            {
                try
                {
                    var json = File.ReadAllText(fullPath);
                    var doc = JsonSerializer.Deserialize<ServiceAccountJson>(json);
                    if (doc is not null)
                    {
                        if (string.IsNullOrWhiteSpace(projectId)) projectId = doc.ProjectId;
                        if (string.IsNullOrWhiteSpace(clientEmail)) clientEmail = doc.ClientEmail;
                        if (string.IsNullOrWhiteSpace(privateKey)) privateKey = doc.PrivateKey;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to read Firebase service account file at configured path.");
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(projectId) &&
            !string.IsNullOrWhiteSpace(clientEmail) &&
            !string.IsNullOrWhiteSpace(privateKey))
        {
            _resolvedCreds = (
                projectId.Trim(),
                clientEmail.Trim(),
                privateKey.Replace("\\n", "\n", StringComparison.Ordinal));
        }

        _credsLoaded = true;
        return _resolvedCreds;
    }

    private async Task<string?> GetAccessTokenAsync(
        (string ProjectId, string ClientEmail, string PrivateKey) creds,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        if (!string.IsNullOrEmpty(_cachedAccessToken) && _cachedTokenExpiry > now.AddMinutes(2))
        {
            return _cachedAccessToken;
        }

        await _tokenLock.WaitAsync(ct);
        try
        {
            now = DateTimeOffset.UtcNow;
            if (!string.IsNullOrEmpty(_cachedAccessToken) && _cachedTokenExpiry > now.AddMinutes(2))
            {
                return _cachedAccessToken;
            }

            var iat = now.ToUnixTimeSeconds();
            var exp = now.AddHours(1).ToUnixTimeSeconds();

            var headerJson = JsonSerializer.Serialize(new { alg = "RS256", typ = "JWT" });
            var claimsJson = JsonSerializer.Serialize(new
            {
                iss = creds.ClientEmail,
                scope = MessagingScope,
                aud = TokenEndpoint,
                iat,
                exp
            });

            var signingInput = $"{Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson))}.{Base64UrlEncode(Encoding.UTF8.GetBytes(claimsJson))}";

            using var rsa = RSA.Create();
            rsa.ImportFromPem(creds.PrivateKey);
            var sigBytes = rsa.SignData(
                Encoding.UTF8.GetBytes(signingInput),
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);

            var assertion = $"{signingInput}.{Base64UrlEncode(sigBytes)}";

            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                ["assertion"] = assertion
            });

            using var response = await _httpClient.PostAsync(TokenEndpoint, content, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to acquire Firebase OAuth2 access token. Status={StatusCode}", (int)response.StatusCode);
                return null;
            }

            var body = await response.Content.ReadAsStringAsync(ct);
            var tokenDoc = JsonSerializer.Deserialize<OAuthTokenResponse>(body);
            if (tokenDoc is null || string.IsNullOrWhiteSpace(tokenDoc.AccessToken))
            {
                return null;
            }

            _cachedAccessToken = tokenDoc.AccessToken;
            var expiresIn = tokenDoc.ExpiresIn > 60 ? tokenDoc.ExpiresIn : 3600;
            _cachedTokenExpiry = now.AddSeconds(expiresIn);
            return _cachedAccessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    private static string Base64UrlEncode(byte[] input)
    {
        return Convert.ToBase64String(input)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private sealed class ServiceAccountJson
    {
        [JsonPropertyName("project_id")]
        public string? ProjectId { get; set; }

        [JsonPropertyName("client_email")]
        public string? ClientEmail { get; set; }

        [JsonPropertyName("private_key")]
        public string? PrivateKey { get; set; }
    }

    private sealed class OAuthTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}
