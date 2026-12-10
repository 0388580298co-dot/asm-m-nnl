using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace AiStudyHub.Api.Common;

/// <summary>Lỗi nghiệp vụ có mã HTTP rõ ràng; được ExceptionMiddleware chuyển thành response chuẩn.</summary>
public class AppException : Exception
{
    public int StatusCode { get; }
    public object? Errors { get; }

    public AppException(int statusCode, string message, object? errors = null) : base(message)
    {
        StatusCode = statusCode;
        Errors = errors;
    }

    public static AppException NotFound(string message = "Không tìm thấy tài nguyên.") => new(404, message);
    public static AppException Forbidden(string message = "Bạn không có quyền thực hiện thao tác này.") => new(403, message);
    public static AppException Unauthorized(string message = "Chưa đăng nhập hoặc phiên đã hết hạn.") => new(401, message);
    public static AppException BadRequest(string message, object? errors = null) => new(400, message, errors);
    public static AppException Conflict(string message) => new(409, message);
}

/// <summary>Response lỗi thống nhất: { message, statusCode, timestamp }.</summary>
public record ErrorResponse(string Message, int StatusCode, DateTime Timestamp, object? Errors = null);

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }

    public static PagedResult<T> Create(List<T> items, int page, int pageSize, int total) => new()
    {
        Items = items,
        Page = page,
        PageSize = pageSize,
        TotalItems = total,
        TotalPages = (int)Math.Ceiling(total / (double)pageSize)
    };
}

public static class ClaimsExtensions
{
    public static string? GetUserId(this ClaimsPrincipal user) => user.FindFirstValue("sub");

    public static string? GetPrimaryRole(this ClaimsPrincipal user)
    {
        // Thứ tự ưu tiên khi user (hiếm) có nhiều role.
        foreach (var r in new[] { Roles.Admin, Roles.Moderator, Roles.Mentor, Roles.Student })
            if (user.IsInRole(r)) return r;
        return null;
    }
}

public static class IdentityResultExtensions
{
    public static void ThrowIfFailed(this IdentityResult result)
    {
        if (result.Succeeded) return;
        var errors = result.Errors.Select(e => e.Description).ToArray();
        throw AppException.BadRequest(string.Join(" ", errors), errors);
    }
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Moderator = "Moderator";
    public const string Mentor = "Mentor";
    public const string Student = "Student";
    public static readonly string[] All = { Admin, Moderator, Mentor, Student };
}

/// <summary>AUTH-06: các claim quyền chi tiết (type = "permission").</summary>
public static class Permissions
{
    public const string ClaimType = "permission";
    public const string CoursePublish = "Course.Publish";
    public const string LessonEdit = "Lesson.Edit";
    public const string AnalyticsView = "Analytics.View";
    public const string StudentBan = "Student.Ban";

    private static readonly Dictionary<string, string[]> ByRole = new()
    {
        [Roles.Admin] = new[] { CoursePublish, LessonEdit, AnalyticsView, StudentBan },
        [Roles.Moderator] = new[] { LessonEdit, AnalyticsView, StudentBan },
        [Roles.Mentor] = new[] { CoursePublish, LessonEdit, AnalyticsView },
        [Roles.Student] = Array.Empty<string>()
    };

    public static IReadOnlyList<string> ForRole(string role) =>
        ByRole.TryGetValue(role, out var p) ? p : Array.Empty<string>();
}

public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string StudentOnly = "StudentOnly";
    public const string CanCreateCourse = "CanCreateCourse";
    public const string CanPublishCourse = "CanPublishCourse";
    public const string CourseOwner = "CourseOwner";
    public const string CanEditLesson = "CanEditLesson";
    public const string LessonEditClaim = "LessonEditClaim";
    public const string CanViewUsers = "CanViewUsers";
    public const string CanViewAnalytics = "CanViewAnalytics";
    public const string CanBanStudent = "CanBanStudent";
}
