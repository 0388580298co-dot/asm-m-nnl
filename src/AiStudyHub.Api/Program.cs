using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AiStudyHub.Api.Authorization;
using AiStudyHub.Api.Common;
using AiStudyHub.Api.Data;
using AiStudyHub.Api.Domain;
using AiStudyHub.Api.Services;
using AiStudyHub.Api.Services.Ai;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// ------------------------------------------------------------------ options
builder.Services.Configure<JwtOptions>(cfg.GetSection("Jwt"));
builder.Services.Configure<AiOptions>(cfg.GetSection("Ai"));
builder.Services.PostConfigure<AiOptions>(o =>
{
    // Cho phép đặt key bằng biến môi trường (không commit key vào repo).
    if (string.IsNullOrWhiteSpace(o.ApiKey))
        o.ApiKey = (o.Provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase)
            ? Environment.GetEnvironmentVariable("OPENAI_API_KEY")
            : Environment.GetEnvironmentVariable("GEMINI_API_KEY")) ?? string.Empty;
});

var jwt = cfg.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException(
        "Jwt:Key chưa cấu hình hoặc quá ngắn (>= 32 ký tự). Dùng: dotnet user-secrets set \"Jwt:Key\" \"<chuỗi ngẫu nhiên dài>\" " +
        "hoặc biến môi trường Jwt__Key.");
if (builder.Environment.IsProduction() && jwt.Key.StartsWith("DEV-ONLY", StringComparison.Ordinal))
    throw new InvalidOperationException("Không được dùng khóa JWT dev trong Production.");

// ------------------------------------------------------------------ database & identity
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(cfg.GetConnectionString("Default")));

builder.Services.AddIdentityCore<ApplicationUser>(o =>
    {
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireUppercase = true;
        o.Password.RequireNonAlphanumeric = false;
        o.User.RequireUniqueEmail = true;
        o.Lockout.AllowedForNewUsers = true;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddRoles<Microsoft.AspNetCore.Identity.IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>();

// ------------------------------------------------------------------ authentication (JWT)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; // giữ nguyên tên claim: sub, role, permission
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
        o.Events = new JwtBearerEvents
        {
            // Tài khoản bị ban có hiệu lực ngay, không phải chờ access token hết hạn.
            OnTokenValidated = async ctx =>
            {
                var id = ctx.Principal?.FindFirstValue("sub");
                var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var active = id is not null && await db.Users.AsNoTracking().AnyAsync(u => u.Id == id && u.IsActive);
                if (!active) ctx.Fail("Tài khoản không tồn tại hoặc đã bị vô hiệu hóa.");
            },
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                return ExceptionMiddleware.WriteAsync(ctx.HttpContext, 401, "Chưa đăng nhập hoặc phiên đã hết hạn.");
            },
            OnForbidden = ctx => ExceptionMiddleware.WriteAsync(ctx.HttpContext, 403, "Bạn không có quyền truy cập chức năng này.")
        };
    });

// ------------------------------------------------------------------ authorization (Role + Claims + Policy)
builder.Services.AddAuthorization(o =>
{
    // Secure by default: mọi endpoint yêu cầu đăng nhập, trừ khi có [AllowAnonymous] tường minh.
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();

    o.AddPolicy(Policies.AdminOnly, p => p.RequireRole(Roles.Admin));
    o.AddPolicy(Policies.StudentOnly, p => p.RequireRole(Roles.Student));
    o.AddPolicy(Policies.CanCreateCourse, p => p.RequireRole(Roles.Admin, Roles.Mentor));

    // Claims
    o.AddPolicy(Policies.CanPublishCourse, p => p.RequireClaim(Permissions.ClaimType, Permissions.CoursePublish));
    o.AddPolicy(Policies.LessonEditClaim, p => p.RequireClaim(Permissions.ClaimType, Permissions.LessonEdit));
    o.AddPolicy(Policies.CanViewAnalytics, p => p.RequireClaim(Permissions.ClaimType, Permissions.AnalyticsView));
    o.AddPolicy(Policies.CanViewUsers, p => p.RequireAssertion(c =>
        c.User.IsInRole(Roles.Admin) || c.User.HasClaim(Permissions.ClaimType, Permissions.StudentBan)));

    // Resource-based policies (chỉ dùng qua IAuthorizationService.AuthorizeAsync với resource tương ứng)
    o.AddPolicy(Policies.CourseOwner, p => p.RequireAuthenticatedUser().AddRequirements(new CourseOwnerRequirement()));
    o.AddPolicy(Policies.CanEditLesson, p => p
        .RequireClaim(Permissions.ClaimType, Permissions.LessonEdit)
        .AddRequirements(new LessonEditRequirement()));
    o.AddPolicy(Policies.CanBanStudent, p => p
        .RequireClaim(Permissions.ClaimType, Permissions.StudentBan)
        .AddRequirements(new BanTargetRequirement()));
});
builder.Services.AddSingleton<IAuthorizationHandler, LessonEditHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, CourseOwnerHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, BanTargetHandler>();

// ------------------------------------------------------------------ app services
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<ILessonAccessService, LessonAccessService>();
builder.Services.AddScoped<IAiAssistantService, AiAssistantService>();
builder.Services.AddSingleton<LocalTutorProvider>();
builder.Services.AddHttpClient<GeminiProvider>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddHttpClient<OpenAiProvider>(c => c.Timeout = TimeSpan.FromSeconds(60));

// ------------------------------------------------------------------ MVC, validation, swagger, cors, rate limit
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(o =>
    {
        // Lỗi validation (400) theo response chuẩn của hệ thống.
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var errors = ctx.ModelState.Where(kv => kv.Value?.Errors.Count > 0)
                .ToDictionary(kv => kv.Key, kv => kv.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
            var first = errors.Values.SelectMany(v => v).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                        ?? "Dữ liệu không hợp lệ.";
            return new BadRequestObjectResult(new ErrorResponse(first, 400, DateTime.UtcNow, errors));
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "AI Study Hub 2026 API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Dán access token (không cần chữ 'Bearer ')."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>()
    });
});

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(cfg.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>())
    .AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = (ctx, ct) => new ValueTask(ExceptionMiddleware.WriteAsync(ctx.HttpContext, 429, "Bạn thao tác quá nhanh. Vui lòng thử lại sau ít phút."));
    // Chống brute-force đăng nhập: theo IP.
    o.AddPolicy("auth", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // Chống lạm dụng AI: theo user.
    o.AddPolicy("ai", http => RateLimitPartition.GetFixedWindowLimiter(
        http.User.FindFirstValue("sub") ?? http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

var app = builder.Build();

// ------------------------------------------------------------------ pipeline
app.UseMiddleware<ExceptionMiddleware>();

app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "no-referrer";
    if (!ctx.Request.Path.StartsWithSegments("/swagger"))
        h["Content-Security-Policy"] =
            "default-src 'self'; img-src 'self' data: https:; style-src 'self' 'unsafe-inline'; script-src 'self'; frame-ancestors 'none'";
    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

// 404 JSON cho đường dẫn /api không tồn tại.
app.MapFallback("/api/{**rest}", (HttpContext ctx) => ExceptionMiddleware.WriteAsync(ctx, 404, "Không tìm thấy endpoint.")).AllowAnonymous();

if (cfg.GetValue("Database:AutoCreate", true))
{
    using var scope = app.Services.CreateScope();
    await DbSeeder.InitializeAsync(scope.ServiceProvider, cfg.GetValue("Database:Seed", true), cfg["Seed:DefaultPassword"] ?? "Study@2026");
}

app.Run();
