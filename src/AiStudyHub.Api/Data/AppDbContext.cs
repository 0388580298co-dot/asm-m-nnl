using AiStudyHub.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AiStudyHub.Api.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<LessonProgress> LessonProgresses => Set<LessonProgress>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<AiUsageLog> AiUsageLogs => Set<AiUsageLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(120).IsRequired();
            e.HasIndex(u => u.IsActive);
        });

        b.Entity<RefreshToken>(e =>
        {
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasOne(t => t.User).WithMany(u => u.RefreshTokens).HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Ignore(t => t.IsActive);
        });

        b.Entity<Course>(e =>
        {
            e.Property(c => c.Price).HasPrecision(18, 2);
            e.Property(c => c.Level).HasConversion<string>().HasMaxLength(20);
            // Restrict: tránh multiple cascade paths trên SQL Server, không xóa Mentor kéo theo Course.
            e.HasOne(c => c.Mentor).WithMany().HasForeignKey(c => c.MentorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.Category).WithMany(c => c.Courses).HasForeignKey(c => c.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(c => new { c.IsPublished, c.CreatedAt });
            e.HasIndex(c => new { c.IsPublished, c.RatingAverage });
            e.HasIndex(c => c.MentorId);
            e.HasIndex(c => c.CategoryId);
            e.HasIndex(c => c.Title);
        });

        b.Entity<Lesson>(e =>
        {
            e.HasOne(l => l.Course).WithMany(c => c.Lessons).HasForeignKey(l => l.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(l => new { l.CourseId, l.Order });
        });

        b.Entity<Enrollment>(e =>
        {
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Course).WithMany(c => c.Enrollments).HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.CourseId }).IsUnique();
            e.HasIndex(x => x.EnrolledAt);
        });

        b.Entity<LessonProgress>(e =>
        {
            e.HasOne(p => p.Lesson).WithMany().HasForeignKey(p => p.LessonId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(p => new { p.UserId, p.LessonId }).IsUnique();
        });

        b.Entity<Review>(e =>
        {
            e.HasOne(r => r.Course).WithMany(c => c.Reviews).HasForeignKey(r => r.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(r => new { r.CourseId, r.UserId }).IsUnique();
        });

        b.Entity<ChatSession>(e =>
        {
            e.HasIndex(s => new { s.UserId, s.UpdatedAt });
        });

        b.Entity<ChatMessage>(e =>
        {
            e.HasOne(m => m.Session).WithMany(s => s.Messages).HasForeignKey(m => m.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(m => new { m.SessionId, m.CreatedAt });
        });

        b.Entity<AiUsageLog>(e =>
        {
            e.HasIndex(l => new { l.UserId, l.CreatedAt });
        });
    }
}
