using System.Security.Claims;
using AiStudyHub.Api.Common;
using AiStudyHub.Api.Data;
using AiStudyHub.Api.Domain;
using AiStudyHub.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace AiStudyHub.Api.Services;

public interface ICourseService
{
    Task<PagedResult<CourseListItemDto>> ListAsync(CourseQuery q, CancellationToken ct);
    Task<PagedResult<CourseListItemDto>> ListMineAsync(string mentorId, int page, int pageSize, CancellationToken ct);
    Task<CourseResponseDto> GetAsync(int id, ClaimsPrincipal user, CancellationToken ct);
}

public class CourseService : ICourseService
{
    private readonly AppDbContext _db;
    public CourseService(AppDbContext db) => _db = db;

    /// <summary>
    /// Tối ưu (API-04/05):
    ///  - AsNoTracking: truy vấn chỉ đọc.
    ///  - Select projection vào DTO: chỉ lấy cột cần thiết, không over-fetch (không kéo Description/Lessons).
    ///  - TotalStudents là subquery COUNT trong CÙNG một câu SQL => không N+1.
    ///  - Phân trang Skip/Take ở DB, pageSize bị chặn tối đa 50.
    /// </summary>
    public async Task<PagedResult<CourseListItemDto>> ListAsync(CourseQuery q, CancellationToken ct)
    {
        var (page, size) = Normalize(q.Page, q.PageSize);
        var query = _db.Courses.AsNoTracking().Where(c => c.IsPublished);

        if (!string.IsNullOrWhiteSpace(q.Keyword))
        {
            var kw = q.Keyword.Trim();
            if (kw.Length > 100) kw = kw[..100];
            query = query.Where(c => c.Title.Contains(kw));
        }
        if (q.CategoryId.HasValue) query = query.Where(c => c.CategoryId == q.CategoryId.Value);
        if (q.Level.HasValue) query = query.Where(c => c.Level == q.Level.Value);

        query = (q.Sort ?? "newest").ToLowerInvariant() switch
        {
            "rating" => query.OrderByDescending(c => c.RatingAverage).ThenByDescending(c => c.RatingCount).ThenByDescending(c => c.Id),
            "popular" => query.OrderByDescending(c => c.Enrollments.Count).ThenByDescending(c => c.Id),
            _ => query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
        };

        var total = await query.CountAsync(ct);
        var items = await Project(query.Skip((page - 1) * size).Take(size)).ToListAsync(ct);
        return PagedResult<CourseListItemDto>.Create(items, page, size, total);
    }

    public async Task<PagedResult<CourseListItemDto>> ListMineAsync(string mentorId, int page, int pageSize, CancellationToken ct)
    {
        var (p, size) = Normalize(page, pageSize);
        var query = _db.Courses.AsNoTracking().Where(c => c.MentorId == mentorId).OrderByDescending(c => c.CreatedAt);
        var total = await query.CountAsync(ct);
        var items = await Project(query.Skip((p - 1) * size).Take(size)).ToListAsync(ct);
        return PagedResult<CourseListItemDto>.Create(items, p, size, total);
    }

    public async Task<CourseResponseDto> GetAsync(int id, ClaimsPrincipal user, CancellationToken ct)
    {
        var uid = user.GetUserId() ?? string.Empty; // "" khi ẩn danh => các EXISTS trả false
        var isStaff = user.IsInRole(Roles.Admin) || user.IsInRole(Roles.Moderator);

        // Một câu SQL duy nhất (projection lồng nhau), không Include thừa.
        var dto = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CourseResponseDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                ThumbnailUrl = c.ThumbnailUrl,
                Price = c.Price,
                Level = c.Level,
                CategoryId = c.CategoryId,
                Category = c.Category.Name,
                MentorId = c.MentorId,
                MentorName = c.Mentor.FullName,
                MentorBio = c.Mentor.Bio,
                IsPublished = c.IsPublished,
                CreatedAt = c.CreatedAt,
                RatingAverage = c.RatingAverage,
                RatingCount = c.RatingCount,
                TotalStudents = c.Enrollments.Count,
                TotalLessons = c.Lessons.Count,
                IsOwner = c.MentorId == uid,
                IsEnrolled = c.Enrollments.Any(e => e.UserId == uid),
                Lessons = c.Lessons.OrderBy(l => l.Order).Select(l => new LessonSummaryDto
                {
                    Id = l.Id,
                    Title = l.Title,
                    Order = l.Order,
                    DurationMinutes = l.DurationMinutes,
                    IsCompleted = _db.LessonProgresses.Any(p => p.UserId == uid && p.LessonId == l.Id)
                }).ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (dto is null) throw AppException.NotFound("Không tìm thấy khóa học.");

        // Khóa học chưa publish chỉ chủ khóa học/Admin/Moderator xem được (404 để không lộ sự tồn tại).
        if (!dto.IsPublished && !dto.IsOwner && !isStaff) throw AppException.NotFound("Không tìm thấy khóa học.");
        return dto;
    }

    private static IQueryable<CourseListItemDto> Project(IQueryable<Course> q) => q.Select(c => new CourseListItemDto
    {
        Id = c.Id,
        Title = c.Title,
        Thumbnail = c.ThumbnailUrl,
        MentorName = c.Mentor.FullName,
        TotalStudents = c.Enrollments.Count,
        Level = c.Level,
        Price = c.Price,
        Category = c.Category.Name,
        RatingAverage = c.RatingAverage,
        IsPublished = c.IsPublished
    });

    private static (int page, int size) Normalize(int page, int size) =>
        (Math.Max(1, page), Math.Clamp(size <= 0 ? 9 : size, 1, 50));
}
