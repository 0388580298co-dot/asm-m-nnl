using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AiStudyHub.Api.Common;
using AiStudyHub.Api.Data;
using AiStudyHub.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AiStudyHub.Api.Services;

public class JwtOptions
{
    public string Issuer { get; set; } = "AiStudyHub";
    public string Audience { get; set; } = "AiStudyHubClients";
    public string Key { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;   // AUTH-04: 15 phút
    public int RefreshTokenDays { get; set; } = 7;      // AUTH-04: 7 ngày
    public bool ReturnRefreshTokenInBody { get; set; } = true;
}

public record IssuedTokens(
    string AccessToken, DateTime AccessExpiresAt,
    string RefreshToken, DateTime RefreshExpiresAt,
    ApplicationUser User, IList<string> Roles, List<string> Permissions);

public interface ITokenService
{
    Task<IssuedTokens> IssueAsync(ApplicationUser user, string? ip, CancellationToken ct = default);
    Task<IssuedTokens> RotateAsync(string refreshToken, string? ip, CancellationToken ct = default);
    Task RevokeAsync(string refreshToken, CancellationToken ct = default);
    Task RevokeAllForUserAsync(string userId, CancellationToken ct = default);
}

public class TokenService : ITokenService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly JwtOptions _opt;

    public TokenService(AppDbContext db, UserManager<ApplicationUser> users, IOptions<JwtOptions> opt)
    {
        _db = db;
        _users = users;
        _opt = opt.Value;
    }

    public async Task<IssuedTokens> IssueAsync(ApplicationUser user, string? ip, CancellationToken ct = default)
    {
        var (access, accessExp, roles, perms) = await BuildAccessTokenAsync(user);
        var (raw, refreshExp) = await CreateRefreshTokenAsync(user.Id, ip, ct);
        await _db.SaveChangesAsync(ct);
        return new IssuedTokens(access, accessExp, raw, refreshExp, user, roles, perms);
    }

    /// <summary>
    /// Refresh token ROTATION + REUSE DETECTION:
    /// - Mỗi lần refresh, token cũ bị thu hồi và thay bằng token mới.
    /// - Nếu một token ĐÃ thu hồi bị dùng lại (dấu hiệu bị đánh cắp) => thu hồi toàn bộ token của user.
    /// </summary>
    public async Task<IssuedTokens> RotateAsync(string refreshToken, string? ip, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var stored = await _db.RefreshTokens.Include(t => t.User).FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null) throw AppException.Unauthorized("Refresh token không hợp lệ.");

        if (stored.RevokedAt is not null)
        {
            await RevokeAllForUserAsync(stored.UserId, ct);
            throw AppException.Unauthorized("Refresh token đã bị thu hồi. Vui lòng đăng nhập lại.");
        }
        if (stored.ExpiresAt <= DateTime.UtcNow) throw AppException.Unauthorized("Refresh token đã hết hạn.");
        if (!stored.User.IsActive) throw AppException.Unauthorized("Tài khoản đã bị vô hiệu hóa.");

        var (access, accessExp, roles, perms) = await BuildAccessTokenAsync(stored.User);
        var (raw, refreshExp) = await CreateRefreshTokenAsync(stored.UserId, ip, ct);

        stored.RevokedAt = DateTime.UtcNow;
        stored.ReplacedByTokenHash = Hash(raw);
        await _db.SaveChangesAsync(ct);

        return new IssuedTokens(access, accessExp, raw, refreshExp, stored.User, roles, perms);
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is { RevokedAt: null })
        {
            stored.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task RevokeAllForUserAsync(string userId, CancellationToken ct = default)
    {
        await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow), ct);
    }

    // ----------------------------------------------------------------------
    private async Task<(string token, DateTime exp, IList<string> roles, List<string> perms)> BuildAccessTokenAsync(
        ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        var perms = (await _users.GetClaimsAsync(user))
            .Where(c => c.Type == Permissions.ClaimType)
            .Select(c => c.Value).Distinct().ToList();

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("name", user.FullName)
        };
        claims.AddRange(roles.Select(r => new Claim("role", r)));
        claims.AddRange(perms.Select(p => new Claim(Permissions.ClaimType, p)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.Key));
        var exp = DateTime.UtcNow.AddMinutes(_opt.AccessTokenMinutes);
        var jwt = new JwtSecurityToken(
            issuer: _opt.Issuer,
            audience: _opt.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: exp,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(jwt), exp, roles, perms);
    }

    private Task<(string raw, DateTime exp)> CreateRefreshTokenAsync(string userId, string? ip, CancellationToken ct)
    {
        var raw = Base64Url(RandomNumberGenerator.GetBytes(64));
        var exp = DateTime.UtcNow.AddDays(_opt.RefreshTokenDays);
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(raw),
            ExpiresAt = exp,
            CreatedByIp = ip?.Length > 64 ? ip[..64] : ip
        });
        return Task.FromResult((raw, exp));
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
