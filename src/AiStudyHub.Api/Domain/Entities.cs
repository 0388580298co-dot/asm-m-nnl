using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace AiStudyHub.Api.Domain;

public enum CourseLevel { Beginner = 0, Intermediate = 1, Advanced = 2 }

/// <summary>AUTH-02: IdentityUser mở rộng với thông tin hồ sơ học tập.</summary>
public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(120)] public string FullName { get; set; } = string.Empty;
    [MaxLength(500)] public string? AvatarUrl { get; set; }
    [MaxLength(1000)] public string? Bio { get; set; }
    [MaxLength(500)] public string? LearningGoal { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}

/// <summary>Refresh token chỉ lưu HASH (SHA-256), không lưu token gốc.</summary>
public class RefreshToken
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    [Required, MaxLength(64)] public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    [MaxLength(64)] public string? ReplacedByTokenHash { get; set; }
    [MaxLength(64)] public string? CreatedByIp { get; set; }

    public bool IsActive => RevokedAt == null && ExpiresAt > DateTime.UtcNow;
}

public class Category
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public class Course
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(4000)] public string? Description { get; set; }
    [MaxLength(500)] public string? ThumbnailUrl { get; set; }
    public decimal Price { get; set; }
    public CourseLevel Level { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    [Required] public string MentorId { get; set; } = string.Empty;
    public ApplicationUser Mentor { get; set; } = null!;
    public bool IsPublished { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    /// <summary>Denormalized để sort theo rating không cần AVG() trên mỗi request.</summary>
    public double RatingAverage { get; set; }
    public int RatingCount { get; set; }

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}

public class Lesson
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    [MaxLength(500)] public string? VideoUrl { get; set; }
    public int Order { get; set; }
    public int DurationMinutes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Enrollment
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
}

public class LessonProgress
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    public int LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
}

public class Review
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    [Required] public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public int Stars { get; set; }
    [MaxLength(1000)] public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ChatSession
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    /// <summary>Không đặt FK để lịch sử chat không bị ràng buộc khi xóa bài học.</summary>
    public int? LessonId { get; set; }
    [MaxLength(200)] public string Title { get; set; } = "Cuộc trò chuyện mới";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}

public class ChatMessage
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public ChatSession Session { get; set; } = null!;
    /// <summary>"user" hoặc "assistant".</summary>
    [Required, MaxLength(16)] public string Role { get; set; } = "user";
    [Required] public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Theo dõi mức sử dụng AI (token, độ trễ, lỗi) cho từng người dùng.</summary>
public class AiUsageLog
{
    public long Id { get; set; }
    [Required, MaxLength(450)] public string UserId { get; set; } = string.Empty;
    [Required, MaxLength(32)] public string Action { get; set; } = string.Empty;
    [MaxLength(32)] public string Provider { get; set; } = string.Empty;
    [MaxLength(64)] public string Model { get; set; } = string.Empty;
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public int DurationMs { get; set; }
    public bool Success { get; set; }
    [MaxLength(500)] public string? Error { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
