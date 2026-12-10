using AiStudyHub.Api.Authorization;
using AiStudyHub.Api.Common;
using AiStudyHub.Api.Data;
using AiStudyHub.Api.Domain;
using AiStudyHub.Api.Dtos;
using AiStudyHub.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiStudyHub.Api.Controllers;

[Route("api")]
public class LessonsController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILessonAccessService _access;
    private readonly IAuthorizationService _authz;

    public LessonsController(AppDbContext db, ILessonAccessService access, IAuthorizationService authz)
    {
        _db = db;
        _access = access;
        _authz = authz;
    }

    [HttpGet("lessons/{id:int}", Name = "GetLesson")]
    public async Task<ActionResult<LessonDto>> Get(int id, CancellationToken ct) => await BuildAsync(id, ct);

    private async Task<LessonDto> BuildAsync(int id, CancellationToken ct)
    {
        var lesson = await _access.GetReadableAsync(id, User, ct);
        var uid = UserId;

        var siblings = await _db.Lessons.AsNoTracking()
            .Where(l => l.CourseId == lesson.CourseId)
            .OrderBy(l => l.Order).ThenBy(l => l.Id)
            .Select(l => l.Id).ToListAsync(ct);
        var idx = siblings.IndexOf(id);
        var completed = await _db.LessonProgresses.AnyAsync(p => p.UserId == uid && p.LessonId == id, ct);
        var canEdit = (await _authz.AuthorizeAsync(User, lesson, Policies.CanEditLesson)).Succeeded;

        return new LessonDto
        {
            Id = lesson.Id,
            CourseId = lesson.CourseId,
            CourseTitle = lesson.Course.Title,
            Title = lesson.Title,
            Content = lesson.Content,
            VideoUrl = lesson.VideoUrl,
            Order = lesson.Order,
            DurationMinutes = lesson.DurationMinutes,
            IsCompleted = completed,
            PrevLessonId = idx > 0 ? siblings[idx - 1] : null,
            NextLessonId = idx >= 0 && idx < siblings.Count - 1 ? siblings[idx + 1] : null,
            CanEdit = canEdit
        };
    }

    /// <summary>Thêm bài học: cần claim Lesson.Edit + là chủ khóa học (hoặc Admin).</summary>
    [HttpPost("courses/{courseId:int}/lessons"), Authorize(Policy = Policies.LessonEditClaim)]
    public async Task<ActionResult<LessonDto>> Create(int courseId, CreateLessonDto dto, CancellationToken ct)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == courseId, ct)
            ?? throw AppException.NotFound("Không tìm thấy khóa học.");
        await EnsureAsync(course, Policies.CourseOwner);

        var order = dto.Order ?? ((await _db.Lessons.Where(l => l.CourseId == courseId).MaxAsync(l => (int?)l.Order, ct)) ?? 0) + 1;
        var lesson = new Lesson
        {
            CourseId = courseId,
            Title = dto.Title.Trim(),
            Content = dto.Content,
            VideoUrl = string.IsNullOrWhiteSpace(dto.VideoUrl) ? null : dto.VideoUrl.Trim(),
            Order = order,
            DurationMinutes = dto.DurationMinutes
        };
        _db.Lessons.Add(lesson);
        await _db.SaveChangesAsync(ct);
        return CreatedAtRoute("GetLesson", new { id = lesson.Id }, await BuildAsync(lesson.Id, ct));
    }

    /// <summary>AUTH-07: policy CanEditLesson (claim + AuthorizationHandler theo ownership/role).</summary>
    [HttpPut("lessons/{id:int}")]
    public async Task<ActionResult<LessonDto>> Update(int id, UpdateLessonDto dto, CancellationToken ct)
    {
        var lesson = await _db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw AppException.NotFound("Không tìm thấy bài học.");
        await EnsureAsync(lesson, Policies.CanEditLesson);

        lesson.Title = dto.Title.Trim();
        lesson.Content = dto.Content;
        lesson.VideoUrl = string.IsNullOrWhiteSpace(dto.VideoUrl) ? null : dto.VideoUrl.Trim();
        lesson.Order = dto.Order;
        lesson.DurationMinutes = dto.DurationMinutes;
        await _db.SaveChangesAsync(ct);
        return await BuildAsync(id, ct);
    }

    [HttpDelete("lessons/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var lesson = await _db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw AppException.NotFound("Không tìm thấy bài học.");
        await EnsureAsync(lesson, Policies.CanEditLesson);
        _db.Lessons.Remove(lesson);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Đánh dấu hoàn thành (idempotent). Chỉ học viên đã ghi danh.</summary>
    [HttpPost("lessons/{id:int}/complete"), Authorize(Policy = Policies.StudentOnly)]
    public async Task<IActionResult> Complete(int id, CancellationToken ct)
    {
        var lesson = await _access.GetReadableAsync(id, User, ct);
        var uid = UserId;
        if (!await _db.LessonProgresses.AnyAsync(p => p.UserId == uid && p.LessonId == lesson.Id, ct))
        {
            _db.LessonProgresses.Add(new LessonProgress { UserId = uid, LessonId = lesson.Id });
            try { await _db.SaveChangesAsync(ct); } catch (DbUpdateException) { /* đã có (race) => bỏ qua */ }
        }
        return NoContent();
    }

    [HttpGet("enrollments/mine"), Authorize(Policy = Policies.StudentOnly)]
    public async Task<ActionResult<List<MyCourseDto>>> MyCourses(CancellationToken ct)
    {
        var uid = UserId;
        // 1 câu SQL: đếm bài học/hoàn thành và bài tiếp theo bằng subquery, không N+1.
        var list = await _db.Enrollments.AsNoTracking()
            .Where(e => e.UserId == uid)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new MyCourseDto
            {
                CourseId = e.CourseId,
                Title = e.Course.Title,
                Thumbnail = e.Course.ThumbnailUrl,
                MentorName = e.Course.Mentor.FullName,
                EnrolledAt = e.EnrolledAt,
                TotalLessons = e.Course.Lessons.Count,
                CompletedLessons = _db.LessonProgresses.Count(p => p.UserId == uid && p.Lesson.CourseId == e.CourseId),
                NextLessonId = e.Course.Lessons
                    .Where(l => !_db.LessonProgresses.Any(p => p.UserId == uid && p.LessonId == l.Id))
                    .OrderBy(l => l.Order).Select(l => (int?)l.Id).FirstOrDefault()
            })
            .ToListAsync(ct);

        foreach (var c in list)
            c.ProgressPercent = c.TotalLessons == 0 ? 0 : c.CompletedLessons * 100 / c.TotalLessons;
        return list;
    }
}
