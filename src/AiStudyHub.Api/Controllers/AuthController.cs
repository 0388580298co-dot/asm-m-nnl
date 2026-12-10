using AiStudyHub.Api.Common;
using AiStudyHub.Api.Dtos;
using AiStudyHub.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace AiStudyHub.Api.Controllers;

[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController : ApiControllerBase
{
    private const string RefreshCookie = "ash_rt";

    private readonly IAuthService _auth;
    private readonly ITokenService _tokens;
    private readonly JwtOptions _jwt;

    public AuthController(IAuthService auth, ITokenService tokens, IOptions<JwtOptions> jwt)
    {
        _auth = auth;
        _tokens = tokens;
        _jwt = jwt.Value;
    }

    [HttpPost("register"), AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto, CancellationToken ct)
    {
        var issued = await _auth.RegisterAsync(dto, Ip, ct);
        return StatusCode(StatusCodes.Status201Created, Respond(issued));
    }

    [HttpPost("login"), AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto, CancellationToken ct)
    {
        var issued = await _auth.LoginAsync(dto, Ip, ct);
        return Respond(issued);
    }

    /// <summary>Làm mới access token. Nhận refresh token từ cookie HttpOnly hoặc body (Postman).</summary>
    [HttpPost("refresh-token"), AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Refresh([FromBody] RefreshRequestDto? dto, CancellationToken ct)
    {
        var token = Request.Cookies[RefreshCookie];
        if (string.IsNullOrWhiteSpace(token)) token = dto?.RefreshToken;
        if (string.IsNullOrWhiteSpace(token)) throw AppException.Unauthorized("Thiếu refresh token.");

        try
        {
            var issued = await _tokens.RotateAsync(token, Ip, ct);
            return Respond(issued);
        }
        catch (AppException)
        {
            ClearCookie(); // token hỏng => xóa cookie để client không lặp lại vô ích
            throw;
        }
    }

    /// <summary>JWT-04: thu hồi refresh token. Cho phép gọi khi access token đã hết hạn.</summary>
    [HttpPost("logout"), AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] RefreshRequestDto? dto, CancellationToken ct)
    {
        var token = Request.Cookies[RefreshCookie];
        if (string.IsNullOrWhiteSpace(token)) token = dto?.RefreshToken;
        if (!string.IsNullOrWhiteSpace(token)) await _tokens.RevokeAsync(token, ct);
        ClearCookie();
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken ct) =>
        await _auth.GetProfileAsync(UserId, ct);

    [HttpPut("me")]
    public async Task<ActionResult<UserProfileDto>> UpdateMe(UpdateProfileDto dto, CancellationToken ct) =>
        await _auth.UpdateProfileAsync(UserId, dto, ct);

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto, CancellationToken ct)
    {
        await _auth.ChangePasswordAsync(UserId, dto, ct);
        ClearCookie();
        return NoContent();
    }

    // ----------------------------------------------------------------------
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    private AuthResponseDto Respond(IssuedTokens t)
    {
        Response.Cookies.Append(RefreshCookie, t.RefreshToken, new CookieOptions
        {
            HttpOnly = true,                       // JS không đọc được => chống XSS đánh cắp
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Strict,        // chống CSRF
            Path = "/api/auth",                    // chỉ gửi tới endpoint auth
            Expires = t.RefreshExpiresAt
        });

        return new AuthResponseDto
        {
            AccessToken = t.AccessToken,
            AccessTokenExpiresAt = t.AccessExpiresAt,
            RefreshToken = _jwt.ReturnRefreshTokenInBody ? t.RefreshToken : null,
            RefreshTokenExpiresAt = t.RefreshExpiresAt,
            User = AuthService.Map(t.User, t.Roles, t.Permissions)
        };
    }

    private void ClearCookie() =>
        Response.Cookies.Delete(RefreshCookie, new CookieOptions { Path = "/api/auth" });
}
