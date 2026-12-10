using System.ComponentModel.DataAnnotations;
using AiStudyHub.Api.Domain;

namespace AiStudyHub.Api.Dtos;

// ------------------------------- AUTH -------------------------------------
// Lưu ý bảo mật: RegisterDto KHÔNG có trường Role => chống mass-assignment / privilege escalation.
public class RegisterDto
{
    [Required, StringLength(120, MinimumLength = 2)] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = string.Empty;
    [Required, StringLength(100, MinimumLength = 8)] public string Password { get; set; } = string.Empty;
    [StringLength(500)] public string? LearningGoal { get; set; }
}

public class LoginDto
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = string.Empty;
    [Required, StringLength(100)] public string Password { get; set; } = string.Empty;
}

public class RefreshRequestDto
{
    [StringLength(512)] public string? RefreshToken { get; set; }
}

public class UserProfileDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? Bio { get; set; }
    public string? LearningGoal { get; set; }
    public List<string> Roles { get; set; } = new();
    public List<string> Permissions { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
}

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }
    /// <summary>Chỉ có khi Jwt:ReturnRefreshTokenInBody = true (tiện test Postman). Frontend dùng cookie HttpOnly.</summary>
    public string? RefreshToken { get; set; }
    public DateTime RefreshTokenExpiresAt { get; set; }
    public UserProfileDto User { get; set; } = new();
}

public class UpdateProfileDto
{
    [Required, StringLength(120, MinimumLength = 2)] public string FullName { get; set; } = string.Empty;
    [StringLength(500), Url] public string? AvatarUrl { get; set; }
    [StringLength(1000)] public string? Bio { get; set; }
    [StringLength(500)] public string? LearningGoal { get; set; }
}

public class ChangePasswordDto
{
    [Required] public string CurrentPassword { get; set; } = string.Empty;
    [Required, StringLength(100, MinimumLength = 8)] public string NewPassword { get; set; } = string.Empty;
}

// ------------------------------- USERS (admin) -----------------------------
public class AdminUserDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SetRoleDto
{
    [Required] public string Role { get; set; } = string.Empty;
}

// ------------------------------- COURSES -----------------------------------
public class CreateCourseDto
{
    [Required, StringLength(200, MinimumLength = 3)] public string Title { get; set; } = string.Empty;
    [StringLength(4000)] public string? Description { get; set; }
    [StringLength(500), Url] public string? ThumbnailUrl { get; set; }
    [Range(typeof(decimal), "0.01", "1000000000", ErrorMessage = "Price phải lớn hơn 0.")] public decimal Price { get; set; }
    [Required] public CourseLevel? Level { get; set; }
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
}

public class UpdateCourseDto
{
    [Required, StringLength(200, MinimumLength = 3)] public string Title { get; set; } = string.Empty;
    [StringLength(4000)] public string? Description { get; set; }
    [StringLength(500), Url] public string? ThumbnailUrl { get; set; }
    [Range(typeof(decimal), "0.01", "1000000000", ErrorMessage = "Price phải lớn hơn 0.")] public decimal Price { get; set; }
    [Required] public CourseLevel? Level { get; set; }
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
}

public class CourseQuery
{
    public string? Keyword { get; set; }
    public int? CategoryId { get; set; }
    public CourseLevel? Level { get; set; }
    /// <summary>newest | rating | popular</summary>
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
}

/// <summary>API-05.2: danh sách chỉ trả các trường cần thiết (projection).</summary>
public class CourseListItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Thumbnail { get; set; }
    public string MentorName { get; set; } = string.Empty;
    public int TotalStudents { get; set; }
    // Trường bổ sung tối thiểu phục vụ UI thẻ khóa học.
    public CourseLevel Level { get; set; }
    public decimal Price { get; set; }
    public string Category { get; set; } = string.Empty;
    public double RatingAverage { get; set; }
    public bool IsPublished { get; set; }
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class LessonSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Order { get; set; }
    public int DurationMinutes { get; set; }
    public bool IsCompleted { get; set; }
}

