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
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("device_id", deviceId.ToString()),
            new Claim("token_use", TokenScopes.Access),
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
        CancellationToken cancellationToken = default)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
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
    }

    public async Task<bool> IsSessionActiveAsync(Guid userId, Guid deviceId, CancellationToken cancellationToken = default)
    {
        var key = GetKey(userId);
        if (_cache.TryGetValue<(bool IsActive, Guid? ActiveDeviceId)>(key, out var cached))
        {
            return cached.IsActive && cached.ActiveDeviceId == deviceId;
        }

        var userState = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.IsActive,
                ActiveDeviceId = u.Devices.Where(d => d.IsActive).Select(d => (Guid?)d.Id).FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var entry = userState is null
            ? (false, (Guid?)null)
            : (userState.IsActive, userState.ActiveDeviceId);

        _cache.Set(key, entry, TimeSpan.FromSeconds(30));
        return entry.Item1 && entry.Item2 == deviceId;
    }

    private static string GetKey(Guid userId) => $"session-active:{userId}";
}
