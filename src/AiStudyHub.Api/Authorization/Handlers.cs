using AiStudyHub.Api.Common;
using AiStudyHub.Api.Domain;
using Microsoft.AspNetCore.Authorization;

namespace AiStudyHub.Api.Authorization;

// ---------------------------------------------------------------------------
// AUTH-07: Policy-based authorization với resource (business logic nằm ở handler,
// không nằm trong controller).
// ---------------------------------------------------------------------------

/// <summary>
/// Chỉnh sửa lesson: được phép nếu
///   (a) Mentor VÀ là chủ khóa học chứa lesson, hoặc
///   (b) Moderator (kiểm duyệt nội dung toàn hệ thống), hoặc
///   (c) Admin.
/// Handler "fail closed": thiếu dữ liệu Course hoặc thiếu user id => không Succeed.
/// Policy còn yêu cầu thêm claim Lesson.Edit (xem Program.cs) nên cần CẢ HAI lớp kiểm tra.
/// </summary>
public class LessonEditRequirement : IAuthorizationRequirement { }

public class LessonEditHandler : AuthorizationHandler<LessonEditRequirement, Lesson>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, LessonEditRequirement requirement, Lesson lesson)
    {
        var userId = context.User.GetUserId();
        if (string.IsNullOrEmpty(userId)) return Task.CompletedTask;

        if (context.User.IsInRole(Roles.Admin) || context.User.IsInRole(Roles.Moderator))
        {
            context.Succeed(requirement);
        }
        else if (context.User.IsInRole(Roles.Mentor)
                 && lesson.Course is not null
                 && lesson.Course.MentorId == userId)
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}

/// <summary>Sửa/xóa/publish khóa học: chỉ Admin hoặc Mentor sở hữu khóa học đó.</summary>
public class CourseOwnerRequirement : IAuthorizationRequirement { }

public class CourseOwnerHandler : AuthorizationHandler<CourseOwnerRequirement, Course>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, CourseOwnerRequirement requirement, Course course)
    {
        var userId = context.User.GetUserId();
        if (string.IsNullOrEmpty(userId)) return Task.CompletedTask;

        if (context.User.IsInRole(Roles.Admin)
            || (context.User.IsInRole(Roles.Mentor) && course.MentorId == userId))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}

/// <summary>Đối tượng bị ban: id + role hiện tại.</summary>
public record BanTarget(string UserId, string? Role);

/// <summary>
/// Ban/unban: không ai tự ban mình; không ai ban được Admin;
/// Moderator chỉ ban được Student; Admin ban được Student/Mentor/Moderator.
/// </summary>
public class BanTargetRequirement : IAuthorizationRequirement { }

public class BanTargetHandler : AuthorizationHandler<BanTargetRequirement, BanTarget>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, BanTargetRequirement requirement, BanTarget target)
    {
        var actorId = context.User.GetUserId();
        if (string.IsNullOrEmpty(actorId) || actorId == target.UserId) return Task.CompletedTask;
        if (target.Role == Roles.Admin) return Task.CompletedTask;

        if (context.User.IsInRole(Roles.Admin))
            context.Succeed(requirement);
        else if (context.User.IsInRole(Roles.Moderator) && target.Role == Roles.Student)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
