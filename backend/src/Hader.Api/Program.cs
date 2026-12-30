using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Hader.Api.Middleware;
using Hader.Api.Security;
using Hader.Application;
using Hader.Application.Common;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Infrastructure;
using Hader.Infrastructure.Notifications;
using Hader.Infrastructure.Persistence;
using Hader.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.SigningKey) && o.SigningKey.Length >= 32,
        "Jwt:SigningKey must be configured (via User Secrets or Environment Variables) with at least 32 characters.")
    .ValidateOnStart();

builder.Services.Configure<SeedAdminOptions>(builder.Configuration.GetSection(SeedAdminOptions.SectionName));
builder.Services.Configure<SeedPlatformAdminOptions>(builder.Configuration.GetSection(SeedPlatformAdminOptions.SectionName));
builder.Services.Configure<FirebaseOptions>(builder.Configuration.GetSection(FirebaseOptions.SectionName));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
builder.Services.AddHttpClient<IPushNotificationSender, FcmPushNotificationSender>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, HttpContextTenantContext>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("HaderWeb", policy =>
    {
        var origins = allowedOrigins.Length > 0
            ? allowedOrigins
            : ["http://localhost:5173", "http://127.0.0.1:5173"];

        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddApplication();

var useCustomDbForTests = builder.Environment.IsEnvironment("Testing");
builder.Services.AddInfrastructure(builder.Configuration, useCustomDbOptions: useCustomDbForTests);

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>, IDateTimeProvider>((options, jwtOpts, clock) =>
    {
        var jwtOptions = jwtOpts.Value;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(15),
            LifetimeValidator = (notBefore, expires, _, _) =>
            {
                var now = clock.UtcNow;
                var skew = TimeSpan.FromSeconds(15);
                if (notBefore.HasValue && notBefore.Value > now.Add(skew))
                {
                    return false;
                }

                if (expires.HasValue && expires.Value <= now.Subtract(skew))
                {
                    return false;
                }

                return true;
            },
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                var tokenUse = ctx.Principal?.FindFirstValue("token_use");
                if (tokenUse == TokenScopes.Access)
                {
                    var userId = ctx.Principal?.TryGetUserId();
                    if (!userId.HasValue)
                    {
                        ctx.Fail("Missing user claim.");
                        return;
                    }

                    var cache = ctx.HttpContext.RequestServices.GetRequiredService<IRevocationCache>();
                    var sessionType = ctx.Principal?.GetSessionType();

                    if (sessionType == SessionTypes.Web)
                    {
                        var webSessionId = ctx.Principal?.TryGetWebSessionId();
                        if (!webSessionId.HasValue)
                        {
                            ctx.Fail("Missing web session claim.");
                            return;
                        }

                        var activeWeb = await cache.IsWebSessionActiveAsync(userId.Value, webSessionId.Value, ctx.HttpContext.RequestAborted);
                        if (!activeWeb)
                        {
                            ctx.Fail("Web session or company has been revoked or suspended.");
                        }
                        return;
                    }

                    var deviceId = ctx.Principal?.TryGetDeviceId();
                    if (!deviceId.HasValue)
                    {
                        ctx.Fail("Missing device claim.");
                        return;
                    }

                    var active = await cache.IsSessionActiveAsync(userId.Value, deviceId.Value, ctx.HttpContext.RequestAborted);
                    if (!active)
                    {
                        ctx.Fail("User, device, or company session has been revoked or suspended.");
                    }
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthPolicies.AuthenticatedAccess, policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("token_use", TokenScopes.Access)
              .RequireClaim("company_id"));

    options.AddPolicy(AuthPolicies.MobileAuthenticatedAccess, policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("token_use", TokenScopes.Access)
              .RequireClaim("session_type", SessionTypes.Mobile)
              .RequireClaim("company_id"));

    options.AddPolicy(AuthPolicies.EmployeeOnly, policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("token_use", TokenScopes.Access)
              .RequireClaim("session_type", SessionTypes.Mobile)
              .RequireClaim("company_id")
              .RequireRole("Employee"));

    options.AddPolicy(AuthPolicies.AdminOnly, policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("token_use", TokenScopes.Access)
              .RequireClaim("company_id")
              .RequireRole("Admin"));

    options.AddPolicy(AuthPolicies.PlatformSuperAdminOnly, policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("token_use", TokenScopes.Access)
              .RequireClaim("session_type", SessionTypes.Web)
              .RequireRole("PlatformSuperAdmin")
              .RequireAssertion(ctx => !ctx.User.HasClaim(c => c.Type == "company_id")));

    options.AddPolicy(AuthPolicies.OnboardingChangePassword, policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("token_use", TokenScopes.OnboardingChangePassword));

    options.AddPolicy(AuthPolicies.OnboardingRegisterDevice, policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("token_use", TokenScopes.OnboardingRegisterDevice));

    options.AddPolicy(AuthPolicies.ChangePasswordAny, policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("token_use", TokenScopes.Access, TokenScopes.OnboardingChangePassword));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "application/problem+json";
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = "Rate limit exceeded. Please try again shortly.",
            Instance = context.HttpContext.Request.Path
        };
        problem.Extensions["errorCode"] = ErrorCodes.RateLimitExceeded;
        await context.HttpContext.Response.WriteAsJsonAsync(problem, token);
    };

    options.AddPolicy("auth-strict", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Environment.IsEnvironment("Testing") ? 1000 : 12,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.User.TryGetUserId()?.ToString()
                          ?? httpContext.Connection.RemoteIpAddress?.ToString()
                          ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Environment.IsEnvironment("Testing") ? 5000 : 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
    options.Preload = true;
});

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo { Title = "Hader Attendance API", Version = "v1" });
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header
        });
        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                },
                Array.Empty<string>()
            }
        });
    });
}

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHsts();
}

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    if (context.Request.Path.StartsWithSegments("/api/v1/auth"))
    {
        context.Response.Headers["Cache-Control"] = "no-store";
    }

    await next();
});

app.UseCors("HaderWeb");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<HaderDbContext>();
    await db.Database.MigrateAsync();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.SeedAsync();
}

app.Run();

public partial class Program;
