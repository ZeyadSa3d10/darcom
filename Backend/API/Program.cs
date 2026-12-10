using System.Text;
using System.Threading.RateLimiting;
using System.Security.Claims;
using System.Globalization;
using API.Hubs;
using API.Middleware;
using API.Security;
using Application;
using Application.BackgroundJobs;
using Application.Common;
using Hangfire;
using Application.Security;
using Application.Services;
using Application.Storage;
using Application.Stores;
using Application.Validators;
using Domain.Entities;
using FluentValidation;
using Infrastructure.BackgroundJobs;
using Infrastructure.Notifications;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Seed;
using Infrastructure.Persistence.Stores;
using Infrastructure.Security;
using Infrastructure.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
// Uses only explicitly configured reverse proxies; X-Forwarded-* from arbitrary clients is ignored.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 2 * 1024 * 1024);
builder.Services.Configure<FormOptions>(options =>
{
    // The generic media endpoint accepts 20 MiB documents plus multipart overhead.
    options.MultipartBodyLengthLimit = 22 * 1024 * 1024;
    options.MultipartHeadersLengthLimit = 16 * 1024;
    options.ValueLengthLimit = 64 * 1024;
});

// Controllers (kept thin â€” business logic lives in Application/Infrastructure).
builder.Services.AddControllers();
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddDataProtection();

var knownProxyAddresses = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];
if (knownProxyAddresses.Length > 0)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        foreach (var address in knownProxyAddresses)
        {
            if (!System.Net.IPAddress.TryParse(address, out var ip))
                throw new InvalidOperationException($"ForwardedHeaders:KnownProxies contains invalid IP '{address}'.");
            options.KnownProxies.Add(ip);
        }
    });
}

// SQL Server via EF Core. Connection string from configuration (never hard-coded).
builder.Services.AddDbContext<DarcomDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// ASP.NET Core Identity configured with custom User/Role (int PKs preserving existing Users/Roles tables)
// and legacy PBKDF2 hash compatibility for smooth password upgrade.
builder.Services.AddScoped<IPasswordHasher<User>, LegacyCompatiblePasswordHasher>();
builder.Services.AddIdentityCore<User>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = false;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 8;
})
.AddRoles<Role>()
.AddEntityFrameworkStores<DarcomDbContext>()
.AddSignInManager<SignInManager<User>>()
.AddDefaultTokenProviders();

// Auth / OTP / SMTP / Google options (bound from configuration / env / user-secrets).
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Section));
builder.Services.Configure<EmailOtpOptions>(builder.Configuration.GetSection(EmailOtpOptions.Section));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.Section));
builder.Services.Configure<GoogleAuthOptions>(builder.Configuration.GetSection(GoogleAuthOptions.Section));
builder.Services.Configure<RentalAvailabilityOptions>(builder.Configuration.GetSection(RentalAvailabilityOptions.Section));

builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPropertyService, PropertyService>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();
builder.Services.AddScoped<IRequestService, RequestService>();
builder.Services.AddScoped<ISellerService, SellerService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IInquiryService, InquiryService>();
builder.Services.AddScoped<IMediaService, MediaService>();
builder.Services.AddScoped<IAuthStore, AuthStore>();
builder.Services.AddScoped<IPropertyStore, PropertyStore>();
builder.Services.AddScoped<IRequestStore, RequestStore>();
builder.Services.AddScoped<IEngagementStore, EngagementStore>();
builder.Services.AddScoped<IAdminStore, AdminStore>();
builder.Services.AddScoped<IAuditWriter, AuditWriter>();
builder.Services.AddScoped<IOtpService, OtpService>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<IEmailOtpService, EmailOtpService>();
builder.Services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
builder.Services.AddHttpClient<IGoogleOAuthService, GoogleOAuthService>();

// MediatR + CQRS + FluentValidation Pipeline + SignalR Real-Time Admin Notifications
builder.Services.AddApplicationLayer();
builder.Services.AddHangfireInfrastructure(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.AddScoped<IAdminRealtimeNotifier, AdminNotificationDispatcher>();
builder.Services.AddScoped<IRealtimeHubPublisher, SignalRAdminHubPublisher>();
builder.Services.AddSingleton<IPrivateDocumentStorage>(_ =>
    new PrivateDocumentStorage(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "private-documents")));
