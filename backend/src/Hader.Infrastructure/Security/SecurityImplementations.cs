using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ClosedXML.Excel;
using Hader.Domain.Enums;

namespace Hader.Infrastructure.Security;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}

public sealed class IdentityPasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(User user, string password) =>
        _hasher.HashPassword(user, password);

    public bool VerifyPassword(User user, string passwordHash, string providedPassword) =>
        _hasher.VerifyHashedPassword(user, passwordHash, providedPassword) != PasswordVerificationResult.Failed;
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;
    private readonly IDateTimeProvider _clock;
    private readonly SymmetricSecurityKey _signingKey;

    public JwtTokenService(IOptions<JwtOptions> options, IDateTimeProvider clock)
    {
        _options = options.Value;
        _clock = clock;

        if (string.IsNullOrWhiteSpace(_options.SigningKey) || _options.SigningKey.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be configured with at least 32 characters.");
        }

        _signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
    }

    public (string Token, DateTime ExpiresAtUtc) CreateAccessToken(User user, Guid deviceId)
    {
        var now = _clock.UtcNow;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("device_id", deviceId.ToString()),
            new("session_type", SessionTypes.Mobile),
            new("token_use", TokenScopes.Access),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        if (user.CompanyId.HasValue)
        {
            claims.Add(new Claim("company_id", user.CompanyId.Value.ToString()));
        }

        var creds = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public (string Token, DateTime ExpiresAtUtc) CreateWebAccessToken(User user, Guid webSessionId)
    {
        var now = _clock.UtcNow;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("web_session_id", webSessionId.ToString()),
            new("session_type", SessionTypes.Web),
            new("token_use", TokenScopes.Access),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        if (user.CompanyId.HasValue)
        {
            claims.Add(new Claim("company_id", user.CompanyId.Value.ToString()));
        }

        var creds = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public (string Token, DateTime ExpiresAtUtc) CreateOnboardingToken(User user, string scope)
    {
        var now = _clock.UtcNow;
        var expires = now.AddMinutes(_options.OnboardingTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("token_use", scope),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var creds = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public string GenerateSecureRandomToken(int byteLength = 32)
    {
        var bytes = RandomNumberGenerator.GetBytes(byteLength);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public string HashToken(string rawValue)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawValue));
        return Convert.ToHexString(bytes);
    }
}

public sealed class EcdsaSignatureVerifier : ISignatureVerifier
{
    public bool VerifyEcdsaP256Sha256(string spkiPublicKeyBase64, string nonce, string derSignatureBase64)
    {
        if (string.IsNullOrWhiteSpace(spkiPublicKeyBase64) ||
            string.IsNullOrWhiteSpace(nonce) ||
            string.IsNullOrWhiteSpace(derSignatureBase64))
        {
            return false;
        }

        try
        {
            var publicKeyBytes = Convert.FromBase64String(spkiPublicKeyBase64.Trim());
            var signatureBytes = Convert.FromBase64String(derSignatureBase64.Trim());
            var dataBytes = Encoding.UTF8.GetBytes(nonce);

            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(publicKeyBytes, out _);
            if (ecdsa.KeySize != 256)
            {
                return false;
            }

            return ecdsa.VerifyData(dataBytes, signatureBytes, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        }
        catch
        {
            return false;
        }
    }
}

public sealed class AuditLogger : IAuditLogger
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IHaderDbContext _db;
    private readonly IDateTimeProvider _clock;

    public AuditLogger(IHaderDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task LogAsync(
        Guid? actorId,
        string action,
        string entity,
        string? entityId,
        object? oldValue,
        object? newValue,
        string? ipAddress,
        CancellationToken cancellationToken = default,
        Guid? companyId = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            ActorId = actorId,
            Action = action,
            Entity = entity,
            EntityId = entityId,
            OldValue = oldValue is null ? null : JsonSerializer.Serialize(oldValue, JsonOptions),
            NewValue = newValue is null ? null : JsonSerializer.Serialize(newValue, JsonOptions),
            IpAddress = ipAddress,
            CreatedAtUtc = _clock.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class MemoryRevocationCache : IRevocationCache
{
    private readonly IMemoryCache _cache;
    private readonly IHaderDbContext _db;

    public MemoryRevocationCache(IMemoryCache cache, IHaderDbContext db)
    {
        _cache = cache;
        _db = db;
    }

    public void InvalidateUser(Guid userId)
    {
        _cache.Remove(GetKey(userId));
        _cache.Remove(GetWebKey(userId));
    }

    public void InvalidateCompany(Guid companyId)
    {
        _cache.Remove(GetCompanyKey(companyId));
    }

    public async Task<bool> IsSessionActiveAsync(Guid userId, Guid deviceId, CancellationToken cancellationToken = default)
    {
        var key = GetKey(userId);
        if (!_cache.TryGetValue<(bool IsActive, Guid? ActiveDeviceId, Guid? CompanyId)>(key, out var entry))
        {
            var userState = await _db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.IsActive,
                    u.CompanyId,
                    ActiveDeviceId = u.Devices.Where(d => d.IsActive).Select(d => (Guid?)d.Id).FirstOrDefault()
                })
                .FirstOrDefaultAsync(cancellationToken);

            entry = userState is null
                ? (false, null, null)
                : (userState.IsActive, userState.ActiveDeviceId, userState.CompanyId);

            _cache.Set(key, entry, TimeSpan.FromSeconds(30));
        }

        if (!entry.IsActive || entry.ActiveDeviceId != deviceId)
        {
            return false;
        }

        if (entry.CompanyId.HasValue)
        {
            return await IsCompanyActiveAsync(entry.CompanyId.Value, cancellationToken);
        }

        return false;
    }

    public async Task<bool> IsWebSessionActiveAsync(Guid userId, Guid webSessionId, CancellationToken cancellationToken = default)
    {
        var key = GetWebKey(userId);
        if (!_cache.TryGetValue<(bool IsActive, Guid? CompanyId, HashSet<Guid> ActiveSessions)>(key, out var entry))
        {
            var userState = await _db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.IsActive,
                    u.CompanyId,
                    ActiveSessionIds = u.WebSessions.Where(ws => ws.IsActive).Select(ws => ws.Id).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            entry = userState is null
                ? (false, null, [])
                : (userState.IsActive, userState.CompanyId, userState.ActiveSessionIds.ToHashSet());

            _cache.Set(key, entry, TimeSpan.FromSeconds(30));
        }

        if (!entry.IsActive || !entry.ActiveSessions.Contains(webSessionId))
        {
            return false;
        }

        if (entry.CompanyId.HasValue)
        {
            return await IsCompanyActiveAsync(entry.CompanyId.Value, cancellationToken);
        }

        return true;
    }

    private async Task<bool> IsCompanyActiveAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var cKey = GetCompanyKey(companyId);
        if (_cache.TryGetValue<bool>(cKey, out var active))
        {
            return active;
        }

        var isCompanyActive = await _db.Companies
            .AsNoTracking()
            .Where(c => c.Id == companyId)
            .Select(c => c.Status == CompanyStatus.Active)
            .FirstOrDefaultAsync(cancellationToken);

        _cache.Set(cKey, isCompanyActive, TimeSpan.FromSeconds(30));
        return isCompanyActive;
    }

    private static string GetKey(Guid userId) => $"session-active:{userId}";
    private static string GetWebKey(Guid userId) => $"web-session-active:{userId}";
    private static string GetCompanyKey(Guid companyId) => $"company-active:{companyId}";
}
