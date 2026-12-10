using AiStudyHub.Api.Common;
using AiStudyHub.Api.Data;
using AiStudyHub.Api.Domain;
using AiStudyHub.Api.Dtos;
using AiStudyHub.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiStudyHub.Api.Controllers;

[Route("api/courses")]
public class CoursesController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICourseService _courses;

    public CoursesController(AppDbContext db, ICourseService courses)
    {
        _db = db;
        _courses = courses;
    }

    /// <summary>GET /api/courses?keyword=ai&amp;level=beginner&amp;categoryId=1&amp;sort=rating&amp;page=1&amp;pageSize=9</summary>
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<PagedResult<CourseListItemDto>>> List([FromQuery] CourseQuery query, CancellationToken ct) =>
        await _courses.ListAsync(query, ct);

    [HttpGet("mine"), Authorize(Policy = Policies.CanCreateCourse)]
    public async Task<ActionResult<PagedResult<CourseListItemDto>>> Mine(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await _courses.ListMineAsync(UserId, page, pageSize, ct);

    [HttpGet("{id:int}", Name = "GetCourse"), AllowAnonymous]
    public async Task<ActionResult<CourseResponseDto>> Get(int id, CancellationToken ct) =>
        await _courses.GetAsync(id, User, ct);

    [HttpPost, Authorize(Policy = Policies.CanCreateCourse)]
    public async Task<ActionResult<CourseResponseDto>> Create(CreateCourseDto dto, CancellationToken ct)
    {
        await EnsureCategoryAsync(dto.CategoryId, ct);
        var course = new Course
        {
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            ThumbnailUrl = string.IsNullOrWhiteSpace(dto.ThumbnailUrl) ? null : dto.ThumbnailUrl.Trim(),
            Price = dto.Price,
            Level = dto.Level!.Value,
            CategoryId = dto.CategoryId,
            MentorId = UserId,          // luôn lấy từ token, không nhận từ client
            IsPublished = false
        };
        _db.Courses.Add(course);
        await _db.SaveChangesAsync(ct);
        var result = await _courses.GetAsync(course.Id, User, ct);
        return CreatedAtRoute("GetCourse", new { id = course.Id }, result);
    }

    [HttpPut("{id:int}"), Authorize(Policy = Policies.CanCreateCourse)]
    public async Task<ActionResult<CourseResponseDto>> Update(int id, UpdateCourseDto dto, CancellationToken ct)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw AppException.NotFound("Không tìm thấy khóa học.");
        await EnsureAsync(course, Policies.CourseOwner);
        await EnsureCategoryAsync(dto.CategoryId, ct);

        course.Title = dto.Title.Trim();
        course.Description = dto.Description?.Trim();
        course.ThumbnailUrl = string.IsNullOrWhiteSpace(dto.ThumbnailUrl) ? null : dto.ThumbnailUrl.Trim();
        course.Price = dto.Price;
        course.Level = dto.Level!.Value;
        course.CategoryId = dto.CategoryId;
        course.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await _courses.GetAsync(id, User, ct);
    }

    [HttpDelete("{id:int}"), Authorize(Policy = Policies.CanCreateCourse)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw AppException.NotFound("Không tìm thấy khóa học.");
        await EnsureAsync(course, Policies.CourseOwner);
        if (await _db.Enrollments.AnyAsync(e => e.CourseId == id, ct))
            throw AppException.Conflict("Khóa học đã có học viên. Hãy gỡ xuất bản thay vì xóa.");
        _db.Courses.Remove(course);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>AUTH-06: cần claim Course.Publish + là chủ khóa học (hoặc Admin).</summary>
    [HttpPost("{id:int}/publish"), Authorize(Policy = Policies.CanPublishCourse)]
    public Task<ActionResult<CourseResponseDto>> Publish(int id, CancellationToken ct) => SetPublishedAsync(id, true, ct);

    [HttpPost("{id:int}/unpublish"), Authorize(Policy = Policies.CanPublishCourse)]
    public Task<ActionResult<CourseResponseDto>> Unpublish(int id, CancellationToken ct) => SetPublishedAsync(id, false, ct);

    [HttpPost("{id:int}/enroll"), Authorize(Policy = Policies.StudentOnly)]
    public async Task<IActionResult> Enroll(int id, CancellationToken ct)
    {
        var uid = UserId;
        var published = await _db.Courses.AsNoTracking().AnyAsync(c => c.Id == id && c.IsPublished, ct);
        if (!published) throw AppException.NotFound("Không tìm thấy khóa học.");
        if (await _db.Enrollments.AnyAsync(e => e.UserId == uid && e.CourseId == id, ct))
            throw AppException.Conflict("Bạn đã ghi danh khóa học này.");

        _db.Enrollments.Add(new Enrollment { UserId = uid, CourseId = id });
        try { await _db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { throw AppException.Conflict("Bạn đã ghi danh khóa học này."); } // race: unique index
        return StatusCode(StatusCodes.Status201Created, new { courseId = id, enrolled = true });
    }

    [HttpGet("{id:int}/reviews"), AllowAnonymous]
    public async Task<ActionResult<List<ReviewDto>>> Reviews(int id, CancellationToken ct)
    {
        // Include + filtered Include + ThenInclude: nạp 20 review mới nhất cùng User trong 1 query.
        var course = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == id && c.IsPublished)
            .Include(c => c.Reviews.OrderByDescending(r => r.CreatedAt).Take(20))
                .ThenInclude(r => r.User)
            .FirstOrDefaultAsync(ct) ?? throw AppException.NotFound("Không tìm thấy khóa học.");

        return course.Reviews.Select(r => new ReviewDto
        {
            Id = r.Id,
            UserName = r.User.FullName,
            Stars = r.Stars,
            Comment = r.Comment,
            CreatedAt = r.CreatedAt
        }).ToList();
    }

    [HttpPost("{id:int}/reviews")]
    public async Task<IActionResult> AddReview(int id, CreateReviewDto dto, CancellationToken ct)
    {
        var uid = UserId;
        if (!await _db.Enrollments.AnyAsync(e => e.UserId == uid && e.CourseId == id, ct))
            throw AppException.Forbidden("Chỉ học viên đã ghi danh mới được đánh giá.");

        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.CourseId == id && r.UserId == uid, ct);
        if (review is null) _db.Reviews.Add(new Review { CourseId = id, UserId = uid, Stars = dto.Stars, Comment = dto.Comment?.Trim() });
        else { review.Stars = dto.Stars; review.Comment = dto.Comment?.Trim(); }
        await _db.SaveChangesAsync(ct);

        // Cập nhật rating tổng hợp bằng 1 truy vấn aggregate.
        var agg = await _db.Reviews.Where(r => r.CourseId == id)
            .GroupBy(r => 1).Select(g => new { Avg = g.Average(r => (double)r.Stars), Count = g.Count() })
            .FirstAsync(ct);
        await _db.Courses.Where(c => c.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(c => c.RatingAverage, Math.Round(agg.Avg, 2))
            .SetProperty(c => c.RatingCount, agg.Count), ct);
        return NoContent();
    }

    // ----------------------------------------------------------------------
    private async Task<ActionResult<CourseResponseDto>> SetPublishedAsync(int id, bool publish, CancellationToken ct)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw AppException.NotFound("Không tìm thấy khóa học.");
        await EnsureAsync(course, Policies.CourseOwner);
        if (publish && !await _db.Lessons.AnyAsync(l => l.CourseId == id, ct))
            throw AppException.BadRequest("Khóa học cần ít nhất 1 bài học trước khi xuất bản.");
        course.IsPublished = publish;
        course.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await _courses.GetAsync(id, User, ct);
    }

    private async Task EnsureCategoryAsync(int categoryId, CancellationToken ct)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == categoryId, ct))
            throw AppException.BadRequest("Danh mục không tồn tại.");
    }
}