builder.Services.AddScoped<ISiteContentService, SiteContentService>();
builder.Services.AddScoped<ISiteContentStore, SiteContentStore>();

// Object storage (website.md #22). Swapping Local â†’ Cloudinary/S3/Azure is a
// Storage:Provider config change plus a new IStorageProvider class â€” no business-logic rewrite.
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.Section));
builder.Services.PostConfigure<StorageOptions>(o =>
{
    if (!Path.IsPathRooted(o.LocalPath))
        o.LocalPath = Path.Combine(builder.Environment.ContentRootPath, o.LocalPath);
});
builder.Services.AddSingleton<IStorageProvider>(sp =>
{
    var provider = builder.Configuration.GetValue("Storage:Provider", "Local");
    return provider switch
    {
        "Local" => new LocalStorageProvider(
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<StorageOptions>>()),
        _ => throw new InvalidOperationException(
            $"Unknown Storage:Provider '{provider}'. Supported: Local (add Cloudinary/S3/Azure classes to use them).")
    };
});

// Validators and MediatR handlers/behaviors are registered via AddApplicationLayer().

// Swagger / OpenAPI with JWT Bearer support.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Darcom API", Version = "v1" });
    var bearerScheme = new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    };
    c.AddSecurityDefinition("Bearer", bearerScheme);
    c.AddSecurityRequirement(_ => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer")] = new List<string>()
    });
});

// CORS â€” origins come from configuration, never hard-coded.
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:5173" };
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials());
});