public class CourseResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public decimal Price { get; set; }
    public CourseLevel Level { get; set; }
    public int CategoryId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string MentorId { get; set; } = string.Empty;
    public string MentorName { get; set; } = string.Empty;
    public string? MentorBio { get; set; }
    public bool IsPublished { get; set; }
    public DateTime CreatedAt { get; set; }
    public double RatingAverage { get; set; }
    public int RatingCount { get; set; }
    public int TotalStudents { get; set; }
    public int TotalLessons { get; set; }
    public bool IsEnrolled { get; set; }
    public bool IsOwner { get; set; }
    public List<LessonSummaryDto> Lessons { get; set; } = new();
}

// ------------------------------- LESSONS -----------------------------------
public class CreateLessonDto
{
    [Required, StringLength(200, MinimumLength = 2)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(50000)] public string Content { get; set; } = string.Empty;
    [StringLength(500), Url] public string? VideoUrl { get; set; }
    [Range(0, 10000)] public int? Order { get; set; }
    [Range(0, 1440)] public int DurationMinutes { get; set; }
}

public class UpdateLessonDto
{
    [Required, StringLength(200, MinimumLength = 2)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(50000)] public string Content { get; set; } = string.Empty;
    [StringLength(500), Url] public string? VideoUrl { get; set; }
    [Range(0, 10000)] public int Order { get; set; }
    [Range(0, 1440)] public int DurationMinutes { get; set; }
}

public class LessonDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? VideoUrl { get; set; }
    public int Order { get; set; }
    public int DurationMinutes { get; set; }
    public bool IsCompleted { get; set; }
    public int? PrevLessonId { get; set; }
    public int? NextLessonId { get; set; }
    public bool CanEdit { get; set; }
}

// ------------------------------- ENROLL / REVIEW ---------------------------
public class MyCourseDto
{
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Thumbnail { get; set; }
    public string MentorName { get; set; } = string.Empty;
    public int TotalLessons { get; set; }
    public int CompletedLessons { get; set; }
    public int ProgressPercent { get; set; }
    public DateTime EnrolledAt { get; set; }
    public int? NextLessonId { get; set; }
}

public class CreateReviewDto
{
    [Range(1, 5)] public int Stars { get; set; }
    [StringLength(1000)] public string? Comment { get; set; }
}

public class ReviewDto
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int Stars { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ------------------------------- ANALYTICS ---------------------------------
public class AnalyticsDto
{
    public string Scope { get; set; } = "all";
    public int TotalCourses { get; set; }
    public int PublishedCourses { get; set; }
    public int TotalLessons { get; set; }
    public int TotalEnrollments { get; set; }
    public int? TotalUsers { get; set; }
    public int? BannedUsers { get; set; }
    public List<TopCourseDto> TopCourses { get; set; } = new();
    public List<DailyCountDto> EnrollmentsLast7Days { get; set; } = new();
    public AiUsageSummaryDto? Ai { get; set; }
}

public class TopCourseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Students { get; set; }
    public double Rating { get; set; }
}

public class DailyCountDto
{
    public string Date { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class AiUsageSummaryDto
{
    public int Requests30Days { get; set; }
    public int Failures30Days { get; set; }
    public long Tokens30Days { get; set; }
    public double AvgLatencyMs { get; set; }
}

// ------------------------------- AI ----------------------------------------
public class ChatRequestDto
{
    public int? SessionId { get; set; }
    public int? LessonId { get; set; }
    [Required, StringLength(4000)] public string Message { get; set; } = string.Empty;
    /// <summary>chat | explain | summarize</summary>
    public string? Mode { get; set; }
}

public class ChatResponseDto
{
    public int SessionId { get; set; }
    public string Reply { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int TotalTokens { get; set; }
}

public class QuizRequestDto
{
    [Range(1, int.MaxValue)] public int LessonId { get; set; }
    [Range(1, 10)] public int Count { get; set; } = 5;
}

public class QuizQuestionDto
{
    public string Question { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public int CorrectIndex { get; set; }
    public string Explanation { get; set; } = string.Empty;
}

public class QuizResponseDto
{
    public int LessonId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public List<QuizQuestionDto> Questions { get; set; } = new();
}

public class ChatSessionDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int? LessonId { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class ChatMessageDto
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ChatSessionDetailDto : ChatSessionDto
{
    public List<ChatMessageDto> Messages { get; set; } = new();
}

public class AiStatusDto
{
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public bool IsExternal { get; set; }
    public int DailyTokenLimit { get; set; }
    public long TokensUsedToday { get; set; }
}
