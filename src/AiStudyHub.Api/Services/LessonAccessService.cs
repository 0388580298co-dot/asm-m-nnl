using System.Security.Claims;
using AiStudyHub.Api.Common;
using AiStudyHub.Api.Data;
using AiStudyHub.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace AiStudyHub.Api.Services;

public interface ILessonAccessService
{
    /// <summary>Trả về lesson (kèm Course) nếu user được phép đọc; ngược lại ném 403/404.</summary>
    Task<Lesson> GetReadableAsync(int lessonId, ClaimsPrincipal user, CancellationToken ct);
}

/// <summary>
/// Quy tắc đọc nội dung bài học (chống IDOR): chủ khóa học, Admin, Moderator,
/// hoặc học viên ĐÃ ghi danh vào khóa học đã publish.
/// </summary>
public class LessonAccessService : ILessonAccessService
{
    private readonly AppDbContext _db;
    public LessonAccessService(AppDbContext db) => _db = db;

    public async Task<Lesson> GetReadableAsync(int lessonId, ClaimsPrincipal user, CancellationToken ct)
    {
        var uid = user.GetUserId() ?? throw AppException.Unauthorized();
        var lesson = await _db.Lessons.AsNoTracking().Include(l => l.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId, ct)
            ?? throw AppException.NotFound("Không tìm thấy bài học.");

        var isStaff = user.IsInRole(Roles.Admin) || user.IsInRole(Roles.Moderator);
        var isOwner = lesson.Course.MentorId == uid;
        if (isStaff || isOwner) return lesson;

        if (!lesson.Course.IsPublished) throw AppException.NotFound("Không tìm thấy bài học.");
        var enrolled = await _db.Enrollments.AnyAsync(e => e.UserId == uid && e.CourseId == lesson.CourseId, ct);
        if (!enrolled) throw AppException.Forbidden("Bạn cần ghi danh khóa học để xem bài học này.");
        return lesson;
    }
}