// Endpoint policies include the remote IP and, after bearer authentication, trusted user ID.
void AddConfiguredRateLimitPolicy(RateLimiterOptions options, string policyName, int defaultPermitLimit, int defaultWindowSeconds)
{
    var policySection = builder.Configuration.GetSection($"RateLimiting:Policies:{policyName}");
    var permitLimit = Math.Max(1, policySection.GetValue("PermitLimit", defaultPermitLimit));
    var windowSeconds = Math.Max(1, policySection.GetValue("WindowSeconds", defaultWindowSeconds));
    options.AddPolicy(policyName, httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContext.User.FindFirstValue("sub")
            ?? "anonymous";
        var key = userId == "anonymous" ? $"{policyName}:ip:{ip}" : $"{policyName}:user:{userId}";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromSeconds(windowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
}

builder.Services.AddRateLimiter(options =>
{
    var globalSection = builder.Configuration.GetSection("RateLimiting:Global");
    var globalPermitLimit = Math.Max(1, globalSection.GetValue("PermitLimit", 1200));
    var globalWindowSeconds = Math.Max(1, globalSection.GetValue("WindowSeconds", 60));
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter($"global-ip:{ip}", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = globalPermitLimit,
            Window = TimeSpan.FromSeconds(globalWindowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
    AddConfiguredRateLimitPolicy(options, "api-read", 300, 60);
    AddConfiguredRateLimitPolicy(options, "auth", 30, 60);
    AddConfiguredRateLimitPolicy(options, "login", 10, 300);
    AddConfiguredRateLimitPolicy(options, "admin-login", 5, 300);
    AddConfiguredRateLimitPolicy(options, "registration", 5, 3600);
    AddConfiguredRateLimitPolicy(options, "otp-send", 5, 600);
    AddConfiguredRateLimitPolicy(options, "otp-verify", 10, 300);
    AddConfiguredRateLimitPolicy(options, "password-reset", 5, 3600);
    AddConfiguredRateLimitPolicy(options, "refresh", 30, 3600);
    AddConfiguredRateLimitPolicy(options, "public-write", 10, 60);
    AddConfiguredRateLimitPolicy(options, "booking-write", 10, 60);
    AddConfiguredRateLimitPolicy(options, "review-write", 5, 3600);
    AddConfiguredRateLimitPolicy(options, "favorite-write", 60, 60);
    AddConfiguredRateLimitPolicy(options, "admin-write", 120, 60);
    AddConfiguredRateLimitPolicy(options, "media-write", 20, 60);
    options.OnRejected = async (context, ct) =>
    {
        var http = context.HttpContext;
        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        http.Response.ContentType = "application/json";
        var retrySeconds = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
            ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
            : 60;
        http.Response.Headers.RetryAfter = retrySeconds.ToString(CultureInfo.InvariantCulture);
        http.RequestServices.GetService<ILoggerFactory>()?.CreateLogger("RateLimiter")
            .LogWarning("Rate limit exceeded for {Method} {Path}; TraceId {TraceId}",
                http.Request.Method, http.Request.Path, http.TraceIdentifier);
        await http.Response.WriteAsJsonAsync(
            ApiResponse.Fail("Too many requests. Please retry after the Retry-After interval."), ct);
    };
});

// JWT Bearer Authentication
var jwtKey = builder.Configuration["JWT:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException(
        "JWT:Key is not configured. Set it via environment variables or user-secrets â€” never commit secrets.");
}
if (jwtKey.Contains("SET_VIA_ENV", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Replace the JWT:Key placeholder with a deployment secret.");
if (!string.IsNullOrWhiteSpace(jwtKey))
{
    if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
        throw new InvalidOperationException("JWT:Key must contain at least 32 UTF-8 bytes for HS256.");
    if (string.IsNullOrWhiteSpace(builder.Configuration["JWT:Issuer"])
        || string.IsNullOrWhiteSpace(builder.Configuration["JWT:Audience"]))
        throw new InvalidOperationException("JWT:Issuer and JWT:Audience must both be configured.");

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            ValidIssuer = builder.Configuration["JWT:Issuer"],
            ValidAudience = builder.Configuration["JWT:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
}

var app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (!app.Environment.IsDevelopment() && app.Configuration.GetValue("Security:RequireHttps", true))
{
    app.Use(async (context, next) =>
    {
        // ForwardedHeaders runs first and only honors X-Forwarded-Proto from configured proxies.
        if (!context.Request.IsHttps)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(
                ApiResponse.Fail("HTTPS is required."), context.RequestAborted);
            return;
        }

        await next();
    });
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    // HTTPS is terminated at the VPS reverse proxy (Nginx) â€” HSTS only,
    // no in-app HTTPS redirection to avoid proxy redirect loops.
    app.UseHsts();
}

app.UseRouting();
app.UseCors("Frontend");

// Local-dev object storage served at /uploads (prod: CDN / cloud URLs instead).
var uploadsRoot = Path.Combine(app.Environment.ContentRootPath, "uploads");
Directory.CreateDirectory(uploadsRoot);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsRoot),
    RequestPath = "/uploads"
});

app.UseAuthentication();
app.UseMiddleware<DatabaseAuthorizationMiddleware>();
app.UseRateLimiter();
app.UseAuthorization();

var hangfireOpts = app.Configuration.GetSection(HangfireOptions.Section).Get<HangfireOptions>() ?? new HangfireOptions();
if (hangfireOpts.Enabled && hangfireOpts.EnableDashboard)
{
    app.UseHangfireDashboard("/hangfire", new DashboardOptions
    {
        DashboardTitle = "Darcom Background Jobs",
        DisplayStorageConnectionString = false,
        Authorization = [new HangfireAdminDashboardAuthorizationFilter()],
        IsReadOnlyFunc = _ => hangfireOpts.ReadOnlyDashboardInProduction && !app.Environment.IsDevelopment()
    });
}

app.MapControllers();
app.MapHub<AdminNotificationHub>("/hubs/admin-notifications");

// PHASE-01 seed (migrate + seed lookups/admin/demo data when enabled).
if (builder.Configuration.GetValue("SeedOnStartup", false))
{
    try
    {
        await DataSeeder.SeedAsync(app.Services, builder.Configuration,
            app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Seeder"));
    }
    catch (Exception ex)
    {
        app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Seeder")
            .LogError(ex, "Database seeding failed.");
    }
}

app.Run();
