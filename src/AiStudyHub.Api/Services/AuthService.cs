using AiStudyHub.Api.Common;
using AiStudyHub.Api.Data;
using AiStudyHub.Api.Domain;
using AiStudyHub.Api.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AiStudyHub.Api.Services;

public interface IAuthService
{
    Task<IssuedTokens> RegisterAsync(RegisterDto dto, string? ip, CancellationToken ct);
    Task<IssuedTokens> LoginAsync(LoginDto dto, string? ip, CancellationToken ct);
    Task<UserProfileDto> GetProfileAsync(string userId, CancellationToken ct);
    Task<UserProfileDto> UpdateProfileAsync(string userId, UpdateProfileDto dto, CancellationToken ct);
    Task ChangePasswordAsync(string userId, ChangePasswordDto dto, CancellationToken ct);
}

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly ITokenService _tokens;
    private readonly AppDbContext _db;
    private readonly ILogger<AuthService> _logger;

    public AuthService(UserManager<ApplicationUser> users, ITokenService tokens, AppDbContext db, ILogger<AuthService> logger)
    {
        _users = users;
        _tokens = tokens;
        _db = db;
        _logger = logger;
    }

    public async Task<IssuedTokens> RegisterAsync(RegisterDto dto, string? ip, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _users.FindByEmailAsync(email) is not null)
            throw AppException.Conflict("Email này đã được đăng ký.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = dto.FullName.Trim(),
            LearningGoal = dto.LearningGoal?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        (await _users.CreateAsync(user, dto.Password)).ThrowIfFailed();
        // Đăng ký công khai LUÔN là Student. Role cao hơn chỉ Admin mới cấp được.
        (await _users.AddToRoleAsync(user, Roles.Student)).ThrowIfFailed();
        await PermissionSync.SyncAsync(_users, user, Roles.Student);

        _logger.LogInformation("User registered {UserId}", user.Id);
        return await _tokens.IssueAsync(user, ip, ct);
    }

    public async Task<IssuedTokens> LoginAsync(LoginDto dto, string? ip, CancellationToken ct)
    {
        var user = await _users.FindByEmailAsync(dto.Email.Trim());
        // Thông báo chung để không lộ email nào tồn tại (user enumeration).
        var invalid = AppException.Unauthorized("Email hoặc mật khẩu không đúng.");
        if (user is null) throw invalid;

        if (await _users.IsLockedOutAsync(user))
            throw new AppException(429, "Tài khoản tạm khóa do đăng nhập sai nhiều lần. Hãy thử lại sau 5 phút.");

        if (!await _users.CheckPasswordAsync(user, dto.Password))
        {
            await _users.AccessFailedAsync(user);
            throw invalid;
        }
        if (!user.IsActive) throw AppException.Forbidden("Tài khoản của bạn đã bị vô hiệu hóa.");

        await _users.ResetAccessFailedCountAsync(user);
        _logger.LogInformation("User logged in {UserId}", user.Id);
        return await _tokens.IssueAsync(user, ip, ct);
    }

    public async Task<UserProfileDto> GetProfileAsync(string userId, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(userId) ?? throw AppException.NotFound("Không tìm thấy người dùng.");
        return await ToProfileAsync(user);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(string userId, UpdateProfileDto dto, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(userId) ?? throw AppException.NotFound("Không tìm thấy người dùng.");
        user.FullName = dto.FullName.Trim();
        user.AvatarUrl = string.IsNullOrWhiteSpace(dto.AvatarUrl) ? null : dto.AvatarUrl.Trim();
        user.Bio = dto.Bio?.Trim();
        user.LearningGoal = dto.LearningGoal?.Trim();
        (await _users.UpdateAsync(user)).ThrowIfFailed();
        return await ToProfileAsync(user);
    }

    public async Task ChangePasswordAsync(string userId, ChangePasswordDto dto, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(userId) ?? throw AppException.NotFound("Không tìm thấy người dùng.");
        (await _users.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword)).ThrowIfFailed();
        // Đổi mật khẩu => mọi phiên refresh cũ bị thu hồi.
        await _tokens.RevokeAllForUserAsync(userId, ct);
    }

    public async Task<UserProfileDto> ToProfileAsync(ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        var perms = (await _users.GetClaimsAsync(user)).Where(c => c.Type == Permissions.ClaimType)
            .Select(c => c.Value).Distinct().ToList();
        return Map(user, roles, perms);
    }

    public static UserProfileDto Map(ApplicationUser u, IEnumerable<string> roles, IEnumerable<string> perms) => new()
    {
        Id = u.Id,
        Email = u.Email ?? string.Empty,
        FullName = u.FullName,
        AvatarUrl = u.AvatarUrl,
        Bio = u.Bio,
        LearningGoal = u.LearningGoal,
        Roles = roles.ToList(),
        Permissions = perms.ToList(),
        CreatedAt = u.CreatedAt,
        IsActive = u.IsActive
    };
}

/// <summary>Đồng bộ claim quyền (permission) theo role của user.</summary>
public static class PermissionSync
{
    public static async Task SyncAsync(UserManager<ApplicationUser> users, ApplicationUser user, string role)
    {
        var existing = (await users.GetClaimsAsync(user)).Where(c => c.Type == Permissions.ClaimType).ToList();
        if (existing.Count > 0) (await users.RemoveClaimsAsync(user, existing)).ThrowIfFailed();

        var wanted = Permissions.ForRole(role).Select(p => new System.Security.Claims.Claim(Permissions.ClaimType, p)).ToList();
        if (wanted.Count > 0) (await users.AddClaimsAsync(user, wanted)).ThrowIfFailed();
    }
}
