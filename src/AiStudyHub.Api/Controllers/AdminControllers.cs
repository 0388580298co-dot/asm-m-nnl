using AiStudyHub.Api.Authorization;
using AiStudyHub.Api.Common;
using AiStudyHub.Api.Data;
using AiStudyHub.Api.Domain;
using AiStudyHub.Api.Dtos;
using AiStudyHub.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiStudyHub.Api.Controllers;

[Route("api/categories")]
public class CategoriesController : ApiControllerBase
{
    private readonly AppDbContext _db;
    public CategoriesController(AppDbContext db) => _db = db;

    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<List<CategoryDto>>> List(CancellationToken ct) =>
        await _db.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name }).ToListAsync(ct);
}

[Route("api/users")]
public class UsersController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ITokenService _tokens;
    private readonly ILogger<UsersController> _logger;

    public UsersController(AppDbContext db, UserManager<ApplicationUser> users, ITokenService tokens, ILogger<UsersController> logger)
    {
        _db = db;
        _users = users;
        _tokens = tokens;
        _logger = logger;
    }

    /// <summary>Admin xem mọi user; Moderator (claim Student.Ban) chỉ thấy Student.</summary>
    [HttpGet, Authorize(Policy = Policies.CanViewUsers)]
    public async Task<ActionResult<PagedResult<AdminUserDto>>> List(
        [FromQuery] string? keyword, [FromQuery] string? role,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        if (!User.IsInRole(Roles.Admin)) role = Roles.Student; // phạm vi dữ liệu của Moderator

        var query = _db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(u => u.FullName.Contains(kw) || u.Email!.Contains(kw));
        }
        if (!string.IsNullOrWhiteSpace(role))
        {
            var roleId = await _db.Roles.Where(r => r.Name == role).Select(r => r.Id).FirstOrDefaultAsync(ct);
            query = query.Where(u => _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(u => u.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new AdminUserDto
            {
                Id = u.Id,
                Email = u.Email!,
                FullName = u.FullName,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                // correlated subquery: lấy role trong cùng 1 câu SQL (không N+1)
                Role = _db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name).FirstOrDefault()
            }).ToListAsync(ct);

        return PagedResult<AdminUserDto>.Create(items, page, pageSize, total);
    }

    [HttpPost("{id}/ban")]
    public Task<IActionResult> Ban(string id, CancellationToken ct) => SetActiveAsync(id, false, ct);

    [HttpPost("{id}/unban")]
    public Task<IActionResult> Unban(string id, CancellationToken ct) => SetActiveAsync(id, true, ct);

    /// <summary>Chỉ Admin. Không tự đổi role của chính mình (tránh mất quyền Admin cuối cùng).</summary>
    [HttpPut("{id}/role"), Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> SetRole(string id, SetRoleDto dto, CancellationToken ct)
    {
        if (!Roles.All.Contains(dto.Role)) throw AppException.BadRequest("Role không hợp lệ.");
        if (id == UserId) throw AppException.BadRequest("Bạn không thể tự đổi vai trò của chính mình.");

        var user = await _users.FindByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy người dùng.");
        var current = await _users.GetRolesAsync(user);
        if (current.Count > 0) (await _users.RemoveFromRolesAsync(user, current)).ThrowIfFailed();
        (await _users.AddToRoleAsync(user, dto.Role)).ThrowIfFailed();
        await PermissionSync.SyncAsync(_users, user, dto.Role);
        await _tokens.RevokeAllForUserAsync(user.Id, ct); // buộc cấp lại token với role/claim mới

        _logger.LogWarning("Admin {Admin} set role of {User} to {Role}", UserId, id, dto.Role);
        return NoContent();
    }

    private async Task<IActionResult> SetActiveAsync(string id, bool active, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy người dùng.");
        var role = (await _users.GetRolesAsync(user)).FirstOrDefault();
        // Policy resource-based: claim Student.Ban + BanTargetHandler (không ban Admin/chính mình, Moderator chỉ ban Student).
        await EnsureAsync(new BanTarget(user.Id, role), Policies.CanBanStudent);

        user.IsActive = active;
        (await _users.UpdateAsync(user)).ThrowIfFailed();
        if (!active) await _tokens.RevokeAllForUserAsync(user.Id, ct);

        _logger.LogWarning("User {Actor} set IsActive={Active} for {Target}", UserId, active, id);
        return NoContent();
    }
}

[Route("api/analytics")]
public class AnalyticsController : ApiControllerBase
{
    private readonly AppDbContext _db;
    public AnalyticsController(AppDbContext db) => _db = db;

    /// <summary>Claim Analytics.View. Mentor chỉ thấy số liệu khóa học của mình; Admin/Moderator thấy toàn hệ thống.</summary>
    [HttpGet("overview"), Authorize(Policy = Policies.CanViewAnalytics)]
    public async Task<ActionResult<AnalyticsDto>> Overview(CancellationToken ct)
    {
        var uid = UserId;
        var global = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Moderator);

        var courses = _db.Courses.AsNoTracking().AsQueryable();
        if (!global) courses = courses.Where(c => c.MentorId == uid);
        var enrollments = _db.Enrollments.AsNoTracking().Where(e => global || e.Course.MentorId == uid);

        var from = DateTime.UtcNow.Date.AddDays(-6);
        var dto = new AnalyticsDto
        {
            Scope = global ? "all" : "mine",
            TotalCourses = await courses.CountAsync(ct),
            PublishedCourses = await courses.CountAsync(c => c.IsPublished, ct),
            TotalLessons = await _db.Lessons.AsNoTracking().CountAsync(l => global || l.Course.MentorId == uid, ct),
            TotalEnrollments = await enrollments.CountAsync(ct)
        };

        dto.TopCourses = await courses.OrderByDescending(c => c.Enrollments.Count).ThenBy(c => c.Id).Take(5)
            .Select(c => new TopCourseDto { Id = c.Id, Title = c.Title, Students = c.Enrollments.Count, Rating = c.RatingAverage })
            .ToListAsync(ct);

        var byDay = await enrollments.Where(e => e.EnrolledAt >= from)
            .GroupBy(e => e.EnrolledAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);
        for (var i = 0; i < 7; i++)
        {
            var d = from.AddDays(i);
            dto.EnrollmentsLast7Days.Add(new DailyCountDto
            {
                Date = d.ToString("yyyy-MM-dd"),
                Count = byDay.FirstOrDefault(x => x.Day == d)?.Count ?? 0
            });
        }

        if (global)
        {
            dto.TotalUsers = await _db.Users.CountAsync(ct);
            dto.BannedUsers = await _db.Users.CountAsync(u => !u.IsActive, ct);
        }

        if (User.IsInRole(Roles.Admin))
        {
            var since = DateTime.UtcNow.AddDays(-30);
            var logs = _db.AiUsageLogs.AsNoTracking().Where(l => l.CreatedAt >= since);
            var agg = await logs.GroupBy(l => 1).Select(g => new
            {
                Requests = g.Count(),
                Failures = g.Count(l => !l.Success),
                Tokens = g.Sum(l => (long)(l.PromptTokens + l.CompletionTokens)),
                Latency = g.Average(l => (double)l.DurationMs)
            }).FirstOrDefaultAsync(ct);
            dto.Ai = new AiUsageSummaryDto
            {
                Requests30Days = agg?.Requests ?? 0,
                Failures30Days = agg?.Failures ?? 0,
                Tokens30Days = agg?.Tokens ?? 0,
                AvgLatencyMs = Math.Round(agg?.Latency ?? 0, 0)
            };
        }
        return dto;
    }
}
